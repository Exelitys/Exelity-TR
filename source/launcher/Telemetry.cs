// SPDX-License-Identifier: GPL-3.0-or-later
// EXELITY v0.1.0 Beta — Real hardware sensors (Win32 + NVML) & DARNER_BENCH_CSV telemetry reader
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace ExelityLauncher
{
    internal sealed class TelemetrySnapshot
    {
        public bool HasFrameData;
        public double? RealFps;
        public double? FgDisplayedFps;
        public double? Low1Fps;
        public double? AvgFrameMs;
        public double? P99FrameMs;
        public double[] RecentFrameMs = new double[0];

        public double? CpuPercent;
        public double? GpuPercent;
        public int? GpuTempC;
        public double? RamUsedGb;
        public double? RamTotalGb;
        public double? VramUsedMb;
        public double? VramTotalMb;
        public double? SharedGpuMb;
        public string SourceLabel = "";
    }

    internal sealed class TelemetryCollector : IDisposable
    {
        // Win32 CPU usage via GetSystemTimes
        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public uint Low;
            public uint High;
            public ulong ToUInt64() { return ((ulong)High << 32) | Low; }
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);

        [StructLayout(LayoutKind.Sequential)]
        private struct MEMORYSTATUSEX
        {
            public uint dwLength;
            public uint dwMemoryLoad;
            public ulong ullTotalPhys;
            public ulong ullAvailPhys;
            public ulong ullTotalPageFile;
            public ulong ullAvailPageFile;
            public ulong ullTotalVirtual;
            public ulong ullAvailVirtual;
            public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

        // Dynamic NVML (nvml.dll) loader — zero crash if non-NVIDIA or absent
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr LoadLibrary(string lpFileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Ansi, SetLastError = true)]
        private static extern IntPtr GetProcAddress(IntPtr hModule, string procName);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FreeLibrary(IntPtr hModule);

        [StructLayout(LayoutKind.Sequential)]
        private struct NvmlUtilization
        {
            public uint Gpu;
            public uint Memory;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct NvmlMemory
        {
            public ulong Total;
            public ulong Free;
            public ulong Used;
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlInitDelegate();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlShutdownDelegate();
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlGetHandleDelegate(uint index, out IntPtr device);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlGetUtilDelegate(IntPtr device, out NvmlUtilization util);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlGetTempDelegate(IntPtr device, uint sensorType, out uint temp);
        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate int NvmlGetMemDelegate(IntPtr device, out NvmlMemory mem);

        private ulong _prevIdle;
        private ulong _prevKernel;
        private ulong _prevUser;
        private bool _hasCpuSample;

        private IntPtr _nvmlModule = IntPtr.Zero;
        private IntPtr _nvmlDevice = IntPtr.Zero;
        private NvmlShutdownDelegate _nvmlShutdown;
        private NvmlGetUtilDelegate _nvmlGetUtil;
        private NvmlGetTempDelegate _nvmlGetTemp;
        private NvmlGetMemDelegate _nvmlGetMem;
        private bool _nvmlReady;

        public TelemetryCollector()
        {
            SampleCpu(); // prime delta
            TryInitNvml();
        }

        private void TryInitNvml()
        {
            try
            {
                string[] candidates =
                {
                    "nvml.dll",
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NVIDIA Corporation", "NVSMI", "nvml.dll")
                };
                foreach (string c in candidates)
                {
                    _nvmlModule = LoadLibrary(c);
                    if (_nvmlModule != IntPtr.Zero) break;
                }
                if (_nvmlModule == IntPtr.Zero) return;

                IntPtr pInit = GetProcAddress(_nvmlModule, "nvmlInit_v2");
                if (pInit == IntPtr.Zero) pInit = GetProcAddress(_nvmlModule, "nvmlInit");
                IntPtr pShut = GetProcAddress(_nvmlModule, "nvmlShutdown");
                IntPtr pHandle = GetProcAddress(_nvmlModule, "nvmlDeviceGetHandleByIndex_v2");
                if (pHandle == IntPtr.Zero) pHandle = GetProcAddress(_nvmlModule, "nvmlDeviceGetHandleByIndex");
                IntPtr pUtil = GetProcAddress(_nvmlModule, "nvmlDeviceGetUtilizationRates");
                IntPtr pTemp = GetProcAddress(_nvmlModule, "nvmlDeviceGetTemperature");
                IntPtr pMem = GetProcAddress(_nvmlModule, "nvmlDeviceGetMemoryInfo");

                if (pInit == IntPtr.Zero || pHandle == IntPtr.Zero) return;

                var init = (NvmlInitDelegate)Marshal.GetDelegateForFunctionPointer(pInit, typeof(NvmlInitDelegate));
                if (init() != 0) return;

                var getHandle = (NvmlGetHandleDelegate)Marshal.GetDelegateForFunctionPointer(pHandle, typeof(NvmlGetHandleDelegate));
                if (getHandle(0, out _nvmlDevice) != 0 || _nvmlDevice == IntPtr.Zero) return;

                if (pShut != IntPtr.Zero) _nvmlShutdown = (NvmlShutdownDelegate)Marshal.GetDelegateForFunctionPointer(pShut, typeof(NvmlShutdownDelegate));
                if (pUtil != IntPtr.Zero) _nvmlGetUtil = (NvmlGetUtilDelegate)Marshal.GetDelegateForFunctionPointer(pUtil, typeof(NvmlGetUtilDelegate));
                if (pTemp != IntPtr.Zero) _nvmlGetTemp = (NvmlGetTempDelegate)Marshal.GetDelegateForFunctionPointer(pTemp, typeof(NvmlGetTempDelegate));
                if (pMem != IntPtr.Zero) _nvmlGetMem = (NvmlGetMemDelegate)Marshal.GetDelegateForFunctionPointer(pMem, typeof(NvmlGetMemDelegate));
                _nvmlReady = true;
            }
            catch
            {
                _nvmlReady = false;
            }
        }

        private double? SampleCpu()
        {
            FILETIME idle, kernel, user;
            if (!GetSystemTimes(out idle, out kernel, out user)) return null;
            ulong i = idle.ToUInt64(), k = kernel.ToUInt64(), u = user.ToUInt64();
            if (!_hasCpuSample)
            {
                _prevIdle = i; _prevKernel = k; _prevUser = u; _hasCpuSample = true;
                return null;
            }
            ulong di = i - _prevIdle;
            ulong dk = k - _prevKernel;
            ulong du = u - _prevUser;
            _prevIdle = i; _prevKernel = k; _prevUser = u;

            ulong total = dk + du;
            if (total == 0) return 0.0;
            double busy = (double)(total > di ? (total - di) : 0UL) * 100.0 / total;
            return Math.Max(0.0, Math.Min(100.0, busy));
        }

        public TelemetrySnapshot Capture(string benchCsvPath, bool frameGenActive)
        {
            var snap = new TelemetrySnapshot();

            // 1. Live CPU %
            snap.CpuPercent = SampleCpu();

            // 2. Live System RAM
            try
            {
                var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
                if (GlobalMemoryStatusEx(ref mem) && mem.ullTotalPhys > 0)
                {
                    snap.RamTotalGb = mem.ullTotalPhys / (1024.0 * 1024.0 * 1024.0);
                    snap.RamUsedGb = (mem.ullTotalPhys - mem.ullAvailPhys) / (1024.0 * 1024.0 * 1024.0);
                }
            }
            catch { }

            // 3. Live NVIDIA NVML GPU %, Temp °C, VRAM MB
            if (_nvmlReady && _nvmlDevice != IntPtr.Zero)
            {
                try
                {
                    if (_nvmlGetUtil != null)
                    {
                        NvmlUtilization u;
                        if (_nvmlGetUtil(_nvmlDevice, out u) == 0) snap.GpuPercent = u.Gpu;
                    }
                    if (_nvmlGetTemp != null)
                    {
                        uint t;
                        if (_nvmlGetTemp(_nvmlDevice, 0, out t) == 0) snap.GpuTempC = (int)t;
                    }
                    if (_nvmlGetMem != null)
                    {
                        NvmlMemory m;
                        if (_nvmlGetMem(_nvmlDevice, out m) == 0 && m.Total > 0)
                        {
                            snap.VramUsedMb = m.Used / (1024.0 * 1024.0);
                            snap.VramTotalMb = m.Total / (1024.0 * 1024.0);
                        }
                    }
                }
                catch { }
            }

            // 4. Parse DARNER_BENCH_CSV (live or recorded session)
            if (!string.IsNullOrEmpty(benchCsvPath) && File.Exists(benchCsvPath))
            {
                snap.SourceLabel = Path.GetFileName(benchCsvPath);
                ReadBenchCsv(benchCsvPath, snap, frameGenActive);
            }

            return snap;
        }

        private static void ReadBenchCsv(string path, TelemetrySnapshot snap, bool frameGenActive)
        {
            try
            {
                var lines = new List<string>();
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (var sr = new StreamReader(fs))
                {
                    string header = sr.ReadLine();
                    if (string.IsNullOrEmpty(header)) return;
                    lines.Add(header);

                    // Keep tail up to 240 rows for responsive rolling metrics + graph
                    var ring = new Queue<string>(245);
                    string row;
                    while ((row = sr.ReadLine()) != null)
                    {
                        if (row.Length == 0) continue;
                        if (ring.Count >= 240) ring.Dequeue();
                        ring.Enqueue(row);
                    }
                    lines.AddRange(ring);
                }

                if (lines.Count <= 1) return;

                string[] cols = lines[0].Split(',');
                int idxFrameMs = Array.IndexOf(cols, "frame_ms");
                int idxVramUsed = Array.IndexOf(cols, "vram_used_mb");
                int idxVramBudget = Array.IndexOf(cols, "vram_budget_mb");
                int idxShared = Array.IndexOf(cols, "shared_used_mb");
                if (idxFrameMs < 0) return;

                var frameTimes = new List<double>(lines.Count - 1);
                double? lastVram = null, lastBudget = null, lastShared = null;

                for (int i = 1; i < lines.Count; i++)
                {
                    string[] parts = lines[i].Split(',');
                    if (parts.Length <= idxFrameMs) continue;
                    double ms;
                    if (double.TryParse(parts[idxFrameMs], NumberStyles.Float, CultureInfo.InvariantCulture, out ms) && ms > 0.1 && ms < 5000.0)
                    {
                        frameTimes.Add(ms);
                    }
                    double tmp;
                    if (idxVramUsed >= 0 && parts.Length > idxVramUsed && double.TryParse(parts[idxVramUsed], NumberStyles.Float, CultureInfo.InvariantCulture, out tmp) && tmp > 0)
                        lastVram = tmp;
                    if (idxVramBudget >= 0 && parts.Length > idxVramBudget && double.TryParse(parts[idxVramBudget], NumberStyles.Float, CultureInfo.InvariantCulture, out tmp) && tmp > 0)
                        lastBudget = tmp;
                    if (idxShared >= 0 && parts.Length > idxShared && double.TryParse(parts[idxShared], NumberStyles.Float, CultureInfo.InvariantCulture, out tmp) && tmp >= 0)
                        lastShared = tmp;
                }

                if (frameTimes.Count == 0) return;

                snap.HasFrameData = true;
                snap.RecentFrameMs = frameTimes.Skip(Math.Max(0, frameTimes.Count - 160)).ToArray();

                double avgMs = frameTimes.Average();
                snap.AvgFrameMs = avgMs;
                snap.RealFps = avgMs > 0 ? (1000.0 / avgMs) : (double?)null;
                if (frameGenActive && snap.RealFps.HasValue)
                {
                    snap.FgDisplayedFps = snap.RealFps.Value * 2.0;
                }

                var sorted = frameTimes.OrderBy(x => x).ToArray();
                int p99Idx = Math.Min(sorted.Length - 1, (int)Math.Floor(sorted.Length * 0.99));
                snap.P99FrameMs = sorted[p99Idx];
                snap.Low1Fps = sorted[p99Idx] > 0 ? (1000.0 / sorted[p99Idx]) : (double?)null;

                if (lastVram.HasValue) snap.VramUsedMb = lastVram.Value;
                if (lastBudget.HasValue && !snap.VramTotalMb.HasValue) snap.VramTotalMb = lastBudget.Value;
                if (lastShared.HasValue) snap.SharedGpuMb = lastShared.Value;
            }
            catch { }
        }

        public void Dispose()
        {
            try
            {
                if (_nvmlReady && _nvmlShutdown != null) _nvmlShutdown();
            }
            catch { }
            if (_nvmlModule != IntPtr.Zero)
            {
                try { FreeLibrary(_nvmlModule); } catch { }
                _nvmlModule = IntPtr.Zero;
            }
            _nvmlReady = false;
        }
    }
}
