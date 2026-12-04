// SPDX-License-Identifier: GPL-3.0-or-later
// EXELITY v0.1.0 Beta — First-time Shader & Pipeline Preload Dialog with real progress bar
using System;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace ExelityLauncher
{
    internal sealed class PreloadWindow : Window
    {
        private static readonly Regex ProgressRegex = new Regex(@"(\d+)\s*(?:of|/)\s*(\d+)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex WarmupCountRegex = new Regex(@"warm-up\s+(\d+)\s+shaders", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private readonly LauncherConfig _cfg;
        private readonly TextBlock _lblStage;
        private readonly TextBlock _lblCounter;
        private readonly ProgressBar _progressBar;
        private readonly TextBox _txtLog;
        private readonly Button _btnCancel;
        private readonly Button _btnClose;
        private readonly Stopwatch _sw = new Stopwatch();
        private readonly DispatcherTimer _clock;
        private Process _proc;
        private bool _cancelled;
        private bool _finished;

        public bool Succeeded { get; private set; }

        public PreloadWindow(LauncherConfig cfg)
        {
            _cfg = cfg;
            Title = Strings.Get(cfg.Language, "pre.title");
            Width = 660;
            Height = 440;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            Background = ThemeFactory.Brush(ThemeFactory.BgObsidian);
            FontFamily = new FontFamily("Segoe UI");

            var outer = new Border
            {
                Background = ThemeFactory.Brush(ThemeFactory.BgCard),
                BorderBrush = ThemeFactory.Brush(ThemeFactory.AccentOrange),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(18, 16, 18, 16)
            };

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Title & description
            var topStack = new StackPanel { Margin = new Thickness(0, 0, 0, 12) };
            topStack.Children.Add(new TextBlock
            {
                Text = Strings.Get(cfg.Language, "pre.title"),
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            });
            topStack.Children.Add(new TextBlock
            {
                Text = Strings.Get(cfg.Language, "pre.desc"),
                FontSize = 12,
                Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 5, 0, 0)
            });
            root.Children.Add(topStack);

            // Stage & counter row
            var statusRow = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            statusRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _lblStage = new TextBlock
            {
                Text = Strings.Get(cfg.Language, "pre.stage.init"),
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeFactory.Brush(ThemeFactory.AccentOrangeLight)
            };
            _lblCounter = new TextBlock
            {
                Text = "00:00",
                FontSize = 12,
                FontFamily = new FontFamily("Consolas"),
                Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary)
            };
            Grid.SetColumn(_lblCounter, 1);
            statusRow.Children.Add(_lblStage);
            statusRow.Children.Add(_lblCounter);
            Grid.SetRow(statusRow, 1);
            root.Children.Add(statusRow);

            // Progress bar
            _progressBar = new ProgressBar
            {
                Height = 14,
                Minimum = 0,
                Maximum = 100,
                IsIndeterminate = true,
                Foreground = ThemeFactory.Brush(ThemeFactory.AccentOrange),
                Background = ThemeFactory.Brush(ThemeFactory.BgInput),
                BorderBrush = ThemeFactory.Brush(ThemeFactory.BorderSubtle),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 0, 12)
            };
            Grid.SetRow(_progressBar, 2);
            root.Children.Add(_progressBar);

            // Live console log
            _txtLog = new TextBox
            {
                Style = (Style)Application.Current.Resources["DarkTextBox"],
                IsReadOnly = true,
                AcceptsReturn = true,
                VerticalContentAlignment = VerticalAlignment.Top,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.2,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(0, 0, 0, 12)
            };
            Grid.SetRow(_txtLog, 3);
            root.Children.Add(_txtLog);

            // Buttons
            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right
            };
            _btnCancel = new Button
            {
                Style = (Style)Application.Current.Resources["DarkButton"],
                Content = Strings.Get(cfg.Language, "pre.cancel"),
                Height = 34,
                Padding = new Thickness(16, 5, 16, 5),
                Margin = new Thickness(0, 0, 10, 0)
            };
            _btnCancel.Click += OnCancelClicked;

            _btnClose = new Button
            {
                Style = (Style)Application.Current.Resources["OrangeLaunchButton"],
                Content = Strings.Get(cfg.Language, "common.ok"),
                FontSize = 13,
                Height = 34,
                Padding = new Thickness(20, 4, 20, 4),
                Visibility = Visibility.Collapsed
            };
            _btnClose.Click += (s, e) => { DialogResult = Succeeded; Close(); };

            btnRow.Children.Add(_btnCancel);
            btnRow.Children.Add(_btnClose);
            Grid.SetRow(btnRow, 4);
            root.Children.Add(btnRow);

            outer.Child = root;
            Content = outer;

            _clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clock.Tick += (s, e) => UpdateElapsed();

            Loaded += (s, e) => StartPreload();
            Closing += (s, e) => StopProcessSafe();
        }

        private void UpdateElapsed()
        {
            if (!_sw.IsRunning) return;
            string elapsed = string.Format("{0:00}:{1:00}", (int)_sw.Elapsed.TotalMinutes, _sw.Elapsed.Seconds);
            string cur = _lblCounter.Text ?? "";
            int pipe = cur.IndexOf('|');
            _lblCounter.Text = pipe >= 0 ? (cur.Substring(0, pipe + 1) + " " + elapsed) : elapsed;
        }

        private void StartPreload()
        {
            _sw.Start();
            _clock.Start();

            Task.Run(() =>
            {
                try
                {
                    var psi = RuntimeRunner.BuildPreloadStartInfo(_cfg);
                    using (var p = Process.Start(psi))
                    {
                        _proc = p;
                        p.OutputDataReceived += (s, e) => { if (e.Data != null) HandleLine(e.Data); };
                        p.ErrorDataReceived += (s, e) => { if (e.Data != null) HandleLine(e.Data); };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        p.WaitForExit();
                        int rc = p.ExitCode;
                        _proc = null;

                        Dispatcher.BeginInvoke(new Action(() =>
                        {
                            _finished = true;
                            _sw.Stop();
                            _clock.Stop();
                            _progressBar.IsIndeterminate = false;
                            if (!_cancelled && rc == 0)
                            {
                                Succeeded = true;
                                _progressBar.Value = 100;
                                _lblStage.Text = Strings.Get(_cfg.Language, "pre.done");
                                _lblStage.Foreground = ThemeFactory.Brush(ThemeFactory.StatusGreen);
                            }
                            else if (_cancelled)
                            {
                                _lblStage.Text = Strings.Get(_cfg.Language, "pre.cancelled");
                                _lblStage.Foreground = ThemeFactory.Brush(ThemeFactory.StatusAmber);
                            }
                            else
                            {
                                _lblStage.Text = Strings.Get(_cfg.Language, "pre.failed") + " (exit " + rc + ")";
                                _lblStage.Foreground = ThemeFactory.Brush(ThemeFactory.StatusRed);
                            }
                            _btnCancel.Visibility = Visibility.Collapsed;
                            _btnClose.Visibility = Visibility.Visible;
                        }));
                    }
                }
                catch (Exception ex)
                {
                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        _finished = true;
                        _sw.Stop();
                        _clock.Stop();
                        _progressBar.IsIndeterminate = false;
                        _lblStage.Text = ex.Message;
                        _lblStage.Foreground = ThemeFactory.Brush(ThemeFactory.StatusRed);
                        _btnCancel.Visibility = Visibility.Collapsed;
                        _btnClose.Visibility = Visibility.Visible;
                    }));
                }
            });
        }

        private void HandleLine(string line)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (_txtLog.Text.Length > 32000)
                {
                    _txtLog.Text = _txtLog.Text.Substring(_txtLog.Text.Length - 16000);
                }
                _txtLog.AppendText(line + Environment.NewLine);
                _txtLog.ScrollToEnd();

                string lower = line.ToLowerInvariant();
                if (lower.Contains("pipeline library"))
                    _lblStage.Text = Strings.Get(_cfg.Language, "pre.stage.library");
                else if (lower.Contains("pipeline") || lower.Contains("warm"))
                    _lblStage.Text = Strings.Get(_cfg.Language, "pre.stage.pipelines");
                else if (lower.Contains("shader") || lower.Contains("translat"))
                    _lblStage.Text = Strings.Get(_cfg.Language, "pre.stage.shaders");

                var m = ProgressRegex.Match(line);
                if (m.Success)
                {
                    long done, total;
                    if (long.TryParse(m.Groups[1].Value, out done) && long.TryParse(m.Groups[2].Value, out total) && total > 0)
                    {
                        double pct = Math.Max(0, Math.Min(100, (done * 100.0) / total));
                        _progressBar.IsIndeterminate = false;
                        _progressBar.Value = pct;
                        string elapsed = string.Format("{0:00}:{1:00}", (int)_sw.Elapsed.TotalMinutes, _sw.Elapsed.Seconds);
                        _lblCounter.Text = string.Format("{0:N0} / {1:N0} ({2:0}%) | {3}", done, total, pct, elapsed);
                    }
                }
                else
                {
                    var wm = WarmupCountRegex.Match(line);
                    if (wm.Success)
                    {
                        string elapsed = string.Format("{0:00}:{1:00}", (int)_sw.Elapsed.TotalMinutes, _sw.Elapsed.Seconds);
                        _lblCounter.Text = wm.Groups[1].Value + " shaders | " + elapsed;
                    }
                }
            }));
        }

        private void OnCancelClicked(object sender, RoutedEventArgs e)
        {
            if (_finished) { Close(); return; }
            _cancelled = true;
            _btnCancel.IsEnabled = false;
            StopProcessSafe();
        }

        private void StopProcessSafe()
        {
            var p = _proc;
            if (p != null)
            {
                try { if (!p.HasExited) p.Kill(); } catch { }
            }
        }
    }
}
