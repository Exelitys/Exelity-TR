// SPDX-License-Identifier: GPL-3.0-or-later
// EXELITY v0.1.0 Beta — Main WPF Window, Header, Navigation, Home Tab, Launch & F4 Hotkey
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;

namespace ExelityLauncher
{
    internal sealed partial class MainWindow : Window
    {
        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_ID_F4 = 0x4558;
        private const uint VK_F4 = 0x73;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly LauncherConfig _cfg;
        private readonly HardwareProfile _hw;
        private readonly TelemetryCollector _telemetry;
        private readonly DispatcherTimer _telemetryTimer;
        private OverlayWindow _overlay;
        private bool _overlayF4Visible;
        private bool _isLaunching;
        private bool _suppressEvents;
        private string _activeTab = "home";
        private ActiveSessionInfo _activeSession;

        // Top nav & chrome
        private readonly Dictionary<string, Border> _navButtons = new Dictionary<string, Border>();
        private readonly Dictionary<string, TextBlock> _navLabels = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, ContentControl> _navIcons = new Dictionary<string, ContentControl>();
        private ComboBox _cbLang;
        private TextBlock _lblSubtitle;
        private TextBlock _btnMaxGlyph, _btnDummyGlyph;

        // Tab content host
        private Grid _tabHost;
        private UIElement _viewHome;
        private UIElement _viewSettings;
        private UIElement _viewPerformance;
        private UIElement _viewLogs;
        private UIElement _viewAbout;

        // Home Tab controls
        private TextBlock _lblSysTitle, _lblCpuKey, _lblGpuKey, _lblRamKey, _lblVramKey, _lblOsKey;
        private TextBlock _valCpu, _valGpu, _valRam, _valVram, _valOs;
        private Border _compatCard;
        private TextBlock _compatTitle, _compatDesc;

        private TextBlock _lblRecTitle, _recProfileTitle, _recProfileDesc;
        private Border _recCard;

        private TextBlock _lblQaTitle;
        private Button _btnQaReset, _btnQaCache, _btnQaBackup, _btnQaFolder;

        private TextBlock _lblGameTitle, _lblSlTitle;
        private TextBox _txtGamePath, _txtSlPath;
        private Button _btnGameBrowse, _btnSlBrowse;
        private Border _slBadge;
        private TextBlock _slBadgeText;

        private TextBlock _lblGfxTitle, _lblDlss, _lblTex, _lblDisplay, _lblStorage, _lblRes;
        private ComboBox _cbDlss, _cbTex, _cbDisplay, _cbStorage, _cbRes;
        private CheckBox _chkFg, _chkReflex;
        private TextBlock _infoDlssTitle, _infoDlssDesc, _infoFgTitle, _infoFgDesc, _infoReflexTitle, _infoReflexDesc;

        private TextBlock _lblProfTitle;
        private readonly Dictionary<string, Border> _profCards = new Dictionary<string, Border>();
        private readonly Dictionary<string, TextBlock> _profNames = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, TextBlock> _profDescs = new Dictionary<string, TextBlock>();
        private readonly Dictionary<string, Border> _profChecks = new Dictionary<string, Border>();

        private TextBlock _lblOverlayTitle;
        private RadioButton _rbOvOff, _rbOvSimple, _rbOvDetailed;

        // Bottom footer
        private Ellipse _footerDot;
        private TextBlock _footerStatus;
        private Button _btnLaunch;
        private TextBlock _btnLaunchText;

        public MainWindow(LauncherConfig cfg, HardwareProfile hw)
        {
            _cfg = cfg;
            _hw = hw;
            _telemetry = new TelemetryCollector();

            Title = "EXELITY " + AppConstants.Version;
            Width = 1260;
            Height = 824;
            MinWidth = 1024;
            MinHeight = 680;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = false;
            ResizeMode = ResizeMode.CanResize;
            Background = ThemeFactory.Brush(ThemeFactory.BgObsidian);
            FontFamily = new FontFamily("Segoe UI");

            TryLoadWindowIcon();
            BuildShell();
            ApplyTranslations();
            SyncControlsFromConfig();
            RefreshHomeStatus();

            _telemetryTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
            _telemetryTimer.Tick += (s, e) => TickTelemetry();

            SourceInitialized += OnWindowSourceInitialized;
            Closing += OnWindowClosing;
            StateChanged += OnWindowStateChanged;
        }

        private string T(string key) { return Strings.Get(_cfg.Language, key); }

        private void TryLoadWindowIcon()
        {
            try
            {
                string ico = System.IO.Path.Combine(_cfg.PackageDir, "branding", "EXELITY.ico");
                if (File.Exists(ico)) Icon = new BitmapImage(new Uri(ico, UriKind.Absolute));
            }
            catch { }
        }

        private BitmapImage LoadBrandingImage(string fileName)
        {
            try
            {
                string p = System.IO.Path.Combine(_cfg.PackageDir, "branding", fileName);
                if (!File.Exists(p)) return null;
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CacheOption = BitmapCacheOption.OnLoad;
                bmp.UriSource = new Uri(p, UriKind.Absolute);
                bmp.EndInit();
                bmp.Freeze();
                return bmp;
            }
            catch { return null; }
        }

        private void OnWindowSourceInitialized(object sender, EventArgs e)
        {
            var helper = new WindowInteropHelper(this);
            var src = HwndSource.FromHwnd(helper.Handle);
            if (src != null)
            {
                src.AddHook(WndProc);
                RegisterHotKey(helper.Handle, HOTKEY_ID_F4, 0, VK_F4);
            }
            _telemetryTimer.Start();
            TickTelemetry();
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID_F4)
            {
                ToggleOverlayViaHotkey();
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _telemetryTimer.Stop();
            try
            {
                var helper = new WindowInteropHelper(this);
                if (helper.Handle != IntPtr.Zero) UnregisterHotKey(helper.Handle, HOTKEY_ID_F4);
            }
            catch { }
            CloseOverlay();
            _telemetry.Dispose();
        }

        private void OnWindowStateChanged(object sender, EventArgs e)
        {
            if (_btnMaxGlyph != null)
            {
                _btnMaxGlyph.Text = (WindowState == WindowState.Maximized) ? "❐" : "□";
            }
            // Reduce telemetry polling when minimized while game is not active
            if (WindowState == WindowState.Minimized && !_isLaunching && !_overlayF4Visible)
            {
                _telemetryTimer.Interval = TimeSpan.FromSeconds(5);
            }
            else
            {
                _telemetryTimer.Interval = TimeSpan.FromMilliseconds(900);
            }
        }

