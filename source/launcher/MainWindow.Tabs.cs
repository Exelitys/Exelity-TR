// SPDX-License-Identifier: GPL-3.0-or-later
// EXELITY v0.1.0 Beta — Settings, Performance (Charts + Live Telemetry), Logs & About Tabs
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Microsoft.Win32;

namespace ExelityLauncher
{
    internal sealed partial class MainWindow
    {
        // Settings tab controls
        private TextBlock _lblSetTitle, _lblSetBehavior, _lblSetEnvTitle, _lblSetEnvDesc, _lblSetPrefTitle, _lblSetAgility;
        private TextBlock _lblCacheTitle, _lblCacheStatus, _lblCachePath;
        private Button _btnCachePreload, _btnCachePick, _btnLegacyImport;
        private CheckBox _chkAutoBackup, _chkMinimizeLaunch, _chkTelemetryCsv;
        private Button _btnRunPreflight;
        private StackPanel _preflightList;
        private TextBox _txtEnvSummary;

        // Performance tab controls
        private TextBlock _lblPerfTitle, _lblPerfSource, _lblPerfChartTitle, _lblPerfChartEmpty, _lblPerfHwTitle, _lblPerfNote;
        private ComboBox _cbPerfSession;
        private Button _btnPerfRefresh, _btnPerfPreviewOv;
        private TextBlock _kpiRealFpsLbl, _kpiRealFpsVal, _kpiFgFpsLbl, _kpiFgFpsVal, _kpiLow1Lbl, _kpiLow1Val, _kpiFtLbl, _kpiFtVal;
        private Canvas _chartCanvas;
        private TextBlock _hwCpuLbl, _hwCpuVal, _hwGpuLbl, _hwGpuVal, _hwTempLbl, _hwTempVal, _hwRamLbl, _hwRamVal;
        private TextBlock _hwVramLbl, _hwVramVal, _hwSharedLbl, _hwSharedVal, _hwDlssLbl, _hwDlssVal, _hwResLbl, _hwResVal;
        private TelemetrySnapshot _lastSnap;

        // Logs tab controls
        private TextBlock _lblLogTitle, _lblLogFile, _lblLogFilter;
        private ComboBox _cbLogFiles, _cbLogFilter;
        private Button _btnLogRefresh, _btnLogCopy, _btnLogExport, _btnLogOpenDir;
        private TextBox _txtLogContent;
        private string _currentLogRaw = "";

        // About tab controls
        private TextBlock _lblAboutTitle, _lblAboutDesc, _lblAboutEngKey, _lblAboutHashKey, _lblAboutLicKey, _lblAboutRepoKey;
        private TextBlock _lblAboutCreditsTitle, _lblAboutCreditsBody;
        private Button _btnOpenLicense, _btnOpenNotices, _btnOpenGithub, _btnOpenIssues;

        private UIElement BuildSettingsTab()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var stack = new StackPanel();

            var hdr = MakeSectionHeader(ThemeFactory.Icons.Settings, out _lblSetTitle);
            stack.Children.Add(hdr);

