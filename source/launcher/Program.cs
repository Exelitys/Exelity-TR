// SPDX-License-Identifier: GPL-3.0-or-later
// EXELITY v0.1.0 Beta — CLI & WPF GUI entry point (including automated screenshot audit)
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace ExelityLauncher
{
    internal static class Program
    {
        [DllImport("kernel32.dll")]
        private static extern bool AttachConsole(int dwProcessId);

        [STAThread]
        public static int Main(string[] args)
        {
            bool check = false;
            bool strict = false;
            bool launch = false;
            bool? frameGenOverride = null;
            string dataModeOverride = null;
            string screenshotDir = null;

            try
            {
                for (int i = 0; i < args.Length; i++)
                {
                    string a = args[i];
                    if (a == "--check") check = true;
                    else if (a == "--strict") strict = true;
                    else if (a == "--launch") launch = true;
                    else if (a == "--framegen") frameGenOverride = true;
                    else if (a == "--no-framegen") frameGenOverride = false;
                    else if (a == "--portable") dataModeOverride = "portable";
                    else if (a == "--appdata") dataModeOverride = "appdata";
                    else if (a == "--screenshot-audit" && i + 1 < args.Length) screenshotDir = args[++i];
                    else if (a == "--help" || a == "-h")
                    {
                        AttachConsole(-1);
                        Console.WriteLine("EXELITY " + AppConstants.Version);
                        Console.WriteLine("Usage: EXELITY.exe [--check [--strict]] [--launch] [--framegen|--no-framegen] [--portable|--appdata]");
                        return 0;
                    }
                    else
                    {
                        throw new ArgumentException("Unknown argument: " + a);
                    }
                }

                var hw = HardwareDetector.Detect();
                var cfg = LauncherConfig.Load(dataModeOverride, hw);
                if (frameGenOverride.HasValue)
                {
                    cfg.FrameGen = frameGenOverride.Value;
                    cfg.EnforceHardwareConstraints(hw);
                }

                if (check || launch)
                {
                    AttachConsole(-1);
                    if (check)
                    {
                        var report = Preflight.Run(cfg, hw, strict);
                        var cacheSt = CacheAndImport.InspectCache(cfg.ResolveCacheDir(), cfg.CacheDir);
                        Console.WriteLine("[HW] CPU=" + hw.CpuName + " | GPU=" + hw.GpuName + " (" + hw.FormatVram() + ") | RAM=" + hw.FormatRam() + " | OS=" + hw.OsDisplay);
                        Console.WriteLine("[CACHE] readiness=" + cacheSt.Readiness + " | lib_mb=" + cacheSt.PipelineLibraryMb.ToString("0.0") + " | external=" + cacheSt.IsExternalReuse + " | path=" + cacheSt.Path);
                        foreach (var item in report.Items)
                        {
                            Console.WriteLine("[" + item.Level + "] " + item.Name + ": " + item.Detail);
                        }
                        if (!report.CoreOk)
                        {
                            Console.Error.WriteLine("Core integrity check FAILED.");
                            return 1;
                        }
                        int rc = RuntimeRunner.RunConfigCheck(cfg);
                        if (rc != 0)
                        {
                            Console.Error.WriteLine("Runtime config check failed with exit code " + rc);
                            return rc;
                        }
                        if (strict && !report.ReadyToLaunch)
                        {
                            Console.Error.WriteLine("Strict launch readiness check FAILED.");
                            return 2;
                        }
                        Console.WriteLine("EXELITY " + AppConstants.Version + " check OK (mode=" + cfg.StorageMode + ", profile=" + cfg.Profile + ", ready_to_launch=" + report.ReadyToLaunch + ").");
                        return 0;
                    }

                    return RuntimeRunner.Launch(cfg, hw);
                }

                var app = new Application();
                app.Resources.MergedDictionaries.Add(ThemeFactory.BuildThemeResources());

                if (!string.IsNullOrEmpty(screenshotDir))
                {
                    AttachConsole(-1);
                    Directory.CreateDirectory(screenshotDir);
                    var auditWin = new MainWindow(cfg, hw);
                    auditWin.RunScreenshotAudit(screenshotDir);
                    Console.WriteLine("Screenshot audit completed: " + screenshotDir);
                    return 0;
                }

                var win = new MainWindow(cfg, hw);
                app.Run(win);
                return 0;
            }
            catch (Exception ex)
            {
                if (check || launch || !string.IsNullOrEmpty(screenshotDir))
                {
                    AttachConsole(-1);
                    Console.Error.WriteLine("ERROR: " + ex);
                }
                else
                {
                    MessageBox.Show(ex.Message, "EXELITY " + AppConstants.Version, MessageBoxButton.OK, MessageBoxImage.Error);
                }
                return 1;
            }
        }
    }
}