        private void BuildShell()
        {
            var outer = new Border
            {
                Background = ThemeFactory.Brush(ThemeFactory.BgObsidian),
                BorderBrush = ThemeFactory.Brush(Color.FromRgb(42, 46, 60)),
                BorderThickness = new Thickness(1)
            };

            var root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(114) }); // Cinematic header + nav
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Tab content
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(62) }); // Bottom CTA footer

            root.Children.Add(BuildHeaderAndNav());

            _tabHost = new Grid { Margin = new Thickness(16, 10, 16, 8) };
            Grid.SetRow(_tabHost, 1);
            _viewHome = BuildHomeTab();
            _viewSettings = BuildSettingsTab();
            _viewPerformance = BuildPerformanceTab();
            _viewLogs = BuildLogsTab();
            _viewAbout = BuildAboutTab();

            _tabHost.Children.Add(_viewHome);
            _tabHost.Children.Add(_viewSettings);
            _tabHost.Children.Add(_viewPerformance);
            _tabHost.Children.Add(_viewLogs);
            _tabHost.Children.Add(_viewAbout);
            root.Children.Add(_tabHost);

            var footer = BuildFooterBar();
            Grid.SetRow(footer, 2);
            root.Children.Add(footer);

            outer.Child = root;
            Content = outer;

            SwitchTab("home");
        }

        private UIElement BuildHeaderAndNav()
        {
            var headerGrid = new Grid { ClipToBounds = true };

            // Sunset coastal city artwork background
            var hdrBmp = LoadBrandingImage("header-sunset.png");
            if (hdrBmp != null)
            {
                var bgImg = new Image
                {
                    Source = hdrBmp,
                    Stretch = Stretch.UniformToFill,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center,
                    Opacity = 0.92
                };
                headerGrid.Children.Add(bgImg);
            }

            // Left-to-right obsidian fade so logo & nav pop clearly
            var leftScrim = new Border
            {
                Background = new LinearGradientBrush(
                    new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb(250, 10, 11, 15), 0.0),
                        new GradientStop(Color.FromArgb(230, 10, 11, 15), 0.34),
                        new GradientStop(Color.FromArgb(120, 12, 13, 19), 0.62),
                        new GradientStop(Color.FromArgb(55, 10, 11, 15), 1.0)
                    },
                    new Point(0, 0.5), new Point(1, 0.5))
            };
            headerGrid.Children.Add(leftScrim);

            // Bottom obsidian fade into window body
            var bottomScrim = new Border
            {
                Background = new LinearGradientBrush(
                    new GradientStopCollection
                    {
                        new GradientStop(Color.FromArgb(30, 10, 11, 15), 0.0),
                        new GradientStop(Color.FromArgb(150, 10, 11, 15), 0.68),
                        new GradientStop(Color.FromArgb(255, 10, 11, 15), 1.0)
                    },
                    new Point(0.5, 0), new Point(0.5, 1)),
                BorderBrush = ThemeFactory.Brush(Color.FromRgb(34, 38, 52)),
                BorderThickness = new Thickness(0, 0, 0, 1)
            };
            headerGrid.Children.Add(bottomScrim);

            // Interactive top layout (Row 0: Logo + window chrome, Row 1: 5-tab nav + language)
            var chromeGrid = new Grid { Margin = new Thickness(16, 8, 14, 8) };
            chromeGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(52) });
            chromeGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            // Top drag zone + Brand + Window Controls
            var topRow = new Grid { Background = Brushes.Transparent };
            topRow.MouseLeftButtonDown += (s, e) =>
            {
                if (e.ClickCount == 2) ToggleMaximize();
                else if (e.ButtonState == MouseButtonState.Pressed) { try { DragMove(); } catch { } }
            };

            var brandStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var logoBmp = LoadBrandingImage("EXELITY.png");
            if (logoBmp != null)
            {
                var logoImg = new Image
                {
                    Source = logoBmp,
                    Width = 44,
                    Height = 44,
                    Margin = new Thickness(0, 0, 12, 0),
                    Effect = ThemeFactory.OrangeGlow(12, 0.45)
                };
                RenderOptions.SetBitmapScalingMode(logoImg, BitmapScalingMode.HighQuality);
                brandStack.Children.Add(logoImg);
            }

            var titleCol = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var nameRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            nameRow.Children.Add(new TextBlock
            {
                Text = "EXELITY",
                FontSize = 25,
                FontWeight = FontWeights.ExtraBold,
                Foreground = Brushes.White,
                Margin = new Thickness(0, -2, 10, 0)
            });

            var betaPill = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(185, 42, 26, 14)),
                BorderBrush = ThemeFactory.Brush(Color.FromRgb(186, 98, 34)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(8, 2, 8, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = AppConstants.Version,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = ThemeFactory.Brush(Color.FromRgb(255, 176, 96))
                }
            };
            nameRow.Children.Add(betaPill);

            _lblSubtitle = new TextBlock
            {
                Text = "Performance Runtime",
                FontSize = 11.5,
                Foreground = ThemeFactory.Brush(Color.FromRgb(176, 184, 202)),
                Margin = new Thickness(1, 0, 0, 0)
            };

            titleCol.Children.Add(nameRow);
            titleCol.Children.Add(_lblSubtitle);
            brandStack.Children.Add(titleCol);
            topRow.Children.Add(brandStack);

            // Custom Window Controls (Minimize / Maximize / Close)
            var winBtns = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top
            };
            winBtns.Children.Add(MakeChromeButton("—", false, () => WindowState = WindowState.Minimized, out _btnDummyGlyph));
            winBtns.Children.Add(MakeChromeButton("□", false, ToggleMaximize, out _btnMaxGlyph));
            winBtns.Children.Add(MakeChromeButton("✕", true, Close, out _btnDummyGlyph));
            topRow.Children.Add(winBtns);
            chromeGrid.Children.Add(topRow);

            // Navigation Bar + Language Selector
            var navRow = new Grid { VerticalAlignment = VerticalAlignment.Bottom };
            Grid.SetRow(navRow, 1);

            var tabsStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            tabsStack.Children.Add(MakeNavButton("home", ThemeFactory.Icons.Home));
            tabsStack.Children.Add(MakeNavButton("settings", ThemeFactory.Icons.Settings));
            tabsStack.Children.Add(MakeNavButton("performance", ThemeFactory.Icons.Chart));
            tabsStack.Children.Add(MakeNavButton("logs", ThemeFactory.Icons.Logs));
            tabsStack.Children.Add(MakeNavButton("about", ThemeFactory.Icons.Info));
            navRow.Children.Add(tabsStack);

            // Right Language Selector Pill
            var langBox = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center
            };
            var globe = ThemeFactory.Icon(ThemeFactory.Icons.Globe, ThemeFactory.TextSecondary, 15);
            globe.Margin = new Thickness(0, 0, 7, 0);
            _cbLang = new ComboBox
            {
                Style = (Style)Application.Current.Resources["DarkComboBox"],
                Width = 112,
                Height = 31
            };
            _cbLang.Items.Add(new ComboBoxItem { Content = "Türkçe", Tag = "tr" });
            _cbLang.Items.Add(new ComboBoxItem { Content = "English", Tag = "en" });
            _cbLang.SelectionChanged += (s, e) =>
            {
                if (_suppressEvents) return;
                var item = _cbLang.SelectedItem as ComboBoxItem;
                if (item != null && item.Tag is string)
                {
                    _cfg.Language = (string)item.Tag;
                    _cfg.Save();
                    ApplyTranslations();
                    SyncControlsFromConfig();
                    RefreshHomeStatus();
                    RefreshSettingsPreflight();
                    TickTelemetry();
                }
            };
            langBox.Children.Add(globe);
            langBox.Children.Add(_cbLang);
            navRow.Children.Add(langBox);

            chromeGrid.Children.Add(navRow);
            headerGrid.Children.Add(chromeGrid);
            return headerGrid;
        }

        private Border MakeChromeButton(string glyph, bool isClose, Action onClick, out TextBlock tb)
        {
            tb = new TextBlock
            {
                Text = glyph,
                FontSize = isClose ? 12 : 13,
                Foreground = ThemeFactory.Brush(Color.FromRgb(205, 212, 226)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            var b = new Border
            {
                Width = 34,
                Height = 28,
                CornerRadius = new CornerRadius(5),
                Background = Brushes.Transparent,
                Cursor = Cursors.Hand,
                Margin = new Thickness(2, 0, 0, 0),
                Child = tb
            };
            var hoverBg = isClose ? Color.FromArgb(210, 220, 53, 69) : Color.FromArgb(130, 48, 54, 72);
            b.MouseEnter += (s, e) => b.Background = ThemeFactory.Brush(hoverBg);
            b.MouseLeave += (s, e) => b.Background = Brushes.Transparent;
            b.MouseLeftButtonDown += (s, e) => { e.Handled = true; onClick(); };
            return b;
        }

        private void ToggleMaximize()
        {
            WindowState = (WindowState == WindowState.Maximized) ? WindowState.Normal : WindowState.Maximized;
        }

        private Border MakeNavButton(string key, string iconPath)
        {
            var iconHost = new ContentControl { Content = ThemeFactory.Icon(iconPath, ThemeFactory.TextSecondary, 15), Margin = new Thickness(0, 0, 8, 0) };
            var lbl = new TextBlock
            {
                Text = key,
                FontSize = 13,
                FontWeight = FontWeights.SemiBold,
                Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary),
                VerticalAlignment = VerticalAlignment.Center
            };

            var row = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            row.Children.Add(iconHost);
            row.Children.Add(lbl);

            var border = new Border
            {
                Padding = new Thickness(14, 7, 16, 7),
                Margin = new Thickness(0, 0, 8, 0),
                CornerRadius = new CornerRadius(7),
                Background = Brushes.Transparent,
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                Tag = iconPath,
                Child = row
            };

            border.MouseEnter += (s, e) =>
            {
                if (_activeTab != key) border.Background = new SolidColorBrush(Color.FromArgb(110, 32, 36, 48));
            };
            border.MouseLeave += (s, e) =>
            {
                if (_activeTab != key) border.Background = Brushes.Transparent;
            };
            border.MouseLeftButtonDown += (s, e) => SwitchTab(key);

            _navButtons[key] = border;
            _navLabels[key] = lbl;
            _navIcons[key] = iconHost;
            return border;
        }

        public void SwitchTab(string key)
        {
            _activeTab = key;
            _viewHome.Visibility = (key == "home") ? Visibility.Visible : Visibility.Collapsed;
            _viewSettings.Visibility = (key == "settings") ? Visibility.Visible : Visibility.Collapsed;
            _viewPerformance.Visibility = (key == "performance") ? Visibility.Visible : Visibility.Collapsed;
            _viewLogs.Visibility = (key == "logs") ? Visibility.Visible : Visibility.Collapsed;
            _viewAbout.Visibility = (key == "about") ? Visibility.Visible : Visibility.Collapsed;

            foreach (var kv in _navButtons)
            {
                bool active = (kv.Key == key);
                var b = kv.Value;
                string iconPath = b.Tag as string ?? "";
                if (active)
                {
                    b.Background = new LinearGradientBrush(
                        Color.FromArgb(220, 62, 34, 14),
                        Color.FromArgb(200, 32, 20, 12), 90);
                    b.BorderBrush = ThemeFactory.Brush(ThemeFactory.AccentOrange);
                    b.Effect = ThemeFactory.OrangeGlow(10, 0.35);
                    _navLabels[kv.Key].Foreground = Brushes.White;
                    _navIcons[kv.Key].Content = ThemeFactory.Icon(iconPath, ThemeFactory.AccentOrangeLight, 15);
                }
                else
                {
                    b.Background = Brushes.Transparent;
                    b.BorderBrush = Brushes.Transparent;
                    b.Effect = null;
                    _navLabels[kv.Key].Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary);
                    _navIcons[kv.Key].Content = ThemeFactory.Icon(iconPath, ThemeFactory.TextSecondary, 15);
                }
            }

            if (key == "settings") RefreshSettingsPreflight();
            else if (key == "performance") { PopulatePerfSessionList(); TickTelemetry(); }
            else if (key == "logs") RefreshLogsList();
        }

        private Border MakeCard(UIElement child, Thickness? padding = null)
        {
            return new Border
            {
                Background = ThemeFactory.Brush(ThemeFactory.BgCard),
                BorderBrush = ThemeFactory.Brush(ThemeFactory.BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = padding ?? new Thickness(13, 10, 13, 10),
                Child = child
            };
        }

        private StackPanel MakeSectionHeader(string iconPath, out TextBlock titleBlock, Color? iconColor = null)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
            var ic = ThemeFactory.Icon(iconPath, iconColor ?? ThemeFactory.AccentOrange, 15);
            ic.Margin = new Thickness(0, 0, 8, 0);
            titleBlock = new TextBlock
            {
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeFactory.Brush(ThemeFactory.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(ic);
            sp.Children.Add(titleBlock);
            return sp;
        }

        private UIElement BuildHomeTab()
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(334) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // LEFT COLUMN: System Info + Recommended Profile + Quick Actions
            var leftScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            var leftStack = new StackPanel();

            // 1. System Info Card
            var sysStack = new StackPanel();
            sysStack.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Monitor, out _lblSysTitle));
            sysStack.Children.Add(MakeSpecRow(ThemeFactory.Icons.Cpu, out _lblCpuKey, out _valCpu));
            sysStack.Children.Add(MakeSpecRow(ThemeFactory.Icons.Gpu, out _lblGpuKey, out _valGpu));
            sysStack.Children.Add(MakeSpecRow(ThemeFactory.Icons.Ram, out _lblRamKey, out _valRam));
            sysStack.Children.Add(MakeSpecRow(ThemeFactory.Icons.Layers, out _lblVramKey, out _valVram));
            sysStack.Children.Add(MakeSpecRow(ThemeFactory.Icons.Monitor, out _lblOsKey, out _valOs));

            // Populate live hardware info (NEVER hardcoded!)
            _valCpu.Text = string.IsNullOrWhiteSpace(_hw.CpuName) ? "—" : _hw.CpuName;
            _valCpu.ToolTip = _valCpu.Text;
            _valGpu.Text = string.IsNullOrWhiteSpace(_hw.GpuName) ? "—" : _hw.GpuName;
            _valGpu.ToolTip = _valGpu.Text;
            _valRam.Text = _hw.FormatRam();
            _valVram.Text = _hw.FormatVram();
            _valOs.Text = _hw.OsDisplay;
            _valOs.ToolTip = _valOs.Text;

            _compatTitle = new TextBlock { FontSize = 13, FontWeight = FontWeights.Bold };
            _compatDesc = new TextBlock { FontSize = 11.2, TextWrapping = TextWrapping.Wrap, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary), Margin = new Thickness(0, 2, 0, 0) };
            var compatRow = new Grid();
            compatRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            compatRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var compatBadge = new Border
            {
                Width = 24, Height = 24, CornerRadius = new CornerRadius(5),
                Background = ThemeFactory.Brush(ThemeFactory.StatusGreen),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 10, 0),
                Child = ThemeFactory.Icon(ThemeFactory.Icons.Check, Colors.White, 14)
            };
            var compatTextStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            compatTextStack.Children.Add(_compatTitle);
            compatTextStack.Children.Add(_compatDesc);
            Grid.SetColumn(compatTextStack, 1);
            compatRow.Children.Add(compatBadge);
            compatRow.Children.Add(compatTextStack);

            _compatCard = new Border
            {
                CornerRadius = new CornerRadius(7),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 9, 10, 9),
                Margin = new Thickness(0, 10, 0, 0),
                Child = compatRow
            };
            sysStack.Children.Add(_compatCard);

            var sysCard = MakeCard(sysStack);
            sysCard.Margin = new Thickness(0, 0, 0, 9);
            leftStack.Children.Add(sysCard);

            // 2. Recommended Profile Card
            var recStack = new StackPanel();
            recStack.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Star, out _lblRecTitle));
            var recInnerStack = new StackPanel();
            var recTop = new StackPanel { Orientation = Orientation.Horizontal };
            var recStar = ThemeFactory.Icon(ThemeFactory.Icons.Star, ThemeFactory.AccentOrange, 14, true);
            recStar.Margin = new Thickness(0, 0, 6, 0);
            _recProfileTitle = new TextBlock { FontSize = 13, FontWeight = FontWeights.Bold, Foreground = ThemeFactory.Brush(ThemeFactory.AccentOrangeLight) };
            recTop.Children.Add(recStar);
            recTop.Children.Add(_recProfileTitle);
            _recProfileDesc = new TextBlock { FontSize = 11.2, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 0) };
            recInnerStack.Children.Add(recTop);
            recInnerStack.Children.Add(_recProfileDesc);

            _recCard = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(200, 32, 21, 13)),
                BorderBrush = ThemeFactory.Brush(ThemeFactory.AccentOrange),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(11, 9, 11, 9),
                Cursor = Cursors.Hand,
                Child = recInnerStack
            };
            _recCard.MouseLeftButtonDown += (s, e) =>
            {
                _cfg.ApplyProfile(_hw.RecommendedProfileKey, _hw);
                _cfg.Save();
                SyncControlsFromConfig();
                RefreshHomeStatus();
            };
            recStack.Children.Add(_recCard);

            var recOuter = MakeCard(recStack);
            recOuter.Margin = new Thickness(0, 0, 0, 9);
            leftStack.Children.Add(recOuter);

            // 3. Quick Actions Card
            var qaStack = new StackPanel();
            qaStack.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Bolt, out _lblQaTitle));
            _btnQaReset = MakeIconActionButton(ThemeFactory.Icons.Reset, OnQuickReset);
            _btnQaCache = MakeIconActionButton(ThemeFactory.Icons.Trash, OnQuickClearCache);
            _btnQaBackup = MakeIconActionButton(ThemeFactory.Icons.Save, OnQuickBackupSaves);
            _btnQaFolder = MakeIconActionButton(ThemeFactory.Icons.Folder, OnQuickOpenFolder);
            qaStack.Children.Add(_btnQaReset);
            qaStack.Children.Add(_btnQaCache);
            qaStack.Children.Add(_btnQaBackup);
            qaStack.Children.Add(_btnQaFolder);
            leftStack.Children.Add(MakeCard(qaStack));

            leftScroll.Content = leftStack;
            grid.Children.Add(leftScroll);

            // RIGHT COLUMN: Game + Streamline + Graphics & Performance + 4 Profiles + Overlay F4
            var rightScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
            Grid.SetColumn(rightScroll, 2);
            var rightStack = new StackPanel();

            // 1. Game (.exe) + Original Banner Art + Streamline Card
            var topCardStack = new StackPanel();

            var gameRow = new Grid();
            gameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            gameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            gameRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });

            var gameLeft = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            gameLeft.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Gamepad, out _lblGameTitle));
            var gameInputRow = new Grid();
            gameInputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            gameInputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            gameInputRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            _txtGamePath = new TextBox { Style = (Style)Application.Current.Resources["DarkTextBox"], Height = 34, IsReadOnly = true };
            _btnGameBrowse = MakeCompactButton(ThemeFactory.Icons.Folder, OnBrowseGame);
            Grid.SetColumn(_btnGameBrowse, 2);
            gameInputRow.Children.Add(_txtGamePath);
            gameInputRow.Children.Add(_btnGameBrowse);
            gameLeft.Children.Add(gameInputRow);
            gameRow.Children.Add(gameLeft);

            // Original neon-sunset prism art card (zero copyrighted game logos!)
            var artBorder = new Border
            {
                Height = 64,
                CornerRadius = new CornerRadius(7),
                BorderBrush = ThemeFactory.Brush(Color.FromRgb(64, 48, 86)),
                BorderThickness = new Thickness(1),
                ClipToBounds = true,
                Background = ThemeFactory.Brush(ThemeFactory.BgObsidian)
            };
            var cardBmp = LoadBrandingImage("banner-card.png");
            if (cardBmp != null)
            {
                var img = new Image { Source = cardBmp, Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                artBorder.Child = img;
            }
            Grid.SetColumn(artBorder, 2);
            gameRow.Children.Add(artBorder);
            topCardStack.Children.Add(gameRow);

            // Subtle divider
            topCardStack.Children.Add(new Border
            {
                Height = 1,
                Background = ThemeFactory.Brush(Color.FromRgb(32, 36, 48)),
                Margin = new Thickness(0, 8, 0, 8)
            });

            // Streamline row
            topCardStack.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Spark, out _lblSlTitle, Color.FromRgb(118, 214, 46)));
            var slRow = new Grid();
            slRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            slRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            slRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            slRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            slRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _slBadgeText = new TextBlock { FontSize = 12, FontWeight = FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center };
            _slBadge = new Border
            {
                CornerRadius = new CornerRadius(6),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 0, 10, 0),
                Height = 34,
                Child = _slBadgeText
            };
            _txtSlPath = new TextBox { Style = (Style)Application.Current.Resources["DarkTextBox"], Height = 34, IsReadOnly = true };
            Grid.SetColumn(_txtSlPath, 2);
            _btnSlBrowse = MakeCompactButton(ThemeFactory.Icons.Folder, OnBrowseStreamline);
            Grid.SetColumn(_btnSlBrowse, 4);
            slRow.Children.Add(_slBadge);
            slRow.Children.Add(_txtSlPath);
            slRow.Children.Add(_btnSlBrowse);
            topCardStack.Children.Add(slRow);

            var topCard = MakeCard(topCardStack);
            topCard.Margin = new Thickness(0, 0, 0, 9);
            rightStack.Children.Add(topCard);

            // 2. Graphics & Performance Settings Card
            var gfxOuter = new StackPanel();
            gfxOuter.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Sliders, out _lblGfxTitle));

            var gfxGrid = new Grid();
            gfxGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            gfxGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            gfxGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            gfxGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(12) });
            gfxGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(202) });

            // Column 0: DLSS, Display Mode, Resolution
            var col0 = new StackPanel();
            col0.Children.Add(MakeFieldLabel(out _lblDlss));
            _cbDlss = MakeComboBox(OnGraphicControlChanged);
            col0.Children.Add(_cbDlss);

            col0.Children.Add(MakeFieldLabel(out _lblDisplay, 6));
            _cbDisplay = MakeComboBox(OnGraphicControlChanged);
            col0.Children.Add(_cbDisplay);

            col0.Children.Add(MakeFieldLabel(out _lblRes, 6));
            _cbRes = MakeComboBox(OnGraphicControlChanged);
            col0.Children.Add(_cbRes);
            gfxGrid.Children.Add(col0);

            // Column 2: Texture Quality, Storage Location, FG + Reflex checkboxes
            var col2 = new StackPanel();
            col2.Children.Add(MakeFieldLabel(out _lblTex));
            _cbTex = MakeComboBox(OnGraphicControlChanged);
            col2.Children.Add(_cbTex);

            col2.Children.Add(MakeFieldLabel(out _lblStorage, 6));
            _cbStorage = MakeComboBox(OnStorageModeChanged);
            col2.Children.Add(_cbStorage);

            _chkFg = new CheckBox
            {
                Style = (Style)Application.Current.Resources["OrangeCheckBox"],
                Margin = new Thickness(0, 10, 0, 6)
            };
            _chkFg.Click += OnGraphicControlChanged;
            _chkReflex = new CheckBox
            {
                Style = (Style)Application.Current.Resources["OrangeCheckBox"],
                Margin = new Thickness(0, 1, 0, 0)
            };
            _chkReflex.Click += OnGraphicControlChanged;
            col2.Children.Add(_chkFg);
            col2.Children.Add(_chkReflex);
            Grid.SetColumn(col2, 2);
            gfxGrid.Children.Add(col2);

            // Column 4: DLSS / FG / Reflex Explainer Box
            var infoStack = new StackPanel();
            infoStack.Children.Add(MakeTechInfoItem(ThemeFactory.Icons.Spark, Color.FromRgb(118, 214, 46), out _infoDlssTitle, out _infoDlssDesc));
            infoStack.Children.Add(MakeTechInfoItem(ThemeFactory.Icons.Layers, Color.FromRgb(118, 214, 46), out _infoFgTitle, out _infoFgDesc, 7));
            infoStack.Children.Add(MakeTechInfoItem(ThemeFactory.Icons.Target, Color.FromRgb(118, 214, 46), out _infoReflexTitle, out _infoReflexDesc, 7));
            var infoBox = new Border
            {
                Background = ThemeFactory.Brush(ThemeFactory.BgCardAlt),
                BorderBrush = ThemeFactory.Brush(Color.FromRgb(38, 44, 58)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 8, 10, 8),
                Child = infoStack
            };
            Grid.SetColumn(infoBox, 4);
            gfxGrid.Children.Add(infoBox);

            gfxOuter.Children.Add(gfxGrid);
            var gfxCard = MakeCard(gfxOuter);
            gfxCard.Margin = new Thickness(0, 0, 0, 9);
            rightStack.Children.Add(gfxCard);

            // 3. Performance Profiles Card (4 equal cards)
            var profOuter = new StackPanel();
            profOuter.Children.Add(MakeSectionHeader(ThemeFactory.Icons.Gauge, out _lblProfTitle));

            var profGrid = new Grid();
            for (int i = 0; i < 4; i++)
            {
                profGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                if (i < 3) profGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(9) });
            }
            AddProfileCard(profGrid, 0, "low", ThemeFactory.Icons.Gauge);
            AddProfileCard(profGrid, 2, "balanced", ThemeFactory.Icons.Gauge);
            AddProfileCard(profGrid, 4, "high", ThemeFactory.Icons.Diamond);
            AddProfileCard(profGrid, 6, "ultra", ThemeFactory.Icons.Crown);
            profOuter.Children.Add(profGrid);

            var profCard = MakeCard(profOuter);
            profCard.Margin = new Thickness(0, 0, 0, 9);
            rightStack.Children.Add(profCard);

            // 4. Performance Overlay (F4) Card
            var ovGrid = new Grid();
            ovGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            ovGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _lblOverlayTitle = new TextBlock
            {
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = ThemeFactory.Brush(ThemeFactory.TextPrimary),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 18, 0)
            };
            ovGrid.Children.Add(_lblOverlayTitle);

            var ovRadios = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };
            _rbOvOff = MakeOverlayRadio("off");
            _rbOvSimple = MakeOverlayRadio("simple");
            _rbOvDetailed = MakeOverlayRadio("detailed");
            ovRadios.Children.Add(_rbOvOff);
            ovRadios.Children.Add(_rbOvSimple);
            ovRadios.Children.Add(_rbOvDetailed);
            Grid.SetColumn(ovRadios, 1);
            ovGrid.Children.Add(ovRadios);

            rightStack.Children.Add(MakeCard(ovGrid, new Thickness(13, 9, 13, 9)));

            rightScroll.Content = rightStack;
            grid.Children.Add(rightScroll);
            return grid;
        }

        private Grid MakeSpecRow(string iconPath, out TextBlock keyBlock, out TextBlock valBlock)
        {
            var g = new Grid { Margin = new Thickness(0, 2.5, 0, 2.5) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(20) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(102) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var ic = ThemeFactory.Icon(iconPath, ThemeFactory.TextMuted, 13);
            keyBlock = new TextBlock { FontSize = 11.8, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary), VerticalAlignment = VerticalAlignment.Center };
            valBlock = new TextBlock { FontSize = 11.8, FontWeight = FontWeights.SemiBold, Foreground = ThemeFactory.Brush(ThemeFactory.TextPrimary), TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };

            Grid.SetColumn(keyBlock, 1);
            Grid.SetColumn(valBlock, 2);
            g.Children.Add(ic);
            g.Children.Add(keyBlock);
            g.Children.Add(valBlock);
            return g;
        }

        private Button MakeIconActionButton(string iconPath, RoutedEventHandler onClick)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            var ic = ThemeFactory.Icon(iconPath, ThemeFactory.TextSecondary, 14);
            ic.Margin = new Thickness(0, 0, 9, 0);
            var tb = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(ic);
            sp.Children.Add(tb);

            var btn = new Button
            {
                Style = (Style)Application.Current.Resources["DarkButton"],
                HorizontalContentAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 5),
                Height = 31,
                Padding = new Thickness(11, 4, 11, 4),
                Content = sp,
                Tag = tb
            };
            btn.Click += onClick;
            return btn;
        }

        private Button MakeCompactButton(string iconPath, RoutedEventHandler onClick)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            var ic = ThemeFactory.Icon(iconPath, ThemeFactory.TextSecondary, 14);
            ic.Margin = new Thickness(0, 0, 6, 0);
            var tb = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(ic);
            sp.Children.Add(tb);

            var btn = new Button
            {
                Style = (Style)Application.Current.Resources["DarkButton"],
                Height = 34,
                MinWidth = 96,
                Content = sp,
                Tag = tb
            };
            btn.Click += onClick;
            return btn;
        }

        private TextBlock MakeFieldLabel(out TextBlock tb, double topMargin = 0)
        {
            tb = new TextBlock
            {
                FontSize = 12,
                Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary),
                Margin = new Thickness(0, topMargin, 0, 5)
            };
            return tb;
        }

        private ComboBox MakeComboBox(SelectionChangedEventHandler handler)
        {
            var cb = new ComboBox { Style = (Style)Application.Current.Resources["DarkComboBox"], Height = 31 };
            cb.SelectionChanged += handler;
            return cb;
        }

        private UIElement MakeTechInfoItem(string iconPath, Color color, out TextBlock title, out TextBlock desc, double topMargin = 0)
        {
            var g = new Grid { Margin = new Thickness(0, topMargin, 0, 0) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(28) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var ic = ThemeFactory.Icon(iconPath, color, 17);
            ic.VerticalAlignment = VerticalAlignment.Top;
            ic.Margin = new Thickness(0, 2, 0, 0);

            var stack = new StackPanel();
            title = new TextBlock { FontSize = 12.2, FontWeight = FontWeights.Bold, Foreground = ThemeFactory.Brush(ThemeFactory.TextPrimary) };
            desc = new TextBlock { FontSize = 11, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) };
            stack.Children.Add(title);
            stack.Children.Add(desc);
            Grid.SetColumn(stack, 1);

            g.Children.Add(ic);
            g.Children.Add(stack);
            return g;
        }

        private void AddProfileCard(Grid parent, int col, string key, string iconPath)
        {
            var outer = new Border
            {
                Background = ThemeFactory.Brush(ThemeFactory.BgCardAlt),
                BorderBrush = ThemeFactory.Brush(ThemeFactory.BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(11, 10, 11, 10),
                Cursor = Cursors.Hand
            };

            var g = new Grid();
            var checkBadge = new Border
            {
                Width = 18,
                Height = 18,
                CornerRadius = new CornerRadius(4),
                Background = ThemeFactory.Brush(ThemeFactory.AccentOrange),
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                Visibility = Visibility.Collapsed,
                Child = ThemeFactory.Icon(ThemeFactory.Icons.Check, Colors.White, 11)
            };

            var contentRow = new Grid();
            contentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(26) });
            contentRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var ic = ThemeFactory.Icon(iconPath, key == "balanced" ? ThemeFactory.AccentOrange : ThemeFactory.TextSecondary, 18);
            ic.VerticalAlignment = VerticalAlignment.Top;
            ic.Margin = new Thickness(0, 2, 0, 0);

            var txtStack = new StackPanel();
            var nameTb = new TextBlock { FontSize = 13, FontWeight = FontWeights.Bold, Foreground = ThemeFactory.Brush(ThemeFactory.TextPrimary) };
            var descTb = new TextBlock { FontSize = 10.8, Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) };
            txtStack.Children.Add(nameTb);
            txtStack.Children.Add(descTb);
            Grid.SetColumn(txtStack, 1);

            contentRow.Children.Add(ic);
            contentRow.Children.Add(txtStack);
            g.Children.Add(contentRow);
            g.Children.Add(checkBadge);
            outer.Child = g;

            outer.MouseLeftButtonDown += (s, e) =>
            {
                _cfg.ApplyProfile(key, _hw);
                _cfg.Save();
                SyncControlsFromConfig();
                RefreshHomeStatus();
            };

            Grid.SetColumn(outer, col);
            parent.Children.Add(outer);
            _profCards[key] = outer;
            _profNames[key] = nameTb;
            _profDescs[key] = descTb;
            _profChecks[key] = checkBadge;
        }

        private RadioButton MakeOverlayRadio(string mode)
        {
            var rb = new RadioButton
            {
                Style = (Style)Application.Current.Resources["OrangeRadioButton"],
                GroupName = "OverlayModeGroup",
                Margin = new Thickness(0, 0, 22, 0),
                Tag = mode
            };
            rb.Checked += (s, e) =>
            {
                if (_suppressEvents) return;
                _cfg.OverlayMode = mode;
                _cfg.Save();
                if (_overlay != null)
                {
                    if (mode == "off") CloseOverlay();
                    else _overlay.SetMode(mode);
                }
            };
            return rb;
        }

        private UIElement BuildFooterBar()
        {
            var bar = new Border
            {
                Background = ThemeFactory.Brush(Color.FromRgb(12, 14, 20)),
                BorderBrush = ThemeFactory.Brush(Color.FromRgb(32, 36, 48)),
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(18, 10, 18, 10)
            };

            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var statusWell = new Border
            {
                Background = ThemeFactory.Brush(ThemeFactory.BgCard),
                BorderBrush = ThemeFactory.Brush(ThemeFactory.BorderSubtle),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 0, 14, 0),
                Height = 46
            };
            var statusRow = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            _footerDot = new Ellipse { Width = 10, Height = 10, Fill = ThemeFactory.Brush(ThemeFactory.StatusGreen), Margin = new Thickness(0, 0, 10, 0) };
            _footerStatus = new TextBlock { FontSize = 12.5, Foreground = ThemeFactory.Brush(Color.FromRgb(205, 212, 226)), VerticalAlignment = VerticalAlignment.Center };
            statusRow.Children.Add(_footerDot);
            statusRow.Children.Add(_footerStatus);
            statusWell.Child = statusRow;
            g.Children.Add(statusWell);

            var launchContent = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var playIc = ThemeFactory.Icon(ThemeFactory.Icons.Play, Colors.White, 16, true);
            playIc.Margin = new Thickness(0, 0, 10, 0);
            _btnLaunchText = new TextBlock { Text = "OYUNU BAŞLAT", VerticalAlignment = VerticalAlignment.Center };
            launchContent.Children.Add(playIc);
            launchContent.Children.Add(_btnLaunchText);

            _btnLaunch = new Button
            {
                Style = (Style)Application.Current.Resources["OrangeLaunchButton"],
                Height = 46,
                MinWidth = 248,
                Content = launchContent
            };
            _btnLaunch.Click += OnLaunchClicked;
            Grid.SetColumn(_btnLaunch, 2);
            g.Children.Add(_btnLaunch);

            bar.Child = g;
            return bar;
        }

        private void ApplyTranslations()
        {
            _suppressEvents = true;
            try
            {
                _lblSubtitle.Text = T("app.subtitle");
                _navLabels["home"].Text = T("nav.home");
                _navLabels["settings"].Text = T("nav.settings");
                _navLabels["performance"].Text = T("nav.performance");
                _navLabels["logs"].Text = T("nav.logs");
                _navLabels["about"].Text = T("nav.about");

                SelectComboByTag(_cbLang, _cfg.Language);

                // System info
                _lblSysTitle.Text = T("sys.title");
                _lblCpuKey.Text = T("sys.cpu");
                _lblGpuKey.Text = T("sys.gpu");
                _lblRamKey.Text = T("sys.ram");
                _lblVramKey.Text = T("sys.vram");
                _lblOsKey.Text = T("sys.os");

                string compat = _hw.CompatibilityLevel;
                _compatTitle.Text = T("sys.compat." + compat + ".title");
                _compatDesc.Text = T("sys.compat." + compat + ".desc");
                if (compat == "ok")
                {
                    _compatCard.Background = new SolidColorBrush(Color.FromArgb(190, 14, 38, 26));
                    _compatCard.BorderBrush = ThemeFactory.Brush(Color.FromRgb(32, 110, 66));
                    _compatTitle.Foreground = ThemeFactory.Brush(ThemeFactory.StatusGreen);
                }
                else if (compat == "warn")
                {
                    _compatCard.Background = new SolidColorBrush(Color.FromArgb(190, 44, 33, 14));
                    _compatCard.BorderBrush = ThemeFactory.Brush(Color.FromRgb(140, 96, 26));
                    _compatTitle.Foreground = ThemeFactory.Brush(ThemeFactory.StatusAmber);
                }
                else
                {
                    _compatCard.Background = new SolidColorBrush(Color.FromArgb(190, 48, 18, 22));
                    _compatCard.BorderBrush = ThemeFactory.Brush(Color.FromRgb(140, 42, 48));
                    _compatTitle.Foreground = ThemeFactory.Brush(ThemeFactory.StatusRed);
                }

                // Recommended profile
                string recKey = _hw.RecommendedProfileKey;
                _lblRecTitle.Text = T("rec.title");
                _recProfileTitle.Text = T("prof." + recKey + ".name") + " " + T("rec.badge");
                _recProfileDesc.Text = T("rec.reason." + recKey);
                _recCard.ToolTip = T("rec.apply");

                // Quick actions
                _lblQaTitle.Text = T("qa.title");
                ((TextBlock)_btnQaReset.Tag).Text = T("qa.reset");
                ((TextBlock)_btnQaCache.Tag).Text = T("qa.clear_cache");
                ((TextBlock)_btnQaBackup.Tag).Text = T("qa.backup_saves");
                ((TextBlock)_btnQaFolder.Tag).Text = T("qa.open_folder");

                // Game & Streamline
                _lblGameTitle.Text = T("game.title");
                ((TextBlock)_btnGameBrowse.Tag).Text = T("game.browse");
                _lblSlTitle.Text = T("sl.title");
                _lblSlTitle.ToolTip = T("sl.tip");
                ((TextBlock)_btnSlBrowse.Tag).Text = T("sl.change");

                // Graphics & Performance
                _lblGfxTitle.Text = T("gfx.title");
                _lblDlss.Text = T("gfx.dlss");
                _lblTex.Text = T("gfx.tex");
                _lblDisplay.Text = T("gfx.display");
                _lblStorage.Text = T("gfx.storage");
                _lblRes.Text = T("gfx.res");
                _chkFg.Content = new TextBlock { Text = T("gfx.fg"), TextTrimming = TextTrimming.CharacterEllipsis };
                _chkReflex.Content = new TextBlock { Text = T("gfx.reflex"), TextTrimming = TextTrimming.CharacterEllipsis };

                _infoDlssTitle.Text = T("gfx.info.dlss.title");
                _infoDlssDesc.Text = T("gfx.info.dlss.desc");
                _infoFgTitle.Text = T("gfx.info.fg.title");
                _infoFgDesc.Text = T("gfx.info.fg.desc");
                _infoReflexTitle.Text = T("gfx.info.reflex.title");
                _infoReflexDesc.Text = T("gfx.info.reflex.desc");

                RebuildCombo(_cbDlss, new[]
                {
                    Tuple.Create("off", T("gfx.dlss.off")),
                    Tuple.Create("quality", T("gfx.dlss.quality")),
                    Tuple.Create("balanced", T("gfx.dlss.balanced")),
                    Tuple.Create("performance", T("gfx.dlss.performance")),
                    Tuple.Create("ultraperformance", T("gfx.dlss.ultraperformance"))
                });
                RebuildCombo(_cbTex, new[]
                {
                    Tuple.Create("half", T("gfx.tex.half")),
                    Tuple.Create("full", T("gfx.tex.full"))
                });
                RebuildCombo(_cbDisplay, new[]
                {
                    Tuple.Create("fullscreen", T("gfx.display.fullscreen")),
                    Tuple.Create("windowed", T("gfx.display.windowed"))
                });
                RebuildCombo(_cbStorage, new[]
                {
                    Tuple.Create("portable", T("gfx.storage.portable")),
                    Tuple.Create("appdata", T("gfx.storage.appdata"))
                });
                RebuildCombo(_cbRes, new[]
                {
                    Tuple.Create("1080", T("gfx.res.1080")),
                    Tuple.Create("1440", T("gfx.res.1440")),
                    Tuple.Create("4k", T("gfx.res.4k"))
                });
                // Disable 4K option on GPUs with <12 GB VRAM with explanation
                if (!_hw.Supports4K && _cbRes.Items.Count >= 3)
                {
                    var item4k = _cbRes.Items[2] as ComboBoxItem;
                    if (item4k != null)
                    {
                        item4k.IsEnabled = false;
                        item4k.ToolTip = T("gate.4k.low_vram");
                    }
                }

                // Profiles
                _lblProfTitle.Text = T("prof.title");
                foreach (string pk in new[] { "low", "balanced", "high", "ultra" })
                {
                    _profNames[pk].Text = T("prof." + pk + ".name");
                    _profDescs[pk].Text = T("prof." + pk + ".desc");
                    _profCards[pk].ToolTip = T("prof." + pk + ".tip");
                }

                // Overlay
                _lblOverlayTitle.Text = T("ov.title");
                _lblOverlayTitle.ToolTip = T("ov.tip");
                _rbOvOff.Content = T("ov.off");
                _rbOvSimple.Content = T("ov.simple");
                _rbOvDetailed.Content = T("ov.detailed");

                _btnLaunchText.Text = _isLaunching ? T("btn.running") : T("btn.launch");

                ApplySecondaryTabTranslations();
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private static void RebuildCombo(ComboBox cb, Tuple<string, string>[] items)
        {
            cb.Items.Clear();
            foreach (var it in items)
            {
                cb.Items.Add(new ComboBoxItem { Content = it.Item2, Tag = it.Item1 });
            }
        }

        private static void SelectComboByTag(ComboBox cb, string tag)
        {
            foreach (ComboBoxItem item in cb.Items)
            {
                if (string.Equals(item.Tag as string, tag, StringComparison.OrdinalIgnoreCase))
                {
                    cb.SelectedItem = item;
                    return;
                }
            }
            if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        }

        private static string GetSelectedTag(ComboBox cb, string fallback)
        {
            var item = cb.SelectedItem as ComboBoxItem;
            return (item != null && item.Tag is string) ? (string)item.Tag : fallback;
        }

        private void SyncControlsFromConfig()
        {
            _suppressEvents = true;
            try
            {
                _cfg.EnforceHardwareConstraints(_hw);

                _txtGamePath.Text = string.IsNullOrWhiteSpace(_cfg.GamePath) ? T("game.placeholder") : _cfg.GamePath;
                _txtGamePath.Foreground = ThemeFactory.Brush(string.IsNullOrWhiteSpace(_cfg.GamePath) ? ThemeFactory.TextMuted : ThemeFactory.TextPrimary);

                string resolvedSl = _cfg.ResolveStreamlineDir();
                _txtSlPath.Text = string.IsNullOrWhiteSpace(resolvedSl) ? T("sl.placeholder") : resolvedSl;
                _txtSlPath.Foreground = ThemeFactory.Brush(string.IsNullOrWhiteSpace(resolvedSl) ? ThemeFactory.TextMuted : ThemeFactory.TextPrimary);

                SelectComboByTag(_cbDlss, _cfg.DlssMode);
                SelectComboByTag(_cbTex, _cfg.TextureQuality);
                SelectComboByTag(_cbDisplay, _cfg.DisplayMode);
                SelectComboByTag(_cbStorage, _cfg.StorageMode);
                SelectComboByTag(_cbRes, _cfg.Resolution);

                // Hardware gating with clear explanation tooltips
                _cbDlss.IsEnabled = _hw.SupportsDlss;
                _cbDlss.ToolTip = _hw.SupportsDlss ? null : T("gate.dlss.non_nvidia");

                bool dlssOn = _cfg.DlssMode != "off";
                bool hasFgDlls = LauncherConfig.HasFrameGenDlls(resolvedSl);
                bool canFg = _hw.SupportsFrameGen && dlssOn;
                _chkFg.IsChecked = _cfg.FrameGen;
                _chkFg.IsEnabled = canFg;
                if (!_hw.SupportsFrameGen) _chkFg.ToolTip = T("gate.fg.non_rtx40");
                else if (!dlssOn) _chkFg.ToolTip = T("gate.fg.dlss_off");
                else if (!hasFgDlls) _chkFg.ToolTip = T("gate.fg.no_dll");
                else _chkFg.ToolTip = T("gfx.info.fg.desc");

                _chkReflex.IsChecked = _cfg.Reflex;
                if (!_hw.SupportsReflex)
                {
                    _chkReflex.IsEnabled = false;
                    _chkReflex.ToolTip = T("gate.reflex.non_nvidia");
                }
                else if (!dlssOn)
                {
                    _chkReflex.IsEnabled = false;
                    _chkReflex.ToolTip = T("gate.reflex.dlss_off");
                }
                else if (_cfg.FrameGen)
                {
                    _chkReflex.IsEnabled = false;
                    _chkReflex.ToolTip = T("gate.reflex.locked_fg");
                }
                else
                {
                    _chkReflex.IsEnabled = true;
                    _chkReflex.ToolTip = T("gfx.info.reflex.desc");
                }

                // Highlight selected profile card
                foreach (var kv in _profCards)
                {
                    bool sel = string.Equals(_cfg.Profile, kv.Key, StringComparison.OrdinalIgnoreCase);
                    kv.Value.BorderBrush = ThemeFactory.Brush(sel ? ThemeFactory.AccentOrange : ThemeFactory.BorderSubtle);
                    kv.Value.Background = sel
                        ? (Brush)new LinearGradientBrush(Color.FromArgb(225, 48, 28, 14), Color.FromArgb(220, 24, 17, 13), 90)
                        : (Brush)ThemeFactory.Brush(ThemeFactory.BgCardAlt);
                    kv.Value.Effect = sel ? ThemeFactory.OrangeGlow(12, 0.35) : null;
                    _profChecks[kv.Key].Visibility = sel ? Visibility.Visible : Visibility.Collapsed;
                }

                _rbOvOff.IsChecked = (_cfg.OverlayMode == "off");
                _rbOvSimple.IsChecked = (_cfg.OverlayMode == "simple");
                _rbOvDetailed.IsChecked = (_cfg.OverlayMode == "detailed");

                SyncSettingsTabControls();
            }
            finally
            {
                _suppressEvents = false;
            }
        }

        private void RefreshHomeStatus()
        {
            var report = Preflight.Run(_cfg, _hw, false);
            string resolvedSl = _cfg.ResolveStreamlineDir();
            bool hasDlss = LauncherConfig.HasDlssDlls(resolvedSl);
            bool hasFg = LauncherConfig.HasFrameGenDlls(resolvedSl);

            if (_cfg.DlssMode == "off")
            {
                _slBadge.Background = ThemeFactory.Brush(Color.FromRgb(26, 30, 42));
                _slBadge.BorderBrush = ThemeFactory.Brush(Color.FromRgb(56, 64, 86));
                _slBadgeText.Foreground = ThemeFactory.Brush(ThemeFactory.TextSecondary);
                _slBadgeText.Text = T("sl.optional");
            }
            else if (hasDlss && (!_cfg.FrameGen || hasFg))
            {
                _slBadge.Background = new SolidColorBrush(Color.FromArgb(200, 14, 42, 28));
                _slBadge.BorderBrush = ThemeFactory.Brush(Color.FromRgb(32, 122, 72));
                _slBadgeText.Foreground = ThemeFactory.Brush(ThemeFactory.StatusGreen);
                _slBadgeText.Text = "✓  " + T("sl.found");
            }
            else
            {
                _slBadge.Background = new SolidColorBrush(Color.FromArgb(200, 48, 34, 14));
                _slBadge.BorderBrush = ThemeFactory.Brush(Color.FromRgb(148, 98, 24));
                _slBadgeText.Foreground = ThemeFactory.Brush(ThemeFactory.StatusAmber);
                _slBadgeText.Text = "!  " + T("sl.missing");
            }

            bool engineOk = report.Items.Any(i => i.Name == "Runtime Integrity" && i.Level == "OK");
            string runtimePart = report.CoreOk ? T("bar.runtime.ready") : T("bar.runtime.error");
            string enginePart = engineOk ? T("bar.engine.ok") : T("bar.engine.missing");
            string slPart = (_cfg.DlssMode == "off") ? T("bar.sl.off")
                : (hasDlss && (!_cfg.FrameGen || hasFg)) ? T("bar.sl.active") : T("bar.sl.missing");

            var cacheSt = CacheAndImport.InspectCache(_cfg.ResolveCacheDir(), _cfg.CacheDir);
            string cachePart = (cacheSt.Readiness == CacheReadiness.Warm)
                ? string.Format(T("bar.cache.warm"), cacheSt.PipelineLibraryGb)
                : (cacheSt.Readiness == CacheReadiness.ShadersOnly ? T("bar.cache.shaders") : T("bar.cache.cold"));

            _footerStatus.Text = runtimePart + "   |   " + enginePart + "   |   " + slPart + "   |   " + cachePart;
            _footerDot.Fill = ThemeFactory.Brush(
                !report.CoreOk ? ThemeFactory.StatusRed
                : (report.ReadyToLaunch && cacheSt.Readiness == CacheReadiness.Warm) ? ThemeFactory.StatusGreen
                : ThemeFactory.StatusAmber);
            RefreshSettingsCacheCard();
        }

        private void OnGraphicControlChanged(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents) return;
            _cfg.DlssMode = GetSelectedTag(_cbDlss, "performance");
            _cfg.TextureQuality = GetSelectedTag(_cbTex, "half");
            _cfg.DisplayMode = GetSelectedTag(_cbDisplay, "fullscreen");
            _cfg.Resolution = GetSelectedTag(_cbRes, "1080");
            _cfg.FrameGen = (_chkFg.IsChecked == true);
            _cfg.Reflex = (_chkReflex.IsChecked == true);
            _cfg.Profile = "custom";
            _cfg.EnforceHardwareConstraints(_hw);
            _cfg.Save();
            SyncControlsFromConfig();
            RefreshHomeStatus();
        }

        private void OnStorageModeChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_suppressEvents) return;
            string newMode = GetSelectedTag(_cbStorage, "portable");
            _cfg.ApplyStorageMode(newMode);
            _cfg.Save();
            RefreshHomeStatus();
            RefreshSettingsPreflight();
        }

        private void OnBrowseGame(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = T("game.dialog.title"),
                Filter = "Executable (*.exe)|*.exe|All Files (*.*)|*.*",
                CheckFileExists = true
            };
            if (!string.IsNullOrWhiteSpace(_cfg.GamePath) && File.Exists(_cfg.GamePath))
            {
                dlg.InitialDirectory = System.IO.Path.GetDirectoryName(_cfg.GamePath);
            }
            if (dlg.ShowDialog(this) == true)
            {
                _cfg.GamePath = dlg.FileName;
                // Auto-detect streamline next to game exe if not configured yet
                if (string.IsNullOrWhiteSpace(_cfg.StreamlineDir))
                {
                    string beside = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(dlg.FileName) ?? "", "streamline");
                    if (LauncherConfig.HasDlssDlls(beside)) _cfg.StreamlineDir = beside;
                }
                _cfg.Save();
                SyncControlsFromConfig();
                RefreshHomeStatus();
            }
        }

        private void OnBrowseStreamline(object sender, RoutedEventArgs e)
        {
            using (var dlg = new System.Windows.Forms.FolderBrowserDialog())
            {
                dlg.Description = T("sl.dialog.desc");
                string cur = _cfg.ResolveStreamlineDir();
                if (!string.IsNullOrEmpty(cur) && Directory.Exists(cur)) dlg.SelectedPath = cur;
                if (dlg.ShowDialog() == System.Windows.Forms.DialogResult.OK)
                {
                    _cfg.StreamlineDir = dlg.SelectedPath;
                    _cfg.Save();
                    SyncControlsFromConfig();
                    RefreshHomeStatus();
                }
            }
        }

        private void OnQuickReset(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, T("qa.reset.confirm"), T("qa.reset"), MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
            _cfg.ResetToDefaults(_hw);
            _cfg.Save();
            SyncControlsFromConfig();
            RefreshHomeStatus();
            MessageBox.Show(this, T("qa.reset.done"), "EXELITY", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void OnQuickClearCache(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show(this, T("qa.cache.confirm"), T("qa.clear_cache"), MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            try
            {
                bool hasExternal = !string.IsNullOrWhiteSpace(_cfg.CustomCacheDir);
                int count = RuntimeRunner.ClearCacheSafely(_cfg);
                string msg = hasExternal
                    ? T("cache.clear.external")
                    : (count > 0 ? string.Format(T("qa.cache.done"), count) : T("qa.cache.empty"));
                MessageBox.Show(this, msg, "EXELITY", MessageBoxButton.OK, MessageBoxImage.Information);
                RefreshHomeStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "EXELITY", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnQuickBackupSaves(object sender, RoutedEventArgs e)
        {
            try
            {
                string dest = RuntimeRunner.CreateManualSaveBackup(_cfg);
                if (string.IsNullOrEmpty(dest))
                    MessageBox.Show(this, T("qa.backup.empty"), "EXELITY", MessageBoxButton.OK, MessageBoxImage.Information);
                else
                    MessageBox.Show(this, string.Format(T("qa.backup.done"), dest), "EXELITY", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "EXELITY", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void OnQuickOpenFolder(object sender, RoutedEventArgs e)
        {
            try
            {
                _cfg.EnsureDirectories();
                Process.Start("explorer.exe", _cfg.DataRoot);
            }
            catch { }
        }

        private async void OnLaunchClicked(object sender, RoutedEventArgs e)
        {
            if (_isLaunching) return;
            _cfg.Save();

            if (string.IsNullOrWhiteSpace(_cfg.GamePath))
            {
                MessageBox.Show(this, T("launch.err.no_game"), T("launch.err.title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var report = Preflight.Run(_cfg, _hw, true);
            if (!report.CoreOk || !report.ReadyToLaunch)
            {
                string fails = string.Join(Environment.NewLine, report.Items.Where(i => i.Level == "FAIL").Select(i => "• " + i.Name + ": " + i.Detail));
                MessageBox.Show(this, string.Format(T("launch.err.preflight"), fails), T("launch.err.title"), MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Guard against cold/incomplete cache black 3D world: auto-link compatible P03 cache or offer Preload
            var cacheSt = CacheAndImport.InspectCache(_cfg.ResolveCacheDir(), _cfg.CacheDir);
            if (cacheSt.Readiness != CacheReadiness.Warm)
            {
                if (CacheAndImport.TryAutoLinkWarmCache(_cfg))
                {
                    _cfg.Save();
                    RefreshHomeStatus();
                    cacheSt = CacheAndImport.InspectCache(_cfg.ResolveCacheDir(), _cfg.CacheDir);
                }
            }
            if (cacheSt.Readiness != CacheReadiness.Warm)
            {
                var choice = MessageBox.Show(
                    this,
                    string.Format(T("cache.cold.prompt"), cacheSt.Path),
                    T("pre.title"),
                    MessageBoxButton.YesNoCancel,
                    MessageBoxImage.Warning);

                if (choice == MessageBoxResult.Cancel) return;
                if (choice == MessageBoxResult.Yes)
                {
                    var pre = new PreloadWindow(_cfg) { Owner = this };
                    pre.ShowDialog();
                    RefreshHomeStatus();
                    if (!pre.Succeeded) return;
                }
            }

            _isLaunching = true;
            _btnLaunch.IsEnabled = false;
            _btnLaunchText.Text = T("btn.running");

            if (_cfg.OverlayMode != "off")
            {
                ShowOverlay(_cfg.OverlayMode);
            }
            if (_cfg.MinimizeOnLaunch)
            {
                WindowState = WindowState.Minimized;
            }

            try
            {
                await Task.Run(() => RuntimeRunner.Launch(_cfg, _hw, sess =>
                {
                    Dispatcher.BeginInvoke(new Action(() => _activeSession = sess));
                }));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, T("launch.err.title"), MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                _isLaunching = false;
                _btnLaunch.IsEnabled = true;
                _btnLaunchText.Text = T("btn.launch");
                if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
                RefreshHomeStatus();
                PopulatePerfSessionList();
                RefreshLogsList();
            }
        }

        private void ShowOverlay(string mode)
        {
            if (mode == "off") { CloseOverlay(); return; }
            if (_overlay == null)
            {
                _overlay = new OverlayWindow();
                _overlay.Show();
            }
            _overlay.SetMode(mode);
            _overlay.Visibility = Visibility.Visible;
            _overlayF4Visible = true;
        }

        private void CloseOverlay()
        {
            _overlayF4Visible = false;
            if (_overlay != null)
            {
                try { _overlay.Close(); } catch { }
                _overlay = null;
            }
        }

        private void ToggleOverlayViaHotkey()
        {
            if (_overlayF4Visible)
            {
                CloseOverlay();
            }
            else
            {
                string mode = (_cfg.OverlayMode == "off") ? "simple" : _cfg.OverlayMode;
                ShowOverlay(mode);
                TickTelemetry();
            }
        }

        // Automated screenshot verification of all tabs, languages, and DPI scales
        public void RunScreenshotAudit(string outDir)
        {
            Show();
            UpdateLayout();

            string[] tabs = { "home", "settings", "performance", "logs", "about" };

            // Capture all 5 tabs in Turkish at 1220x790 (100% DPI)
            _cfg.Language = "tr";
            ApplyTranslations();
            SyncControlsFromConfig();
            RefreshHomeStatus();
            foreach (string tab in tabs)
            {
                SwitchTab(tab);
                DoEventsAndRender(System.IO.Path.Combine(outDir, "tr-" + tab + "-1220x790.png"), 96);
            }

            // Capture Home & Performance in English
            _cfg.Language = "en";
            ApplyTranslations();
            SyncControlsFromConfig();
            RefreshHomeStatus();
            SwitchTab("home");
            DoEventsAndRender(System.IO.Path.Combine(outDir, "en-home-1220x790.png"), 96);
            SwitchTab("performance");
            DoEventsAndRender(System.IO.Path.Combine(outDir, "en-performance-1220x790.png"), 96);

            // Capture compact 1024x680 layout in Turkish (verify zero clipping)
            _cfg.Language = "tr";
            ApplyTranslations();
            SyncControlsFromConfig();
            RefreshHomeStatus();
            Width = 1024;
            Height = 680;
            SwitchTab("home");
            DoEventsAndRender(System.IO.Path.Combine(outDir, "tr-home-compact-1024x680.png"), 96);

            // Capture 125% DPI high-res render (120 DPI) at 1260x824
            Width = 1260;
            Height = 824;
            SwitchTab("home");
            DoEventsAndRender(System.IO.Path.Combine(outDir, "tr-home-dpi125.png"), 120);

            Close();
        }

        private void DoEventsAndRender(string pngPath, double dpi)
        {
            Dispatcher.Invoke(DispatcherPriority.Render, new Action(() => { }));
            UpdateLayout();
            double scale = dpi / 96.0;
            int w = Math.Max(1, (int)Math.Round(ActualWidth * scale));
            int h = Math.Max(1, (int)Math.Round(ActualHeight * scale));
            var rtb = new RenderTargetBitmap(w, h, dpi, dpi, PixelFormats.Pbgra32);
            rtb.Render(this);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using (var fs = File.Create(pngPath)) enc.Save(fs);
        }
    }
}
