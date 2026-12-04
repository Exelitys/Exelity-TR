// SPDX-License-Identifier: GPL-3.0-or-later
// EXELITY v0.1.0 Beta — Compatible cache detection, health inspection & non-destructive legacy import
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ExelityLauncher
{
    internal enum CacheReadiness
    {
        Cold,
        ShadersOnly,
        Warm
    }

    internal sealed class CacheStatus
    {
        public string Path = "";
        public CacheReadiness Readiness = CacheReadiness.Cold;
        public long PipelineLibraryBytes;
        public int ShaderFileCount;
        public bool HasPipelineBook;
        public bool IsExternalReuse;

        public double PipelineLibraryMb { get { return PipelineLibraryBytes / (1024.0 * 1024.0); } }
        public double PipelineLibraryGb { get { return PipelineLibraryBytes / (1024.0 * 1024.0 * 1024.0); } }
    }

    internal sealed class LegacyInstallation
    {
        public string Label = "";
        public string CacheDir = "";
        public CacheStatus CacheInfo;
        public string SavesDir = "";
        public int SaveFileCount;
        public string SettingsIniPath = "";
        public string StreamlineDir = "";

        public bool HasAnything
        {
            get
            {
                return (CacheInfo != null && CacheInfo.Readiness != CacheReadiness.Cold)
                    || SaveFileCount > 0
                    || !string.IsNullOrEmpty(SettingsIniPath)
                    || !string.IsNullOrEmpty(StreamlineDir);
            }
        }
    }

    internal sealed class LegacyImportResult
    {
        public bool CacheLinked;
        public int CacheFilesCopied;
        public int SaveFilesCopied;
        public bool SettingsImported;
        public bool StreamlineImported;
    }

    internal static class CacheAndImport
    {
        private const long WarmLibraryThresholdBytes = 300L * 1024L * 1024L; // 300 MB+ compiled 3D pipeline library

        public static CacheStatus InspectCache(string cacheDir, string ownLocalCacheDir)
        {
            var st = new CacheStatus { Path = cacheDir ?? "" };
            if (!string.IsNullOrEmpty(cacheDir) && !string.IsNullOrEmpty(ownLocalCacheDir))
            {
                try
                {
                    string a = Path.GetFullPath(cacheDir).TrimEnd(Path.DirectorySeparatorChar);
                    string b = Path.GetFullPath(ownLocalCacheDir).TrimEnd(Path.DirectorySeparatorChar);
                    st.IsExternalReuse = !string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
                }
                catch { }
            }

            if (string.IsNullOrEmpty(cacheDir) || !Directory.Exists(cacheDir)) return st;

            try
            {
                string adaptersDir = Path.Combine(cacheDir, "pipelines", "adapters");
                if (Directory.Exists(adaptersDir))
                {
                    foreach (string f in Directory.EnumerateFiles(adaptersDir, "*", SearchOption.AllDirectories))
                    {
                        try { st.PipelineLibraryBytes += new FileInfo(f).Length; } catch { }
                    }
                }

                string knownPipes = Path.Combine(cacheDir, "pipelines", "known-pipelines.bin");
                st.HasPipelineBook = File.Exists(knownPipes);

                string shadersDir = Path.Combine(cacheDir, "shaders");
                if (Directory.Exists(shadersDir))
                {
                    int count = 0;
                    foreach (string _ in Directory.EnumerateFiles(shadersDir, "*", SearchOption.AllDirectories))
                    {
                        count++;
                        if (count >= 2500) break; // fast cap sufficient to classify
                    }
                    st.ShaderFileCount = count;
                }

                if (st.PipelineLibraryBytes >= WarmLibraryThresholdBytes)
                    st.Readiness = CacheReadiness.Warm;
                else if (st.ShaderFileCount >= 500)
                    st.Readiness = CacheReadiness.ShadersOnly;
                else
                    st.Readiness = CacheReadiness.Cold;
            }
            catch { }

            return st;
        }

        // Portable discovery using ONLY relative sibling folders & standard %LOCALAPPDATA% (zero hardcoded user paths)
        public static List<LegacyInstallation> DiscoverLegacyInstallations(LauncherConfig cfg)
        {
            var results = new List<LegacyInstallation>();
            var seenCaches = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            string pkgFull = Path.GetFullPath(cfg.PackageDir).TrimEnd(Path.DirectorySeparatorChar);
            string ownCacheFull = Path.GetFullPath(cfg.CacheDir).TrimEnd(Path.DirectorySeparatorChar);
            string ownSavesFull = Path.GetFullPath(cfg.SavesDir).TrimEnd(Path.DirectorySeparatorChar);
            DirectoryInfo parentDir = Directory.GetParent(pkgFull);

            // 1. Sibling ..\Shared (EXELITY Performance-01/02/03 shared data layout)
            if (parentDir != null && parentDir.Exists)
            {
                string shared = Path.Combine(parentDir.FullName, "Shared");
                if (Directory.Exists(shared))
                {
                    var leg = BuildLegacyEntry(
                        "EXELITY Shared (P01/P02/P03)",
                        Path.Combine(shared, "Cache", "Darner"),
                        Path.Combine(shared, "Saves", "Darner", "data"),
                        Path.Combine(shared, "Settings", "Darner", "exelity.ini"),
                        Path.Combine(shared, "Runtime", "Darner", "Streamline"),
                        ownCacheFull, ownSavesFull);
                    if (leg != null && leg.HasAnything)
                    {
                        results.Add(leg);
                        if (!string.IsNullOrEmpty(leg.CacheDir)) seenCaches.Add(leg.CacheDir);
                    }
                }

                // 2. Sibling portable EXELITY folders (..\*\data)
                try
                {
                    foreach (string sibling in Directory.GetDirectories(parentDir.FullName))
                    {
                        string sibFull = Path.GetFullPath(sibling).TrimEnd(Path.DirectorySeparatorChar);
                        if (string.Equals(sibFull, pkgFull, StringComparison.OrdinalIgnoreCase)) continue;
                        string dataDir = Path.Combine(sibFull, "data");
                        if (!Directory.Exists(dataDir)) continue;

                        string cDir = Path.Combine(dataDir, "cache");
                        if (seenCaches.Contains(cDir)) continue;

                        var leg = BuildLegacyEntry(
                            Path.GetFileName(sibFull),
                            cDir,
                            Path.Combine(dataDir, "saves"),
                            Path.Combine(dataDir, "settings", "exelity.ini"),
                            Path.Combine(sibFull, "streamline"),
                            ownCacheFull, ownSavesFull);
                        if (leg != null && leg.HasAnything)
                        {
                            results.Add(leg);
                            if (!string.IsNullOrEmpty(leg.CacheDir)) seenCaches.Add(leg.CacheDir);
                        }
                    }
                }
                catch { }
            }

            // 3. Standard %LOCALAPPDATA%\darner and %LOCALAPPDATA%\EXELITY
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(localApp))
            {
                var appCandidates = new[]
                {
                    Tuple.Create("Darner (%LOCALAPPDATA%\\darner)",
                        Path.Combine(localApp, "darner", "cache"),
                        Path.Combine(localApp, "darner", "data"),
                        "",
                        Path.Combine(localApp, "darner", "streamline")),
                    Tuple.Create("EXELITY (%LOCALAPPDATA%\\EXELITY)",
                        Path.Combine(localApp, "EXELITY", "cache"),
                        Path.Combine(localApp, "EXELITY", "saves"),
                        Path.Combine(localApp, "EXELITY", "settings", "exelity.ini"),
                        "")
                };

                foreach (var cand in appCandidates)
                {
                    if (seenCaches.Contains(cand.Item2)) continue;
                    var leg = BuildLegacyEntry(cand.Item1, cand.Item2, cand.Item3, cand.Item4, cand.Item5, ownCacheFull, ownSavesFull);
                    if (leg != null && leg.HasAnything)
                    {
                        results.Add(leg);
                        if (!string.IsNullOrEmpty(leg.CacheDir)) seenCaches.Add(leg.CacheDir);
                    }
                }
            }

            // Rank best warm cache first
            return results
                .OrderByDescending(r => r.CacheInfo != null ? (int)r.CacheInfo.Readiness : 0)
                .ThenByDescending(r => r.CacheInfo != null ? r.CacheInfo.PipelineLibraryBytes : 0L)
                .ThenByDescending(r => r.SaveFileCount)
                .ToList();
        }

        private static LegacyInstallation BuildLegacyEntry(
            string label, string cacheDir, string savesDir, string iniPath, string slDir,
            string ownCacheFull, string ownSavesFull)
        {
            var leg = new LegacyInstallation { Label = label };

            if (!string.IsNullOrEmpty(cacheDir) && Directory.Exists(cacheDir))
            {
                string full = Path.GetFullPath(cacheDir).TrimEnd(Path.DirectorySeparatorChar);
                if (!string.Equals(full, ownCacheFull, StringComparison.OrdinalIgnoreCase))
                {
                    var st = InspectCache(full, ownCacheFull);
                    if (st.Readiness != CacheReadiness.Cold)
                    {
                        leg.CacheDir = full;
                        leg.CacheInfo = st;
                    }
                }
            }

            if (!string.IsNullOrEmpty(savesDir) && Directory.Exists(savesDir))
            {
                string full = Path.GetFullPath(savesDir).TrimEnd(Path.DirectorySeparatorChar);
                if (!string.Equals(full, ownSavesFull, StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        int count = Directory.EnumerateFiles(full, "*", SearchOption.AllDirectories)
                            .Count(f => f.IndexOf(Path.DirectorySeparatorChar + "saves" + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) >= 0);
                        if (count > 0)
                        {
                            leg.SavesDir = full;
                            leg.SaveFileCount = count;
                        }
                    }
                    catch { }
                }
            }

            if (!string.IsNullOrEmpty(iniPath) && File.Exists(iniPath))
            {
                leg.SettingsIniPath = Path.GetFullPath(iniPath);
            }

            if (!string.IsNullOrEmpty(slDir) && LauncherConfig.HasDlssDlls(slDir))
            {
                leg.StreamlineDir = Path.GetFullPath(slDir);
            }

            return leg;
        }

        // Auto-reuse best compatible warm cache if current active cache is not Warm (<300 MB library) — never deletes anything
        public static bool TryAutoLinkWarmCache(LauncherConfig cfg)
        {
            string effective = cfg.ResolveCacheDir();
            var current = InspectCache(effective, cfg.CacheDir);
            if (current.Readiness == CacheReadiness.Warm) return false;

            var legacy = DiscoverLegacyInstallations(cfg);
            var best = legacy.FirstOrDefault(l =>
                l.CacheInfo != null &&
                l.CacheInfo.Readiness == CacheReadiness.Warm &&
                l.CacheInfo.PipelineLibraryBytes > current.PipelineLibraryBytes * 2);
            if (best != null && !string.IsNullOrEmpty(best.CacheDir))
            {
                cfg.CustomCacheDir = best.CacheDir;
                return true;
            }
            return false;
        }

        // Non-destructive import: NEVER deletes or moves source files
        public static LegacyImportResult ImportFromLegacy(
            LauncherConfig cfg, HardwareProfile hw, LegacyInstallation src,
            bool importCacheDirectLink, bool copyCacheIntoPortable, bool importSaves, bool importSettings)
        {
            var res = new LegacyImportResult();
            cfg.EnsureDirectories();

            if (importCacheDirectLink && !string.IsNullOrEmpty(src.CacheDir) && Directory.Exists(src.CacheDir))
            {
                cfg.CustomCacheDir = src.CacheDir;
                res.CacheLinked = true;
            }
            else if (copyCacheIntoPortable && !string.IsNullOrEmpty(src.CacheDir) && Directory.Exists(src.CacheDir))
            {
                res.CacheFilesCopied = CopyDirectoryMerge(src.CacheDir, cfg.CacheDir, false);
                cfg.CustomCacheDir = "";
            }

            if (importSaves && !string.IsNullOrEmpty(src.SavesDir) && Directory.Exists(src.SavesDir))
            {
                // Back up existing destination saves first so nothing can ever be lost
                if (Directory.Exists(cfg.SavesDir) && Directory.EnumerateFiles(cfg.SavesDir, "*", SearchOption.AllDirectories).Any())
                {
                    RuntimeRunner.CreateManualSaveBackup(cfg);
                }
                res.SaveFilesCopied = CopyDirectoryMerge(src.SavesDir, cfg.SavesDir, true);
            }

            if (importSettings)
            {
                if (!string.IsNullOrEmpty(src.SettingsIniPath) && File.Exists(src.SettingsIniPath))
                {
                    var kv = IniUtil.Read(src.SettingsIniPath);
                    string v;
                    if (kv.TryGetValue("game", out v) && File.Exists(v))
                    {
                        cfg.GamePath = v;
                        res.SettingsImported = true;
                    }
                    if (kv.TryGetValue("streamline", out v) && LauncherConfig.HasDlssDlls(v))
                    {
                        cfg.StreamlineDir = v;
                        res.StreamlineImported = true;
                    }
                    if (kv.TryGetValue("dlss", out v) && new[] { "off", "quality", "balanced", "performance", "ultraperformance" }.Contains(v.ToLowerInvariant()))
                    {
                        cfg.DlssMode = v.ToLowerInvariant();
                        res.SettingsImported = true;
                    }
                    if (kv.TryGetValue("texture_quality", out v) && (v.ToLowerInvariant() == "half" || v.ToLowerInvariant() == "full"))
                    {
                        cfg.TextureQuality = v.ToLowerInvariant();
                        res.SettingsImported = true;
                    }
                    if (kv.TryGetValue("display", out v) && (v.ToLowerInvariant() == "fullscreen" || v.ToLowerInvariant() == "windowed"))
                    {
                        cfg.DisplayMode = v.ToLowerInvariant();
                        res.SettingsImported = true;
                    }
                }

                if (string.IsNullOrWhiteSpace(cfg.StreamlineDir) && !string.IsNullOrEmpty(src.StreamlineDir))
                {
                    cfg.StreamlineDir = src.StreamlineDir;
                    res.StreamlineImported = true;
                }
            }

            cfg.EnforceHardwareConstraints(hw);
            cfg.Save();
            return res;
        }

        private static int CopyDirectoryMerge(string srcDir, string dstDir, bool overwrite)
        {
            int count = 0;
            Directory.CreateDirectory(dstDir);
            foreach (string file in Directory.GetFiles(srcDir))
            {
                string destFile = Path.Combine(dstDir, Path.GetFileName(file));
                if (overwrite || !File.Exists(destFile))
                {
                    try { File.Copy(file, destFile, overwrite); count++; } catch { }
                }
            }
            foreach (string sub in Directory.GetDirectories(srcDir))
            {
                count += CopyDirectoryMerge(sub, Path.Combine(dstDir, Path.GetFileName(sub)), overwrite);
            }
            return count;
        }
    }
}
