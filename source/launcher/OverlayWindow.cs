// SPDX-License-Identifier: GPL-3.0-or-later
// EXELITY v0.1.0 Beta — Lightweight click-through F4 Performance Overlay HUD
using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace ExelityLauncher
{
    internal sealed class OverlayWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        private readonly TextBlock _txtHeader;
        private readonly TextBlock _txtMain;
        private readonly TextBlock _txtDetails;
        private string _mode = "simple";

        public OverlayWindow()
        {
            Title = "EXELITY Overlay";
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Brushes.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            Focusable = false;
            IsHitTestVisible = false;
            SizeToContent = SizeToContent.WidthAndHeight;
            Left = 18;
            Top = 18;

            var card = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(215, 11, 13, 18)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(190, 255, 123, 28)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 14, 8)
            };

            var stack = new StackPanel { Orientation = Orientation.Vertical };

            _txtHeader = new TextBlock
            {
                Text = "EXELITY  ·  F4",
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(Color.FromRgb(255, 138, 43)),
                Margin = new Thickness(0, 0, 0, 3)
            };

            _txtMain = new TextBlock
            {
                Text = "FPS: —  |  — ms",
                FontFamily = new FontFamily("Consolas"),
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Color.FromRgb(245, 247, 252))
            };

            _txtDetails = new TextBlock
            {
                Text = "",
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                Foreground = new SolidColorBrush(Color.FromRgb(188, 196, 212)),
                Margin = new Thickness(0, 4, 0, 0),
                Visibility = Visibility.Collapsed
            };

            stack.Children.Add(_txtHeader);
            stack.Children.Add(_txtMain);
            stack.Children.Add(_txtDetails);
            card.Child = stack;
            Content = card;

            SourceInitialized += OnSourceInitialized;
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd != IntPtr.Zero)
            {
                int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
                SetWindowLong(hwnd, GWL_EXSTYLE, ex | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE);
            }
        }

        public void SetMode(string mode)
        {
            _mode = mode ?? "off";
            _txtDetails.Visibility = (_mode == "detailed") ? Visibility.Visible : Visibility.Collapsed;
        }

        public void UpdateMetrics(TelemetrySnapshot snap, LauncherConfig cfg)
        {
            if (snap == null) return;
            string na = Strings.Get(cfg.Language, "perf.na");

            string fpsPart = snap.RealFps.HasValue ? snap.RealFps.Value.ToString("0.0") + " FPS" : Strings.Get(cfg.Language, "perf.idle");
            if (snap.FgDisplayedFps.HasValue)
            {
                fpsPart += "  (FG " + snap.FgDisplayedFps.Value.ToString("0.0") + ")";
            }
            string msPart = snap.AvgFrameMs.HasValue ? snap.AvgFrameMs.Value.ToString("0.0") + " ms" : "— ms";
            _txtMain.Text = fpsPart + "  ·  " + msPart;

            if (_mode == "detailed")
            {
                string low1 = snap.Low1Fps.HasValue ? snap.Low1Fps.Value.ToString("0.0") : "—";
                string cpu = snap.CpuPercent.HasValue ? snap.CpuPercent.Value.ToString("0") + "%" : na;
                string gpu = snap.GpuPercent.HasValue ? snap.GpuPercent.Value.ToString("0") + "%" : na;
                string temp = snap.GpuTempC.HasValue ? snap.GpuTempC.Value + "°C" : "—";
                string ram = (snap.RamUsedGb.HasValue && snap.RamTotalGb.HasValue)
                    ? snap.RamUsedGb.Value.ToString("0.0") + "/" + snap.RamTotalGb.Value.ToString("0") + " GB"
                    : na;
                string vram = snap.VramUsedMb.HasValue
                    ? (snap.VramUsedMb.Value / 1024.0).ToString("0.00") + (snap.VramTotalMb.HasValue ? "/" + (snap.VramTotalMb.Value / 1024.0).ToString("0.0") : "") + " GB"
                    : na;
                string shared = snap.SharedGpuMb.HasValue ? (snap.SharedGpuMb.Value / 1024.0).ToString("0.00") + " GB" : "—";
                string dlss = cfg.DlssMode == "off" ? "OFF" : cfg.DlssMode.ToUpperInvariant() + (cfg.FrameGen ? " + FG2x" : "");

                _txtDetails.Text =
                    "1% Low: " + low1 + "   |   DLSS: " + dlss + "\n" +
                    "CPU: " + cpu + "   |   GPU: " + gpu + " (" + temp + ")\n" +
                    "RAM: " + ram + "   |   VRAM: " + vram + "   |   Shared: " + shared;
            }
        }
    }
}
