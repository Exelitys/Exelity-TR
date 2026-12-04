// SPDX-License-Identifier: GPL-3.0-or-later
// EXELITY v0.1.0 Beta — Portable config, smart profiles, preflight & Performance-03 runner
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace ExelityLauncher
{
    internal static class AppConstants
    {
        public const string Version = "v0.1.0 Beta";
        public const string EngineName = "EXELITY Performance-03 (Darner v2026.12.03.01 / bd0de0c)";
        public const string EngineHash = "C3C36A1B274B7206F945ED61061F791A9BC2F532A13B36D21388B622BC1B5B8E";
        public const string RepoUrl = "https://github.com/Exelitys/Exelity-TR";
        public const string IssuesUrl = "https://github.com/Exelitys/Exelity-TR/issues";

        public static readonly string[] DlssRequiredDlls =
        {
            "sl.interposer.dll",
            "sl.common.dll",
            "sl.dlss.dll",
            "nvngx_dlss.dll"
        };

        public static readonly string[] FrameGenRequiredDlls =
        {
            "sl.dlss_g.dll",
            "sl.reflex.dll",
            "nvngx_dlssg.dll"
        };
    }

    internal sealed class LauncherConfig
    {
        public string PackageDir;
        public string StorageMode = "portable"; // "portable" or "appdata"
        public string DataRoot;
        public string SettingsDir;
        public string SettingsPath;
        public string SavesDir;
        public string CacheDir;
        public string LogsDir;
        public string TempDir;
        public string BackupsDir;
        public string ManualBackupsDir;

        public string Language = "tr";
        public string GamePath = "";
        public string StreamlineDir = "";
        public string CustomCacheDir = "";           // optional reused compatible P03/Darner cache
        public string Profile = "balanced";          // "low", "balanced", "high", "ultra", "custom"
        public string DlssMode = "performance";      // "off", "quality", "balanced", "performance", "ultraperformance"
        public bool FrameGen = false;
        public bool Reflex = true;
        public string TextureQuality = "half";       // "half", "full"
        public string DisplayMode = "fullscreen";    // "fullscreen", "windowed"
        public string Resolution = "1080";           // "1080", "1440", "4k"
        public string OverlayMode = "simple";        // "off", "simple", "detailed"
        public bool AutoBackupSaves = true;
        public bool MinimizeOnLaunch = true;
        public bool EnableTelemetryCsv = true;

        public static LauncherConfig Load(string storageOverride, HardwareProfile hw)
        {
            string pkg = AppDomain.CurrentDomain.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var cfg = new LauncherConfig { PackageDir = pkg };

            string marker = Path.Combine(pkg, "portable.mode");
            string portableRoot = Path.Combine(pkg, "data");
            string appDataRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EXELITY");

            bool canWritePkg = IsDirectoryWritable(pkg);
            string chosenMode = "portable";
            if (!string.IsNullOrEmpty(storageOverride))
            {
                chosenMode = storageOverride;
            }
            else if (!canWritePkg)
            {
                chosenMode = "appdata";
            }
            else if (File.Exists(marker))
            {
                string m = File.ReadAllText(marker).Trim().ToLowerInvariant();
                if (m == "appdata") chosenMode = "appdata";
            }
            else
            {
                string pIni = Path.Combine(portableRoot, "settings", "exelity.ini");
                string aIni = Path.Combine(appDataRoot, "settings", "exelity.ini");
                if (!File.Exists(pIni) && File.Exists(aIni)) chosenMode = "appdata";
            }

            cfg.ApplyStorageMode(chosenMode);

            // Fresh default language follows Windows UI culture
            string ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
            cfg.Language = (ui == "tr") ? "tr" : "en";

            if (File.Exists(cfg.SettingsPath))
            {
                var kv = IniUtil.Read(cfg.SettingsPath);
                string v;
                if (kv.TryGetValue("language", out v) && (v == "tr" || v == "en")) cfg.Language = v;
                if (kv.TryGetValue("game", out v)) cfg.GamePath = v;
                if (kv.TryGetValue("streamline", out v)) cfg.StreamlineDir = v;
                if (kv.TryGetValue("cache_dir", out v)) cfg.CustomCacheDir = v;
                if (kv.TryGetValue("profile", out v) && new[] { "low", "balanced", "high", "ultra", "custom" }.Contains(v.ToLowerInvariant()))
                    cfg.Profile = v.ToLowerInvariant();
                if (kv.TryGetValue("dlss", out v) && new[] { "off", "quality", "balanced", "performance", "ultraperformance" }.Contains(v.ToLowerInvariant()))
                    cfg.DlssMode = v.ToLowerInvariant();
                if (kv.TryGetValue("framegen", out v)) cfg.FrameGen = ParseBool(v, false);
                if (kv.TryGetValue("reflex", out v)) cfg.Reflex = ParseBool(v, true);
                if (kv.TryGetValue("texture_quality", out v) && (v.ToLowerInvariant() == "half" || v.ToLowerInvariant() == "full"))
                    cfg.TextureQuality = v.ToLowerInvariant();
                if (kv.TryGetValue("display", out v) && (v.ToLowerInvariant() == "fullscreen" || v.ToLowerInvariant() == "windowed"))
                    cfg.DisplayMode = v.ToLowerInvariant();
                if (kv.TryGetValue("resolution", out v) && new[] { "1080", "1440", "4k" }.Contains(v.ToLowerInvariant()))
                    cfg.Resolution = v.ToLowerInvariant();
                if (kv.TryGetValue("overlay", out v) && new[] { "off", "simple", "detailed" }.Contains(v.ToLowerInvariant()))
                    cfg.OverlayMode = v.ToLowerInvariant();
                if (kv.TryGetValue("auto_backup", out v)) cfg.AutoBackupSaves = ParseBool(v, true);
                if (kv.TryGetValue("minimize_on_launch", out v)) cfg.MinimizeOnLaunch = ParseBool(v, true);
                if (kv.TryGetValue("telemetry_csv", out v)) cfg.EnableTelemetryCsv = ParseBool(v, true);
            }
            else
            {
                // Auto-detect local .\streamline\ if user already placed DLLs there
                string localSl = Path.Combine(pkg, "streamline");
                if (HasDlssDlls(localSl)) cfg.StreamlineDir = localSl;

                // Apply hardware-recommended profile on fresh setup
                cfg.ApplyProfile(hw != null ? hw.RecommendedProfileKey : "balanced", hw);
            }

            // Auto-link an existing compatible warm P03/Darner cache if active cache is cold (never deletes anything)
            if (string.IsNullOrWhiteSpace(cfg.CustomCacheDir))
            {
                CacheAndImport.TryAutoLinkWarmCache(cfg);
            }

            cfg.EnforceHardwareConstraints(hw);
            return cfg;
        }

        public void ResetToDefaults(HardwareProfile hw)
        {
            string keepLang = Language;
            string keepGame = GamePath;
            string keepSl = StreamlineDir;
            DisplayMode = "fullscreen";
            OverlayMode = "simple";
            AutoBackupSaves = true;
            MinimizeOnLaunch = true;
            EnableTelemetryCsv = true;
            Language = keepLang;
            GamePath = keepGame;
            StreamlineDir = keepSl;
            if (string.IsNullOrEmpty(StreamlineDir))
            {
                string localSl = Path.Combine(PackageDir, "streamline");
                if (HasDlssDlls(localSl)) StreamlineDir = localSl;
            }
            ApplyProfile(hw != null ? hw.RecommendedProfileKey : "balanced", hw);
            EnforceHardwareConstraints(hw);
        }

        public void ApplyProfile(string profileKey, HardwareProfile hw)
        {
            Profile = profileKey;
            bool canDlss = hw == null || hw.SupportsDlss;
            bool canFg = hw != null && hw.SupportsFrameGen && HasFrameGenDlls(ResolveStreamlineDir());

            switch (profileKey)
            {
                case "low":
                    Resolution = "1080";
                    DlssMode = canDlss ? "ultraperformance" : "off";
                    TextureQuality = "half";
                    FrameGen = false;
                    Reflex = canDlss;
                    break;
                case "high":
                    Resolution = "1080";
                    DlssMode = canDlss ? "quality" : "off";
                    TextureQuality = "full";
                    FrameGen = canFg;
                    Reflex = canDlss;
                    break;
                case "ultra":
                    Resolution = (hw != null && hw.Supports1440p) ? "1440" : "1080";
                    DlssMode = canDlss ? "quality" : "off";
                    TextureQuality = "full";
                    FrameGen = canFg;
                    Reflex = canDlss;
                    break;
                default: // "balanced"
                    Profile = "balanced";
                    Resolution = "1080";
                    DlssMode = canDlss ? "performance" : "off";
                    TextureQuality = "half";
                    FrameGen = canFg;
                    Reflex = canDlss;
                    break;
            }

            EnforceHardwareConstraints(hw);
        }

        public void EnforceHardwareConstraints(HardwareProfile hw)
        {
            if (hw != null)
            {
                if (!hw.SupportsDlss)
                {
                    DlssMode = "off";
                    FrameGen = false;
                    Reflex = false;
                }
                if (!hw.SupportsFrameGen)
                {
                    FrameGen = false;
                }
                if (!hw.Supports4K && Resolution == "4k")
                {
                    Resolution = "1080";
                }
            }

            if (DlssMode == "off")
            {
                FrameGen = false;
                Reflex = false;
            }
            if (FrameGen)
            {
                Reflex = true; // Streamline FG requires Reflex
            }
        }

        public void ApplyStorageMode(string mode)
        {
            StorageMode = (mode == "appdata") ? "appdata" : "portable";
            DataRoot = (StorageMode == "appdata")
                ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EXELITY")
                : Path.Combine(PackageDir, "data");
            SettingsDir = Path.Combine(DataRoot, "settings");
            SettingsPath = Path.Combine(SettingsDir, "exelity.ini");
            SavesDir = Path.Combine(DataRoot, "saves");
            CacheDir = Path.Combine(DataRoot, "cache");
            LogsDir = Path.Combine(DataRoot, "logs");
            TempDir = Path.Combine(DataRoot, "temp");
            BackupsDir = Path.Combine(DataRoot, "backups", "sessions");
            ManualBackupsDir = Path.Combine(DataRoot, "backups", "manual");
        }

        public string ResolveCacheDir()
        {
            if (!string.IsNullOrWhiteSpace(CustomCacheDir))
            {
                string c = CustomCacheDir.Trim();
                if (!Path.IsPathRooted(c)) c = Path.Combine(PackageDir, c);
                try
                {
                    string full = Path.GetFullPath(c);
                    if (Directory.Exists(full)) return full;
                }
                catch { }
            }
            return CacheDir;
        }

        public string ResolveStreamlineDir()
        {
            if (!string.IsNullOrWhiteSpace(StreamlineDir))
            {
                string s = StreamlineDir.Trim();
                if (!Path.IsPathRooted(s)) s = Path.Combine(PackageDir, s);
                try { return Path.GetFullPath(s); } catch { return s; }
            }

            // Auto-detect 1: .\streamline\ beside EXELITY.exe
            string localSl = Path.Combine(PackageDir, "streamline");
            if (HasDlssDlls(localSl)) return localSl;

            // Auto-detect 2: sibling ..\Shared\Runtime\Darner\Streamline (portable relative check)
            try
            {
                var parent = Directory.GetParent(Path.GetFullPath(PackageDir).TrimEnd(Path.DirectorySeparatorChar));
                if (parent != null)
                {
                    string sharedSl = Path.Combine(parent.FullName, "Shared", "Runtime", "Darner", "Streamline");
                    if (HasDlssDlls(sharedSl)) return sharedSl;
                }
            }
            catch { }

            // Auto-detect 3: <GameDir>\streamline\ if user already selected a game exe
            if (!string.IsNullOrWhiteSpace(GamePath) && File.Exists(GamePath))
            {
                string gameDir = Path.GetDirectoryName(GamePath);
                if (!string.IsNullOrEmpty(gameDir))
                {
                    string beside = Path.Combine(gameDir, "streamline");
                    if (HasDlssDlls(beside)) return beside;
                }
            }

            return "";
        }

        public void GetResolutionInfo(out string internalRes, out string outputRes)
        {
            if (Resolution == "4k")
            {
                outputRes = "3840 × 2160";
                switch (DlssMode)
                {
                    case "quality": internalRes = "2560 × 1440"; break;
                    case "balanced": internalRes = "2227 × 1253"; break;
                    case "performance": internalRes = "1920 × 1080"; break;
                    case "ultraperformance": internalRes = "1280 × 720"; break;
                    default: internalRes = "2560 × 1440"; break;
                }
            }
            else if (Resolution == "1440")
            {
                outputRes = "2560 × 1440";
                switch (DlssMode)
                {
                    case "quality": internalRes = "1707 × 960"; break;
                    case "balanced": internalRes = "1485 × 835"; break;
                    case "performance": internalRes = "1280 × 720"; break;
                    case "ultraperformance": internalRes = "853 × 480"; break;
                    default: internalRes = "2560 × 1440"; break;
                }
            }
            else
            {
                outputRes = "1920 × 1080";
                switch (DlssMode)
                {
                    case "quality": internalRes = "1280 × 720"; break;
                    case "balanced": internalRes = "1114 × 626"; break;
                    case "performance": internalRes = "960 × 540"; break;
                    case "ultraperformance": internalRes = "640 × 360"; break;
                    default: internalRes = "1280 × 720"; break;
                }
            }
        }

        public void Save()
        {
            EnsureDirectories();
            var lines = new List<string>
            {
                "# EXELITY " + AppConstants.Version + " Configuration",
                "language=" + Language,
                "storage=" + StorageMode,
                "game=" + (GamePath ?? "").Trim(),
                "streamline=" + (StreamlineDir ?? "").Trim(),
                "cache_dir=" + (CustomCacheDir ?? "").Trim(),
                "profile=" + Profile,
                "dlss=" + DlssMode,
                "framegen=" + (FrameGen ? "on" : "off"),
                "reflex=" + (Reflex ? "on" : "off"),
                "texture_quality=" + TextureQuality,
                "display=" + DisplayMode,
                "resolution=" + Resolution,
                "overlay=" + OverlayMode,
                "auto_backup=" + (AutoBackupSaves ? "on" : "off"),
                "minimize_on_launch=" + (MinimizeOnLaunch ? "on" : "off"),
                "telemetry_csv=" + (EnableTelemetryCsv ? "on" : "off")
            };
            File.WriteAllLines(SettingsPath, lines, new UTF8Encoding(false));
            try
            {
                if (IsDirectoryWritable(PackageDir))
                {
                    File.WriteAllText(Path.Combine(PackageDir, "portable.mode"), StorageMode + Environment.NewLine, Encoding.ASCII);
                }
            }
            catch { }
        }

        public void EnsureDirectories()
        {
            foreach (string dir in new[] { DataRoot, SettingsDir, SavesDir, CacheDir, LogsDir, TempDir, BackupsDir, ManualBackupsDir })
            {
                RuntimeRunner.CheckPlain(dir);
                Directory.CreateDirectory(dir);
            }
        }

        public static bool HasDlssDlls(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
            return AppConstants.DlssRequiredDlls.All(d => File.Exists(Path.Combine(dir, d)));
        }

        public static bool HasFrameGenDlls(string dir)
        {
            if (!HasDlssDlls(dir)) return false;
            return AppConstants.FrameGenRequiredDlls.All(d => File.Exists(Path.Combine(dir, d)));
        }

        private static bool ParseBool(string val, bool fallback)
        {
            if (string.IsNullOrEmpty(val)) return fallback;
            string s = val.Trim().ToLowerInvariant();
            if (s == "1" || s == "on" || s == "true" || s == "yes") return true;
            if (s == "0" || s == "off" || s == "false" || s == "no") return false;
            return fallback;
        }

        private static bool IsDirectoryWritable(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, ".exelity-write-test-" + Process.GetCurrentProcess().Id);
                File.WriteAllText(probe, "ok");
                File.Delete(probe);
                return true;
            }
            catch { return false; }
        }
    }

    internal sealed class CheckItem
    {
        public string Level; // "OK", "WARN", "FAIL"
        public string Name;
        public string Detail;
    }

    internal sealed class PreflightReport
    {
        public List<CheckItem> Items = new List<CheckItem>();
        public bool CoreOk = true;
        public bool ReadyToLaunch = true;

        public void Add(string level, string name, string detail, bool coreCritical, bool launchCritical)
        {
            Items.Add(new CheckItem { Level = level, Name = name, Detail = detail });
            if (level == "FAIL")
            {
                if (coreCritical) CoreOk = false;
                if (launchCritical) ReadyToLaunch = false;
            }
        }
    }

    internal static class Preflight
    {
        public static PreflightReport Run(LauncherConfig cfg, HardwareProfile hw, bool strict)
        {
            var r = new PreflightReport();

            // 1. OS & 64-bit check
            if (!Environment.Is64BitOperatingSystem)
            {
                r.Add("FAIL", "OS", "64-bit Windows 10/11 is required.", true, true);
            }
            else
            {
                var v = HardwareDetector.GetTrueOsVersion();
                bool isWin11 = v.Major >= 10 && v.Build >= 22000;
                r.Add("OK", "OS", "Windows " + (isWin11 ? "11" : "10") + " x64 (build " + v.Build + ")", true, true);
                if (!isWin11)
                {
                    string agility = Path.Combine(cfg.PackageDir, "runtime", "D3D12", "D3D12Core.dll");
                    if (File.Exists(agility))
                        r.Add("OK", "D3D12 Agility SDK", "Found runtime\\D3D12\\D3D12Core.dll (Shader Model 6.6+)", false, false);
                    else
                        r.Add("WARN", "D3D12 Agility SDK", "Windows 10 requires D3D12 Agility SDK (Shader Model 6.6+). Place D3D12Core.dll in runtime\\D3D12\\.", false, false);
                }
            }

            // 2. Direct3D 12 system DLL
            string d3d12 = Path.Combine(Environment.SystemDirectory, "d3d12.dll");
            if (File.Exists(d3d12))
                r.Add("OK", "Direct3D 12", "System d3d12.dll present", true, true);
            else
                r.Add("FAIL", "Direct3D 12", "System d3d12.dll not found.", true, true);

            // 3. Engine binary & SHA256
            string engine = Path.Combine(cfg.PackageDir, "runtime", "exelity-runtime.exe");
            if (!File.Exists(engine))
            {
                r.Add("FAIL", "Runtime Binary", "Missing runtime\\exelity-runtime.exe", true, true);
            }
            else
            {
                string actual = Sha256(engine);
                if (string.Equals(actual, AppConstants.EngineHash, StringComparison.OrdinalIgnoreCase))
                    r.Add("OK", "Runtime Integrity", "exelity-runtime.exe SHA256 verified (Performance-03)", true, true);
                else
                    r.Add("FAIL", "Runtime Integrity", "SHA256 mismatch: " + actual, true, true);
            }

            // 4. Config assets
            string defaultsEnv = Path.Combine(cfg.PackageDir, "upstream-defaults.env");
            string toml = Path.Combine(cfg.PackageDir, "darner.toml");
            if (File.Exists(defaultsEnv) && File.Exists(toml))
                r.Add("OK", "Runtime Profile", "upstream-defaults.env & darner.toml present", true, true);
            else
                r.Add("FAIL", "Runtime Profile", "Missing upstream-defaults.env or darner.toml", true, true);

            // 5. Game executable
            if (string.IsNullOrWhiteSpace(cfg.GamePath))
            {
                r.Add(strict ? "FAIL" : "WARN", "Game Executable", "Not selected yet. Choose your game executable (.exe).", false, true);
                r.ReadyToLaunch = false;
            }
            else if (!File.Exists(cfg.GamePath))
            {
                r.Add("FAIL", "Game Executable", "File not found: " + cfg.GamePath, false, true);
            }
            else
            {
                r.Add("OK", "Game Executable", Path.GetFileName(cfg.GamePath), false, true);
            }

            // 6. Optional NVIDIA Streamline / DLSS / FrameGen DLLs
            if (cfg.DlssMode == "off")
            {
                r.Add("OK", "Upscaler", "DLSS Off (built-in FidelityFX — no Streamline DLLs required)", false, false);
            }
            else
            {
                string sl = cfg.ResolveStreamlineDir();
                if (string.IsNullOrEmpty(sl) || !Directory.Exists(sl))
                {
                    r.Add(strict ? "FAIL" : "WARN", "NVIDIA Streamline (DLSS)", "Not configured. Place NVIDIA Streamline DLLs in .\\streamline\\ or select folder, or set DLSS = Off.", false, true);
                    r.ReadyToLaunch = false;
                }
                else
                {
                    var missing = AppConstants.DlssRequiredDlls.Where(d => !File.Exists(Path.Combine(sl, d))).ToList();
                    if (cfg.FrameGen)
                        missing.AddRange(AppConstants.FrameGenRequiredDlls.Where(d => !File.Exists(Path.Combine(sl, d))));

                    if (missing.Count == 0)
                        r.Add("OK", "NVIDIA Streamline", (cfg.FrameGen ? "DLSS + 2× Frame Generation + Reflex DLLs verified" : "DLSS DLLs verified") + " (" + sl + ")", false, true);
                    else
                        r.Add("FAIL", "NVIDIA Streamline", "Missing DLLs in " + sl + ": " + string.Join(", ", missing), false, true);
                }
            }

            return r;
        }

        public static string Sha256(string path)
        {
            using (var fs = File.OpenRead(path))
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
        }
    }

    internal sealed class ActiveSessionInfo
    {
        public string Stamp;
        public string OutLogPath;
        public string ErrLogPath;
        public string BenchCsvPath;
        public bool FrameGenEnabled;
    }

    internal static class RuntimeRunner
    {
        public static int RunConfigCheck(LauncherConfig cfg)
        {
            cfg.EnsureDirectories();
            var info = BuildProcessStartInfo(cfg, true, null);
            using (var p = Process.Start(info))
            {
                var err = p.StandardError.ReadToEndAsync();
                Console.Write(p.StandardOutput.ReadToEnd());
                p.WaitForExit();
                Console.Error.Write(err.GetAwaiter().GetResult());
                return p.ExitCode;
            }
        }

        public static int Launch(LauncherConfig cfg, HardwareProfile hw, Action<ActiveSessionInfo> onSessionStarted = null)
        {
            var report = Preflight.Run(cfg, hw, true);
            if (!report.CoreOk || !report.ReadyToLaunch)
            {
                string msg = string.Join(Environment.NewLine, report.Items.Where(i => i.Level == "FAIL").Select(i => "• " + i.Name + ": " + i.Detail));
                throw new InvalidOperationException(msg);
            }

            cfg.EnsureDirectories();
            string stamp = Stamp();
            string benchCsv = cfg.EnableTelemetryCsv ? Path.Combine(cfg.LogsDir, "frames-" + stamp + ".csv") : null;
            var info = BuildProcessStartInfo(cfg, false, benchCsv);

            using (File.Open(Path.Combine(cfg.SettingsDir, "exelity-session.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                if (cfg.AutoBackupSaves)
                {
                    BackupSaves(cfg.SavesDir, Path.Combine(cfg.BackupsDir, stamp));
                }

                string logBase = Path.Combine(cfg.LogsDir, "exelity-v0.1.0-beta-" + stamp);
                var session = new ActiveSessionInfo
                {
                    Stamp = stamp,
                    OutLogPath = logBase + ".out.log",
                    ErrLogPath = logBase + ".err.log",
                    BenchCsvPath = benchCsv,
                    FrameGenEnabled = (cfg.DlssMode != "off" && cfg.FrameGen)
                };

                using (var outFile = new FileStream(session.OutLogPath, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite))
                using (var errFile = new FileStream(session.ErrLogPath, FileMode.CreateNew, FileAccess.Write, FileShare.ReadWrite))
                using (var child = Process.Start(info))
                {
                    if (onSessionStarted != null) onSessionStarted(session);
                    var copyOut = child.StandardOutput.BaseStream.CopyToAsync(outFile);
                    var copyErr = child.StandardError.BaseStream.CopyToAsync(errFile);
                    child.WaitForExit();
                    Task.WaitAll(copyOut, copyErr);
                    return child.ExitCode;
                }
            }
        }

        public static int ClearCacheSafely(LauncherConfig cfg)
        {
            if (string.IsNullOrEmpty(cfg.CacheDir) || !Directory.Exists(cfg.CacheDir)) return 0;
            // Absolute safety guard: CacheDir must NEVER equal or contain SavesDir
            string fullCache = Path.GetFullPath(cfg.CacheDir).TrimEnd(Path.DirectorySeparatorChar);
            string fullSaves = Path.GetFullPath(cfg.SavesDir).TrimEnd(Path.DirectorySeparatorChar);
            if (string.Equals(fullCache, fullSaves, StringComparison.OrdinalIgnoreCase) ||
                fullSaves.StartsWith(fullCache + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Safety guard: cache directory overlaps saves directory.");
            }

            CheckPlain(fullCache);
            int deleted = 0;
            foreach (string file in Directory.GetFiles(fullCache, "*", SearchOption.AllDirectories))
            {
                try { File.Delete(file); deleted++; } catch { }
            }
            foreach (string dir in Directory.GetDirectories(fullCache, "*", SearchOption.AllDirectories).OrderByDescending(d => d.Length))
            {
                try { if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir); } catch { }
            }
            return deleted;
        }

        public static string CreateManualSaveBackup(LauncherConfig cfg)
        {
            cfg.EnsureDirectories();
            if (!Directory.Exists(cfg.SavesDir)) return null;
            bool hasFiles = Directory.EnumerateFiles(cfg.SavesDir, "*", SearchOption.AllDirectories).Any();
            if (!hasFiles) return null;
            string dest = Path.Combine(cfg.ManualBackupsDir, "saves-" + Stamp());
            string staging = dest + ".partial";
            CopyTree(cfg.SavesDir, staging);
            Directory.Move(staging, dest);
            return dest;
        }

        private static ProcessStartInfo BuildProcessStartInfo(LauncherConfig cfg, bool check, string benchCsvPath)
        {
            string engine = Path.Combine(cfg.PackageDir, "runtime", "exelity-runtime.exe");
            string configToml = Path.Combine(cfg.PackageDir, "darner.toml");

            bool useSeriesX = (cfg.Resolution == "1440" || cfg.Resolution == "4k");
            string consoleArg = useSeriesX ? "series-x" : "series-s";
            string args = check
                ? "config"
                : "run \"" + Path.GetFullPath(cfg.GamePath) + "\" --console " + consoleArg + " --execute";

            var info = new ProcessStartInfo(engine, args)
            {
                WorkingDirectory = cfg.PackageDir,
                UseShellExecute = false,
                CreateNoWindow = check,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            var env = info.EnvironmentVariables;
            foreach (string key in env.Keys.Cast<string>().Where(k =>
                k.StartsWith("DARNER_", StringComparison.OrdinalIgnoreCase) ||
                k.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase)).ToArray())
            {
                env.Remove(key);
            }

            // Load proven Performance-03 defaults without altering any optimizations
            foreach (var pair in IniUtil.Read(Path.Combine(cfg.PackageDir, "upstream-defaults.env")))
            {
                env[pair.Key] = pair.Value;
            }

            string effectiveCache = cfg.ResolveCacheDir();
            Directory.CreateDirectory(effectiveCache);

            env["DARNER_HOME"] = cfg.SettingsDir;
            env["DARNER_CACHE_DIR"] = effectiveCache;
            env["DARNER_DATA_DIR"] = cfg.SavesDir;
            env["DARNER_CONFIG"] = configToml;
            if (!string.IsNullOrWhiteSpace(cfg.GamePath) && File.Exists(cfg.GamePath))
            {
                env["DARNER_GAME_DIR"] = Path.GetDirectoryName(Path.GetFullPath(cfg.GamePath));
            }

            if (cfg.Resolution == "1440")
            {
                env["DARNER_NATIVE_1440P"] = "1";
            }

            // Profile-specific real VRAM headroom tuning (keeps Performance-03 engine defaults intact)
            if (cfg.Profile == "low")
            {
                env["DARNER_TEXTURE_SOFT_MB"] = "2048";
                env["DARNER_TEXTURE_ROOM_PERCENT"] = "75";
            }
            else if (cfg.Profile == "high")
            {
                env["DARNER_TEXTURE_SOFT_MB"] = "4096";
            }
            else if (cfg.Profile == "ultra")
            {
                env["DARNER_TEXTURE_SOFT_MB"] = "6144";
            }

            bool dlssOn = cfg.DlssMode != "off";
            env["DARNER_DLSS"] = dlssOn ? "1" : "0";
            env["DARNER_DLSS_MODE"] = dlssOn ? cfg.DlssMode : "quality";
            env["DARNER_FRAMEGEN"] = (dlssOn && cfg.FrameGen) ? "1" : "0";

            if (dlssOn && cfg.FrameGen)
            {
                // Exact Performance-03 RTX 4060 8 GB VRAM-safe 2x DLSS Frame Generation profile
                env["DARNER_PRESENT_SENT"] = "0";
                env["DARNER_WINDOWS_BAR_MB"] = "2048";
                env["DARNER_WINDOWS_BAR_PERCENT"] = "85";
                env["DARNER_SMALL_CARD_HEADROOM_MB"] = "512";
                env["DARNER_TEXTURE_ROOM_PERCENT"] = "80";
            }
            else if (dlssOn && cfg.Reflex)
            {
                // Route present through Streamline for Reflex bookkeeping when FG is off
                env["DARNER_STREAMLINE_PRESENT"] = "1";
            }

            env["DARNER_HW_RT"] = "0";
            env["DARNER_BVH_BUILDER"] = "0";
            env["DARNER_TEXTURE_QUALITY"] = cfg.TextureQuality;
            env["DARNER_FULLSCREEN"] = (cfg.DisplayMode == "fullscreen") ? "1" : "0";
            env["DARNER_LOG"] = "info";
            env["DARNER_LONG_FRAMES"] = "1";
            env["TEMP"] = cfg.TempDir;
            env["TMP"] = cfg.TempDir;

            if (!check && !string.IsNullOrEmpty(benchCsvPath))
            {
                env["DARNER_BENCH_CSV"] = benchCsvPath;
            }

            if (dlssOn)
            {
                string sl = cfg.ResolveStreamlineDir();
                if (!string.IsNullOrEmpty(sl)) env["DARNER_STREAMLINE_DIR"] = sl;
            }

            return info;
        }

        public static ProcessStartInfo BuildPreloadStartInfo(LauncherConfig cfg)
        {
            cfg.EnsureDirectories();
            string engine = Path.Combine(cfg.PackageDir, "runtime", "exelity-runtime.exe");
            string configToml = Path.Combine(cfg.PackageDir, "darner.toml");
            string gameDir = Path.GetDirectoryName(Path.GetFullPath(cfg.GamePath));
            int safeJobs = Math.Max(2, Math.Min(8, Environment.ProcessorCount / 2));
            string args = "preload \"" + gameDir + "\" --jobs " + safeJobs;

            var info = new ProcessStartInfo(engine, args)
            {
                WorkingDirectory = cfg.PackageDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };

            var env = info.EnvironmentVariables;
            foreach (string key in env.Keys.Cast<string>().Where(k =>
                k.StartsWith("DARNER_", StringComparison.OrdinalIgnoreCase) ||
                k.StartsWith("VICTORY_", StringComparison.OrdinalIgnoreCase)).ToArray())
            {
                env.Remove(key);
            }

            string effectiveCache = cfg.ResolveCacheDir();
            Directory.CreateDirectory(effectiveCache);

            env["DARNER_HOME"] = cfg.SettingsDir;
            env["DARNER_CACHE_DIR"] = effectiveCache;
            env["DARNER_DATA_DIR"] = cfg.SavesDir;
            env["DARNER_GAME_DIR"] = gameDir;
            env["DARNER_CONFIG"] = configToml;
            env["DARNER_KEEP_OLD_SHADERS"] = "1";
            env["TEMP"] = cfg.TempDir;
            env["TMP"] = cfg.TempDir;
            return info;
        }

        private static string Stamp()
        {
            return DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + "-" + Process.GetCurrentProcess().Id;
        }

        public static void CheckPlain(string path)
        {
            for (string current = path; !string.IsNullOrEmpty(current); current = Path.GetDirectoryName(current))
            {
                if ((Directory.Exists(current) || File.Exists(current)) &&
                    (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new IOException("Symlink / reparse point is not allowed in data path: " + current);
                }
            }
        }

        private static void BackupSaves(string savesRoot, string dest)
        {
            if (!Directory.Exists(savesRoot)) return;
            bool anyFile = Directory.EnumerateFiles(savesRoot, "*", SearchOption.AllDirectories).Any();
            if (!anyFile) return;

            string staging = dest + ".partial";
            CopyTree(savesRoot, staging);
            Directory.Move(staging, dest);
        }

        private static void CopyTree(string src, string dst)
        {
            CheckPlain(src);
            Directory.CreateDirectory(dst);
            foreach (string f in Directory.GetFiles(src))
            {
                CheckPlain(f);
                File.Copy(f, Path.Combine(dst, Path.GetFileName(f)), false);
            }
            foreach (string d in Directory.GetDirectories(src))
            {
                CopyTree(d, Path.Combine(dst, Path.GetFileName(d)));
            }
        }
    }

    internal static class IniUtil
    {
        public static Dictionary<string, string> Read(string path)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(path)) return map;
            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                int idx = line.IndexOf('=');
                if (idx <= 0) continue;
                string k = line.Substring(0, idx).Trim();
                string v = line.Substring(idx + 1).Trim();
                map[k] = v;
            }
            return map;
        }
    }
}