            var topGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: Launcher behavior
            var behStack = new StackPanel();
            behStack.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Sliders, out _lblSetBehavior));
            _chkAutoBackup = new CheckBox { Style = (Style)Application.Current.Resources["OrangeCheckBox"], Margin = new Thickness(0, 4, 0, 10) };
            _chkMinimizeLaunch = new CheckBox { Style = (Style)Application.Current.Resources["OrangeCheckBox"], Margin = new Thickness(0, 0, 0, 10) };
            _chkTelemetryCsv = new CheckBox { Style = (Style)Application.Current.Resources["OrangeCheckBox"], Margin = new Thickness(0, 0, 0, 12) };
            _chkAutoBackup.Click += OnBehaviorOptionChanged;
            _chkMinimizeLaunch.Click += OnBehaviorOptionChanged;
            _chkTelemetryCsv.Click += OnBehaviorOptionChanged;

            _lblSetAgility = new TextBlock
            {
                FontSize = 11.8,
                Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 0)
            };

            behStack.Children.Add(_chkAutoBackup);
            behStack.Children.Add(_chkMinimizeLaunch);
            behStack.Children.Add(_chkTelemetryCsv);
            behStack.Children.Add(new Border
            {
                Background = ThemeFactory.Brush(ThemeFactory.BgCardAlt),
                BorderBrush = ThemeFactory.Brush(ThemeFactory.BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 8, 10, 8),
                Child = _lblSetAgility
            });
            topGrid.Children.Add(MakeCard(behStack));

            // Right: Preflight Dependency Verification
            var prefStack = new StackPanel();
            var prefHdrRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            prefHdrRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            prefHdrRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var ph = MakeSectionHeader(ThemeFactory.Icons.Check, out _lblSetPrefTitle, ThemeFactory.StatusGreen);
            ph.Margin = new Thickness(0);
            _btnRunPreflight = new Button
            {
                Style = (Style)Application.Current.Resources["DarkButton"],
                Height = 30,
                Padding = new Thickness(12, 4, 12, 4)
            };
            _btnRunPreflight.Click += (s, e) => { RefreshSettingsPreflight(); RefreshHomeStatus(); };
            Grid.SetColumn(_btnRunPreflight, 1);
            prefHdrRow.Children.Add(ph);
            prefHdrRow.Children.Add(_btnRunPreflight);
            prefStack.Children.Add(prefHdrRow);

            _preflightList = new StackPanel();
            prefStack.Children.Add(_preflightList);
            var prefCard = MakeCard(prefStack);
            Grid.SetColumn(prefCard, 2);
            topGrid.Children.Add(prefCard);
            stack.Children.Add(topGrid);

            // Middle: Cache Readiness, Preload & Legacy Import Card
            var cacheStack = new StackPanel();
            cacheStack.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Layers, out _lblCacheTitle));
            _lblCacheStatus = new TextBlock { FontSize = 12.2, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 3) };
            _lblCachePath = new TextBlock { FontSize = 11.2, FontFamily = new FontFamily("Consolas"), Foreground = ThemeFactory.Brush(ThemeFactory.TextMuted), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 0, 10) };
            var cacheBtns = new StackPanel { Orientation = Orientation.Horizontal };
            _btnCachePreload = new Button { Style = (Style)Application.Current.Resources["DarkButton"], Height = 32, Padding = new Thickness(13, 4, 13, 4), Margin = new Thickness(0, 0, 10, 0) };
            _btnCachePreload.Click += OnOpenPreloadClicked;
            _btnCachePick = new Button { Style = (Style)Application.Current.Resources["DarkButton"], Height = 32, Padding = new Thickness(13, 4, 13, 4), Margin = new Thickness(0, 0, 10, 0) };
            _btnCachePick.Click += OnPickCacheDirClicked;
            _btnLegacyImport = new Button { Style = (Style)Application.Current.Resources["DarkButton"], Height = 32, Padding = new Thickness(13, 4, 13, 4) };
            _btnLegacyImport.Click += OnLegacyImportClicked;
            cacheBtns.Children.Add(_btnCachePreload);
            cacheBtns.Children.Add(_btnCachePick);
            cacheBtns.Children.Add(_btnLegacyImport);
            cacheStack.Children.Add(_lblCacheStatus);
            cacheStack.Children.Add(_lblCachePath);
            cacheStack.Children.Add(cacheBtns);
            var cacheCard = MakeCard(cacheStack);
            cacheCard.Margin = new Thickness(0, 0, 0, 12);
            stack.Children.Add(cacheCard);

            // Bottom: Performance-03 Verified Engine Profile Summary (Read-Only)
            var envStack = new StackPanel();
            envStack.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Bolt, out _lblSetEnvTitle));
            _lblSetEnvDesc = new TextBlock
            {
                FontSize = 12,
                Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 10)
            };
            envStack.Children.Add(_lblSetEnvDesc);

            string envFile = System.IO.Path.Combine(_cfg.PackageDir, "upstream-defaults.env");
            string envText = File.Exists(envFile) ? File.ReadAllText(envFile) : "(upstream-defaults.env missing)";
            _txtEnvSummary = new TextBox
            {
                Style = (Style)Application.Current.Resources["DarkTextBox"],
                Text = envText,
                IsReadOnly = true,
                AcceptsReturn = true,
                VerticalContentAlignment = VerticalAlignment.Top,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                Height = 148,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            envStack.Children.Add(_txtEnvSummary);
            stack.Children.Add(MakeCard(envStack));

            scroll.Content = stack;
            return scroll;
        }

        private void OnBehaviorOptionChanged(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents) return;
            _cfg.AutoBackupSaves = (_chkAutoBackup.IsChecked == true);
            _cfg.MinimizeOnLaunch = (_chkMinimizeLaunch.IsChecked == true);
            _cfg.EnableTelemetryCsv = (_chkTelemetryCsv.IsChecked == true);
            _cfg.Save();
        }

        private void SyncSettingsTabControls()
        {
            _chkAutoBackup.IsChecked = _cfg.AutoBackupSaves;
            _chkMinimizeLaunch.IsChecked = _cfg.MinimizeOnLaunch;
            _chkTelemetryCsv.IsChecked = _cfg.EnableTelemetryCsv;

            if (_hw.IsWin11)
            {
                _lblSetAgility.Text = "✓  " + T("set.agility.win11");
                _lblSetAgility.Foreground = ThemeFactory.Brush(ThemeFactory.StatusGreen);
            }
            else
            {
                bool hasAgility = File.Exists(System.IO.Path.Combine(_cfg.PackageDir, "runtime", "D3D12", "D3D12Core.dll"));
                _lblSetAgility.Text = (hasAgility ? "✓  " : "!  ") + T(hasAgility ? "set.agility.win10.ok" : "set.agility.win10.warn");
                _lblSetAgility.Foreground = ThemeFactory.Brush(hasAgility ? ThemeFactory.StatusGreen : ThemeFactory.StatusAmber);
            }
            RefreshSettingsCacheCard();
        }

        private void RefreshSettingsCacheCard()
        {
            if (_lblCacheStatus == null) return;
            var st = CacheAndImport.InspectCache(_cfg.ResolveCacheDir(), _cfg.CacheDir);
            _lblCachePath.Text = st.Path;
            _lblCachePath.ToolTip = st.Path;
            if (st.Readiness == CacheReadiness.Warm)
            {
                string srcDesc = st.IsExternalReuse ? T("cache.source.shared") : T("cache.source.local");
                _lblCacheStatus.Text = "✓  " + string.Format(T("cache.status.warm"), st.PipelineLibraryGb, srcDesc);
                _lblCacheStatus.Foreground = ThemeFactory.Brush(ThemeFactory.StatusGreen);
            }
            else if (st.Readiness == CacheReadiness.ShadersOnly)
            {
                _lblCacheStatus.Text = "!  " + T("cache.status.shaders");
                _lblCacheStatus.Foreground = ThemeFactory.Brush(ThemeFactory.StatusAmber);
            }
            else
            {
                _lblCacheStatus.Text = "!  " + T("cache.status.cold");
                _lblCacheStatus.Foreground = ThemeFactory.Brush(ThemeFactory.StatusAmber);
            }
        }

        private void OnOpenPreloadClicked(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_cfg.GamePath) || !File.Exists(_cfg.GamePath))
            {
                MessageBox.Show(this, T("pre.need_game"), T("pre.title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _cfg.Save();
            var dlg = new PreloadWindow(_cfg) { Owner = this };
            dlg.ShowDialog();
            RefreshHomeStatus();
        }

        private void OnPickCacheDirClicked(object sender, RoutedEventArgs e)
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description = T("cache.pick.desc");
                string cur = _cfg.ResolveCacheDir();
                if (!string.IsNullOrEmpty(cur) && Directory.Exists(cur)) dlg.SelectedPath = cur;
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    _cfg.CustomCacheDir = dlg.SelectedPath;
                    _cfg.Save();
                    RefreshHomeStatus();
                }
            }
        }

        private void OnLegacyImportClicked(object sender, RoutedEventArgs e)
        {
            var found = CacheAndImport.DiscoverLegacyInstallations(_cfg);
            if (found.Count == 0)
            {
                MessageBox.Show(this, T("import.none"), T("cache.btn.import"), MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            var best = found[0];
            var details = new List<string>();
            if (best.CacheInfo != null && best.CacheInfo.Readiness != CacheReadiness.Cold)
                details.Add(string.Format("• Cache: {0:0.00} GB pipeline ({1})", best.CacheInfo.PipelineLibraryGb, best.CacheDir));
            if (best.SaveFileCount > 0)
                details.Add(string.Format("• Saves: {0} files ({1})", best.SaveFileCount, best.SavesDir));
            if (!string.IsNullOrEmpty(best.SettingsIniPath))
                details.Add("• Settings: " + best.SettingsIniPath);
            if (!string.IsNullOrEmpty(best.StreamlineDir))
                details.Add("• Streamline: " + best.StreamlineDir);

            string prompt = string.Format(T("import.confirm"), best.Label, string.Join(Environment.NewLine, details));
            if (MessageBox.Show(this, prompt, T("cache.btn.import"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            var res = CacheAndImport.ImportFromLegacy(_cfg, _hw, best, true, false, true, true);
            var summary = new List<string>();
            if (res.CacheLinked) summary.Add("• Cache linked: " + _cfg.ResolveCacheDir());
            if (res.SaveFilesCopied > 0) summary.Add("• Saves copied: " + res.SaveFilesCopied + " files");
            if (res.SettingsImported) summary.Add("• Settings imported");
            if (res.StreamlineImported) summary.Add("• Streamline linked: " + _cfg.ResolveStreamlineDir());

            SyncControlsFromConfig();
            RefreshHomeStatus();
            RefreshSettingsPreflight();
            MessageBox.Show(this, string.Format(T("import.done"), string.Join(Environment.NewLine, summary)), "EXELITY", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void RefreshSettingsPreflight()
        {
            if (_preflightList == null) return;
            _preflightList.Children.Clear();
            var report = Preflight.Run(_cfg, _hw, false);
            foreach (var item in report.Items)
            {
                var row = new Grid { Margin = new Thickness(0, 3.5, 0, 3.5) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(154) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                Color badgeColor = item.Level == "OK" ? ThemeFactory.StatusGreen
                    : item.Level == "WARN" ? ThemeFactory.StatusAmber : ThemeFactory.StatusRed;
                var pill = new Border
                {
                    Background = new SolidColorBrush(Color.FromArgb(40, badgeColor.R, badgeColor.G, badgeColor.B)),
                    BorderBrush = ThemeFactory.Brush(badgeColor),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Top,
                    Padding = new Thickness(6, 1, 6, 1),
                    Child = new TextBlock { Text = item.Level, FontSize = 10.5, FontWeight = FontWeights.Bold, Foreground = ThemeFactory.Brush(badgeColor) }
                };
                var nameTb = new TextBlock { Text = item.Name, FontSize = 11.8, FontWeight = FontWeights.SemiBold, Foreground = ThemeFactory.Brush(ThemeFactory.TextPrimary), TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 1, 10, 0), VerticalAlignment = VerticalAlignment.Top };
                var detTb = new TextBlock { Text = item.Detail, FontSize = 11.5, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 1, 0, 0), VerticalAlignment = VerticalAlignment.Top };
                Grid.SetColumn(nameTb, 1);
                Grid.SetColumn(detTb, 2);
                row.Children.Add(pill);
                row.Children.Add(nameTb);
                row.Children.Add(detTb);
                _preflightList.Children.Add(row);
            }
        }

        // ======================== PERFORMANCE TAB ========================
        private UIElement BuildPerformanceTab()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var stack = new StackPanel();

            // Header bar with data source selector & F4 preview
            var topBar = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topBar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var hdr = MakeSectionHeader(ThemeFactory.Icons.Chart, out _lblPerfTitle);
            hdr.Margin = new Thickness(0);
            topBar.Children.Add(hdr);

            var controls = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _lblPerfSource = new TextBlock { FontSize = 12, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            _cbPerfSession = new ComboBox { Style = (Style)Application.Current.Resources["DarkComboBox"], Width = 230, Height = 31, Margin = new Thickness(0, 0, 8, 0) };
            _cbPerfSession.SelectionChanged += (s, e) => { if (!_suppressEvents) TickTelemetry(); };

            _btnPerfRefresh = new Button { Style = (Style)Application.Current.Resources["DarkButton"], Height = 31, Padding = new Thickness(12, 4, 12, 4), Margin = new Thickness(0, 0, 8, 0) };
            _btnPerfRefresh.Click += (s, e) => { PopulatePerfSessionList(); TickTelemetry(); };

            _btnPerfPreviewOv = new Button { Style = (Style)Application.Current.Resources["DarkButton"], Height = 31, Padding = new Thickness(12, 4, 12, 4) };
            _btnPerfPreviewOv.Click += (s, e) => ToggleOverlayViaHotkey();

            controls.Children.Add(_lblPerfSource);
            controls.Children.Add(_cbPerfSession);
            controls.Children.Add(_btnPerfRefresh);
            controls.Children.Add(_btnPerfPreviewOv);
            Grid.SetColumn(controls, 1);
            topBar.Children.Add(controls);
            stack.Children.Add(topBar);

            // 4 KPI Cards (Real FPS, FG FPS, 1% Low, Avg Frametime)
            var kpiGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            for (int i = 0; i < 4; i++)
            {
                kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (i < 3) kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            }
            kpiGrid.Children.Add(MakeKpiCard(0, ThemeFactory.AccentOrange, out _kpiRealFpsLbl, out _kpiRealFpsVal));
            kpiGrid.Children.Add(MakeKpiCard(2, ThemeFactory.StatusGreen, out _kpiFgFpsLbl, out _kpiFgFpsVal));
            kpiGrid.Children.Add(MakeKpiCard(4, ThemeFactory.StatusAmber, out _kpiLow1Lbl, out _kpiLow1Val));
            kpiGrid.Children.Add(MakeKpiCard(6, Color.FromRgb(108, 178, 255), out _kpiFtLbl, out _kpiFtVal));
            stack.Children.Add(kpiGrid);

            // Frametime Graph Card
            var chartStack = new StackPanel();
            chartStack.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Chart, out _lblPerfChartTitle));
            var chartHost = new Grid { Height = 156 };
            _chartCanvas = new Canvas { Background = ThemeFactory.Brush(ThemeFactory.BgInput), ClipToBounds = true };
            _chartCanvas.SizeChanged += (s, e) => RenderFrametimeChart(_lastSnap);
            _lblPerfChartEmpty = new TextBlock
            {
                FontSize = 12,
                Foreground = ThemeFactory.Brush(ThemeFactory.TextMuted),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 520
            };
            chartHost.Children.Add(new Border
            {
                BorderBrush = ThemeFactory.Brush(ThemeFactory.BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                ClipToBounds = true,
                Child = _chartCanvas
            });
            chartHost.Children.Add(_lblPerfChartEmpty);
            chartStack.Children.Add(chartHost);
            var chartCard = MakeCard(chartStack);
            chartCard.Margin = new Thickness(0, 0, 0, 12);
            stack.Children.Add(chartCard);

            // Hardware & Memory Telemetry Grid (8 live tiles)
            var hwStack = new StackPanel();
            hwStack.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Cpu, out _lblPerfHwTitle));
            var hwGrid = new Grid();
            for (int c = 0; c < 4; c++)
            {
                hwGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (c < 3) hwGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
            }
            hwGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            hwGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(10) });
            hwGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            AddHwTile(hwGrid, 0, 0, out _hwCpuLbl, out _hwCpuVal);
            AddHwTile(hwGrid, 0, 2, out _hwGpuLbl, out _hwGpuVal);
            AddHwTile(hwGrid, 0, 4, out _hwTempLbl, out _hwTempVal);
            AddHwTile(hwGrid, 0, 6, out _hwRamLbl, out _hwRamVal);
            AddHwTile(hwGrid, 2, 0, out _hwVramLbl, out _hwVramVal);
            AddHwTile(hwGrid, 2, 2, out _hwSharedLbl, out _hwSharedVal);
            AddHwTile(hwGrid, 2, 4, out _hwDlssLbl, out _hwDlssVal);
            AddHwTile(hwGrid, 2, 6, out _hwResLbl, out _hwResVal);
            hwStack.Children.Add(hwGrid);

            _lblPerfNote = new TextBlock
            {
                FontSize = 11.2,
                Foreground = ThemeFactory.Brush(ThemeFactory.TextMuted),
                Margin = new Thickness(0, 10, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            hwStack.Children.Add(_lblPerfNote);
            stack.Children.Add(MakeCard(hwStack));

            scroll.Content = stack;
            PopulatePerfSessionList();
            return scroll;
        }

        private Border MakeKpiCard(int col, Color accent, out TextBlock lbl, out TextBlock val)
        {
            var sp = new StackPanel();
            lbl = new TextBlock { FontSize = 12, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary) };
            val = new TextBlock { Text = "—", FontSize = 24, FontWeight = FontWeights.Bold, Foreground = ThemeFactory.Brush(accent), Margin = new Thickness(0, 4, 0, 0) };
            sp.Children.Add(lbl);
            sp.Children.Add(val);
            var card = MakeCard(sp, new Thickness(14, 12, 14, 12));
            Grid.SetColumn(card, col);
            return card;
        }

        private void AddHwTile(Grid g, int row, int col, out TextBlock lbl, out TextBlock val)
        {
            var sp = new StackPanel();
            lbl = new TextBlock { FontSize = 11.5, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary) };
            val = new TextBlock { Text = "—", FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = ThemeFactory.Brush(ThemeFactory.TextPrimary), Margin = new Thickness(0, 3, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };
            sp.Children.Add(lbl);
            sp.Children.Add(val);
            var b = new Border
            {
                Background = ThemeFactory.Brush(ThemeFactory.BgCardAlt),
                BorderBrush = ThemeFactory.Brush(ThemeFactory.BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(12, 10, 12, 10),
                Child = sp
            };
            Grid.SetRow(b, row);
            Grid.SetColumn(b, col);
            g.Children.Add(b);
        }

        private void PopulatePerfSessionList()
        {
            if (_cbPerfSession == null) return;
            _suppressEvents = true;
            try
            {
                string prevTag = GetSelectedTag(_cbPerfSession, "__live__");
                _cbPerfSession.Items.Clear();
                _cbPerfSession.Items.Add(new ComboBoxItem { Content = T("perf.source.live"), Tag = "__live__" });

                if (Directory.Exists(_cfg.LogsDir))
                {
                    var csvs = Directory.GetFiles(_cfg.LogsDir, "*.csv")
                        .OrderByDescending(File.GetLastWriteTimeUtc)
                        .Take(15);
                    foreach (string f in csvs)
                    {
                        _cbPerfSession.Items.Add(new ComboBoxItem { Content = System.IO.Path.GetFileName(f), Tag = f });
                    }
                }
                SelectComboByTag(_cbPerfSession, prevTag);
            }
            finally { _suppressEvents = false; }
        }

        private void TickTelemetry()
        {
            bool needPerfUi = (_activeTab == "performance") || _overlayF4Visible;
            if (!needPerfUi) return;

            string csvPath = null;
            bool fgActive = (_cfg.DlssMode != "off" && _cfg.FrameGen);

            string selected = GetSelectedTag(_cbPerfSession, "__live__");
            if (selected == "__live__")
            {
                if (_activeSession != null && !string.IsNullOrEmpty(_activeSession.BenchCsvPath) && File.Exists(_activeSession.BenchCsvPath))
                {
                    csvPath = _activeSession.BenchCsvPath;
                    fgActive = _activeSession.FrameGenEnabled;
                }
                else if (Directory.Exists(_cfg.LogsDir))
                {
                    csvPath = Directory.GetFiles(_cfg.LogsDir, "frames-*.csv")
                        .OrderByDescending(File.GetLastWriteTimeUtc)
                        .FirstOrDefault();
                }
            }
            else if (File.Exists(selected))
            {
                csvPath = selected;
            }

            var snap = _telemetry.Capture(csvPath, fgActive);
            _lastSnap = snap;

            if (_overlayF4Visible && _overlay != null)
            {
                _overlay.UpdateMetrics(snap, _cfg);
            }

            if (_activeTab != "performance") return;

            string na = T("perf.na");
            _kpiRealFpsVal.Text = snap.RealFps.HasValue ? snap.RealFps.Value.ToString("0.0") + " FPS" : "—";
            _kpiFgFpsVal.Text = snap.FgDisplayedFps.HasValue
                ? snap.FgDisplayedFps.Value.ToString("0.0") + " FPS"
                : (_cfg.FrameGen ? "—" : T("common.off"));
            _kpiLow1Val.Text = snap.Low1Fps.HasValue ? snap.Low1Fps.Value.ToString("0.0") + " FPS" : "—";
            _kpiFtVal.Text = snap.AvgFrameMs.HasValue ? snap.AvgFrameMs.Value.ToString("0.0") + " ms" : "—";

            _hwCpuVal.Text = snap.CpuPercent.HasValue ? snap.CpuPercent.Value.ToString("0.0") + "%" : na;
            _hwGpuVal.Text = snap.GpuPercent.HasValue ? snap.GpuPercent.Value.ToString("0") + "%" : na;
            _hwTempVal.Text = snap.GpuTempC.HasValue ? snap.GpuTempC.Value + " °C" : na;
            _hwRamVal.Text = (snap.RamUsedGb.HasValue && snap.RamTotalGb.HasValue)
                ? snap.RamUsedGb.Value.ToString("0.0") + " / " + snap.RamTotalGb.Value.ToString("0.0") + " GB"
                : na;
            _hwVramVal.Text = snap.VramUsedMb.HasValue
                ? (snap.VramUsedMb.Value / 1024.0).ToString("0.00") + " / " + ((snap.VramTotalMb ?? (_hw.VramGb * 1024.0)) / 1024.0).ToString("0.0") + " GB"
                : na;
            _hwSharedVal.Text = snap.SharedGpuMb.HasValue ? (snap.SharedGpuMb.Value / 1024.0).ToString("0.00") + " GB" : na;

            string dlssText = _cfg.DlssMode == "off"
                ? T("gfx.dlss.off")
                : T("gfx.dlss." + _cfg.DlssMode) + (_cfg.FrameGen ? " + FG 2×" : "");
            _hwDlssVal.Text = dlssText;

            string inRes, outRes;
            _cfg.GetResolutionInfo(out inRes, out outRes);
            _hwResVal.Text = inRes + " → " + outRes;

            RenderFrametimeChart(snap);
        }

        private void RenderFrametimeChart(TelemetrySnapshot snap)
        {
            if (_chartCanvas == null) return;
            _chartCanvas.Children.Clear();

            double w = _chartCanvas.ActualWidth;
            double h = _chartCanvas.ActualHeight;
            if (w < 40 || h < 40) return;

            // Grid reference lines (16.6 ms = 60 FPS, 33.3 ms = 30 FPS, 50 ms = 20 FPS, 80 ms)
            double maxMs = 80.0;
            if (snap != null && snap.RecentFrameMs != null && snap.RecentFrameMs.Length > 0)
            {
                double peak = snap.RecentFrameMs.Max();
                if (peak > 80.0) maxMs = Math.Min(160.0, Math.Ceiling(peak / 20.0) * 20.0);
            }

            foreach (double msRef in new[] { 16.6, 33.3, 50.0 })
            {
                if (msRef >= maxMs) continue;
                double y = h - (msRef / maxMs) * (h - 18) - 8;
                var line = new Line
                {
                    X1 = 0, X2 = w, Y1 = y, Y2 = y,
                    Stroke = ThemeFactory.Brush(Color.FromRgb(32, 36, 50)),
                    StrokeThickness = 1,
                    StrokeDashArray = new DoubleCollection { 4, 4 }
                };
                _chartCanvas.Children.Add(line);

                var lbl = new TextBlock
                {
                    Text = msRef.ToString("0.0") + " ms",
                    FontSize = 10,
                    Foreground = ThemeFactory.Brush(ThemeFactory.TextMuted)
                };
                Canvas.SetLeft(lbl, 6);
                Canvas.SetTop(lbl, y - 14);
                _chartCanvas.Children.Add(lbl);
            }

            if (snap == null || !snap.HasFrameData || snap.RecentFrameMs == null || snap.RecentFrameMs.Length < 2)
            {
                _lblPerfChartEmpty.Visibility = Visibility.Visible;
                return;
            }

            _lblPerfChartEmpty.Visibility = Visibility.Collapsed;
            var pts = snap.RecentFrameMs;
            double stepX = (w - 16) / Math.Max(1, pts.Length - 1);

            var linePts = new PointCollection();
            var fillPts = new PointCollection();
            fillPts.Add(new Point(8, h));

            for (int i = 0; i < pts.Length; i++)
            {
                double x = 8 + i * stepX;
                double clamped = Math.Min(maxMs, Math.Max(0, pts[i]));
                double y = h - (clamped / maxMs) * (h - 18) - 8;
                linePts.Add(new Point(x, y));
                fillPts.Add(new Point(x, y));
            }
            fillPts.Add(new Point(8 + (pts.Length - 1) * stepX, h));

            var fillPoly = new Polygon
            {
                Points = fillPts,
                Fill = new LinearGradientBrush(
                    Color.FromArgb(95, 255, 123, 28),
                    Color.FromArgb(8, 255, 123, 28), 90)
            };
            var strokeLine = new Polyline
            {
                Points = linePts,
                Stroke = ThemeFactory.Brush(ThemeFactory.AccentOrange),
                StrokeThickness = 2
            };
            _chartCanvas.Children.Add(fillPoly);
            _chartCanvas.Children.Add(strokeLine);
        }

        // ======================== LOGS TAB ========================
        private UIElement BuildLogsTab()
        {
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var hdr = MakeSectionHeader(ThemeFactory.Icons.Logs, out _lblLogTitle);
            grid.Children.Add(hdr);

            var toolbar = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            toolbar.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var leftBar = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _lblLogFile = new TextBlock { FontSize = 12, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            _cbLogFiles = new ComboBox { Style = (Style)Application.Current.Resources["DarkComboBox"], Width = 270, Height = 32, Margin = new Thickness(0, 0, 14, 0) };
            _cbLogFiles.SelectionChanged += (s, e) => { if (!_suppressEvents) LoadSelectedLogFile(); };

            _lblLogFilter = new TextBlock { FontSize = 12, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
            _cbLogFilter = new ComboBox { Style = (Style)Application.Current.Resources["DarkComboBox"], Width = 148, Height = 32 };
            _cbLogFilter.SelectionChanged += (s, e) => { if (!_suppressEvents) ApplyLogFilter(); };

            leftBar.Children.Add(_lblLogFile);
            leftBar.Children.Add(_cbLogFiles);
            leftBar.Children.Add(_lblLogFilter);
            leftBar.Children.Add(_cbLogFilter);
            toolbar.Children.Add(leftBar);

            var rightBar = new StackPanel { Orientation = Orientation.Horizontal };
            _btnLogRefresh = MakeLogButton(OnLogRefresh);
            _btnLogCopy = MakeLogButton(OnLogCopy);
            _btnLogExport = MakeLogButton(OnLogExport);
            _btnLogOpenDir = MakeLogButton(OnLogOpenDir);
            rightBar.Children.Add(_btnLogRefresh);
            rightBar.Children.Add(_btnLogCopy);
            rightBar.Children.Add(_btnLogExport);
            rightBar.Children.Add(_btnLogOpenDir);
            Grid.SetColumn(rightBar, 1);
            toolbar.Children.Add(rightBar);
            Grid.SetRow(toolbar, 1);
            grid.Children.Add(toolbar);

            _txtLogContent = new TextBox
            {
                Style = (Style)Application.Current.Resources["DarkTextBox"],
                IsReadOnly = true,
                AcceptsReturn = true,
                VerticalContentAlignment = VerticalAlignment.Top,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.8,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto
            };
            var logCard = MakeCard(_txtLogContent, new Thickness(10));
            Grid.SetRow(logCard, 2);
            grid.Children.Add(logCard);

            return grid;
        }

        private Button MakeLogButton(RoutedEventHandler handler)
        {
            var b = new Button
            {
                Style = (Style)Application.Current.Resources["DarkButton"],
                Height = 32,
                Padding = new Thickness(11, 4, 11, 4),
                Margin = new Thickness(6, 0, 0, 0)
            };
            b.Click += handler;
            return b;
        }

        private void RefreshLogsList()
        {
            if (_cbLogFiles == null) return;
            _suppressEvents = true;
            try
            {
                _cbLogFiles.Items.Clear();
                if (Directory.Exists(_cfg.LogsDir))
                {
                    var files = Directory.GetFiles(_cfg.LogsDir)
                        .Where(f => f.EndsWith(".log", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(File.GetLastWriteTimeUtc)
                        .Take(30);
                    foreach (string f in files)
                    {
                        _cbLogFiles.Items.Add(new ComboBoxItem { Content = System.IO.Path.GetFileName(f), Tag = f });
                    }
                }
                if (_cbLogFiles.Items.Count > 0) _cbLogFiles.SelectedIndex = 0;
            }
            finally { _suppressEvents = false; }

            LoadSelectedLogFile();
        }

        private void LoadSelectedLogFile()
        {
            string path = GetSelectedTag(_cbLogFiles, "");
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                _currentLogRaw = "";
                _txtLogContent.Text = T("log.empty");
                return;
            }
            try
            {
                // Cap at last 400 KB for instant responsiveness
                using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    if (fs.Length > 400 * 1024) fs.Seek(-400 * 1024, SeekOrigin.End);
                    using (var sr = new StreamReader(fs, Encoding.UTF8, true))
                    {
                        _currentLogRaw = sr.ReadToEnd();
                    }
                }
                ApplyLogFilter();
            }
            catch (Exception ex)
            {
                _txtLogContent.Text = ex.Message;
            }
        }

        private void ApplyLogFilter()
        {
            if (string.IsNullOrEmpty(_currentLogRaw))
            {
                _txtLogContent.Text = T("log.empty");
                return;
            }
            string flt = GetSelectedTag(_cbLogFilter, "all");
            if (flt == "all")
            {
                _txtLogContent.Text = _currentLogRaw;
                return;
            }
            var lines = _currentLogRaw.Split(new[] { "\r\n", "\n" }, StringSplitOptions.None);
            var matched = lines.Where(l =>
                flt == "warn"
                    ? (l.IndexOf("WARN", StringComparison.OrdinalIgnoreCase) >= 0 || l.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) >= 0)
                    : (l.IndexOf("ERROR", StringComparison.OrdinalIgnoreCase) >= 0 || l.IndexOf("FAIL", StringComparison.OrdinalIgnoreCase) >= 0 || l.IndexOf("PANIC", StringComparison.OrdinalIgnoreCase) >= 0));
            _txtLogContent.Text = string.Join(Environment.NewLine, matched);
        }

        private void OnLogRefresh(object sender, RoutedEventArgs e) { RefreshLogsList(); }

        private void OnLogCopy(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(_txtLogContent.Text ?? "");
                MessageBox.Show(this, T("log.copied"), "EXELITY", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch { }
        }

        private void OnLogExport(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "Log File (*.log)|*.log|Text File (*.txt)|*.txt",
                FileName = "exelity-diagnostic-log.txt"
            };
            if (dlg.ShowDialog(this) == true)
            {
                File.WriteAllText(dlg.FileName, _txtLogContent.Text ?? "", new UTF8Encoding(false));
                MessageBox.Show(this, string.Format(T("log.exported"), dlg.FileName), "EXELITY", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void OnLogOpenDir(object sender, RoutedEventArgs e)
        {
            try
            {
                _cfg.EnsureDirectories();
                Process.Start("explorer.exe", _cfg.LogsDir);
            }
            catch { }
        }

        // ======================== ABOUT TAB ========================
        private UIElement BuildAboutTab()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            var stack = new StackPanel();

            // Hero About Card
            var heroGrid = new Grid();
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var logoBmp = LoadBrandingImage("EXELITY.png");
            if (logoBmp != null)
            {
                var img = new Image
                {
                    Source = logoBmp,
                    Width = 72,
                    Height = 72,
                    Margin = new Thickness(0, 0, 18, 0),
                    VerticalAlignment = VerticalAlignment.Top,
                    Effect = ThemeFactory.OrangeGlow(14, 0.45)
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                heroGrid.Children.Add(img);
            }

            var heroText = new StackPanel();
            _lblAboutTitle = new TextBlock { FontSize = 19, FontWeight = FontWeights.Bold, Foreground = Brushes.White };
            _lblAboutDesc = new TextBlock { FontSize = 12.8, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 12) };
            heroText.Children.Add(_lblAboutTitle);
            heroText.Children.Add(_lblAboutDesc);

            // Key-value metadata table
            heroText.Children.Add(MakeAboutMetaRow(out _lblAboutEngKey, AppConstants.EngineName));
            heroText.Children.Add(MakeAboutMetaRow(out _lblAboutHashKey, AppConstants.EngineHash));
            heroText.Children.Add(MakeAboutMetaRow(out _lblAboutLicKey, "GNU General Public License v3.0 or later (GPL-3.0-or-later)"));
            heroText.Children.Add(MakeAboutMetaRow(out _lblAboutRepoKey, AppConstants.RepoUrl));

            var btnBar = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 14, 0, 0) };
            _btnOpenGithub = MakeAboutButton(() => OpenExternal(AppConstants.RepoUrl));
            _btnOpenIssues = MakeAboutButton(() => OpenExternal(AppConstants.IssuesUrl));
            _btnOpenLicense = MakeAboutButton(() => OpenPackageDoc("LICENSE"));
            _btnOpenNotices = MakeAboutButton(() => OpenPackageDoc("THIRD-PARTY-NOTICES.md"));
            btnBar.Children.Add(_btnOpenGithub);
            btnBar.Children.Add(_btnOpenIssues);
            btnBar.Children.Add(_btnOpenLicense);
            btnBar.Children.Add(_btnOpenNotices);
            heroText.Children.Add(btnBar);

            Grid.SetColumn(heroText, 1);
            heroGrid.Children.Add(heroText);
            var heroCard = MakeCard(heroGrid, new Thickness(18, 16, 18, 16));
            heroCard.Margin = new Thickness(0, 0, 0, 12);
            stack.Children.Add(heroCard);

            // Credits & License Card
            var credStack = new StackPanel();
            credStack.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Info, out _lblAboutCreditsTitle));
            _lblAboutCreditsBody = new TextBlock
            {
                FontSize = 12.5,
                Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 22
            };
            credStack.Children.Add(_lblAboutCreditsBody);
            stack.Children.Add(MakeCard(credStack, new Thickness(18, 14, 18, 14)));

            scroll.Content = stack;
            return scroll;
        }

        private Grid MakeAboutMetaRow(out TextBlock keyTb, string valText)
        {
            var g = new Grid { Margin = new Thickness(0, 3, 0, 3) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(130) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            keyTb = new TextBlock { FontSize = 12, Foreground = ThemeFactory.Brush(ThemeFactory.TextMuted), VerticalAlignment = VerticalAlignment.Center };
            var valTb = new TextBlock
            {
                Text = valText,
                FontSize = 12,
                FontFamily = valText.Length > 50 ? new FontFamily("Consolas") : new FontFamily("Segoe UI"),
                Foreground = ThemeFactory.Brush(ThemeFactory.TextPrimary),
                TextWrapping = TextWrapping.Wrap
            };
            Grid.SetColumn(valTb, 1);
            g.Children.Add(keyTb);
            g.Children.Add(valTb);
            return g;
        }

        private Button MakeAboutButton(Action action)
        {
            var b = new Button
            {
                Style = (Style)Application.Current.Resources["DarkButton"],
                Height = 34,
                Padding = new Thickness(14, 5, 14, 5),
                Margin = new Thickness(0, 0, 10, 0)
            };
            b.Click += (s, e) => action();
            return b;
        }

        private static void OpenExternal(string url)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
        }

        private void OpenPackageDoc(string relativeFile)
        {
            try
            {
                string path = System.IO.Path.Combine(_cfg.PackageDir, relativeFile);
                if (File.Exists(path)) Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch { }
        }

        private void ApplySecondaryTabTranslations()
        {
            // Settings
            _lblSetTitle.Text = T("set.title");
            _lblSetBehavior.Text = T("set.behavior");
            _chkAutoBackup.Content = T("set.autobackup");
            _chkMinimizeLaunch.Content = T("set.minimize");
            _chkTelemetryCsv.Content = T("set.telemetry");
            _lblSetPrefTitle.Text = T("set.preflight.title");
            _btnRunPreflight.Content = T("set.preflight.run");
            _lblSetEnvTitle.Text = T("set.env.title");
            _lblSetEnvDesc.Text = T("set.env.desc");
            _lblCacheTitle.Text = T("cache.title");
            _btnCachePreload.Content = T("cache.btn.preload");
            _btnCachePick.Content = T("cache.btn.pick");
            _btnLegacyImport.Content = T("cache.btn.import");
            RefreshSettingsCacheCard();

            // Performance
            _lblPerfTitle.Text = T("perf.title");
            _lblPerfSource.Text = T("perf.source");
            _btnPerfRefresh.Content = T("perf.refresh");
            _btnPerfPreviewOv.Content = T("perf.preview_ov");
            _kpiRealFpsLbl.Text = T("perf.kpi.real_fps");
            _kpiFgFpsLbl.Text = T("perf.kpi.fg_fps");
            _kpiLow1Lbl.Text = T("perf.kpi.low1");
            _kpiFtLbl.Text = T("perf.kpi.ft");
            _lblPerfChartTitle.Text = T("perf.chart.title");
            _lblPerfChartEmpty.Text = T("perf.chart.empty");
            _lblPerfHwTitle.Text = T("perf.hw.title");
            _hwCpuLbl.Text = T("perf.hw.cpu");
            _hwGpuLbl.Text = T("perf.hw.gpu");
            _hwTempLbl.Text = T("perf.hw.temp");
            _hwRamLbl.Text = T("perf.hw.ram");
            _hwVramLbl.Text = T("perf.hw.vram");
            _hwSharedLbl.Text = T("perf.hw.shared");
            _hwDlssLbl.Text = T("perf.hw.dlss");
            _hwResLbl.Text = T("perf.hw.res");
            _lblPerfNote.Text = T("perf.bench.note");
            PopulatePerfSessionList();

            // Logs
            _lblLogTitle.Text = T("log.title");
            _lblLogFile.Text = T("log.file");
            _lblLogFilter.Text = T("log.filter");
            _btnLogRefresh.Content = T("log.refresh");
            _btnLogCopy.Content = T("log.copy");
            _btnLogExport.Content = T("log.export");
            _btnLogOpenDir.Content = T("log.open_dir");
            RebuildCombo(_cbLogFilter, new[]
            {
                Tuple.Create("all", T("log.filter.all")),
                Tuple.Create("warn", T("log.filter.warn")),
                Tuple.Create("err", T("log.filter.err"))
            });
            SelectComboByTag(_cbLogFilter, "all");

            // About
            _lblAboutTitle.Text = T("about.title");
            _lblAboutDesc.Text = T("about.desc");
            _lblAboutEngKey.Text = T("about.engine");
            _lblAboutHashKey.Text = T("about.hash");
            _lblAboutLicKey.Text = T("about.license");
            _lblAboutRepoKey.Text = T("about.repo");
            _btnOpenGithub.Content = T("about.btn.github");
            _btnOpenIssues.Content = T("about.btn.issues");
            _btnOpenLicense.Content = T("about.btn.license");
            _btnOpenNotices.Content = T("about.btn.notices");
            _lblAboutCreditsTitle.Text = T("about.credits.title");
            _lblAboutCreditsBody.Text = T("about.credits.body");
        }
    }
}
