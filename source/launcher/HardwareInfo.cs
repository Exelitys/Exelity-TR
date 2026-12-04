// SPDX-License-Identifier: GPL-3.0-or-later
// EXELITY v0.1.0 Beta — Live hardware detection (DXGI VRAM, WMI CPU/RAM, RtlGetVersion OS)
using System;
using System.Collections.Generic;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace ExelityLauncher
{
    internal sealed class HardwareProfile
    {
        public string CpuName = "";
        public int CpuCores;
        public int CpuLogical;
        public string GpuName = "";
        public uint GpuVendorId; // 0x10DE = NVIDIA, 0x1002 = AMD, 0x8086 = Intel
        public ulong DedicatedVramBytes;
        public ulong SharedGpuBytes;
        public ulong RamTotalBytes;
        public int RamSpeedMhz;
        public string RamDdrType = "";
        public string OsDisplay = "";
        public uint OsMajor;
        public uint OsMinor;
        public uint OsBuild;
        public bool IsWin11;
        public bool Is64Bit;

        public double VramGb { get { return DedicatedVramBytes / (1024.0 * 1024.0 * 1024.0); } }
        public double RamGb { get { return RamTotalBytes / (1024.0 * 1024.0 * 1024.0); } }
        public bool IsNvidia { get { return GpuVendorId == 0x10DE || GpuName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0; } }
        public bool IsNvidiaRtx { get { return IsNvidia && GpuName.IndexOf("RTX", StringComparison.OrdinalIgnoreCase) >= 0; } }
        public bool SupportsFrameGen
        {
            get
            {
                if (!IsNvidiaRtx) return false;
                // RTX 40xx / RTX 50xx / RTX PRO 4000-6000 Ada/Blackwell
                var m = Regex.Match(GpuName, @"RTX\s*(?:PRO\s*)?(\d{4})", RegexOptions.IgnoreCase);
                if (m.Success)
                {
                    int model;
                    if (int.TryParse(m.Groups[1].Value, out model))
                    {
                        return model >= 4000;
                    }
                }
                return false;
            }
        }

        public bool SupportsDlss { get { return IsNvidiaRtx; } }
        public bool SupportsReflex { get { return IsNvidiaRtx; } }
        public bool Supports4K { get { return VramGb >= 11.5; } }
        public bool Supports1440p { get { return VramGb >= 7.5; } }

        public string CompatibilityLevel // "ok", "warn", "fail"
        {
            get
            {
                if (!Is64Bit || OsMajor < 10 || DedicatedVramBytes == 0) return "fail";
                if (VramGb < 5.5 || RamGb < 11.5 || !IsWin11) return "warn";
                return "ok";
            }
        }

        public string RecommendedProfileKey // "low", "balanced", "high", "ultra"
        {
            get
            {
                if (VramGb >= 15.0 && RamGb >= 28.0) return "ultra";
                if (VramGb >= 9.5 && RamGb >= 15.0) return "high";
                if (VramGb >= 7.2 && RamGb >= 14.0) return "balanced";
                return "low";
            }
        }

        public string FormatRam()
        {
            if (RamTotalBytes == 0) return "—";
            long gb = (long)Math.Round(RamGb);
            string ddr = string.IsNullOrEmpty(RamDdrType) ? "" : " " + RamDdrType;
            string mhz = RamSpeedMhz > 0 ? " (" + RamSpeedMhz + " MHz)" : "";
            return gb + " GB" + ddr + mhz;
        }

        public string FormatVram()
        {
            if (DedicatedVramBytes == 0) return "—";
            double gb = VramGb;
            if (Math.Abs(gb - Math.Round(gb)) < 0.25) return ((int)Math.Round(gb)) + " GB";
            return gb.ToString("0.0") + " GB";
        }
    }

    internal static class HardwareDetector
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct RtlOsVersionInfoW
        {
            public uint Size;
            public uint Major;
            public uint Minor;
            public uint Build;
            public uint PlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string CsdVersion;
        }

        [DllImport("ntdll.dll")]
        private static extern int RtlGetVersion(ref RtlOsVersionInfoW info);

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

        // Minimal DXGI COM interop to obtain exact DedicatedVideoMemory (>4 GB)
        [DllImport("dxgi.dll")]
        private static extern int CreateDXGIFactory1(ref Guid riid, out IntPtr ppFactory);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DXGI_ADAPTER_DESC1
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string Description;
            public uint VendorId;
            public uint DeviceId;
            public uint SubSysId;
            public uint Revision;
            public UIntPtr DedicatedVideoMemory;
            public UIntPtr DedicatedSystemMemory;
            public UIntPtr SharedSystemMemory;
            public long AdapterLuid;
            public uint Flags;
        }

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int EnumAdapters1Delegate(IntPtr factory, uint index, out IntPtr adapter);

        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        private delegate int GetDesc1Delegate(IntPtr adapter, out DXGI_ADAPTER_DESC1 desc);

        public static RtlOsVersionInfoW GetTrueOsVersion()
        {
            var info = new RtlOsVersionInfoW { Size = (uint)Marshal.SizeOf(typeof(RtlOsVersionInfoW)) };
            if (RtlGetVersion(ref info) != 0)
            {
                var v = Environment.OSVersion.Version;
                info.Major = (uint)v.Major;
                info.Minor = (uint)v.Minor;
                info.Build = (uint)v.Build;
            }
            return info;
        }

        public static HardwareProfile Detect()
        {
            var hw = new HardwareProfile
            {
                Is64Bit = Environment.Is64BitOperatingSystem,
                CpuLogical = Environment.ProcessorCount
            };

            DetectOs(hw);
            DetectMemory(hw);
            DetectCpu(hw);
            DetectGpuDxgi(hw);
            if (string.IsNullOrWhiteSpace(hw.GpuName))
            {
                DetectGpuWmiFallback(hw);
            }

            return hw;
        }

        private static void DetectOs(HardwareProfile hw)
        {
            var v = GetTrueOsVersion();
            hw.OsMajor = v.Major;
            hw.OsMinor = v.Minor;
            hw.OsBuild = v.Build;
            hw.IsWin11 = v.Major >= 10 && v.Build >= 22000;

            string edition = hw.IsWin11 ? "Windows 11" : "Windows 10";
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (key != null)
                    {
                        string prod = key.GetValue("ProductName") as string ?? "";
                        if (hw.IsWin11 && prod.IndexOf("Windows 10", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            prod = prod.Replace("Windows 10", "Windows 11");
                        }
                        if (!string.IsNullOrWhiteSpace(prod)) edition = prod.Trim();
                    }
                }
            }
            catch { }

            hw.OsDisplay = edition + " (" + hw.OsBuild + ")";
        }

        private static void DetectMemory(HardwareProfile hw)
        {
            try
            {
                var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX)) };
                if (GlobalMemoryStatusEx(ref mem))
                {
                    hw.RamTotalBytes = mem.ullTotalPhys;
                }
            }
            catch { }

            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT Capacity, Speed, ConfiguredClockSpeed, SMBIOSMemoryType FROM Win32_PhysicalMemory"))
                {
                    ulong sum = 0;
                    int maxSpeed = 0;
                    int smbiosType = 0;
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        using (obj)
                        {
                            if (obj["Capacity"] != null) sum += Convert.ToUInt64(obj["Capacity"]);
                            int spd = 0;
                            if (obj["ConfiguredClockSpeed"] != null) spd = Convert.ToInt32(obj["ConfiguredClockSpeed"]);
                            if (spd <= 0 && obj["Speed"] != null) spd = Convert.ToInt32(obj["Speed"]);
                            if (spd > maxSpeed) maxSpeed = spd;
                            if (obj["SMBIOSMemoryType"] != null)
                            {
                                int t = Convert.ToInt32(obj["SMBIOSMemoryType"]);
                                if (t > 0) smbiosType = t;
                            }
                        }
                    }
                    if (sum > hw.RamTotalBytes) hw.RamTotalBytes = sum;
                    hw.RamSpeedMhz = maxSpeed;
                    switch (smbiosType)
                    {
                        case 24: hw.RamDdrType = "DDR3"; break;
                        case 26: hw.RamDdrType = "DDR4"; break;
                        case 34: hw.RamDdrType = "DDR5"; break;
                        case 30: hw.RamDdrType = "LPDDR4"; break;
                        case 35: hw.RamDdrType = "LPDDR5"; break;
                        default: hw.RamDdrType = ""; break;
                    }
                }
            }
            catch { }
        }

        private static void DetectCpu(HardwareProfile hw)
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT Name, NumberOfCores FROM Win32_Processor"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        using (obj)
                        {
                            string name = (obj["Name"] as string ?? "").Trim();
                            if (!string.IsNullOrEmpty(name))
                            {
                                name = Regex.Replace(name, @"\s+", " ");
                                name = name.Replace("(R)", "").Replace("(TM)", "").Replace("CPU ", "").Trim();
                                name = Regex.Replace(name, @"\b\d+(th|st|nd|rd) Gen\s+", "", RegexOptions.IgnoreCase);
                                hw.CpuName = name;
                            }
                            if (obj["NumberOfCores"] != null) hw.CpuCores = Convert.ToInt32(obj["NumberOfCores"]);
                            break;
                        }
                    }
                }
            }
            catch { }
        }

        private static void DetectGpuDxgi(HardwareProfile hw)
        {
            IntPtr factory = IntPtr.Zero;
            try
            {
                Guid iidFactory1 = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
                int hr = CreateDXGIFactory1(ref iidFactory1, out factory);
                if (hr != 0 || factory == IntPtr.Zero) return;

                IntPtr vtable = Marshal.ReadIntPtr(factory);
                // IDXGIFactory1::EnumAdapters1 is vtable slot 12
                IntPtr enumPtr = Marshal.ReadIntPtr(vtable, 12 * IntPtr.Size);
                var enumAdapters1 = (EnumAdapters1Delegate)Marshal.GetDelegateForFunctionPointer(enumPtr, typeof(EnumAdapters1Delegate));

                DXGI_ADAPTER_DESC1 best = default(DXGI_ADAPTER_DESC1);
                bool found = false;
                ulong bestScore = 0;

                for (uint i = 0; i < 16; i++)
                {
                    IntPtr adapter = IntPtr.Zero;
                    if (enumAdapters1(factory, i, out adapter) != 0 || adapter == IntPtr.Zero) break;
                    try
                    {
                        IntPtr aVtable = Marshal.ReadIntPtr(adapter);
                        // IDXGIAdapter1::GetDesc1 is vtable slot 10
                        IntPtr descPtr = Marshal.ReadIntPtr(aVtable, 10 * IntPtr.Size);
                        var getDesc1 = (GetDesc1Delegate)Marshal.GetDelegateForFunctionPointer(descPtr, typeof(GetDesc1Delegate));

                        DXGI_ADAPTER_DESC1 desc;
                        if (getDesc1(adapter, out desc) == 0)
                        {
                            // Skip software adapter (DXGI_ADAPTER_FLAG_SOFTWARE = 2)
                            if ((desc.Flags & 2u) != 0) continue;
                            ulong vram = desc.DedicatedVideoMemory.ToUInt64();
                            ulong score = vram + ((desc.VendorId == 0x10DE || desc.VendorId == 0x1002) ? (1UL << 40) : 0UL);
                            if (!found || score > bestScore)
                            {
                                best = desc;
                                bestScore = score;
                                found = true;
                            }
                        }
                    }
                    finally
                    {
                        Marshal.Release(adapter);
                    }
                }

                if (found)
                {
                    hw.GpuName = (best.Description ?? "").Trim();
                    hw.GpuVendorId = best.VendorId;
                    hw.DedicatedVramBytes = best.DedicatedVideoMemory.ToUInt64();
                    hw.SharedGpuBytes = best.SharedSystemMemory.ToUInt64();
                }
            }
            catch { }
            finally
            {
                if (factory != IntPtr.Zero) Marshal.Release(factory);
            }
        }

        private static void DetectGpuWmiFallback(HardwareProfile hw)
        {
            try
            {
                using (var searcher = new ManagementObjectSearcher("SELECT Name, AdapterRAM FROM Win32_VideoController"))
                {
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        using (obj)
                        {
                            string name = (obj["Name"] as string ?? "").Trim();
                            if (string.IsNullOrEmpty(name)) continue;
                            hw.GpuName = name;
                            if (obj["AdapterRAM"] != null) hw.DedicatedVramBytes = Convert.ToUInt64(obj["AdapterRAM"]);
                            if (name.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0) hw.GpuVendorId = 0x10DE;
                            else if (name.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("Radeon", StringComparison.OrdinalIgnoreCase) >= 0) hw.GpuVendorId = 0x1002;
                            else if (name.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0) hw.GpuVendorId = 0x8086;
                            break;
                        }
                    }
                }
            }
            catch { }
        }
    }
}
