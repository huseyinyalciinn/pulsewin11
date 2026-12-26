using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using PulseWin11.Winter;

namespace PulseWin11
{
    public class MainWindow : Window
    {
        private readonly HardwareMonitor _hw = new HardwareMonitor();
        private readonly ProcessInspectorEngine _procInspector = new ProcessInspectorEngine();
        private readonly DispatcherTimer _liveTimer;
        private System.Windows.Forms.NotifyIcon _trayIcon;
        private bool _allowRealExit = false;
        private bool _isClosed = false;
        private int _autopilotTickCounter = 0;

        // Top Telemetry Labels
        private TextBlock _hdrCpuTitle;
        private TextBlock _hdrCpuVal;
        private TextBlock _hdrCpuSub;
        private TextBlock _hdrRamTitle;
        private TextBlock _hdrRamVal;
        private TextBlock _hdrRamSub;
        private TextBlock _hdrNetTitle;
        private TextBlock _hdrNetVal;
        private TextBlock _hdrNetSub;
        private TextBlock _hdrGpuTitle;
        private TextBlock _hdrGpuVal;
        private TextBlock _hdrGpuSub;
        private TextBlock _hdrPwrTitle;
        private TextBlock _hdrPwrVal;
        private TextBlock _hdrPwrSub;
        private Button _btnAutopilotPill;
        private Button _btnAdminBadge;
        private static readonly SolidColorBrush WinterActiveBg = UiTheme.BrushHex("#132944");
        private Button _btnUpdateCheck;
        private Button _btnGuide;
        private Button _btnFeedback;
        private Button _btnSidebarMode;
        private Button _btnWinterToggle;
        private WinterHeaderSnowOverlay _winterSnow;
        private int _winterBusyCount = 0;
        private bool _windowInactive = false;
        private ComboBox _cmbLang;
        private Button _btnHideTray;
        private TextBlock _lblBrandSub;
        private TextBlock _lblDevCredit;
        private TextBlock _footerStatus;
        private bool _showcaseReadOnly = false;
        private bool _guideVisible = false;
        private int _guideStep = 1;
        private bool _forceSimplePreview = false;

        internal bool HasHealthReportReady { get { return _cachedHealthReport != null; } }
        internal bool HasTopRamRowsReady { get { return _ramTopProcsGrid != null && _ramTopProcsGrid.Items.Count > 0; } }
        internal void EnableShowcaseReadOnlyMode(string langOverride)
        {
            _showcaseReadOnly = true;
            if (!string.IsNullOrEmpty(langOverride))
            {
                Loc.SetLanguage(langOverride);
                if (_cmbLang != null)
                {
                    for (int i = 0; i < _cmbLang.Items.Count; i++)
                    {
                        LangOption opt = _cmbLang.Items[i] as LangOption;
                        if (opt != null && string.Equals(opt.Code, langOverride, StringComparison.OrdinalIgnoreCase))
                        {
                            _cmbLang.SelectedIndex = i;
                            break;
                        }
                    }
                }
            }
            RebuildNavLabels();
            SwitchTab(0);
        }

        // Navigation
        private readonly List<Button> _navButtons = new List<Button>();
        private ContentControl _pageHost;
        private int _activeTabIndex = 0;

        // Live RAM View Widgets
        private ProgressBar _ramBarUsed;
        private TextBlock _ramSummaryBig;
        private TextBlock _ramBreakdownText;
        private TextBlock _ramLastCleanBox;
        private SparklineControl _ramSparkline;
        private SparklineControl _cpuSparkline;
        private DataGrid _ramTopProcsGrid;

        // Cached state
        private HardwareSnapshot _lastSnap;
        private SystemHealthReport _cachedHealthReport;
        private List<AutomationRule> _automationRules;
        private List<DiskCategoryItem> _diskCategories;
        private List<LargeFolderItem> _largeFolders;
        private List<DnsPresetItem> _dnsPresets;
        private List<InstalledBloatApp> _bloatApps;

        public MainWindow(bool startHiddenInTray) : this(startHiddenInTray, false)
        {
        }

        public MainWindow(bool startHiddenInTray, bool showcaseReadOnly)
        {
            _showcaseReadOnly = showcaseReadOnly;
            Title = "PulseWin11 " + SystemExtraTools.AppVersionTag + " — Open-Source Windows System & Thermal Shield";
            Width = Math.Min(1320, Math.Max(960, SystemParameters.WorkArea.Width - 40));
            Height = Math.Min(850, Math.Max(580, SystemParameters.WorkArea.Height - 40));
            MinWidth = 960;
            MinHeight = 580;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = UiTheme.BgWindow;
            Foreground = UiTheme.TextPrimary;
            FontFamily = new FontFamily("Segoe UI");
            FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

            _automationRules = AutopilotAndAuditEngine.LoadOrCreateDefaultRules(!_showcaseReadOnly);
            _guideVisible = !_showcaseReadOnly && !StorageManager.Config.GuideSeen;

            SourceInitialized += delegate
            {
                IntPtr hwnd = new WindowInteropHelper(this).Handle;
                NativeMethods.ApplyDarkTitleBar(hwnd);
            };

            InitSystemTray();
            BuildShellLayout();
            OnLiveTimerTick(null, null);
            SwitchTab(0);

            _liveTimer = new DispatcherTimer();
            _liveTimer.Interval = TimeSpan.FromMilliseconds(1500);
            _liveTimer.Tick += OnLiveTimerTick;
            _liveTimer.Start();

            Loc.LanguageChanged += delegate
            {
                FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
                if (!_showcaseReadOnly) StorageManager.SaveConfig();
                RebuildNavLabels();
                RebuildTrayMenu();
                SwitchTab(_activeTabIndex);
                OnLiveTimerTick(null, null);
            };

            StateChanged += delegate { SyncWinterPauseState(); };
            Activated += delegate { _windowInactive = false; SyncWinterPauseState(); };
            Deactivated += delegate { _windowInactive = true; SyncWinterPauseState(); };
            IsVisibleChanged += delegate { SyncWinterPauseState(); };

            if (startHiddenInTray)
            {
                Loaded += delegate
                {
                    Hide();
                    ShowTrayBalloon(
                        Loc.T("PulseWin11 Otopilot", "PulseWin11 Autopilot"),
                        Loc.T("Arka planda otonom koruma ve öz-denetim aktif.", "Autonomous protection & self-audit active in tray."));
                };
            }
        }

        private void InitSystemTray()
        {
            try
            {
                _trayIcon = new System.Windows.Forms.NotifyIcon();
                try
                {
                    string exePath = Process.GetCurrentProcess().MainModule.FileName;
                    _trayIcon.Icon = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
                }
                catch
                {
                    _trayIcon.Icon = System.Drawing.SystemIcons.Shield;
                }
                _trayIcon.Text = "PulseWin11 " + SystemExtraTools.AppVersionShort;
                _trayIcon.Visible = true;
                _trayIcon.DoubleClick += delegate { RestoreFromTray(); };

                RebuildTrayMenu();
            }
            catch { }
        }

        private void RebuildTrayMenu()
        {
            try
            {
                if (_trayIcon == null) return;
                System.Windows.Forms.ContextMenu oldMenu = _trayIcon.ContextMenu;
                System.Windows.Forms.ContextMenu menu = new System.Windows.Forms.ContextMenu();
                menu.MenuItems.Add(Loc.T("PulseWin11 Panelini Aç", "Open PulseWin11 Panel"), delegate { RestoreFromTray(); });
                menu.MenuItems.Add("-");
                menu.MenuItems.Add(Loc.T("⚡ Akıllı RAM Temizle", "⚡ Smart RAM Clean"), delegate { TriggerSmartRamClean(); });
                menu.MenuItems.Add(Loc.T("✨ Tek Tık Otonom İyileştir (Auto-Heal)", "✨ 1-Click Autonomous Self-Heal"), delegate
                {
                    if (!ConfirmAutoHeal()) return;
                    Task.Run(delegate
                    {
                        string res = AutopilotAndAuditEngine.RunOneClickAutoHeal();
                        ShowTrayBalloon(Loc.T("PulseWin11 Otopilot", "PulseWin11 Autopilot"), res);
                    });
                });
                menu.MenuItems.Add(Loc.T("🤫 Sessiz & Serin Güç Modu", "🤫 Silent & Cool Power Mode"), delegate { PowerPlanEngine.ApplyPreset(PowerProfilePreset.SilentEco); });
                menu.MenuItems.Add(Loc.T("🔥 Akıllı Tam Güç (Oyun Modu)", "🔥 Smart Full Power (Gaming Mode)"), delegate { PowerPlanEngine.ApplyPreset(PowerProfilePreset.MaxGamingSafeIdle); });
                menu.MenuItems.Add("-");
                menu.MenuItems.Add(Loc.T("Çıkış (Tamamen Kapat)", "Exit (Quit Completely)"), delegate
                {
                    _allowRealExit = true;
                    if (_trayIcon != null) _trayIcon.Visible = false;
                    Application.Current.Shutdown();
                });
                _trayIcon.ContextMenu = menu;
                if (oldMenu != null) oldMenu.Dispose();
            }
            catch { }
        }

        private void RestoreFromTray()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        // Called when a second copy of the program is started: show this window instead.
        public void BringToFront()
        {
            RestoreFromTray();
        }

        public void MinimizeToTray()
        {
            Hide();
            ShowTrayBalloon(
                Loc.T("PulseWin11 Otopilot", "PulseWin11 Autopilot"),
                Loc.T("Uygulama sistem tepsisinde otonom denetime devam ediyor. Çift tıklayarak açabilirsiniz.",
                      "PulseWin11 continues autonomous guarding in the system tray."));
        }

        private void ShowTrayBalloon(string title, string body)
        {
            try
            {
                if (_trayIcon != null && _trayIcon.Visible)
                {
                    _trayIcon.ShowBalloonTip(3000, title, body, System.Windows.Forms.ToolTipIcon.Info);
                }
            }
            catch { }
        }

        public void AllowRealExitAndClose()
        {
            _allowRealExit = true;
            Close();
        }

        protected override void OnClosing(System.ComponentModel.CancelEventArgs e)
        {
            if (!_allowRealExit && AutopilotAndAuditEngine.AutopilotMasterEnabled && _trayIcon != null && _trayIcon.Visible)
            {
                e.Cancel = true;
                MinimizeToTray();
                return;
            }
            base.OnClosing(e);
        }

        protected override void OnClosed(EventArgs e)
        {
            _isClosed = true;
            if (_liveTimer != null) _liveTimer.Stop();
            if (_winterSnow != null)
            {
                _winterSnow.Dispose();
                _winterSnow = null;
            }
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            base.OnClosed(e);
        }

        private void BuildShellLayout()
        {
            Grid root = new Grid();
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // 1. TOP TELEMETRY HEADER BAR
            Border topBar = new Border
            {
                Background = UiTheme.BgSidebar,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(0),
                ClipToBounds = true
            };

            Grid topGrid = new Grid
            {
                Margin = new Thickness(14, 10, 14, 10)
            };
            for (int c = 0; c < 5; c++)
                topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            topGrid.Children.Add(MakeHeaderMetricCard(0, Loc.K("hdr_cpu"), out _hdrCpuTitle, out _hdrCpuVal, out _hdrCpuSub, UiTheme.AccentCyan));
            topGrid.Children.Add(MakeHeaderMetricCard(1, Loc.K("hdr_ram"), out _hdrRamTitle, out _hdrRamVal, out _hdrRamSub, UiTheme.Emerald));
            topGrid.Children.Add(MakeHeaderMetricCard(2, Loc.K("hdr_net"), out _hdrNetTitle, out _hdrNetVal, out _hdrNetSub, UiTheme.AccentHover));
            topGrid.Children.Add(MakeHeaderMetricCard(3, Loc.K("hdr_gpu"), out _hdrGpuTitle, out _hdrGpuVal, out _hdrGpuSub, UiTheme.Amber));
            topGrid.Children.Add(MakeHeaderMetricCard(4, Loc.K("hdr_pwr"), out _hdrPwrTitle, out _hdrPwrVal, out _hdrPwrSub, UiTheme.Rose));

            StackPanel topActions = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, 0, 0, 0)
            };

            _btnAutopilotPill = UiTheme.MakeButton(
                "● Otopilot: AÇIK",
                UiTheme.EmeraldBg, UiTheme.Emerald, new Thickness(10, 6, 10, 6));
            _btnAutopilotPill.Click += delegate
            {
                if (_showcaseReadOnly) return;
                AutopilotAndAuditEngine.AutopilotMasterEnabled = !AutopilotAndAuditEngine.AutopilotMasterEnabled;
                RebuildNavLabels();
                if (_activeTabIndex == 1) SwitchTab(1);
            };

            bool isAdmin = ElevationHelper.IsAdministrator();
            _btnAdminBadge = UiTheme.MakeButton(
                isAdmin ? "✓ Yönetici" : "▲ Yönetici Başlat",
                isAdmin ? UiTheme.EmeraldBg : UiTheme.AmberBg,
                isAdmin ? UiTheme.Emerald : UiTheme.Amber,
                new Thickness(10, 6, 10, 6));
            _btnAdminBadge.Click += delegate
            {
                if (!ElevationHelper.IsAdministrator())
                {
                    if (ElevationHelper.RestartAsAdmin())
                    {
                        _allowRealExit = true;
                        Application.Current.Shutdown();
                    }
                }
            };

            _cmbLang = new ComboBox
            {
                Width = 138,
                Height = 32,
                VerticalContentAlignment = VerticalAlignment.Center,
                FontWeight = FontWeights.SemiBold,
                FontSize = 12,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            int selLangIdx = 0;
            for (int li = 0; li < Loc.SupportedLanguages.Length; li++)
            {
                _cmbLang.Items.Add(Loc.SupportedLanguages[li]);
                if (Loc.SupportedLanguages[li].Code == Loc.CurrentLang) selLangIdx = li;
            }
            _cmbLang.SelectedIndex = selLangIdx;
            _cmbLang.SelectionChanged += delegate
            {
                LangOption opt = _cmbLang.SelectedItem as LangOption;
                if (opt != null && opt.Code != Loc.CurrentLang)
                {
                    Loc.SetLanguage(opt.Code);
                }
            };

            _btnGuide = UiTheme.MakeSecondaryButton(Loc.K("btn_guide"));
            _btnGuide.Padding = new Thickness(9, 6, 9, 6);
            _btnGuide.Click += delegate
            {
                _guideVisible = true;
                _guideStep = 1;
                SwitchTab(0);
            };

            _btnFeedback = UiTheme.MakeSecondaryButton(Loc.K("btn_feedback"));
            _btnFeedback.Padding = new Thickness(9, 6, 9, 6);
            _btnFeedback.Click += delegate { ShowFeedbackDialog(); };

            _btnUpdateCheck = UiTheme.MakeSecondaryButton(Loc.K("btn_update"));
            _btnUpdateCheck.Padding = new Thickness(9, 6, 9, 6);
            _btnUpdateCheck.Click += delegate
            {
                SetStatus(Loc.T("GitHub üzerinden yeni sürüm kontrol ediliyor...", "Checking GitHub for updates..."));
                Task.Run(delegate
                {
                    string res = SystemExtraTools.CheckGitHubUpdate(SystemExtraTools.AppVersionTag);
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        SetStatus(res);
                        if (res.Contains("🎉"))
                        {
                            try { Process.Start(new ProcessStartInfo { FileName = "https://github.com/huseyinyalciinn/pulsewin11/releases/latest", UseShellExecute = true }); } catch { }
                        }
                    }));
                });
            };

            bool isWinter = WinterHeaderSnowOverlay.IsWinterSeason();
            topActions.Children.Add(_btnAutopilotPill);
            topActions.Children.Add(_btnAdminBadge);
            topActions.Children.Add(_btnGuide);
            topActions.Children.Add(_btnFeedback);
            topActions.Children.Add(_btnUpdateCheck);
            if (isWinter)
            {
                _btnWinterToggle = UiTheme.MakeButton("❄", UiTheme.BgCardAlt, UiTheme.AccentCyan, new Thickness(8, 6, 8, 6));
                _btnWinterToggle.FontSize = 13;
                _btnWinterToggle.Click += delegate
                {
                    if (_winterSnow == null) return;
                    _winterSnow.Toggle();
                    if (!_showcaseReadOnly)
                    {
                        StorageManager.Config.WinterSnowDisabled = !_winterSnow.Enabled;
                        StorageManager.SaveConfig();
                    }
                    UpdateWinterToggleUi();
                };
                topActions.Children.Add(_btnWinterToggle);
            }
            topActions.Children.Add(_cmbLang);
            Grid.SetColumn(topActions, 5);
            topGrid.Children.Add(topActions);

            Grid topHost = new Grid();
            topHost.Children.Add(topGrid);
            if (isWinter)
            {
                _winterSnow = new WinterHeaderSnowOverlay(26);
                _winterSnow.Enabled = !StorageManager.Config.WinterSnowDisabled;
                Panel.SetZIndex(_winterSnow, 1);
                topHost.Children.Add(_winterSnow);
                UpdateWinterToggleUi();
                SyncWinterPauseState();
            }

            topBar.Child = topHost;
            Grid.SetRow(topBar, 0);
            root.Children.Add(topBar);

            // 2. MAIN BODY: LEFT SIDEBAR + CONTENT HOST
            Grid body = new Grid();
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(245) });
            body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border sidebar = new Border
            {
                Background = UiTheme.BgSidebar,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 0, 1, 0),
                Padding = new Thickness(10, 12, 10, 12)
            };

            DockPanel sideDock = new DockPanel();
            StackPanel brandBox = new StackPanel { Margin = new Thickness(8, 0, 8, 10) };
            brandBox.Children.Add(new TextBlock
            {
                Text = "⚡ PulseWin11",
                FontSize = 17,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.AccentCyan
            });
            _lblBrandSub = new TextBlock
            {
                Text = Loc.T("Sistem & Termal Kalkan " + SystemExtraTools.AppVersionTag,
                             "System & Thermal Shield " + SystemExtraTools.AppVersionTag),
                FontSize = 11,
                Foreground = UiTheme.TextMuted
            };
            brandBox.Children.Add(_lblBrandSub);
            _btnSidebarMode = UiTheme.MakeButton(
                Loc.K("mode_simple"), UiTheme.BgCardAlt, UiTheme.AccentCyan, new Thickness(8, 5, 8, 5));
            _btnSidebarMode.Margin = new Thickness(0, 8, 0, 0);
            _btnSidebarMode.FontSize = 11.2;
            _btnSidebarMode.Click += delegate
            {
                if (_showcaseReadOnly) return;
                StorageManager.Config.ExpertSidebarMode = !StorageManager.Config.ExpertSidebarMode;
                StorageManager.SaveConfig();
                if (!StorageManager.Config.ExpertSidebarMode && !IsEssentialSimpleTab(_activeTabIndex))
                {
                    SwitchTab(0);
                }
                else
                {
                    RebuildNavLabels();
                }
            };
            brandBox.Children.Add(_btnSidebarMode);
            DockPanel.SetDock(brandBox, Dock.Top);
            sideDock.Children.Add(brandBox);

            StackPanel bottomSide = new StackPanel { Margin = new Thickness(4, 6, 4, 0) };
            _btnHideTray = UiTheme.MakeSecondaryButton(Loc.K("btn_tray"));
            _btnHideTray.Margin = new Thickness(0, 0, 0, 6);
            _btnHideTray.Click += delegate { MinimizeToTray(); };
            bottomSide.Children.Add(_btnHideTray);

            Button btnAuthorLink = UiTheme.MakeButton(
                "✦ Hüseyin Yalçın · @Huseyinyallcin",
                UiTheme.BgInput, UiTheme.AccentCyan, new Thickness(8, 6, 8, 6));
            btnAuthorLink.Margin = new Thickness(0);
            btnAuthorLink.FontSize = 11;
            btnAuthorLink.ToolTip = "Hüseyin Yalçın tarafından geliştirildi — İletişim: https://x.com/Huseyinyallcin";
            btnAuthorLink.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo { FileName = "https://x.com/Huseyinyallcin", UseShellExecute = true }); } catch { }
            };
            bottomSide.Children.Add(btnAuthorLink);

            DockPanel.SetDock(bottomSide, Dock.Bottom);
            sideDock.Children.Add(bottomSide);

            ScrollViewer navScroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel navStack = new StackPanel();
            for (int i = 0; i < 13; i++)
            {
                int idx = i;
                Button nb = UiTheme.MakeButton("", Brushes.Transparent, UiTheme.TextSecondary, new Thickness(11, 7.5, 11, 7.5));
                nb.HorizontalContentAlignment = HorizontalAlignment.Left;
                nb.BorderThickness = new Thickness(0);
                nb.Margin = new Thickness(0, 1, 0, 1);
                nb.Click += delegate { SwitchTab(idx); };
                _navButtons.Add(nb);
                navStack.Children.Add(nb);
            }
            RebuildNavLabels();
            navScroll.Content = navStack;
            sideDock.Children.Add(navScroll);
            sidebar.Child = sideDock;

            Grid.SetColumn(sidebar, 0);
            body.Children.Add(sidebar);

            _pageHost = new ContentControl
            {
                Margin = new Thickness(18, 14, 18, 14)
            };
            Grid.SetColumn(_pageHost, 1);
            body.Children.Add(_pageHost);

            Grid.SetRow(body, 1);
            root.Children.Add(body);

            // 3. FOOTER STATUS BAR
            Border footer = new Border
            {
                Background = UiTheme.BgSidebar,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(16, 7, 16, 7)
            };
            DockPanel footerDock = new DockPanel();
            _lblDevCredit = new TextBlock
            {
                Text = Loc.T("Hüseyin Yalçın tarafından geliştirildi  ·  İletişim: x.com/Huseyinyallcin",
                             "Developed by Hüseyin Yalçın  ·  Contact: x.com/Huseyinyallcin"),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.AccentCyan,
                Cursor = System.Windows.Input.Cursors.Hand,
                Margin = new Thickness(16, 0, 0, 0)
            };
            _lblDevCredit.MouseLeftButtonUp += delegate
            {
                try { Process.Start(new ProcessStartInfo { FileName = "https://x.com/Huseyinyallcin", UseShellExecute = true }); } catch { }
            };
            DockPanel.SetDock(_lblDevCredit, Dock.Right);
            footerDock.Children.Add(_lblDevCredit);

            _footerStatus = new TextBlock
            {
                Text = Loc.T("Hazır — Tüm değişiklikler yerel JSON yedeğiyle %100 geri alınabilir.",
                             "Ready — All changes are 100% reversible via local JSON snapshots."),
                FontSize = 12,
                Foreground = UiTheme.TextMuted
            };
            footerDock.Children.Add(_footerStatus);
            footer.Child = footerDock;
            Grid.SetRow(footer, 2);
            root.Children.Add(footer);

            Content = root;
        }

        private Border MakeHeaderMetricCard(int col, string title, out TextBlock titleLbl, out TextBlock mainVal, out TextBlock subVal, SolidColorBrush accent)
        {
            Border card = new Border
            {
                Background = UiTheme.BgCard,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 8, 0)
            };

            StackPanel sp = new StackPanel();
            titleLbl = new TextBlock
            {
                Text = title,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = accent
            };
            sp.Children.Add(titleLbl);

            mainVal = new TextBlock
            {
                Text = "...",
                FontSize = 13.5,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.TextPrimary,
                Margin = new Thickness(0, 2, 0, 1),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            subVal = new TextBlock
            {
                Text = "...",
                FontSize = 11,
                Foreground = UiTheme.TextMuted,
                TextTrimming = TextTrimming.CharacterEllipsis
            };

            sp.Children.Add(mainVal);
            sp.Children.Add(subVal);
            card.Child = sp;
            Grid.SetColumn(card, col);
            return card;
        }

        private static bool IsEssentialSimpleTab(int idx)
        {
            return idx == 0 || idx == 2 || idx == 3 || idx == 4 || idx == 10 || idx == 12;
        }

        private void RebuildNavLabels()
        {
            string[] labels = new string[]
            {
                Loc.K("nav_0"), Loc.K("nav_1"), Loc.K("nav_2"), Loc.K("nav_3"),
                Loc.K("nav_4"), Loc.K("nav_5"), Loc.K("nav_6"), Loc.K("nav_7"),
                Loc.K("nav_8"), Loc.K("nav_9"), Loc.K("nav_10"), Loc.K("nav_11"),
                Loc.K("nav_12")
            };

            bool simpleActive = _forceSimplePreview || (!_showcaseReadOnly && !StorageManager.Config.ExpertSidebarMode);

            for (int i = 0; i < _navButtons.Count && i < labels.Length; i++)
            {
                SolidColorBrush fg = (i == _activeTabIndex)
                    ? Brushes.White
                    : (i == 12 ? UiTheme.Amber : UiTheme.TextSecondary);
                _navButtons[i].Content = new TextBlock
                {
                    Text = labels[i],
                    FontSize = 12.4,
                    FontWeight = (i == _activeTabIndex || i == 12) ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = fg
                };
                _navButtons[i].Background = (i == _activeTabIndex) ? UiTheme.AccentPrimary : Brushes.Transparent;
                _navButtons[i].Visibility = (!simpleActive || IsEssentialSimpleTab(i)) ? Visibility.Visible : Visibility.Collapsed;
            }

            if (_btnSidebarMode != null)
            {
                _btnSidebarMode.Content = simpleActive ? Loc.K("mode_simple") : Loc.K("mode_expert");
            }
            if (_btnGuide != null) _btnGuide.Content = Loc.K("btn_guide");
            if (_btnFeedback != null) _btnFeedback.Content = Loc.K("btn_feedback");

            if (_hdrCpuTitle != null) _hdrCpuTitle.Text = Loc.K("hdr_cpu");
            if (_hdrRamTitle != null) _hdrRamTitle.Text = Loc.K("hdr_ram");
            if (_hdrNetTitle != null) _hdrNetTitle.Text = Loc.K("hdr_net");
            if (_hdrGpuTitle != null) _hdrGpuTitle.Text = Loc.K("hdr_gpu");
            if (_hdrPwrTitle != null) _hdrPwrTitle.Text = Loc.K("hdr_pwr");

            if (_btnHideTray != null) _btnHideTray.Content = Loc.K("btn_tray");
            if (_btnUpdateCheck != null) _btnUpdateCheck.Content = Loc.K("btn_update");
            if (_lblBrandSub != null)
            {
                _lblBrandSub.Text = Loc.T("Sistem & Termal Kalkan " + SystemExtraTools.AppVersionTag,
                                          "System & Thermal Shield " + SystemExtraTools.AppVersionTag);
            }
            if (_lblDevCredit != null)
            {
                _lblDevCredit.Text = Loc.T("Hüseyin Yalçın tarafından geliştirildi  ·  İletişim: x.com/Huseyinyallcin",
                                           "Developed by Hüseyin Yalçın  ·  Contact: x.com/Huseyinyallcin");
            }

            bool ap = !_showcaseReadOnly && AutopilotAndAuditEngine.AutopilotMasterEnabled;
            if (_btnAutopilotPill != null)
            {
                _btnAutopilotPill.Content = ap ? Loc.K("autopilot_on") : Loc.K("autopilot_off");
                _btnAutopilotPill.Background = ap ? UiTheme.EmeraldBg : UiTheme.BgCardAlt;
                _btnAutopilotPill.Foreground = ap ? UiTheme.Emerald : UiTheme.TextMuted;
            }

            bool isAdmin = ElevationHelper.IsAdministrator();
            if (_btnAdminBadge != null)
            {
                _btnAdminBadge.Content = isAdmin ? Loc.K("admin_yes") : Loc.K("admin_no");
            }
            UpdateWinterToggleUi();
        }

        private void UpdateWinterToggleUi()
        {
            if (_btnWinterToggle == null || _winterSnow == null) return;
            bool on = _winterSnow.Enabled;
            _btnWinterToggle.Background = on ? WinterActiveBg : UiTheme.BgCardAlt;
            _btnWinterToggle.BorderBrush = on ? UiTheme.BorderAccent : UiTheme.BorderSubtle;
            _btnWinterToggle.Foreground = on ? UiTheme.AccentCyan : UiTheme.TextMuted;
            _btnWinterToggle.Opacity = on ? 1.0 : 0.72;
            _btnWinterToggle.ToolTip = on ? Loc.K("snow_tip_on") : Loc.K("snow_tip_off");
        }

        private void SyncWinterPauseState()
        {
            if (_winterSnow == null) return;
            bool shouldPause = _isClosed || _windowInactive || _winterBusyCount > 0 || !IsVisible || WindowState == WindowState.Minimized;
            _winterSnow.Paused = shouldPause;
        }

        private void BeginWinterBusyPause()
        {
            _winterBusyCount++;
            SyncWinterPauseState();
        }

        private void EndWinterBusyPause()
        {
            if (_winterBusyCount > 0) _winterBusyCount--;
            SyncWinterPauseState();
        }

        private void SetStatus(string msg)
        {
            if (_footerStatus != null) _footerStatus.Text = "[" + DateTime.Now.ToString("HH:mm:ss") + "] " + msg;
        }

        public void OnLiveTimerTickProxy()
        {
            OnLiveTimerTick(null, null);
        }

        private void ApplySnapToHeader(HardwareSnapshot snap)
        {
            if (snap == null) return;

            _hdrCpuVal.Text = string.Format("%{0:0}  ·  {1} MHz", snap.CpuPercent, snap.CpuMhz);
            _hdrCpuSub.Text = snap.CpuName;

            _hdrRamVal.Text = string.Format("%{0}  ({1} / {2})",
                snap.RamLoadPercent, Loc.FormatBytes(snap.UsedRamBytes), Loc.FormatBytes(snap.TotalRamBytes));
            _hdrRamSub.Text = Loc.K("lbl_free") + Loc.FormatBytes(snap.AvailRamBytes) +
                              " · " + Loc.K("lbl_cached") + Loc.FormatBytes(snap.CachedRamBytes);

            _hdrNetVal.Text = string.Format("↓ {0:0} KB/s   ↑ {1:0} KB/s", snap.DownloadKbps, snap.UploadKbps);
            _hdrNetSub.Text = snap.OsSummary;

            _hdrGpuVal.Text = snap.GpuSummary;
            _hdrGpuSub.Text = snap.GpuTempC > 0
                ? (snap.GpuTempC >= 80 ? Loc.T("▲ Yüksek Sıcaklık!", "▲ High Temp!") : Loc.K("lbl_thermal_ok"))
                : Loc.T("Hibrit Grafik Aktif", "Hybrid GPU Active");

            string batTxt = snap.HasBattery
                ? (snap.IsOnBattery
                    ? string.Format(Loc.T("Pilde %{0}", "Battery {0}%"), snap.BatteryPercent)
                    : string.Format(Loc.T("AC Fişte %{0}", "AC Plugged {0}%"), snap.BatteryPercent))
                : Loc.T("Masaüstü AC", "Desktop AC");

            _hdrPwrVal.Text = snap.PowerPlanName + " · " + batTxt;
            _hdrPwrSub.Text = snap.MinCpuLockedAt100
                ? Loc.T("▲ Alt sınır %100! Fan/ısınma yapar", "▲ Min CPU 100%! Causes fan noise")
                : Loc.K("lbl_cstate_ok");
            _hdrPwrSub.Foreground = snap.MinCpuLockedAt100 ? UiTheme.Amber : UiTheme.Emerald;

            // Update System Tray Tooltip
            if (_trayIcon != null)
            {
                string stateStr = (!_showcaseReadOnly && AutopilotAndAuditEngine.AutopilotMasterEnabled)
                    ? Loc.T("AÇIK", "ON")
                    : Loc.T("KAPALI", "OFF");
                string tip = string.Format(
                    Loc.T("PulseWin11 | CPU %{0:0} | RAM %{1} | Otopilot: {2}", "PulseWin11 | CPU {0:0}% | RAM {1}% | Autopilot: {2}"),
                    snap.CpuPercent, snap.RamLoadPercent, stateStr);
                if (tip.Length > 63) tip = tip.Substring(0, 63);
                _trayIcon.Text = tip;
            }
        }

        private void OnLiveTimerTick(object sender, EventArgs e)
        {
            HardwareSnapshot snap = _hw.Sample();
            _lastSnap = snap;
            ApplySnapToHeader(snap);

            _hw.TriggerBackgroundPollIfDue(delegate
            {
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (_isClosed || _lastSnap == null) return;
                    _hw.ApplyCachedSlowTelemetry(_lastSnap);
                    ApplySnapToHeader(_lastSnap);
                }));
            });

            // Evaluate Autonomous Rules every 4 ticks (~6 seconds) on background thread
            _autopilotTickCounter++;
            if (!_showcaseReadOnly && _autopilotTickCounter % 4 == 0 && AutopilotAndAuditEngine.AutopilotMasterEnabled)
            {
                HardwareSnapshot snapCopy = snap;
                Task.Run(delegate
                {
                    List<string> fired = AutopilotAndAuditEngine.EvaluateRulesTick(snapCopy, _automationRules);
                    if (fired != null && fired.Count > 0)
                    {
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            string msg = "[Otopilot] " + fired[0];
                            SetStatus(msg);
                            ShowTrayBalloon(Loc.T("PulseWin11 Otopilot", "PulseWin11 Autopilot"), fired[0]);
                        }));
                    }
                });
            }

            // Update live RAM view widgets if Tab 2 is active
            if (_activeTabIndex == 2 && _ramBarUsed != null)
            {
                _ramBarUsed.Value = snap.RamLoadPercent;
                _ramSummaryBig.Text = string.Format(
                    Loc.T("Kullanılan: {0}  (%{1})   |   Kullanılabilir Boş: {2}",
                          "Used: {0}  ({1}%)   |   Available Free: {2}"),
                    Loc.FormatBytes(snap.UsedRamBytes), snap.RamLoadPercent, Loc.FormatBytes(snap.AvailRamBytes));
                _ramBreakdownText.Text = string.Format(
                    Loc.T("Toplam Fiziksel: {0}   ·   Bekleme Önbelleği (Standby/Cache): {1}   ·   Bugüne Kadar Kazanılan: {2}",
                          "Total Physical: {0}   ·   Standby/System Cache: {1}   ·   Lifetime Freed: {2}"),
                    Loc.FormatBytes(snap.TotalRamBytes),
                    Loc.FormatBytes(snap.CachedRamBytes),
                    Loc.FormatBytes(StorageManager.Config.TotalRamFreedBytes));

                _ramSparkline.RenderValues(_hw.RamHistory, 100);
                _cpuSparkline.RenderValues(_hw.CpuHistory, 100);
            }
        }

        public void SwitchTab(int idx)
        {
            _activeTabIndex = idx;
            RebuildNavLabels();

            switch (idx)
            {
                case 0: _pageHost.Content = BuildSelfAuditTab(); break;
                case 1: _pageHost.Content = BuildAutopilotRulesTab(); break;
                case 2: _pageHost.Content = BuildRamTab(); break;
                case 3: _pageHost.Content = BuildPowerTab(); break;
                case 4: _pageHost.Content = BuildOptimizerTab(); break;
                case 5: _pageHost.Content = BuildDebloatTab(); break;
                case 6: _pageHost.Content = BuildProcessesTab(true); break;
                case 7: _pageHost.Content = BuildProcessesTab(false); break;
                case 8: _pageHost.Content = BuildStartupTab(); break;
                case 9: _pageHost.Content = BuildServicesTab(); break;
                case 10: _pageHost.Content = BuildDiskTab(); break;
                case 11: _pageHost.Content = BuildSecurityAndRepairTab(); break;
                case 12: _pageHost.Content = BuildPlansAndTechnicianTab(); break;
            }
        }

        // =========================================================================
        // TAB 0: SELF-AUDIT & 0-100 SYSTEM HEALTH DASHBOARD
        // =========================================================================
        private UIElement BuildSelfAuditTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            if (_guideVisible)
            {
                sp.Children.Add(BuildWelcomeGuideCard());
            }

            Border heroCard = UiTheme.MakeCard(new Thickness(20), new Thickness(0, 0, 0, 12));
            Grid heroGrid = new Grid();
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(195) });
            heroGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border scoreBadge = new Border
            {
                Background = UiTheme.BgInput,
                BorderBrush = UiTheme.AccentCyan,
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 18, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            StackPanel scoreSp = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center };
            TextBlock lblScoreNum = new TextBlock
            {
                Text = _cachedHealthReport != null ? (_cachedHealthReport.OverallScore + " / 100") : "...",
                FontSize = 28,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.AccentCyan,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            TextBlock lblGrade = new TextBlock
            {
                Text = _cachedHealthReport != null
                    ? (Loc.T("Derece: ", "Grade: ") + _cachedHealthReport.Grade)
                    : Loc.T("Denetleniyor...", "Auditing..."),
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.Emerald,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            };
            scoreSp.Children.Add(lblScoreNum);
            scoreSp.Children.Add(lblGrade);
            scoreBadge.Child = scoreSp;
            Grid.SetColumn(scoreBadge, 0);
            heroGrid.Children.Add(scoreBadge);

            StackPanel rightHero = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            rightHero.Children.Add(UiTheme.MakeTitle(Loc.K("hero_hook_title"), 18));
            rightHero.Children.Add(new TextBlock
            {
                Text = Loc.K("hero_hook_sub"),
                Foreground = UiTheme.TextSecondary,
                FontSize = 12.8,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 12)
            });

            WrapPanel heroBtns = new WrapPanel();
            Button btnAutoHeal = UiTheme.MakePrimaryButton(Loc.K("btn_autoheal"));
            Button btnReAudit = UiTheme.MakeSecondaryButton(Loc.K("btn_reaudit"));
            Button btnHtmlRep = UiTheme.MakeSecondaryButton(Loc.K("btn_html"));
            Button btnShareCard = UiTheme.MakeSecondaryButton(Loc.K("btn_share"));
            btnAutoHeal.Margin = new Thickness(0, 0, 8, 6);
            btnReAudit.Margin = new Thickness(0, 0, 8, 6);
            btnHtmlRep.Margin = new Thickness(0, 0, 8, 6);
            btnShareCard.Margin = new Thickness(0, 0, 0, 6);
            heroBtns.Children.Add(btnAutoHeal);
            heroBtns.Children.Add(btnReAudit);
            heroBtns.Children.Add(btnHtmlRep);
            heroBtns.Children.Add(btnShareCard);
            rightHero.Children.Add(heroBtns);

            TextBlock lblCoachTip = new TextBlock
            {
                Text = Loc.T("💡 İpucu: Sisteminiz taranıyor — hiçbir ayar siz onaylamadan değiştirilmez.",
                             "💡 Tip: Auditing your PC — nothing is changed without your confirmation."),
                Foreground = UiTheme.Emerald,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 0)
            };
            rightHero.Children.Add(lblCoachTip);

            Grid.SetColumn(rightHero, 1);
            heroGrid.Children.Add(rightHero);
            heroCard.Child = heroGrid;
            sp.Children.Add(heroCard);

            // 5 Pillar Mini Score Cards
            UniformGrid pillars = new UniformGrid { Columns = 5, Margin = new Thickness(0, 0, 0, 12) };
            TextBlock pMem, pThm, pDsk, pSec, pOpt;
            pillars.Children.Add(MakePillarCard(Loc.K("pil_mem"), out pMem, UiTheme.Emerald));
            pillars.Children.Add(MakePillarCard(Loc.K("pil_thm"), out pThm, UiTheme.AccentCyan));
            pillars.Children.Add(MakePillarCard(Loc.K("pil_dsk"), out pDsk, UiTheme.Amber));
            pillars.Children.Add(MakePillarCard(Loc.K("pil_sec"), out pSec, UiTheme.AccentHover));
            pillars.Children.Add(MakePillarCard(Loc.K("pil_opt"), out pOpt, UiTheme.Emerald));
            sp.Children.Add(pillars);

            // Detected Findings & Actionable Fixes Grid
            Border issuesCard = UiTheme.MakeCard(new Thickness(15), new Thickness(0, 0, 0, 12));
            StackPanel isp = new StackPanel();
            isp.Children.Add(UiTheme.MakeTitle(Loc.T("🔍 Öz-Denetim Bulguları ve Akıllı Öneriler", "🔍 Self-Audit Findings & Smart Recommendations"), 15));
            DataGrid dgIssues = UiTheme.MakeModernGrid();
            dgIssues.Height = 200;
            dgIssues.Margin = new Thickness(0, 8, 0, 0);
            UiTheme.AddTextColumn(dgIssues, Loc.T("Alan", "Pillar"), "Pillar", 130, false);
            UiTheme.AddTextColumn(dgIssues, Loc.T("Önem", "Severity"), "Severity", 90, false);
            UiTheme.AddTextColumn(dgIssues, Loc.T("Tespit Edilen Durum", "Detected Issue"), "Title", 1.3, true);
            UiTheme.AddTextColumn(dgIssues, Loc.T("Önerilen Çözüm", "Recommended Action"), "Recommendation", 1.6, true);
            isp.Children.Add(dgIssues);
            issuesCard.Child = isp;
            sp.Children.Add(issuesCard);

            // Recent Autonomous & Manual Audit History Log
            Border logCard = UiTheme.MakeCard(new Thickness(15), new Thickness(0));
            StackPanel lsp = new StackPanel();
            lsp.Children.Add(UiTheme.MakeTitle(Loc.T("📜 Son Otonom Otopilot & Denetim Günlüğü", "📜 Recent Autonomous Autopilot & Audit Log"), 14.5));
            DataGrid dgLog = UiTheme.MakeModernGrid();
            dgLog.Height = 165;
            dgLog.Margin = new Thickness(0, 8, 0, 0);
            UiTheme.AddTextColumn(dgLog, Loc.T("Zaman", "Timestamp"), "Timestamp", 150, false);
            UiTheme.AddTextColumn(dgLog, Loc.T("Kaynak", "Source"), "Source", 105, false);
            UiTheme.AddTextColumn(dgLog, Loc.T("İşlem / Kural", "Action / Rule"), "ActionTitle", 1.2, true);
            UiTheme.AddTextColumn(dgLog, Loc.T("Sonuç", "Outcome"), "ResultSummary", 1.5, true);
            dgLog.ItemsSource = AutopilotAndAuditEngine.LoadAuditLog();
            lsp.Children.Add(dgLog);
            logCard.Child = lsp;
            sp.Children.Add(logCard);

            Action applyReportToUi = delegate
            {
                if (_cachedHealthReport == null) return;
                lblScoreNum.Text = _cachedHealthReport.OverallScore + " / 100";
                lblGrade.Text = Loc.K("lbl_grade") + _cachedHealthReport.Grade;
                pMem.Text = _cachedHealthReport.MemoryScore + " / 100";
                pThm.Text = _cachedHealthReport.ThermalPowerScore + " / 100";
                pDsk.Text = _cachedHealthReport.DiskScore + " / 100";
                pSec.Text = _cachedHealthReport.SecurityScore + " / 100";
                pOpt.Text = _cachedHealthReport.StartupTweakScore + " / 100";
                dgIssues.ItemsSource = _cachedHealthReport.Issues;
                dgLog.ItemsSource = AutopilotAndAuditEngine.LoadAuditLog();
                lblCoachTip.Text = _cachedHealthReport.OverallScore >= 85
                    ? Loc.T("🟢 Durum Harika: Bilgisayarınız dengeli çalışıyor. Yalnızca RAM veya fan yükseldiğinde tek tıkla rahatlatabilirsiniz.",
                            "🟢 Looking Great: Your PC is running smoothly. Just click Boost whenever RAM or fan noise rises.")
                    : Loc.T("💡 Ne Yapmalıyım? Birkaç güvenli iyileştirme fırsatı bulundu — tek tıkla rahatlatabilir veya soldan tek tek inceleyebilirsiniz.",
                            "💡 What should I do? A few safe improvements are ready — click Boost Now or inspect tabs on the left.");
            };

            Action runAuditAsync = delegate
            {
                SetStatus(Loc.T("Kendi kendine kapsamlı sistem ve güvenlik denetimi yapılıyor...", "Running comprehensive system & security self-audit..."));
                HardwareSnapshot snapNow = _lastSnap != null ? _lastSnap : _hw.Sample();
                BeginWinterBusyPause();
                Task.Run(delegate
                {
                    try
                    {
                        SystemHealthReport rep = AutopilotAndAuditEngine.RunComprehensiveSelfAudit(snapNow);
                        _cachedHealthReport = rep;
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            applyReportToUi();
                            SetStatus(string.Format(Loc.T("✓ Öz-Denetim tamamlandı — Sistem Sağlık Skoru: {0}/100 ({1})",
                                                          "✓ Self-Audit complete — System Health Score: {0}/100 ({1})"), rep.OverallScore, rep.Grade));
                        }));
                    }
                    finally
                    {
                        Dispatcher.BeginInvoke(new Action(EndWinterBusyPause));
                    }
                });
            };

            btnReAudit.Click += delegate { runAuditAsync(); };
            btnAutoHeal.Click += delegate
            {
                if (!ConfirmAutoHeal()) return;
                SetStatus(Loc.T("✨ Otonom iyileştirme (RAM + Termal + Önbellek + Önerilen Ayarlar) uygulanıyor...",
                                "✨ Running 1-Click Autonomous Self-Heal..."));
                BeginWinterBusyPause();
                Task.Run(delegate
                {
                    try
                    {
                        string summary = AutopilotAndAuditEngine.RunOneClickAutoHeal();
                        HardwareSnapshot fresh = _hw.Sample();
                        _cachedHealthReport = AutopilotAndAuditEngine.RunComprehensiveSelfAudit(fresh);
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            applyReportToUi();
                            SetStatus("✓ Auto-Heal: " + summary);
                        }));
                    }
                    finally
                    {
                        Dispatcher.BeginInvoke(new Action(EndWinterBusyPause));
                    }
                });
            };

            btnHtmlRep.Click += delegate
            {
                if (_cachedHealthReport == null) return;
                string htmlPath = AutopilotAndAuditEngine.ExportHtmlHealthReport(_cachedHealthReport, _lastSnap != null ? _lastSnap : _hw.Sample());
                SetStatus(Loc.T("✓ HTML Denetim Raporu kaydedildi: ", "✓ HTML Report exported: ") + htmlPath);
                try { Process.Start(htmlPath); } catch { }
            };

            btnShareCard.Click += delegate
            {
                if (_cachedHealthReport == null) return;
                string cardPath = ExportShareableScorePng(_cachedHealthReport, _lastSnap != null ? _lastSnap : _hw.Sample());
                SetStatus(Loc.T("✓ Paylaşılabilir Skor Kartı oluşturuldu: ", "✓ Shareable Score Card saved: ") + cardPath);
                try { Process.Start(CommandRunner.ResolveToolPath("explorer.exe"), "/select,\"" + cardPath + "\""); } catch { }
            };

            if (_cachedHealthReport != null) applyReportToUi();
            else runAuditAsync();

            sv.Content = sp;
            return sv;
        }

        private Border MakePillarCard(string title, out TextBlock valLabel, SolidColorBrush accent)
        {
            Border b = UiTheme.MakeCard(new Thickness(12, 10, 12, 10), new Thickness(0, 0, 8, 0));
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 10.5,
                FontWeight = FontWeights.Bold,
                Foreground = accent
            });
            valLabel = new TextBlock
            {
                Text = "-- / 100",
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.TextPrimary,
                Margin = new Thickness(0, 4, 0, 0)
            };
            sp.Children.Add(valLabel);
            b.Child = sp;
            return b;
        }

        private Border BuildWelcomeGuideCard()
        {
            Border card = UiTheme.MakeCard(new Thickness(16), new Thickness(0, 0, 0, 12));
            card.Background = UiTheme.BgCardAlt;
            card.BorderBrush = UiTheme.AccentCyan;
            card.BorderThickness = new Thickness(1.5);

            StackPanel gsp = new StackPanel();
            DockPanel topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            string dots = _guideStep == 1 ? "● ○ ○" : (_guideStep == 2 ? "○ ● ○" : "○ ○ ●");
            Border stepPill = UiTheme.MakePillBadge(
                string.Format(Loc.T("Başlangıç Rehberi · Adım {0}/3  {1}", "Quick Guide · Step {0}/3  {1}"), _guideStep, dots),
                UiTheme.BgInput, UiTheme.AccentCyan);
            Button btnCloseGuide = UiTheme.MakeSecondaryButton(Loc.T("✕ Kapat", "✕ Skip"));
            btnCloseGuide.Padding = new Thickness(8, 3, 8, 3);
            btnCloseGuide.Margin = new Thickness(0);
            btnCloseGuide.Click += delegate
            {
                _guideVisible = false;
                if (!_showcaseReadOnly)
                {
                    StorageManager.Config.GuideSeen = true;
                    StorageManager.SaveConfig();
                }
                SwitchTab(0);
            };
            DockPanel.SetDock(btnCloseGuide, Dock.Right);
            topRow.Children.Add(btnCloseGuide);
            topRow.Children.Add(stepPill);
            gsp.Children.Add(topRow);

            string title = _guideStep == 1
                ? Loc.T("👋 Hoş Geldiniz! Tek Bakışta Bilgisayarınızın Sağlığı", "👋 Welcome! Your PC Health at a Glance")
                : (_guideStep == 2
                    ? Loc.T("✨ Tek Tıkla Güvenli Rahatlatma (%100 Geri Alınabilir)", "✨ Safe 1-Click Boost (100% Reversible)")
                    : Loc.T("🎯 Sade Görünüm & 1-Tık Geri Bildirim", "🎯 Simple Mode & 1-Click Feedback"));

            string body = _guideStep == 1
                ? Loc.T("Karmaşık ayarlarda kaybolmayın. Aşağıdaki 0-100 Sağlık Skoru RAM, fan/ısınma, disk ve güvenlik durumunu tek bakışta özetler; siz onaylamadan hiçbir şeyi değiştirmez.",
                        "No confusing menus. The 0-100 Health Score below summarizes RAM, cooling, disk, and security at a glance — nothing changes until you confirm.")
                : (_guideStep == 2
                    ? Loc.T("Mavi 'Bilgisayarımı Şimdi Rahatlat' düğmesi arka plan RAM yükünü ve geçici çöpleri temizler. Her ayar JSON olarak yedeklenir; Defender ve Güncellemelere asla dokunulmaz.",
                            "The blue 'Boost & Fix My PC Now' button trims background RAM and temp caches. Every tweak is backed up to JSON; Defender and Windows Update stay untouched.")
                    : Loc.T("Solda kafa karıştırmaması için en temel 6 araç açıktır; isterseniz tek tıkla 'Tüm Araçlar (13)' görünümüne geçebilirsiniz. Öneri/hata için üstteki '💬 Geri Bildirim' düğmesi her zaman yanınızda!",
                            "Only the 6 essential tools are shown on the left for clarity — toggle 'All Tools (13)' anytime. Use '💬 Feedback' at the top to reach us without any login or GitHub account!"));

            gsp.Children.Add(UiTheme.MakeTitle(title, 15));
            gsp.Children.Add(new TextBlock
            {
                Text = body,
                Foreground = UiTheme.TextSecondary,
                FontSize = 12.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 4, 0, 10)
            });

            WrapPanel nav = new WrapPanel();
            if (_guideStep > 1)
            {
                Button btnPrev = UiTheme.MakeSecondaryButton(Loc.T("← Geri", "← Back"));
                btnPrev.Click += delegate { _guideStep--; SwitchTab(0); };
                nav.Children.Add(btnPrev);
            }
            Button btnNext = UiTheme.MakePrimaryButton(
                _guideStep < 3 ? Loc.T("İleri →", "Next →") : Loc.T("✓ Anladım, Başlayalım!", "✓ Got it, Let's Start!"));
            btnNext.Click += delegate
            {
                if (_guideStep < 3)
                {
                    _guideStep++;
                    SwitchTab(0);
                }
                else
                {
                    _guideVisible = false;
                    if (!_showcaseReadOnly)
                    {
                        StorageManager.Config.GuideSeen = true;
                        StorageManager.SaveConfig();
                    }
                    SwitchTab(0);
                }
            };
            nav.Children.Add(btnNext);
            gsp.Children.Add(nav);
            card.Child = gsp;
            return card;
        }

        internal Border BuildFeedbackPanel(Action onClose)
        {
            Border panel = UiTheme.MakeCard(new Thickness(18), new Thickness(0));
            panel.Background = UiTheme.BgWindow;
            panel.BorderBrush = UiTheme.AccentCyan;
            panel.BorderThickness = new Thickness(1.5);

            StackPanel sp = new StackPanel();
            sp.Children.Add(UiTheme.MakeTitle(
                Loc.T("💬 Bize Yazın — Üyelik veya GitHub Gerekmez", "💬 Send Feedback — No Login or GitHub Needed"), 16));
            sp.Children.Add(UiTheme.MakeMuted(
                Loc.T("Neyi daha sade, keyifli veya faydalı yapalım? Mesajınız doğrudan Hüseyin Yalçın ekibine ulaşır.",
                      "How can we make PulseWin11 simpler or more helpful? Your note goes straight to our team."), 12));

            ComboBox cmbCat = new ComboBox { Height = 30, Margin = new Thickness(0, 10, 0, 8), FontSize = 12.5 };
            cmbCat.Items.Add(Loc.T("💡 Öneri / Yeni Fikir", "💡 Suggestion / Idea"));
            cmbCat.Items.Add(Loc.T("🐞 Hata / Sorun Bildir", "🐞 Report a Bug"));
            cmbCat.Items.Add(Loc.T("❤️ Yorum / Teşekkür", "❤️ Compliment / Note"));
            cmbCat.SelectedIndex = 0;
            sp.Children.Add(cmbCat);

            TextBox txtMsg = new TextBox
            {
                Height = 105,
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Background = UiTheme.BgInput,
                Foreground = UiTheme.TextPrimary,
                CaretBrush = UiTheme.AccentCyan,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8),
                FontSize = 12.5,
                MaxLength = 1200,
                ToolTip = Loc.T("Mesajınızı buraya yazın...", "Write your message here...")
            };
            sp.Children.Add(txtMsg);

            TextBox txtContact = UiTheme.MakeSearchBox(Loc.T("İsteğe bağlı e-posta (yanıt isterseniz)", "Optional email (if you want a reply)"));
            txtContact.Width = double.NaN;
            txtContact.Margin = new Thickness(0, 8, 0, 8);
            sp.Children.Add(txtContact);

            CheckBox chkDiag = UiTheme.MakeCheckBox(
                Loc.T("Sadece Windows ve uygulama sürümünü ekle (kişisel veri gönderilmez)",
                      "Include only Windows & app version (no personal data sent)"), true);
            chkDiag.Margin = new Thickness(0, 0, 0, 10);
            sp.Children.Add(chkDiag);

            TextBlock lblRes = UiTheme.MakeMuted("", 12);
            lblRes.Foreground = UiTheme.Emerald;
            lblRes.Margin = new Thickness(0, 0, 0, 8);
            sp.Children.Add(lblRes);

            WrapPanel btns = new WrapPanel();
            Button btnSend = UiTheme.MakePrimaryButton(Loc.T("📨 Gönder", "📨 Send Feedback"));
            Button btnCancel = UiTheme.MakeSecondaryButton(Loc.T("Kapat", "Close"));
            btnCancel.Click += delegate { if (onClose != null) onClose(); };
            btnSend.Click += delegate
            {
                string catCode = cmbCat.SelectedIndex == 1 ? "bug" : (cmbCat.SelectedIndex == 2 ? "praise" : "suggestion");
                string msgText = txtMsg.Text;
                string contactText = txtContact.Text;
                bool incDiag = chkDiag.IsChecked == true;
                string osSum = _lastSnap != null ? _lastSnap.OsSummary : "";
                string screen = "pulsewin11_tab_" + _activeTabIndex;
                btnSend.IsEnabled = false;
                lblRes.Foreground = UiTheme.AccentCyan;
                lblRes.Text = Loc.T("Gönderiliyor...", "Sending...");
                Task.Run(delegate
                {
                    string outMsg;
                    bool ok = FeedbackClient.SendFeedback(screen, catCode, msgText, contactText, incDiag, osSum, out outMsg);
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        btnSend.IsEnabled = true;
                        lblRes.Foreground = ok ? UiTheme.Emerald : UiTheme.Rose;
                        lblRes.Text = outMsg;
                        if (ok) { txtMsg.Text = ""; SetStatus(outMsg); }
                    }));
                });
            };
            btns.Children.Add(btnSend);
            btns.Children.Add(btnCancel);
            sp.Children.Add(btns);

            panel.Child = sp;
            return panel;
        }

        private void ShowFeedbackDialog()
        {
            Window dlg = new Window
            {
                Title = Loc.T("PulseWin11 — Geri Bildirim", "PulseWin11 — Feedback"),
                Width = 510,
                Height = 420,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                Background = UiTheme.BgWindow,
                Foreground = UiTheme.TextPrimary,
                FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight
            };
            dlg.Content = BuildFeedbackPanel(delegate { dlg.Close(); });
            dlg.ShowDialog();
        }

        internal void EnableUxGuidePreviewMode(string langOverride)
        {
            _showcaseReadOnly = true;
            _forceSimplePreview = true;
            _guideVisible = true;
            _guideStep = 1;
            if (!string.IsNullOrEmpty(langOverride)) Loc.SetLanguage(langOverride);
            RebuildNavLabels();
            SwitchTab(0);
        }

        // =========================================================================
        // TAB 1: AUTOPILOT, PROGRAMMABLE IF->THEN RULES, PRESETS & CLI
        // =========================================================================
        private UIElement BuildAutopilotRulesTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            // 1. Autopilot Master Controls & Preset Profiles
            Border topCard = UiTheme.MakeCard(new Thickness(16), new Thickness(0, 0, 0, 12));
            StackPanel tsp = new StackPanel();

            DockPanel hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            StackPanel rightExport = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnExportJson = UiTheme.MakeSecondaryButton(Loc.T("📤 Profili Dışa Aktar (.json)", "📤 Export Profile (.json)"));
            Button btnImportJson = UiTheme.MakeSecondaryButton(Loc.T("📥 Profil İçe Aktar (.json)", "📥 Import Profile (.json)"));
            rightExport.Children.Add(btnExportJson);
            rightExport.Children.Add(btnImportJson);
            DockPanel.SetDock(rightExport, Dock.Right);
            hdr.Children.Add(rightExport);
            hdr.Children.Add(UiTheme.MakeTitle(Loc.T("⚙ Otonom Otopilot, Hazır Profiller & Programlanabilir Kurallar", "⚙ Autonomous Autopilot, Smart Presets & Programmable Rules"), 16.5));
            tsp.Children.Add(hdr);

            StackPanel togglesRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 12) };
            CheckBox chkMaster = UiTheme.MakeCheckBox(
                Loc.T("Otonom Otopilot Motoru Aktif (Kuralları arka planda otomatik çalıştır)", "Enable Autonomous Autopilot Engine (Evaluate rules automatically)"),
                AutopilotAndAuditEngine.AutopilotMasterEnabled);
            CheckBox chkStartup = UiTheme.MakeCheckBox(
                Loc.T("Windows açılışında Sistem Tepsisinde (--tray) otonom başlat", "Start automatically in Windows System Tray (--tray) at login"),
                AutopilotAndAuditEngine.IsAutostartEnabled());

            chkMaster.Click += delegate
            {
                if (_showcaseReadOnly) return;
                AutopilotAndAuditEngine.AutopilotMasterEnabled = (chkMaster.IsChecked == true);
                RebuildNavLabels();
            };
            chkStartup.Click += delegate
            {
                AutopilotAndAuditEngine.SetAutostart(chkStartup.IsChecked == true);
                SetStatus(chkStartup.IsChecked == true
                    ? Loc.T("✓ PulseWin11 başlangıçta sistem tepsisinde otonom çalışacak şekilde ayarlandı.", "✓ Enabled Windows login autostart in tray mode.")
                    : Loc.T("Başlangıçta otomatik çalışma kapatıldı.", "Disabled Windows login autostart."));
            };
            togglesRow.Children.Add(chkMaster);
            togglesRow.Children.Add(chkStartup);
            tsp.Children.Add(togglesRow);

            // 4 One-Click Preset Buttons
            WrapPanel presetRow = new WrapPanel();
            presetRow.Children.Add(MakePresetProfileBtn(Loc.T("🛡 Tam Otonom Kalkan (Önerilen)", "🛡 Autonomous Shield (Recommended)"), "autonomous_shield"));
            presetRow.Children.Add(MakePresetProfileBtn(Loc.T("🎮 Oyuncu / E-Spor Profili", "🎮 Gamer / Esports Profile"), "gaming"));
            presetRow.Children.Add(MakePresetProfileBtn(Loc.T("🔋 Laptop Sessizlik & Pil Profili", "🔋 Laptop Silent & Battery"), "laptop_silent"));
            presetRow.Children.Add(MakePresetProfileBtn(Loc.T("💻 Geliştirici / Çoklu Görev", "💻 Developer Workstation"), "developer"));
            tsp.Children.Add(presetRow);
            topCard.Child = tsp;
            sp.Children.Add(topCard);

            // 2. Programmable Rules DataGrid
            Border rulesCard = UiTheme.MakeCard(new Thickness(16), new Thickness(0, 0, 0, 12));
            StackPanel rsp = new StackPanel();
            rsp.Children.Add(UiTheme.MakeTitle(Loc.T("📋 Aktif Otonom Kurallar (Eğer [Koşul] -> O Zaman [Eylem])", "📋 Active Programmable Rules (If [Condition] -> Then [Action])"), 15));

            DataGrid dgRules = UiTheme.MakeModernGrid();
            dgRules.Height = 245;
            dgRules.Margin = new Thickness(0, 8, 0, 12);
            dgRules.Columns.Add(new DataGridCheckBoxColumn { Header = Loc.T("Aktif", "On"), Binding = new Binding("Enabled"), Width = 55 });
            UiTheme.AddTextColumn(dgRules, Loc.T("Programlanan Kural", "Programmed Rule"), "DisplayName", 1.9, true);
            UiTheme.AddTextColumn(dgRules, Loc.T("Eşik / Süre", "Threshold"), "Threshold", 85, false);
            UiTheme.AddTextColumn(dgRules, Loc.T("İzlenen Uygulamalar", "Watched Apps"), "ProcessWatchList", 1.2, true);
            UiTheme.AddTextColumn(dgRules, Loc.T("Son Tetiklenme", "Last Fired"), "LastTriggered", 105, false);
            UiTheme.AddTextColumn(dgRules, Loc.T("Sayaç", "Runs"), "TriggerCount", 65, false);
            dgRules.ItemsSource = _automationRules;
            rsp.Children.Add(dgRules);

            // Custom Rule Builder Bar
            Border builderBar = new Border
            {
                Background = UiTheme.BgInput,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10, 12, 10)
            };
            WrapPanel bWrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
            bWrap.Children.Add(new TextBlock
            {
                Text = Loc.T("➕ Yeni Kural Ekle:  Eğer ", "➕ Add Rule:  If "),
                Foreground = UiTheme.AccentCyan,
                FontWeight = FontWeights.SemiBold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });

            ComboBox cmbTrig = new ComboBox { Width = 195, Height = 30, Margin = new Thickness(0, 0, 8, 0) };
            cmbTrig.Items.Add("RamAbove");
            cmbTrig.Items.Add("ProcessRunning");
            cmbTrig.Items.Add("PeriodicMinutes");
            cmbTrig.Items.Add("DiskFreeBelowGb");
            cmbTrig.Items.Add("OnBattery");
            cmbTrig.SelectedIndex = 0;

            TextBox txtParam = UiTheme.MakeSearchBox(Loc.T("Eşik (örn: 85) veya süreç (örn: chrome,cs2)", "Threshold (e.g. 85) or process (e.g. cs2)"));
            txtParam.Width = 155;
            txtParam.Text = "85";

            ComboBox cmbAct = new ComboBox { Width = 195, Height = 30, Margin = new Thickness(0, 0, 8, 0) };
            cmbAct.Items.Add("SmartRamClean");
            cmbAct.Items.Add("PowerMaxGaming");
            cmbAct.Items.Add("PowerSilent");
            cmbAct.Items.Add("PowerCoolPerf");
            cmbAct.Items.Add("CleanTempJunk");
            cmbAct.Items.Add("RunSelfAudit");
            cmbAct.SelectedIndex = 0;

            Button btnAddRule = UiTheme.MakePrimaryButton(Loc.T("Kuralı Kaydet", "Add & Save Rule"));
            Button btnSaveEdits = UiTheme.MakeSecondaryButton(Loc.T("Tablo Değişikliklerini Kaydet", "Save Table Toggles"));

            btnAddRule.Click += delegate
            {
                string trig = Convert.ToString(cmbTrig.SelectedItem);
                string act = Convert.ToString(cmbAct.SelectedItem);
                int th = 85;
                int.TryParse(txtParam.Text.Trim(), out th);
                string procList = trig == "ProcessRunning" ? txtParam.Text.Trim() : "";

                string desc = string.Format("{0} ({1}) -> {2}", trig, txtParam.Text.Trim(), act);
                _automationRules.Add(new AutomationRule
                {
                    Id = "custom_" + Guid.NewGuid().ToString("N").Substring(0, 6),
                    Enabled = true,
                    NameTr = "Özel Kural: " + desc,
                    NameEn = "Custom Rule: " + desc,
                    TriggerType = trig,
                    Threshold = th,
                    ProcessWatchList = procList,
                    ActionType = act,
                    CooldownSeconds = 90,
                    LastTriggered = "-",
                    TriggerCount = 0
                });
                AutopilotAndAuditEngine.SaveRules(_automationRules);
                dgRules.ItemsSource = null;
                dgRules.ItemsSource = _automationRules;
                SetStatus(Loc.T("✓ Yeni otonom kural eklendi ve etkinleştirildi.", "✓ Custom automation rule saved & activated."));
            };

            btnSaveEdits.Click += delegate
            {
                AutopilotAndAuditEngine.SaveRules(_automationRules);
                SetStatus(Loc.T("✓ Otopilot kural tablosu kaydedildi.", "✓ Automation rules saved."));
            };

            bWrap.Children.Add(cmbTrig);
            bWrap.Children.Add(txtParam);
            bWrap.Children.Add(cmbAct);
            bWrap.Children.Add(btnAddRule);
            bWrap.Children.Add(btnSaveEdits);
            builderBar.Child = bWrap;
            rsp.Children.Add(builderBar);
            rulesCard.Child = rsp;
            sp.Children.Add(rulesCard);

            // 3. Headless CLI & Task Scheduler Reference Card
            Border cliCard = UiTheme.MakeCard(new Thickness(15), new Thickness(0));
            StackPanel clisp = new StackPanel();
            clisp.Children.Add(UiTheme.MakeTitle(Loc.T("💻 Komut Satırı (CLI) & Betik / Görev Zamanlayıcı Otomasyonu", "💻 Headless CLI & Script / Task Scheduler Automation"), 14.5));
            clisp.Children.Add(new TextBlock
            {
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                Foreground = UiTheme.AccentCyan,
                Margin = new Thickness(0, 6, 0, 0),
                Text = Loc.K("cli_ref_block")
            });
            cliCard.Child = clisp;
            sp.Children.Add(cliCard);

            btnExportJson.Click += delegate
            {
                SaveFileDialog sfd = new SaveFileDialog
                {
                    Filter = "JSON Profile (*.json)|*.json",
                    FileName = "PulseWin11_Profile.json"
                };
                if (sfd.ShowDialog() == true)
                {
                    AutopilotAndAuditEngine.ExportProfileToFile(sfd.FileName, "CustomProfile", _automationRules);
                    SetStatus(Loc.T("✓ Profil dışa aktarıldı: ", "✓ Profile exported: ") + sfd.FileName);
                }
            };

            btnImportJson.Click += delegate
            {
                OpenFileDialog ofd = new OpenFileDialog { Filter = "JSON Profile (*.json)|*.json" };
                if (ofd.ShowDialog() == true)
                {
                    if (!Confirm(
                        Loc.T("Profil İçe Aktar", "Import Profile"),
                        Loc.T("Bu profil otopilot kurallarınızı değiştirir, otopilotu açıp kapatabilir ve içinde listelenen ayarları kayıt defterine uygular (yedeklenir).\n\nYalnızca güvendiğiniz bir kaynaktan gelen profilleri içe aktarın. Devam edilsin mi?",
                              "This profile replaces your autopilot rules, can switch autopilot on or off, and applies the tweaks it lists to the registry (backed up).\n\nOnly import profiles from a source you trust. Continue?")))
                    {
                        return;
                    }
                    ExportedProfileBundle b = AutopilotAndAuditEngine.ImportProfileFromFile(ofd.FileName);
                    if (b != null && b.Rules != null) _automationRules = b.Rules;
                    SwitchTab(1);
                    SetStatus(Loc.T("✓ Profil başarıyla yüklendi ve uygulandı!", "✓ Profile imported & applied!"));
                }
            };

            sv.Content = sp;
            return sv;
        }

        private Button MakePresetProfileBtn(string label, string presetKey)
        {
            Button b = UiTheme.MakeSecondaryButton(label);
            b.Margin = new Thickness(0, 0, 8, 6);
            b.Click += delegate
            {
                _automationRules = AutopilotAndAuditEngine.BuildPresetRules(presetKey);
                AutopilotAndAuditEngine.SaveRules(_automationRules);
                if (presetKey == "gaming") PowerPlanEngine.ApplyPreset(PowerProfilePreset.MaxGamingSafeIdle);
                else if (presetKey == "laptop_silent") PowerPlanEngine.ApplyPreset(PowerProfilePreset.SilentEco);
                else if (presetKey == "developer") PowerPlanEngine.ApplyPreset(PowerProfilePreset.CoolPerformance);
                else PowerPlanEngine.ApplyPreset(PowerProfilePreset.SmartBalanced);

                SwitchTab(1);
                SetStatus(Loc.T("✓ Hazır profil ve otonom kurallar yüklendi: ", "✓ Loaded preset profile & rules: ") + label);
            };
            return b;
        }

        // =========================================================================
        // TAB 2: SMART RAM GUARD
        // =========================================================================
        private UIElement BuildRamTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            Border topCard = UiTheme.MakeCard(new Thickness(18), new Thickness(0, 0, 0, 12));
            StackPanel tc = new StackPanel();

            DockPanel hdr = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            _ramSummaryBig = UiTheme.MakeTitle(Loc.T("Bellek durumu ölçülüyor...", "Measuring memory..."), 17);
            Button btnCleanNow = UiTheme.MakePrimaryButton(Loc.T("⚡ Akıllı RAM Temizle (Ön Plan Korumalı)", "⚡ Smart RAM Clean (Foreground-Safe)"));
            btnCleanNow.Click += delegate { TriggerSmartRamClean(); };
            DockPanel.SetDock(btnCleanNow, Dock.Right);
            hdr.Children.Add(btnCleanNow);
            hdr.Children.Add(_ramSummaryBig);
            tc.Children.Add(hdr);

            _ramBarUsed = new ProgressBar
            {
                Minimum = 0,
                Maximum = 100,
                Height = 16,
                Foreground = UiTheme.AccentCyan,
                Background = UiTheme.BgInput,
                BorderBrush = UiTheme.BorderSubtle,
                Margin = new Thickness(0, 4, 0, 8)
            };
            tc.Children.Add(_ramBarUsed);

            _ramBreakdownText = UiTheme.MakeMuted("", 12.5);
            tc.Children.Add(_ramBreakdownText);

            _ramLastCleanBox = new TextBlock
            {
                Text = Loc.T("💡 Ön Plan Koruması: Aktif kullandığınız pencereyi ve ses/görüntü motorlarını (audiodg/dwm) koruyarak takılma (page-fault lag) yaratmadan önbellek ve arka plan belleğini boşaltır.",
                             "💡 Foreground Guard: Protects your active window and audio/DWM compositors to prevent page-fault stutters while freeing standby & idle memory."),
                Foreground = UiTheme.Emerald,
                FontSize = 12,
                Margin = new Thickness(0, 10, 0, 0),
                TextWrapping = TextWrapping.Wrap
            };
            tc.Children.Add(_ramLastCleanBox);
            topCard.Child = tc;
            sp.Children.Add(topCard);

            Grid chartsGrid = new Grid { Margin = new Thickness(0, 0, 0, 12) };
            chartsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            chartsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border ramChartCard = UiTheme.MakeCard(new Thickness(14), new Thickness(0, 0, 6, 0));
            StackPanel rcp = new StackPanel();
            rcp.Children.Add(UiTheme.MakeTitle(Loc.T("Son 90 Saniye — RAM Kullanımı (%)", "Last 90 Seconds — RAM Load (%)"), 13));
            _ramSparkline = new SparklineControl(UiTheme.Emerald, 85) { Margin = new Thickness(0, 8, 0, 0) };
            rcp.Children.Add(_ramSparkline);
            ramChartCard.Child = rcp;
            Grid.SetColumn(ramChartCard, 0);
            chartsGrid.Children.Add(ramChartCard);

            Border cpuChartCard = UiTheme.MakeCard(new Thickness(14), new Thickness(6, 0, 0, 0));
            StackPanel ccp = new StackPanel();
            ccp.Children.Add(UiTheme.MakeTitle(Loc.T("Son 90 Saniye — İşlemci Yükü (%)", "Last 90 Seconds — CPU Load (%)"), 13));
            _cpuSparkline = new SparklineControl(UiTheme.AccentCyan, 85) { Margin = new Thickness(0, 8, 0, 0) };
            ccp.Children.Add(_cpuSparkline);
            cpuChartCard.Child = ccp;
            Grid.SetColumn(cpuChartCard, 1);
            chartsGrid.Children.Add(cpuChartCard);

            sp.Children.Add(chartsGrid);

            Border tblCard = UiTheme.MakeCard(new Thickness(14), new Thickness(0));
            StackPanel tsp = new StackPanel();
            DockPanel thdr = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            Button btnRefreshTop = UiTheme.MakeSecondaryButton(Loc.T("🔄 Listeyi Yenile", "🔄 Refresh List"));
            DockPanel.SetDock(btnRefreshTop, Dock.Right);
            thdr.Children.Add(btnRefreshTop);
            thdr.Children.Add(UiTheme.MakeTitle(Loc.T("En Çok Bellek Tüketen Programlar", "Top Memory Consumers"), 14.5));
            tsp.Children.Add(thdr);

            _ramTopProcsGrid = UiTheme.MakeModernGrid();
            _ramTopProcsGrid.Height = 275;
            UiTheme.AddTextColumn(_ramTopProcsGrid, Loc.T("Süreç Adı", "Process"), "Name", 1.4, true);
            UiTheme.AddTextColumn(_ramTopProcsGrid, Loc.T("Adet", "Count"), "InstanceCount", 70, false);
            UiTheme.AddTextColumn(_ramTopProcsGrid, Loc.T("İmza / Yayıncı", "Signature / Publisher"), "SignatureText", 1.5, true);
            UiTheme.AddTextColumn(_ramTopProcsGrid, Loc.T("Bellek", "Memory"), "RamFormatted", 110, false);

            DataGridTemplateColumn trimCol = new DataGridTemplateColumn { Header = Loc.T("İşlem", "Action"), Width = 110 };
            FrameworkElementFactory btnTrimF = new FrameworkElementFactory(typeof(Button));
            btnTrimF.SetValue(Button.ContentProperty, Loc.T("Boşalt", "Trim RAM"));
            btnTrimF.SetValue(Control.BackgroundProperty, UiTheme.BgInput);
            btnTrimF.SetValue(Control.ForegroundProperty, UiTheme.AccentCyan);
            btnTrimF.SetValue(Control.BorderBrushProperty, UiTheme.BorderSubtle);
            btnTrimF.SetValue(Control.CursorProperty, System.Windows.Input.Cursors.Hand);
            btnTrimF.AddHandler(Button.ClickEvent, new RoutedEventHandler(delegate(object s, RoutedEventArgs ev)
            {
                ProcessRowItem row = ((FrameworkElement)s).DataContext as ProcessRowItem;
                if (row != null)
                {
                    long freed = MemoryCleanerEngine.TrimSingleProcess(row.Pid);
                    SetStatus(row.Name + " -> " + Loc.FormatBytes(freed) + Loc.T(" bellek boşaltıldı.", " memory trimmed."));
                    RefreshTopRamGrid();
                }
            }));
            trimCol.CellTemplate = new DataTemplate { VisualTree = btnTrimF };
            _ramTopProcsGrid.Columns.Add(trimCol);

            btnRefreshTop.Click += delegate { RefreshTopRamGrid(); };
            tsp.Children.Add(_ramTopProcsGrid);
            tblCard.Child = tsp;
            sp.Children.Add(tblCard);

            RefreshTopRamGrid();
            sv.Content = sp;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(delegate { OnLiveTimerTick(null, null); }));
            return sv;
        }

        private void RefreshTopRamGrid()
        {
            Task.Run(delegate
            {
                List<ProcessRowItem> rows = _procInspector.SampleProcesses(true, false, false, "");
                if (rows.Count > 20) rows.RemoveRange(20, rows.Count - 20);
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    if (_ramTopProcsGrid != null) _ramTopProcsGrid.ItemsSource = rows;
                }));
            });
        }

        private void TriggerSmartRamClean()
        {
            SetStatus(Loc.T("Akıllı RAM temizliği çalışıyor...", "Running foreground-safe Smart RAM cleanup..."));
            BeginWinterBusyPause();
            Task.Run(delegate
            {
                try
                {
                    MemoryCleanResult res = MemoryCleanerEngine.CleanMemory(true);
                    AutopilotAndAuditEngine.AppendAuditLog("Manuel", "Akıllı RAM Temizliği",
                        string.Format("%{0} -> %{1} (+{2})", res.BeforePercent, res.AfterPercent, Loc.FormatBytes(res.GainedBytes)));
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        List<string> topNames = new List<string>();
                        for (int i = 0; i < Math.Min(4, res.TopFreedApps.Count); i++)
                        {
                            topNames.Add(res.TopFreedApps[i].ProcessName + " (" + Loc.FormatBytes(res.TopFreedApps[i].FreedBytes) + ")");
                        }
                        string appsStr = topNames.Count > 0 ? string.Join(", ", topNames.ToArray()) : "-";
                        string summary = string.Format(
                            Loc.T("✓ Son Temizlik ({0:HH:mm:ss}): %{1} -> %{2}  |  +{3} kullanılabilir RAM kazanıldı ({4} süreç rahatlatıldı{5}). En çok bırakanlar: {6}",
                                  "✓ Last Clean ({0:HH:mm:ss}): {1}% -> {2}%  |  +{3} available RAM gained ({4} processes trimmed{5}). Top freed: {6}"),
                            res.Timestamp, res.BeforePercent, res.AfterPercent,
                            Loc.FormatBytes(res.GainedBytes), res.TrimmedProcessCount,
                            res.StandbyPurged ? Loc.T(" + Standby Önbellek temizlendi", " + Standby List purged") : "",
                            appsStr);

                        if (_ramLastCleanBox != null) _ramLastCleanBox.Text = summary;
                        SetStatus(summary);
                        RefreshTopRamGrid();
                        OnLiveTimerTick(null, null);
                    }));
                }
                finally
                {
                    Dispatcher.BeginInvoke(new Action(EndWinterBusyPause));
                }
            });
        }

        // =========================================================================
        // TAB 3: POWER & LAPTOP THERMAL ENGINE
        // =========================================================================
        private UIElement BuildPowerTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            Border infoCard = UiTheme.MakeCard(new Thickness(18), new Thickness(0, 0, 0, 14));
            StackPanel isp = new StackPanel();
            isp.Children.Add(UiTheme.MakeTitle(Loc.T("❄ Akıllı Güç & Termal Yönetim (C-State ve Laptop Korumalı)", "❄ Smart Power & Thermal Profiles (C-State Safe)"), 17));
            isp.Children.Add(new TextBlock
            {
                Text = Loc.T(
                    "Mühendislik Farkı: Klasik hızlandırıcılar 'Tam Güç' modunda İşlemci Alt Sınırını %100'e kilitler; bu durum laptoplarda işlemcinin boşta uyumasını (C-State) kapatıp fanı sürekli bağırtır ve termal kısıtlamaya (Thermal Throttling) yol açar. PulseWin11 maksimum Turbo hızı korurken boşta %5 C-State uykusunu açık tutar!",
                    "Engineering Upgrade: Typical boosters lock Minimum CPU State to 100%, disabling C-states on laptops, spinning fans constantly, and causing thermal throttling. PulseWin11 delivers full Turbo boost while preserving 5% idle C-state cooling!"),
                Foreground = UiTheme.AccentCyan,
                FontSize = 12.5,
                Margin = new Thickness(0, 8, 0, 10),
                TextWrapping = TextWrapping.Wrap
            });

            Button btnFix100 = UiTheme.MakeSecondaryButton(Loc.T("🛠 İşlemci %100 Fan Tuzağını Düzelt (Alt Sınır -> %5)", "🛠 Fix 100% Min-CPU Fan Trap (Set Min -> 5%)"));
            btnFix100.HorizontalAlignment = HorizontalAlignment.Left;
            btnFix100.Click += delegate
            {
                string msg = PowerPlanEngine.FixMinCpu100Trap();
                SetStatus(msg);
                OnLiveTimerTick(null, null);
            };
            isp.Children.Add(btnFix100);
            infoCard.Child = isp;
            sp.Children.Add(infoCard);

            UniformGrid cards = new UniformGrid { Columns = 2 };
            cards.Children.Add(MakePowerCard(
                Loc.T("🤫 Sessiz & Serin (Pil Dostu)", "🤫 Silent & Cool (Battery Saver)"),
                Loc.T("Alt: %5 · Üst: %75 · EPP: 80\nGece kullanımı, ofis/ders ve pilde maksimum süre. Fan neredeyse hiç açılmaz.",
                      "Min: 5% · Max: 75% · EPP: 80\nZero fan noise, cool chassis, maximum laptop battery endurance."),
                PowerProfilePreset.SilentEco, UiTheme.Emerald));

            cards.Children.Add(MakePowerCard(
                Loc.T("⚖ Akıllı Laptop Dengesi (Önerilen)", "⚖ Smart Laptop Balance (Recommended)"),
                Loc.T("Alt: %5 · Üst: %100 · EPP: 35\nGünlük kullanım için en ideal ayar: Tıklamalarda anlık %100 Turbo, boşta serin uyku.",
                      "Min: 5% · Max: 100% · EPP: 35\nBest daily profile: instant 100% Turbo bursts with cool idle sleep."),
                PowerProfilePreset.SmartBalanced, UiTheme.AccentCyan));

            cards.Children.Add(MakePowerCard(
                Loc.T("❄ Serin Performans (Termal Korumalı)", "❄ Cool Performance (Anti-Throttling)"),
                Loc.T("Alt: %5 · Üst: %100 · EPP: 15\nUzun süreli derleme, sanal makine ve çoklu görevlerde aşırı ısınmadan yüksek hız.",
                      "Min: 5% · Max: 100% · EPP: 15\nSustained heavy workloads without hitting 95°C PROCHOT throttling."),
                PowerProfilePreset.CoolPerformance, UiTheme.Amber));

            cards.Children.Add(MakePowerCard(
                Loc.T("🔥 Akıllı Tam Güç (Oyun & Render)", "🔥 Smart Full Power (Gaming & Render)"),
                Loc.T("Alt: %5 (Boşta Serin!) · Üst: %100 · EPP: 0\nMaksimum tek/çok çekirdek frekans tepkisi; masaüstünde boşta fan bağırtmaz!",
                      "Min: 5% (Cool Idle!) · Max: 100% · EPP: 0\nZero-latency maximum boost under load without cooking idle temperatures!"),
                PowerProfilePreset.MaxGamingSafeIdle, UiTheme.Rose));

            sp.Children.Add(cards);

            // Laptop Battery Wear & Health Analyzer Card
            Border batCard = UiTheme.MakeCard(new Thickness(18), new Thickness(0, 4, 0, 0));
            StackPanel bsp = new StackPanel();
            DockPanel bhdr = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            TextBlock lblBatResult = UiTheme.MakeMuted(
                Loc.T("Laptop bataryanızın fabrika kapasitesi ile mevcut tam dolum kapasitesini karşılaştırarak gerçek pil sağlığı yüzdesini ölçün.",
                      "Measure real battery wear level by comparing factory design capacity against current full-charge capacity."), 12.5);
            Button btnBatCheck = UiTheme.MakePrimaryButton(Loc.T("🔋 Pil Sağlığını & Ömrünü Ölç", "🔋 Check Battery Wear & Health"));
            DockPanel.SetDock(btnBatCheck, Dock.Right);
            bhdr.Children.Add(btnBatCheck);
            bhdr.Children.Add(UiTheme.MakeTitle(Loc.T("🔋 Laptop Batarya Sağlığı & Aşınma Analizi", "🔋 Laptop Battery Health & Wear Analyzer"), 15.5));
            bsp.Children.Add(bhdr);
            bsp.Children.Add(lblBatResult);

            btnBatCheck.Click += delegate
            {
                lblBatResult.Text = Loc.T("Batarya donanım raporu okunuyor...", "Reading ACPI battery capacity telemetry...");
                Task.Run(delegate
                {
                    BatteryWearReport brep = SystemExtraTools.AnalyzeBatteryHealth();
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        lblBatResult.Text = brep.Summary;
                        lblBatResult.Foreground = brep.HasBattery
                            ? (brep.HealthPercent >= 80 ? UiTheme.Emerald : UiTheme.Amber)
                            : UiTheme.TextMuted;
                        SetStatus(brep.Summary);
                    }));
                });
            };
            batCard.Child = bsp;
            sp.Children.Add(batCard);

            sv.Content = sp;
            return sv;
        }

        private Border MakePowerCard(string title, string desc, PowerProfilePreset preset, SolidColorBrush accent)
        {
            Border b = UiTheme.MakeCard(new Thickness(18), new Thickness(0, 0, 10, 10));
            StackPanel sp = new StackPanel();
            TextBlock t = UiTheme.MakeTitle(title, 15.5);
            t.Foreground = accent;
            sp.Children.Add(t);
            TextBlock d = UiTheme.MakeMuted(desc, 12.5);
            d.Margin = new Thickness(0, 8, 0, 14);
            sp.Children.Add(d);

            Button btn = UiTheme.MakePrimaryButton(Loc.T("Bu Güç Modunu Etkinleştir", "Activate This Profile"));
            btn.HorizontalAlignment = HorizontalAlignment.Left;
            btn.Click += delegate
            {
                string msg = PowerPlanEngine.ApplyPreset(preset);
                AutopilotAndAuditEngine.AppendAuditLog("Manuel", title, msg);
                SetStatus(msg);
                OnLiveTimerTick(null, null);
            };
            sp.Children.Add(btn);
            b.Child = sp;
            return b;
        }

        // =========================================================================
        // TAB 4: REVERSIBLE WINDOWS 11 OPTIMIZER
        // =========================================================================
        private UIElement BuildOptimizerTab()
        {
            DockPanel root = new DockPanel();
            Border hdrCard = UiTheme.MakeCard(new Thickness(16), new Thickness(0, 0, 0, 12));
            DockPanel hdr = new DockPanel();

            List<SystemTweak> tweaks = OptimizerEngine.GetApplicableTweaks();
            int appliedCount = 0;
            for (int i = 0; i < tweaks.Count; i++) if (OptimizerEngine.IsTweakApplied(tweaks[i])) appliedCount++;
            string osLabel = OptimizerEngine.GetCurrentOsBuild() >= 22000 ? "Windows 11" : "Windows 10";

            StackPanel leftInfo = new StackPanel();
            leftInfo.Children.Add(UiTheme.MakeTitle(
                string.Format(Loc.T("🚀 Geri Alınabilir {2} Hızlandırma ({0} / {1} Uygulanmış)",
                                    "🚀 Reversible {2} Optimizer ({0} / {1} Applied)"), appliedCount, tweaks.Count, osLabel), 16.5));
            leftInfo.Children.Add(UiTheme.MakeMuted(
                Loc.T("Windows Defender, Güvenlik Duvarı, UAC ve Windows Update çekirdeğine asla dokunulmaz. Her değişiklik öncesi mevcut değeriniz JSON olarak yedeklenir.",
                      "Windows Defender, Firewall, UAC, and core Windows Update are strictly untouched. Original values are backed up to JSON before every change."), 12));

            StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Button btnApplyRec = UiTheme.MakePrimaryButton(Loc.T("✓ Önerilenleri Uygula", "✓ Apply Recommended"));
            Button btnUndoAll = UiTheme.MakeSecondaryButton(Loc.T("↩ Tümünü İlk Haline Döndür", "↩ Undo All Changes"));
            Button btnRestorePt = UiTheme.MakeSecondaryButton(Loc.T("🛡 Geri Yükleme Noktası", "🛡 Create Restore Point"));

            btnApplyRec.Click += delegate
            {
                int ok = 0;
                int skippedAdmin = 0;
                foreach (SystemTweak t in tweaks)
                {
                    if (!t.Recommended) continue;
                    string err;
                    if (OptimizerEngine.ApplyTweak(t, out err)) ok++;
                    else if (t.RequiresAdmin) skippedAdmin++;
                }
                SetStatus(string.Format(Loc.T("{0} önerilen ayar uygulandı.{1}", "{0} recommended tweaks applied.{1}"),
                    ok, skippedAdmin > 0 ? Loc.T(" (HKLM ayarları için Yönetici Başlat'a tıklayın)", " (Run as Admin for HKLM tweaks)") : ""));
                SwitchTab(4);
            };

            btnUndoAll.Click += delegate
            {
                int reverted = 0;
                foreach (SystemTweak t in OptimizerEngine.GetAllTweaks())
                {
                    if (OptimizerEngine.IsTweakApplied(t))
                    {
                        string err;
                        if (OptimizerEngine.UndoTweak(t, out err)) reverted++;
                    }
                }
                SetStatus(string.Format(Loc.T("{0} ayar JSON yedeğinden eski haline döndürüldü.", "{0} settings restored from JSON backup."), reverted));
                SwitchTab(4);
            };

            btnRestorePt.Click += delegate
            {
                if (!ElevationHelper.IsAdministrator())
                {
                    SetStatus(Loc.T("Geri yükleme noktası için Yönetici yetkisi gerekir.", "Administrator privileges required for System Restore Point."));
                    return;
                }
                SetStatus(Loc.T("Sistem geri yükleme noktası oluşturuluyor...", "Creating Windows System Restore Point..."));
                Task.Run(delegate
                {
                    string rpMsg;
                    SystemExtraTools.CreateRestorePoint(out rpMsg);
                    Dispatcher.BeginInvoke(new Action(delegate { SetStatus(rpMsg); }));
                });
            };

            actions.Children.Add(btnApplyRec);
            actions.Children.Add(btnUndoAll);
            actions.Children.Add(btnRestorePt);
            DockPanel.SetDock(actions, Dock.Right);
            hdr.Children.Add(actions);
            hdr.Children.Add(leftInfo);
            hdrCard.Child = hdr;
            DockPanel.SetDock(hdrCard, Dock.Top);
            root.Children.Add(hdrCard);

            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel listPanel = new StackPanel();
            string lastCat = "";

            foreach (SystemTweak tw in tweaks)
            {
                SystemTweak currentTweak = tw;
                string cat = Loc.IsEnglish ? currentTweak.CategoryEn : currentTweak.CategoryTr;
                if (cat != lastCat)
                {
                    lastCat = cat;
                    TextBlock catHdr = UiTheme.MakeTitle("▸ " + cat, 14.5);
                    catHdr.Foreground = UiTheme.AccentCyan;
                    catHdr.Margin = new Thickness(4, 10, 0, 6);
                    listPanel.Children.Add(catHdr);
                }

                bool isApplied = OptimizerEngine.IsTweakApplied(currentTweak);
                Border rowCard = UiTheme.MakeCard(new Thickness(14, 10, 14, 10), new Thickness(0, 0, 0, 6));
                DockPanel rowDock = new DockPanel();

                StackPanel rightBtns = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                rightBtns.Children.Add(UiTheme.MakePillBadge(
                    isApplied ? Loc.T("Uygulandı", "Applied") : Loc.T("Varsayılan", "Default"),
                    isApplied ? UiTheme.EmeraldBg : UiTheme.BgInput,
                    isApplied ? UiTheme.Emerald : UiTheme.TextMuted));

                if (currentTweak.RequiresAdmin)
                    rightBtns.Children.Add(UiTheme.MakePillBadge("HKLM", UiTheme.AmberBg, UiTheme.Amber));

                Button btnToggle = isApplied
                    ? UiTheme.MakeSecondaryButton(Loc.T("Geri Al", "Undo"))
                    : UiTheme.MakePrimaryButton(Loc.T("Uygula", "Apply"));
                btnToggle.Margin = new Thickness(8, 0, 0, 0);
                btnToggle.Click += delegate
                {
                    string err;
                    bool ok = isApplied
                        ? OptimizerEngine.UndoTweak(currentTweak, out err)
                        : OptimizerEngine.ApplyTweak(currentTweak, out err);
                    SetStatus(ok ? ((Loc.IsEnglish ? currentTweak.TitleEn : currentTweak.TitleTr) + " — OK") : err);
                    SwitchTab(4);
                };
                rightBtns.Children.Add(btnToggle);

                DockPanel.SetDock(rightBtns, Dock.Right);
                rowDock.Children.Add(rightBtns);

                StackPanel txtStack = new StackPanel();
                txtStack.Children.Add(UiTheme.MakeTitle(Loc.IsEnglish ? currentTweak.TitleEn : currentTweak.TitleTr, 13.5));
                txtStack.Children.Add(UiTheme.MakeMuted(Loc.IsEnglish ? currentTweak.DescEn : currentTweak.DescTr, 12));
                if (currentTweak.Actions != null)
                {
                    for (int ai = 0; ai < currentTweak.Actions.Count; ai++)
                    {
                        RegActionSpec spec = currentTweak.Actions[ai];
                        txtStack.Children.Add(new TextBlock
                        {
                            Text = string.Format("🔍 {0}\\{1}  →  {2} = {3}", spec.Hive, spec.SubKey, spec.ValueName, spec.TargetValue),
                            FontFamily = new FontFamily("Consolas"),
                            FontSize = 10.8,
                            Foreground = UiTheme.AccentCyan,
                            Opacity = 0.85,
                            TextWrapping = TextWrapping.Wrap,
                            Margin = new Thickness(0, ai == 0 ? 4 : 2, 0, 0)
                        });
                    }
                }
                rowDock.Children.Add(txtStack);

                rowCard.Child = rowDock;
                listPanel.Children.Add(rowCard);
            }

            sv.Content = listPanel;
            root.Children.Add(sv);
            return root;
        }

        // =========================================================================
        // TAB 5: BLOATWARE APPX REMOVER
        // =========================================================================
        private UIElement BuildDebloatTab()
        {
            DockPanel root = new DockPanel();
            Border hdr = UiTheme.MakeCard(new Thickness(16), new Thickness(0, 0, 0, 12));
            DockPanel hd = new DockPanel();

            Button btnScan = UiTheme.MakeSecondaryButton(Loc.T("🔄 Yüklü Bloatware Tara", "🔄 Scan Installed Bloatware"));
            Button btnRemove = UiTheme.MakeDangerButton(Loc.T("🗑 Seçilenleri Kaldır", "🗑 Remove Selected"));

            StackPanel acts = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            acts.Children.Add(btnScan);
            acts.Children.Add(btnRemove);
            DockPanel.SetDock(acts, Dock.Right);
            hd.Children.Add(acts);

            StackPanel info = new StackPanel();
            info.Children.Add(UiTheme.MakeTitle(Loc.T("🧹 Windows İçine Gömülü Gereksiz Microsoft Uygulamaları", "🧹 Built-in Microsoft Bloatware Cleaner"), 16));
            info.Children.Add(UiTheme.MakeMuted(Loc.T("Microsoft Store, Winget, Hesap Makinesi, Fotoğraflar, Not Defteri ve Windows Güvenliği kesinlikle korunur.", "Microsoft Store, Winget, Calculator, Photos, Notepad, and Windows Security are strictly preserved."), 12));
            hd.Children.Add(info);
            hdr.Child = hd;
            DockPanel.SetDock(hdr, Dock.Top);
            root.Children.Add(hdr);

            DataGrid dg = UiTheme.MakeModernGrid();
            dg.Columns.Add(new DataGridCheckBoxColumn { Header = "✓", Binding = new Binding("IsSelected"), Width = 50 });
            UiTheme.AddTextColumn(dg, Loc.T("Uygulama Adı", "App Name"), "FriendlyName", 1.2, true);
            UiTheme.AddTextColumn(dg, Loc.T("Paket Kimliği", "Package ID"), "PackagePattern", 1.2, true);
            UiTheme.AddTextColumn(dg, Loc.T("Açıklama", "Description"), Loc.IsEnglish ? "DescEn" : "DescTr", 1.5, true);

            Action loadBloat = delegate
            {
                SetStatus(Loc.T("Yüklü Appx paketleri taranıyor...", "Scanning installed Appx packages..."));
                Task.Run(delegate
                {
                    _bloatApps = OptimizerEngine.ScanInstalledBloatware();
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        dg.ItemsSource = _bloatApps;
                        SetStatus(string.Format(Loc.T("{0} adet kaldırılabilir Microsoft bloatware uygulaması bulundu.", "{0} removable Microsoft bloatware apps detected."), _bloatApps.Count));
                    }));
                });
            };

            btnScan.Click += delegate { loadBloat(); };
            btnRemove.Click += delegate
            {
                if (_bloatApps == null) return;
                List<InstalledBloatApp> picked = new List<InstalledBloatApp>();
                string pickedNames = "";
                foreach (InstalledBloatApp app in _bloatApps)
                {
                    if (app.IsSelected)
                    {
                        picked.Add(app);
                        pickedNames += "• " + app.FriendlyName + "\n";
                    }
                }
                if (picked.Count == 0)
                {
                    SetStatus(Loc.T("Hiçbir uygulama seçilmedi.", "No app selected."));
                    return;
                }
                if (!Confirm(
                    Loc.T("Uygulamaları Kaldır", "Remove Apps"),
                    string.Format(Loc.T(
                        "Şu {0} uygulama bu kullanıcı hesabından kaldırılacak:\n\n{1}\nBu işlem buradan geri alınamaz; uygulamalar Microsoft Store'dan yeniden kurulabilir. Devam edilsin mi?",
                        "These {0} apps will be removed from this user account:\n\n{1}\nThis cannot be undone from here; the apps can be reinstalled from the Microsoft Store. Continue?"),
                        picked.Count, pickedNames)))
                {
                    return;
                }
                SetStatus(Loc.T("Seçilen gereksiz uygulamalar kaldırılıyor...", "Removing selected bloatware packages..."));
                Task.Run(delegate
                {
                    int removed = 0;
                    for (int i = 0; i < picked.Count; i++)
                    {
                        if (OptimizerEngine.RemoveBloatApp(picked[i].PackagePattern)) removed++;
                    }
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        SetStatus(removed == picked.Count
                            ? string.Format(Loc.T("✓ {0} adet gereksiz uygulama kaldırıldı.", "✓ {0} bloatware apps removed."), removed)
                            : string.Format(Loc.T("{0}/{1} uygulama kaldırıldı; kalanlar kaldırılamadı.", "{0} of {1} apps removed; the rest could not be removed."), removed, picked.Count));
                        loadBloat();
                    }));
                });
            };

            if (_bloatApps == null) loadBloat();
            else dg.ItemsSource = _bloatApps;

            root.Children.Add(dg);
            return root;
        }

        // =========================================================================
        // TAB 6 & 7: NETWORK MONITOR & PROCESS MONITOR
        // =========================================================================
        private UIElement BuildProcessesTab(bool networkFocus)
        {
            DockPanel root = new DockPanel();
            Border filterCard = UiTheme.MakeCard(new Thickness(14), new Thickness(0, 0, 0, 10));
            DockPanel bar = new DockPanel();

            TextBox txtSearch = UiTheme.MakeSearchBox(Loc.T("Süreç, yayıncı veya IP ara...", "Search process, publisher, or IP..."));
            CheckBox chkMerge = UiTheme.MakeCheckBox(Loc.T("Aynı adları birleştir", "Merge same name"), true);
            CheckBox chkSusp = UiTheme.MakeCheckBox(Loc.T("Yalnızca imzasız / şüpheli", "Unsigned / suspicious only"), false);
            Button btnRefresh = UiTheme.MakePrimaryButton(Loc.T("🔄 Yenile", "🔄 Refresh"));

            StackPanel leftControls = new StackPanel { Orientation = Orientation.Horizontal };
            leftControls.Children.Add(txtSearch);
            leftControls.Children.Add(chkMerge);
            leftControls.Children.Add(chkSusp);

            DockPanel.SetDock(btnRefresh, Dock.Right);
            bar.Children.Add(btnRefresh);
            bar.Children.Add(leftControls);
            filterCard.Child = bar;
            DockPanel.SetDock(filterCard, Dock.Top);
            root.Children.Add(filterCard);

            DataGrid dg = UiTheme.MakeModernGrid();
            UiTheme.AddTextColumn(dg, Loc.T("Süreç", "Process"), "Name", 1.1, true);
            UiTheme.AddTextColumn(dg, Loc.T("Adet", "Count"), "InstanceCount", 60, false);
            UiTheme.AddTextColumn(dg, Loc.T("İmza / Yayıncı", "Signature / Publisher"), "SignatureText", 1.4, true);

            if (networkFocus)
            {
                UiTheme.AddTextColumn(dg, Loc.T("Toplam Bağl.", "Total Conn."), "TotalConnections", 95, false);
                UiTheme.AddTextColumn(dg, Loc.T("Aktif (ESTAB)", "Established"), "EstablishedConnections", 95, false);
                UiTheme.AddTextColumn(dg, Loc.T("Örnek Uzak IP:Port", "Sample Remote IP:Port"), "EndpointsSummary", 1.5, true);
                UiTheme.AddTextColumn(dg, Loc.T("Bellek", "RAM"), "RamFormatted", 90, false);
            }
            else
            {
                UiTheme.AddTextColumn(dg, "CPU %", "CpuPercent", 75, false);
                ((DataGridTextColumn)dg.Columns[dg.Columns.Count - 1]).Binding = new Binding("CpuPercent") { StringFormat = "{0:0.0}%" };
                UiTheme.AddTextColumn(dg, Loc.T("Bellek", "RAM"), "RamFormatted", 95, false);
                UiTheme.AddTextColumn(dg, Loc.T("Disk G/Ç", "Disk I/O"), "IoFormatted", 95, false);
                UiTheme.AddTextColumn(dg, Loc.T("Ağ Bağl.", "Net Conn."), "TotalConnections", 80, false);
            }

            DataGridTemplateColumn actCol = new DataGridTemplateColumn { Header = Loc.T("Konum", "Location"), Width = 105 };
            FrameworkElementFactory btnLoc = new FrameworkElementFactory(typeof(Button));
            btnLoc.SetValue(Button.ContentProperty, Loc.T("Konumu Aç", "Open Folder"));
            btnLoc.SetValue(Control.BackgroundProperty, UiTheme.BgInput);
            btnLoc.SetValue(Control.ForegroundProperty, UiTheme.TextSecondary);
            btnLoc.AddHandler(Button.ClickEvent, new RoutedEventHandler(delegate(object s, RoutedEventArgs ev)
            {
                ProcessRowItem r = ((FrameworkElement)s).DataContext as ProcessRowItem;
                if (r != null) ProcessInspectorEngine.OpenFileLocation(r.ExePath);
            }));
            actCol.CellTemplate = new DataTemplate { VisualTree = btnLoc };
            dg.Columns.Add(actCol);

            Action refresh = delegate
            {
                bool merge = (chkMerge.IsChecked == true);
                bool susp = (chkSusp.IsChecked == true);
                string q = txtSearch.Text;
                Task.Run(delegate
                {
                    List<ProcessRowItem> items = _procInspector.SampleProcesses(merge, susp, networkFocus, q);
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        dg.ItemsSource = items;
                        SetStatus(string.Format(Loc.T("{0} süreç listelendi.", "{0} processes listed."), items.Count));
                    }));
                });
            };

            btnRefresh.Click += delegate { refresh(); };
            chkMerge.Click += delegate { refresh(); };
            chkSusp.Click += delegate { refresh(); };
            txtSearch.TextChanged += delegate { refresh(); };

            refresh();
            root.Children.Add(dg);
            return root;
        }

        // =========================================================================
        // TAB 8: STARTUP & SCHEDULED TASKS
        // =========================================================================
        private UIElement BuildStartupTab()
        {
            DockPanel root = new DockPanel();
            Border top = UiTheme.MakeCard(new Thickness(14), new Thickness(0, 0, 0, 10));
            DockPanel bar = new DockPanel();

            CheckBox chkTasks = UiTheme.MakeCheckBox(Loc.T("Üçüncü taraf zamanlanmış görevleri dahil et", "Include 3rd-party scheduled tasks"), true);
            Button btnRefresh = UiTheme.MakePrimaryButton(Loc.T("🔄 Yeniden Tara", "🔄 Rescan"));
            DockPanel.SetDock(btnRefresh, Dock.Right);
            bar.Children.Add(btnRefresh);
            bar.Children.Add(chkTasks);
            top.Child = bar;
            DockPanel.SetDock(top, Dock.Top);
            root.Children.Add(top);

            DataGrid dg = UiTheme.MakeModernGrid();
            UiTheme.AddTextColumn(dg, Loc.T("Öğe Adı", "Name"), "Name", 1.2, true);
            UiTheme.AddTextColumn(dg, Loc.T("Tür", "Type"), "SourceType", 130, false);
            UiTheme.AddTextColumn(dg, Loc.T("İmza / Yazar", "Signature / Author"), "SignatureBadge", 1.2, true);
            UiTheme.AddTextColumn(dg, Loc.T("Durum", "Status"), "StatusText", 95, false);
            UiTheme.AddTextColumn(dg, Loc.T("Komut / Konum", "Command / Path"), "RawCommand", 1.5, true);

            Action load = null;
            DataGridTemplateColumn toggleCol = new DataGridTemplateColumn { Header = Loc.T("İşlem", "Action"), Width = 135 };
            FrameworkElementFactory btnT = new FrameworkElementFactory(typeof(Button));
            btnT.SetValue(Button.ContentProperty, Loc.T("Aç / Kapat", "Toggle"));
            btnT.SetValue(Control.BackgroundProperty, UiTheme.BgInput);
            btnT.SetValue(Control.ForegroundProperty, UiTheme.AccentCyan);
            btnT.AddHandler(Button.ClickEvent, new RoutedEventHandler(delegate(object s, RoutedEventArgs ev)
            {
                StartupEntryItem item = ((FrameworkElement)s).DataContext as StartupEntryItem;
                if (item != null)
                {
                    string msg;
                    StartupAndServicesEngine.ToggleRegistryStartupItem(item, out msg);
                    SetStatus(msg);
                    if (load != null) load();
                }
            }));
            toggleCol.CellTemplate = new DataTemplate { VisualTree = btnT };
            dg.Columns.Add(toggleCol);

            load = delegate
            {
                bool incTasks = (chkTasks.IsChecked == true);
                Task.Run(delegate
                {
                    List<StartupEntryItem> items = StartupAndServicesEngine.ScanStartupItems(incTasks);
                    int suspCount = 0;
                    for (int i = 0; i < items.Count; i++) if (items[i].IsUnsignedOrSuspicious) suspCount++;
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        dg.ItemsSource = items;
                        SetStatus(string.Format(Loc.T("{0} başlangıç/görev öğesi bulundu ({1} adet imzasız/inceleme gerektirir).",
                                                      "{0} startup/task items found ({1} unsigned/needs review)."), items.Count, suspCount));
                    }));
                });
            };

            btnRefresh.Click += delegate { load(); };
            chkTasks.Click += delegate { load(); };
            load();

            root.Children.Add(dg);
            return root;
        }

        // =========================================================================
        // TAB 9: SERVICES AUDITOR
        // =========================================================================
        private UIElement BuildServicesTab()
        {
            DockPanel root = new DockPanel();
            Border top = UiTheme.MakeCard(new Thickness(14), new Thickness(0, 0, 0, 10));
            DockPanel bar = new DockPanel();

            TextBox txtSearch = UiTheme.MakeSearchBox(Loc.T("Servis ara...", "Search services..."));
            CheckBox chkSafeOnly = UiTheme.MakeCheckBox(Loc.T("Yalnızca kapatılabilir / şüpheli servisler", "Only safe-to-stop / suspicious"), true);
            Button btnStopSel = UiTheme.MakePrimaryButton(Loc.T("⏹ Seçilenleri Durdur & Kapat", "⏹ Stop & Disable Selected"));
            Button btnUndo = UiTheme.MakeSecondaryButton(Loc.T("↩ Değişiklikleri Geri Al", "↩ Undo Service Changes"));

            StackPanel right = new StackPanel { Orientation = Orientation.Horizontal };
            right.Children.Add(btnStopSel);
            right.Children.Add(btnUndo);
            DockPanel.SetDock(right, Dock.Right);

            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal };
            left.Children.Add(txtSearch);
            left.Children.Add(chkSafeOnly);

            bar.Children.Add(right);
            bar.Children.Add(left);
            top.Child = bar;
            DockPanel.SetDock(top, Dock.Top);
            root.Children.Add(top);

            DataGrid dg = UiTheme.MakeModernGrid();
            dg.Columns.Add(new DataGridCheckBoxColumn { Header = "✓", Binding = new Binding("IsSelected"), Width = 45 });
            UiTheme.AddTextColumn(dg, Loc.T("Servis Adı", "Service"), "ServiceName", 150, false);
            UiTheme.AddTextColumn(dg, Loc.T("Görünen Ad", "Display Name"), "DisplayName", 1.5, true);
            UiTheme.AddTextColumn(dg, Loc.T("Kategori", "Category"), "Category", 155, false);
            UiTheme.AddTextColumn(dg, Loc.T("Durum", "State"), "StatusText", 95, false);
            UiTheme.AddTextColumn(dg, Loc.T("Başlangıç", "Startup"), "StartModeText", 95, false);
            UiTheme.AddTextColumn(dg, Loc.T("İmza", "Signature"), "SignatureBadge", 1.1, true);

            List<ServiceRowItem> currentRows = new List<ServiceRowItem>();
            Action load = delegate
            {
                bool safeOnly = (chkSafeOnly.IsChecked == true);
                string q = txtSearch.Text;
                Task.Run(delegate
                {
                    currentRows = StartupAndServicesEngine.ScanServices(safeOnly, q);
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        dg.ItemsSource = currentRows;
                        SetStatus(string.Format(Loc.T("{0} servis listelendi.", "{0} services listed."), currentRows.Count));
                    }));
                });
            };

            btnStopSel.Click += delegate
            {
                List<ServiceRowItem> picked = new List<ServiceRowItem>();
                string pickedNames = "";
                foreach (ServiceRowItem r in currentRows)
                {
                    if (r.IsSelected)
                    {
                        picked.Add(r);
                        pickedNames += "• " + r.DisplayName + " (" + r.ServiceName + ")\n";
                    }
                }
                if (picked.Count == 0)
                {
                    SetStatus(Loc.T("Hiçbir servis seçilmedi.", "No service selected."));
                    return;
                }
                if (!Confirm(
                    Loc.T("Servisleri Durdur", "Stop Services"),
                    string.Format(Loc.T(
                        "Şu {0} servis durdurulacak ve devre dışı bırakılacak:\n\n{1}\nBu servislere bağlı özellikler çalışmayabilir. Özgün durum yedeklenir ve 'Geri Al' ile döndürülebilir. Devam edilsin mi?",
                        "These {0} services will be stopped and disabled:\n\n{1}\nFeatures that depend on them may stop working. The original state is backed up and can be restored with Undo. Continue?"),
                        picked.Count, pickedNames)))
                {
                    return;
                }
                SetStatus(Loc.T("Seçilen servisler durduruluyor...", "Stopping selected services..."));
                Task.Run(delegate
                {
                    int count = 0;
                    string lastErr = "";
                    for (int i = 0; i < picked.Count; i++)
                    {
                        string err;
                        if (StartupAndServicesEngine.StopAndDisableService(picked[i], true, out err)) count++;
                        else lastErr = err;
                    }
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        SetStatus(count == picked.Count
                            ? string.Format(Loc.T("✓ {0} servis durduruldu ve JSON yedeğe kaydedildi.", "✓ {0} services stopped & backed up."), count)
                            : string.Format(Loc.T("{0}/{1} servis durduruldu. Son hata: {2}", "{0} of {1} services stopped. Last error: {2}"), count, picked.Count, lastErr));
                        load();
                    }));
                });
            };

            btnUndo.Click += delegate
            {
                int n = StartupAndServicesEngine.UndoAllServiceChanges();
                SetStatus(string.Format(Loc.T("{0} servis eski durumuna geri yüklendi.", "{0} services restored to original state."), n));
                load();
            };

            chkSafeOnly.Click += delegate { load(); };
            txtSearch.TextChanged += delegate { load(); };
            load();

            root.Children.Add(dg);
            return root;
        }

        // =========================================================================
        // TAB 10: DISK CLEANER + BONUS LARGE FOLDER ANALYZER
        // =========================================================================
        private UIElement BuildDiskTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            UniformGrid driveGrid = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 10) };
            List<DriveSummaryInfo> drives = DiskCleanupEngine.GetDrives();
            foreach (DriveSummaryInfo d in drives)
            {
                Border dc = UiTheme.MakeCard(new Thickness(14), new Thickness(0, 0, 8, 6));
                StackPanel dsp = new StackPanel();
                dsp.Children.Add(UiTheme.MakeTitle(string.Format("{0} [{1}] — %{2} Dolu ({3} Boş / {4})",
                    d.Name, d.Label, d.UsedPercent, Loc.FormatBytes(d.FreeBytes), Loc.FormatBytes(d.TotalBytes)), 13.5));
                ProgressBar pb = new ProgressBar
                {
                    Minimum = 0,
                    Maximum = 100,
                    Value = d.UsedPercent,
                    Height = 10,
                    Foreground = d.UsedPercent >= 85 ? UiTheme.Amber : UiTheme.Emerald,
                    Background = UiTheme.BgInput,
                    Margin = new Thickness(0, 8, 0, 0)
                };
                dsp.Children.Add(pb);
                dc.Child = dsp;
                driveGrid.Children.Add(dc);
            }
            sp.Children.Add(driveGrid);

            Border cleanCard = UiTheme.MakeCard(new Thickness(16), new Thickness(0, 0, 0, 12));
            StackPanel csp = new StackPanel();
            DockPanel chdr = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            TextBlock lblTotalJunk = UiTheme.MakeTitle(Loc.T("💾 Önizlemeli Güvenli Çöp Temizliği", "💾 Safe Junk Cleaner with Dry-Run Preview"), 15.5);

            StackPanel cbtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnRescan = UiTheme.MakeSecondaryButton(Loc.T("🔍 Yeniden Hesapla", "🔍 Rescan Junk"));
            Button btnClean = UiTheme.MakePrimaryButton(Loc.T("🧹 Seçilen Çöpleri Temizle", "🧹 Clean Selected Junk"));
            cbtns.Children.Add(btnRescan);
            cbtns.Children.Add(btnClean);
            DockPanel.SetDock(cbtns, Dock.Right);
            chdr.Children.Add(cbtns);
            chdr.Children.Add(lblTotalJunk);
            csp.Children.Add(chdr);

            DataGrid dgCats = UiTheme.MakeModernGrid();
            dgCats.Height = 240;
            dgCats.Columns.Add(new DataGridCheckBoxColumn { Header = "✓", Binding = new Binding("IsSelected"), Width = 45 });
            UiTheme.AddTextColumn(dgCats, Loc.T("Kategori", "Category"), Loc.IsEnglish ? "TitleEn" : "TitleTr", 1.4, true);
            UiTheme.AddTextColumn(dgCats, Loc.T("Dosya Sayısı", "Files"), "ScannedFileCount", 100, false);

            DataGridTextColumn szCol = new DataGridTextColumn
            {
                Header = Loc.T("Boyut (Bayt)", "Bytes"),
                Binding = new Binding("ScannedBytes") { StringFormat = "{0:N0} B" },
                IsReadOnly = true,
                Width = 140
            };
            dgCats.Columns.Add(szCol);
            csp.Children.Add(dgCats);
            cleanCard.Child = csp;
            sp.Children.Add(cleanCard);

            Border hogCard = UiTheme.MakeCard(new Thickness(16), new Thickness(0));
            StackPanel hsp = new StackPanel();
            DockPanel hhdr = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            Button btnScanHogs = UiTheme.MakeSecondaryButton(Loc.T("🔎 Büyük Klasörleri Analiz Et", "🔎 Scan Largest Folders"));
            DockPanel.SetDock(btnScanHogs, Dock.Right);
            hhdr.Children.Add(btnScanHogs);
            hhdr.Children.Add(UiTheme.MakeTitle(Loc.T("📦 C:\\ Diskinde En Çok Yer Kaplayan Kullanıcı/AppData Klasörleri", "📦 Largest User & AppData Space Consumers on C:\\"), 14.5));
            hsp.Children.Add(hhdr);

            DataGrid dgHogs = UiTheme.MakeModernGrid();
            dgHogs.Height = 215;
            UiTheme.AddTextColumn(dgHogs, Loc.T("Klasör", "Folder"), "FolderName", 180, false);
            UiTheme.AddTextColumn(dgHogs, Loc.T("Tam Yol", "Full Path"), "FullPath", 1.8, true);
            dgHogs.Columns.Add(new DataGridTextColumn
            {
                Header = Loc.T("Boyut (Bayt)", "Size (Bytes)"),
                Binding = new Binding("SizeBytes") { StringFormat = "{0:N0} B" },
                IsReadOnly = true,
                Width = 145
            });

            DataGridTemplateColumn openHogCol = new DataGridTemplateColumn { Header = Loc.T("Aç", "Open"), Width = 95 };
            FrameworkElementFactory btnOpenF = new FrameworkElementFactory(typeof(Button));
            btnOpenF.SetValue(Button.ContentProperty, Loc.T("Klasörü Aç", "Open"));
            btnOpenF.SetValue(Control.BackgroundProperty, UiTheme.BgInput);
            btnOpenF.SetValue(Control.ForegroundProperty, UiTheme.AccentCyan);
            btnOpenF.AddHandler(Button.ClickEvent, new RoutedEventHandler(delegate(object s, RoutedEventArgs ev)
            {
                LargeFolderItem lf = ((FrameworkElement)s).DataContext as LargeFolderItem;
                if (lf != null) { try { Process.Start(CommandRunner.ResolveToolPath("explorer.exe"), "\"" + lf.FullPath + "\""); } catch { } }
            }));
            openHogCol.CellTemplate = new DataTemplate { VisualTree = btnOpenF };
            dgHogs.Columns.Add(openHogCol);

            hsp.Children.Add(dgHogs);
            hogCard.Child = hsp;
            sp.Children.Add(hogCard);

            Action runJunkScan = delegate
            {
                SetStatus(Loc.T("Geçici dosya kategorileri hesaplanıyor...", "Calculating reclaimable junk categories..."));
                BeginWinterBusyPause();
                Task.Run(delegate
                {
                    try
                    {
                        if (_diskCategories == null) _diskCategories = DiskCleanupEngine.BuildCategories();
                        DiskCleanupEngine.ScanCategories(_diskCategories);
                        long total = 0;
                        int files = 0;
                        foreach (DiskCategoryItem c in _diskCategories) { total += c.ScannedBytes; files += c.ScannedFileCount; }
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            dgCats.ItemsSource = null;
                            dgCats.ItemsSource = _diskCategories;
                            lblTotalJunk.Text = string.Format(
                                Loc.T("💾 Kazanılabilir Alan: {0} ({1} dosya)  ·  Bugüne Kadar: {2}",
                                      "💾 Reclaimable Space: {0} ({1} files)  ·  Lifetime Freed: {2}"),
                                Loc.FormatBytes(total), files, Loc.FormatBytes(StorageManager.Config.TotalDiskFreedBytes));
                            SetStatus(Loc.T("Disk önbellek analizi tamamlandı.", "Disk junk scan completed."));
                        }));
                    }
                    finally
                    {
                        Dispatcher.BeginInvoke(new Action(EndWinterBusyPause));
                    }
                });
            };

            btnRescan.Click += delegate { runJunkScan(); };
            btnClean.Click += delegate
            {
                if (_diskCategories == null) return;
                string catNames = "";
                long catBytes = 0;
                int catCount = 0;
                foreach (DiskCategoryItem selCat in _diskCategories)
                {
                    if (!selCat.IsSelected) continue;
                    catCount++;
                    catBytes += selCat.ScannedBytes;
                    catNames += "• " + (Loc.IsEnglish ? selCat.TitleEn : selCat.TitleTr) + "\n";
                }
                if (catCount == 0)
                {
                    SetStatus(Loc.T("Hiçbir kategori seçilmedi.", "No category selected."));
                    return;
                }
                if (!Confirm(
                    Loc.T("Disk Temizliği", "Disk Cleanup"),
                    string.Format(Loc.T(
                        "Şu kategorilerdeki dosyalar kalıcı olarak silinecek (yaklaşık {0}):\n\n{1}\nSilinen dosyalar Geri Dönüşüm Kutusu'na gitmez. Devam edilsin mi?",
                        "Files in these categories will be permanently deleted (about {0}):\n\n{1}\nDeleted files do not go to the Recycle Bin. Continue?"),
                        Loc.FormatBytes(catBytes), catNames)))
                {
                    return;
                }
                SetStatus(Loc.T("Seçilen önbellek dosyaları güvenle siliniyor...", "Cleaning selected cache files..."));
                BeginWinterBusyPause();
                Task.Run(delegate
                {
                    try
                    {
                        int delFiles;
                        long freed = DiskCleanupEngine.CleanSelected(_diskCategories, out delFiles);
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            SetStatus(string.Format(Loc.T("✓ {0} alan açıldı ({1} dosya temizlendi).", "✓ Freed {0} ({1} files removed)."),
                                Loc.FormatBytes(freed), delFiles));
                            runJunkScan();
                        }));
                    }
                    finally
                    {
                        Dispatcher.BeginInvoke(new Action(EndWinterBusyPause));
                    }
                });
            };

            btnScanHogs.Click += delegate
            {
                SetStatus(Loc.T("C:\\ üzerindeki en büyük klasörler taranıyor...", "Scanning largest C:\\ user/AppData folders..."));
                BeginWinterBusyPause();
                Task.Run(delegate
                {
                    try
                    {
                        _largeFolders = DiskCleanupEngine.ScanTopUserSpaceHogs();
                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            dgHogs.ItemsSource = _largeFolders;
                            SetStatus(Loc.T("Büyük klasör analizi tamamlandı.", "Large folder scan finished."));
                        }));
                    }
                    finally
                    {
                        Dispatcher.BeginInvoke(new Action(EndWinterBusyPause));
                    }
                });
            };

            runJunkScan();
            if (_largeFolders != null) dgHogs.ItemsSource = _largeFolders;

            sv.Content = sp;
            return sv;
        }

        // =========================================================================
        // TAB 11: SECURITY RISK SCANNER, LIVE DNS BENCHMARK & WINDOWS REPAIR
        // =========================================================================
        private UIElement BuildSecurityAndRepairTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            Border secCard = UiTheme.MakeCard(new Thickness(16), new Thickness(0, 0, 0, 12));
            StackPanel ssp = new StackPanel();
            DockPanel shdr = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };

            StackPanel sbtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnRiskScan = UiTheme.MakePrimaryButton(Loc.T("🛡 Sistemi Tara (SHA-256)", "🛡 Scan Risks (SHA-256)"));
            Button btnDefQuick = UiTheme.MakeSecondaryButton(Loc.T("🦠 Defender Hızlı Tarama", "🦠 Defender Quick Scan"));
            Button btnRestoreQ = UiTheme.MakeSecondaryButton(Loc.T("↩ Karantinadan Geri Yükle", "↩ Restore Quarantined"));
            sbtns.Children.Add(btnRiskScan);
            sbtns.Children.Add(btnDefQuick);
            sbtns.Children.Add(btnRestoreQ);
            DockPanel.SetDock(sbtns, Dock.Right);
            shdr.Children.Add(sbtns);
            shdr.Children.Add(UiTheme.MakeTitle(Loc.T("🛡 Sistem Risk Analizi & Güvenli Karantina", "🛡 Security Risk Scanner & Safe Quarantine"), 15.5));
            ssp.Children.Add(shdr);

            DataGrid dgRisk = UiTheme.MakeModernGrid();
            dgRisk.Height = 200;
            UiTheme.AddTextColumn(dgRisk, Loc.T("Önem", "Severity"), "Severity", 85, false);
            UiTheme.AddTextColumn(dgRisk, Loc.T("Kategori", "Category"), "Category", 125, false);
            UiTheme.AddTextColumn(dgRisk, Loc.T("Bulgu", "Finding"), "Title", 1.3, true);
            UiTheme.AddTextColumn(dgRisk, "SHA-256", "Sha256Short", 145, false);
            UiTheme.AddTextColumn(dgRisk, Loc.T("Konum / Detay", "Path / Detail"), "Detail", 1.5, true);

            DataGridTemplateColumn qCol = new DataGridTemplateColumn { Header = Loc.T("Karantina", "Quarantine"), Width = 110 };
            FrameworkElementFactory btnQF = new FrameworkElementFactory(typeof(Button));
            btnQF.SetValue(Button.ContentProperty, Loc.T("Karantinaya Al", "Quarantine"));
            btnQF.SetValue(Control.BackgroundProperty, UiTheme.RoseBg);
            btnQF.SetValue(Control.ForegroundProperty, UiTheme.Rose);
            btnQF.AddHandler(Button.ClickEvent, new RoutedEventHandler(delegate(object s, RoutedEventArgs ev)
            {
                RiskFindingItem item = ((FrameworkElement)s).DataContext as RiskFindingItem;
                if (item != null && item.CanQuarantine)
                {
                    if (!Confirm(
                        Loc.T("Karantinaya Al", "Quarantine"),
                        Loc.T("Bu dosyadan çalışan süreçler sonlandırılacak ve dosya karantinaya taşınacak:\n\n",
                              "Processes running from this file will be terminated and the file will be moved to quarantine:\n\n")
                        + item.FilePath
                        + Loc.T("\n\nKaydedilmemiş veriler kaybolabilir. Devam edilsin mi?", "\n\nUnsaved data may be lost. Continue?")))
                    {
                        return;
                    }
                    string msg;
                    SecurityAndRepairEngine.QuarantineFile(item, out msg);
                    SetStatus(msg);
                }
            }));
            qCol.CellTemplate = new DataTemplate { VisualTree = btnQF };
            dgRisk.Columns.Add(qCol);
            ssp.Children.Add(dgRisk);
            secCard.Child = ssp;
            sp.Children.Add(secCard);

            Border dnsCard = UiTheme.MakeCard(new Thickness(16), new Thickness(0, 0, 0, 12));
            StackPanel dsp = new StackPanel();
            DockPanel dhdr = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };

            DataGrid dgDns = UiTheme.MakeModernGrid();
            dgDns.Height = 200;

            StackPanel dbtns = new StackPanel { Orientation = Orientation.Horizontal };
            Button btnPingDns = UiTheme.MakePrimaryButton(Loc.T("⚡ Canlı DNS Hız Testi Yap (ms)", "⚡ Benchmark Fastest DNS (ms)"));
            Button btnApplyDns = UiTheme.MakeSecondaryButton(Loc.T("✓ Seçili DNS'i Uygula", "✓ Apply Selected DNS"));
            dbtns.Children.Add(btnPingDns);
            dbtns.Children.Add(btnApplyDns);
            DockPanel.SetDock(dbtns, Dock.Right);
            dhdr.Children.Add(dbtns);
            dhdr.Children.Add(UiTheme.MakeTitle(Loc.T("🌐 Canlı Ping Testli DNS Değiştirici", "🌐 Live Latency Benchmark DNS Switcher"), 15.5));
            dsp.Children.Add(dhdr);

            UiTheme.AddTextColumn(dgDns, Loc.T("DNS Sağlayıcı", "DNS Provider"), "Name", 220, false);
            UiTheme.AddTextColumn(dgDns, "IPv4 (1)", "PrimaryIp", 115, false);
            UiTheme.AddTextColumn(dgDns, "IPv4 (2)", "SecondaryIp", 115, false);
            UiTheme.AddTextColumn(dgDns, Loc.T("Canlı Gecikme", "Live Latency"), "PingBadge", 145, false);
            UiTheme.AddTextColumn(dgDns, Loc.T("Açıklama", "Description"), Loc.IsEnglish ? "DescEn" : "DescTr", 1.4, true);

            if (_dnsPresets == null) _dnsPresets = SecurityAndRepairEngine.GetDnsPresets();
            dgDns.ItemsSource = _dnsPresets;
            dsp.Children.Add(dgDns);
            dnsCard.Child = dsp;
            sp.Children.Add(dnsCard);

            Border repCard = UiTheme.MakeCard(new Thickness(16), new Thickness(0));
            StackPanel rsp = new StackPanel();
            rsp.Children.Add(UiTheme.MakeTitle(Loc.T("🔧 Windows Sistem Onarımı, Ağ Sıfırlama ve Hızlı Araçlar", "🔧 Windows System Repair, Network Reset & Quick Tools"), 15.5));

            WrapPanel repairWrap = new WrapPanel { Margin = new Thickness(0, 10, 0, 6) };
            repairWrap.Children.Add(MakeQuickCmdButton(Loc.T("📦 Eski Programların Tümünü Güncelle (Winget)", "📦 Update All Outdated Apps (Winget)"), "cmd.exe", "/k winget upgrade --all --accept-package-agreements --accept-source-agreements", true));
            repairWrap.Children.Add(MakeQuickCmdButton("🔍 SFC /scannow", "cmd.exe", "/k sfc /scannow", true));
            repairWrap.Children.Add(MakeQuickCmdButton("🩺 DISM /RestoreHealth", "cmd.exe", "/k DISM /Online /Cleanup-Image /RestoreHealth", true));
            repairWrap.Children.Add(MakeQuickCmdButton("🧹 Update Artıklarını Temizle", "cmd.exe", "/k DISM /Online /Cleanup-Image /StartComponentCleanup", true));
            repairWrap.Children.Add(MakeQuickActionBtn(Loc.T("⚡ DNS Önbelleğini Temizle", "⚡ Flush DNS Cache"), delegate
            {
                CommandRunner.RunCapture("ipconfig.exe", "/flushdns", 2000);
                SetStatus(Loc.T("✓ DNS önbelleği temizlendi (ipconfig /flushdns).", "✓ DNS resolver cache flushed."));
            }));
            repairWrap.Children.Add(MakeQuickActionBtn(Loc.T("🔄 Explorer'ı Yeniden Başlat", "🔄 Restart File Explorer"), delegate
            {
                CommandRunner.RunCapture("taskkill.exe", "/f /im explorer.exe", 2000);
                Process.Start(CommandRunner.ResolveToolPath("explorer.exe"));
                SetStatus(Loc.T("✓ Dosya Gezgini yeniden başlatıldı.", "✓ Windows Explorer restarted."));
            }));
            repairWrap.Children.Add(MakeQuickCmdButton(Loc.T("📦 Program Ekle/Kaldır", "📦 Installed Apps"), "appwiz.cpl", "", false));
            repairWrap.Children.Add(MakeQuickCmdButton(Loc.T("📊 Kaynak İzleyicisi", "📊 Resource Monitor"), "resmon.exe", "", false));
            repairWrap.Children.Add(MakeQuickCmdButton(Loc.T("🛡 Windows Güvenliği", "🛡 Windows Security"), "explorer.exe", "windowsdefender:", false));
            repairWrap.Children.Add(MakeQuickCmdButton(Loc.T("📋 Olay Görüntüleyicisi", "📋 Event Viewer"), "eventvwr.msc", "", false));

            rsp.Children.Add(repairWrap);
            repCard.Child = rsp;
            sp.Children.Add(repCard);

            Action runRisk = delegate
            {
                SetStatus(Loc.T("Sistem süreçleri, imzalar, IFEO ve hosts dosyası taranıyor...", "Scanning running processes, signatures, IFEO, and hosts..."));
                Task.Run(delegate
                {
                    List<RiskFindingItem> list = SecurityAndRepairEngine.RunSystemRiskScan();
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        dgRisk.ItemsSource = list;
                        SetStatus(string.Format(Loc.T("Risk analizi tamamlandı: {0} incelenecek bulgu.", "Risk scan finished: {0} findings."), list.Count));
                    }));
                });
            };

            btnRiskScan.Click += delegate { runRisk(); };
            btnRestoreQ.Click += delegate
            {
                QuarantineEntry lastQ = SecurityAndRepairEngine.PeekLastQuarantined();
                if (lastQ != null && !Confirm(
                    Loc.T("Karantinadan Geri Yükle", "Restore from Quarantine"),
                    Loc.T("Şu dosya özgün konumuna geri taşınacak:\n\n", "This file will be moved back to its original location:\n\n")
                    + lastQ.OriginalPath
                    + Loc.T("\n\nYolun beklediğiniz yer olduğundan emin olun. Devam edilsin mi?", "\n\nMake sure the path is where you expect. Continue?")))
                {
                    return;
                }
                string msg;
                SecurityAndRepairEngine.RestoreLastQuarantined(out msg);
                SetStatus(msg);
            };
            btnDefQuick.Click += delegate
            {
                SetStatus(Loc.T("Windows Defender hızlı tarama başlatıldı...", "Running Microsoft Defender quick scan..."));
                Task.Run(delegate
                {
                    string outMsg = SecurityAndRepairEngine.ScanWithDefender("");
                    Dispatcher.BeginInvoke(new Action(delegate { SetStatus("Defender: " + outMsg.Trim()); }));
                });
            };

            btnPingDns.Click += delegate
            {
                SetStatus(Loc.T("DNS sunucularına canlı ping hız testi yapılıyor...", "Benchmarking DNS latency..."));
                Task.Run(delegate
                {
                    SecurityAndRepairEngine.BenchmarkDnsPresets(_dnsPresets);
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        dgDns.ItemsSource = null;
                        dgDns.ItemsSource = _dnsPresets;
                        SetStatus(Loc.T("✓ DNS hız testi tamamlandı! En düşük ms değerine sahip sunucuyu seçebilirsiniz.",
                                        "✓ DNS latency benchmark completed!"));
                    }));
                });
            };

            btnApplyDns.Click += delegate
            {
                DnsPresetItem sel = dgDns.SelectedItem as DnsPresetItem;
                if (sel == null)
                {
                    SetStatus(Loc.T("Lütfen tablodan bir DNS sağlayıcısı seçin.", "Please select a DNS row first."));
                    return;
                }
                string msg;
                SecurityAndRepairEngine.ApplyDnsToActiveAdapters(sel, out msg);
                SetStatus(msg);
            };

            runRisk();
            sv.Content = sp;
            return sv;
        }

        // =========================================================================
        // TAB 12: OPEN SOURCE (MIT), GITHUB SPONSORS & TECHNICIAN REPORT DEMO
        // =========================================================================
        private UIElement BuildPlansAndTechnicianTab()
        {
            ScrollViewer sv = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
            StackPanel sp = new StackPanel();

            int tweakCount = OptimizerEngine.GetApplicableTweaks().Count;

            Border intro = UiTheme.MakeCard(new Thickness(18), new Thickness(0, 0, 0, 12));
            StackPanel isp = new StackPanel();
            isp.Children.Add(UiTheme.MakeTitle(
                Loc.T("💎 Ücretsiz & MIT · GitHub Sponsors (yakında)",
                      "💎 Free & MIT Open Source · GitHub Sponsors (coming soon)"), 17));
            isp.Children.Add(UiTheme.MakeMuted(
                Loc.T("PulseWin11'in tüm özellikleri (RAM koruma, C-State termal profilleri, JSON yedekli ayarlar, 7/24 otopilot ve teknisyen teslim karnesi) istisnasız herkese ücretsiz ve MIT açık kaynaklıdır. Hiçbir özellik ücretli katman arkasında kilitlenmez.",
                      "Every capability in PulseWin11 (RAM guard, C-State thermal profiles, JSON-backed tweaks, 24/7 autopilot, and technician handover reports) is 100% free and MIT open source. No features are locked behind paid tiers."), 12.5));
            intro.Child = isp;
            sp.Children.Add(intro);

            UniformGrid tiers = new UniformGrid { Columns = 2, Margin = new Thickness(0, 0, 0, 14) };

            // Card 1: Free & MIT Open Source
            Border t1 = UiTheme.MakeCard(new Thickness(16), new Thickness(0, 0, 6, 0));
            t1.BorderBrush = UiTheme.Emerald;
            StackPanel s1 = new StackPanel();
            s1.Children.Add(UiTheme.MakeTitle(Loc.T("🌱 Ücretsiz & MIT Açık Kaynak", "🌱 Free & MIT Open Source"), 15.5));
            s1.Children.Add(new TextBlock
            {
                Text = Loc.T("Ücretsiz & MIT", "Free & MIT ($0)"),
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.Emerald,
                Margin = new Thickness(0, 6, 0, 8)
            });
            s1.Children.Add(UiTheme.MakeMuted(string.Format(Loc.T(
                "✓ Tek Tık Hızlandırma & Ön Plan Korumalı RAM\n✓ 4 Termal Güç Modu & ACPI Pil Sağlığı\n✓ {0} JSON Yedekli Geri Alınabilir Windows Ayarı\n✓ 7/24 İsteğe Bağlı Otopilot & Ping DNS\n✓ Teknisyen / Müşteri HTML Bakım Karnesi (Ücretsiz)\n✓ Sıfır Telemetri · Reklamsız · MIT Lisans",
                "✓ 1-Click Boost & Foreground-Safe RAM Guard\n✓ 4 Thermal Power Modes & ACPI Battery Check\n✓ {0} JSON-Backed Reversible Windows Tweaks\n✓ Optional 24/7 Autopilot & DNS Ping Benchmark\n✓ Technician / Client HTML Health Report (Free)\n✓ Zero Telemetry · Ad-Free · MIT License"), tweakCount), 12));
            Button b1 = UiTheme.MakeSecondaryButton(Loc.T("🔍 GitHub Kaynak Kodunu İncele", "🔍 Inspect Source on GitHub"));
            b1.Margin = new Thickness(0, 14, 0, 0);
            b1.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo { FileName = "https://github.com/huseyinyalciinn/pulsewin11", UseShellExecute = true }); } catch { }
            };
            s1.Children.Add(b1);
            t1.Child = s1;
            tiers.Children.Add(t1);

            // Card 2: GitHub Sponsors (coming soon)
            Border t2 = UiTheme.MakeCard(new Thickness(16), new Thickness(6, 0, 0, 0));
            t2.BorderBrush = UiTheme.AccentCyan;
            t2.BorderThickness = new Thickness(2);
            StackPanel s2 = new StackPanel();
            s2.Children.Add(UiTheme.MakeTitle(Loc.T("❤️ Topluluk Desteği & Açık Kaynak Sürdürülebilirliği", "❤️ Community Support & Open-Source Sustainability"), 15.5));
            s2.Children.Add(new TextBlock
            {
                Text = Loc.T("Ücretsiz & MIT · GitHub Sponsors (yakında)", "Free & MIT · GitHub Sponsors (coming soon)"),
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.AccentCyan,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 6, 0, 8)
            });
            s2.Children.Add(UiTheme.MakeMuted(Loc.T(
                "✓ Tüm güncellemeler ve gelecekteki imzalı sürümler herkese ücretsiz kalır\n✓ GitHub Sponsors (%0 platform komisyonu) yakında açılıyor\n✓ İsteğe bağlı gönüllü destek, bakım ve kod imzalama sürecine katkı sağlar\n✓ GitHub'da yıldız vermek ve geri bildirim paylaşmak da büyük destektir",
                "✓ All updates and future signed releases stay free for everyone\n✓ GitHub Sponsors (0% platform fee) is coming soon\n✓ Voluntary support helps fund maintenance and code-signing workflows\n✓ Starring the repository on GitHub and sharing feedback also helps directly"), 12));
            Button b2 = UiTheme.MakePrimaryButton(Loc.T("⭐ GitHub'da Yıldızla & Takip Et", "⭐ Star & Follow on GitHub"));
            b2.Margin = new Thickness(0, 14, 0, 0);
            b2.Click += delegate
            {
                try { Process.Start(new ProcessStartInfo { FileName = "https://github.com/huseyinyalciinn/pulsewin11", UseShellExecute = true }); } catch { }
            };
            s2.Children.Add(b2);
            t2.Child = s2;
            tiers.Children.Add(t2);

            sp.Children.Add(tiers);

            // Interactive Technician Report Live Preview Demo!
            Border demoCard = UiTheme.MakeCard(new Thickness(18), new Thickness(0));
            StackPanel dsp = new StackPanel();
            dsp.Children.Add(UiTheme.MakeTitle(
                Loc.T("🧪 Canlı Deneyin: Kendi Servis Adınızla 'Müşteri Cihaz Teslim Karnesi' Önizlemesi",
                      "🧪 Try Live Preview: Generate a Branded 'Client PC Service Certificate'"), 15));
            dsp.Children.Add(UiTheme.MakeMuted(
                Loc.T("Bilgisayar servisleri ve BT uzmanları için de ücretsiz sunulan bu raporu kendi dükkan/şirket adınızla hemen test edin:",
                      "Test the free HTML maintenance handover certificate for PC repair shops and IT technicians with your own brand name:"), 12));

            WrapPanel formRow = new WrapPanel { Margin = new Thickness(0, 10, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            TextBox txtShop = UiTheme.MakeSearchBox(Loc.T("Servis / Şirket Adı", "Shop / Company Name"));
            txtShop.Width = 250;
            txtShop.Text = Loc.T("Örnek Bilgisayar Teknik Servisi", "Apex PC Repair & IT Services");

            TextBox txtClient = UiTheme.MakeSearchBox(Loc.T("Müşteri / Cihaz Adı", "Customer / Asset Name"));
            txtClient.Width = 220;
            txtClient.Text = Loc.T("Ahmet Yılmaz — Gaming Laptop", "Client Laptop #104");

            Button btnGenDemo = UiTheme.MakePrimaryButton(Loc.T("📄 Logolu Servis Karnesi Oluştur & Aç", "📄 Generate Branded Certificate"));
            btnGenDemo.Click += delegate
            {
                HardwareSnapshot snapNow = _lastSnap != null ? _lastSnap : _hw.Sample();
                SystemHealthReport repNow = _cachedHealthReport != null ? _cachedHealthReport : AutopilotAndAuditEngine.RunComprehensiveSelfAudit(snapNow);
                string file = SystemExtraTools.ExportTechnicianCustomerReport(txtShop.Text, txtClient.Text, repNow, snapNow);
                SetStatus(Loc.T("✓ Servis teslim karnesi oluşturuldu: ", "✓ Branded service report generated: ") + file);
                try { Process.Start(file); } catch { }
            };

            formRow.Children.Add(txtShop);
            formRow.Children.Add(txtClient);
            formRow.Children.Add(btnGenDemo);
            dsp.Children.Add(formRow);
            demoCard.Child = dsp;
            sp.Children.Add(demoCard);

            sv.Content = sp;
            return sv;
        }

        // Every action that deletes, removes, stops or rewrites something asks first and
        // says what it is about to do. Cancel is the default button.
        private bool Confirm(string title, string body)
        {
            MessageBoxResult r = IsVisible
                ? System.Windows.MessageBox.Show(this, body, title, MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel)
                : System.Windows.MessageBox.Show(body, title, MessageBoxButton.OKCancel, MessageBoxImage.Warning, MessageBoxResult.Cancel);
            return r == MessageBoxResult.OK;
        }

        private bool ConfirmAutoHeal()
        {
            int pending = 0;
            List<SystemTweak> tweaks = OptimizerEngine.GetApplicableTweaks();
            for (int i = 0; i < tweaks.Count; i++)
            {
                if (tweaks[i].Recommended && !OptimizerEngine.IsTweakApplied(tweaks[i])) pending++;
            }
            return Confirm(
                Loc.T("Tek Tık İyileştirme", "1-Click Self-Heal"),
                string.Format(Loc.T(
                    "Bu işlem şunları yapacak:\n\n• İşlemci alt sınırını %5'e ayarlar\n• Arka plandaki uygulamaların belleğini boşaltır\n• Varsayılan geçici dosya ve önbellekleri kalıcı olarak siler (%TEMP%, Windows Temp, çökme dökümleri ve tarayıcı medya/kod önbellekleri)\n• Henüz uygulanmamış {0} önerilen ayarı uygular (yedeklenir, geri alınabilir)\n\nSilinen dosyalar geri getirilemez. Devam edilsin mi?",
                    "This will:\n\n• Set the minimum processor state to 5%\n• Trim the memory of background apps\n• Permanently delete default temporary files and caches (%TEMP%, Windows Temp, crash dumps, and browser media/code caches)\n• Apply {0} recommended tweaks that are not applied yet (backed up, reversible)\n\nDeleted files cannot be recovered. Continue?"),
                    pending));
        }

        private Button MakeQuickCmdButton(string label, string exe, string args, bool runAsAdmin)
        {
            Button b = UiTheme.MakeSecondaryButton(label);
            b.Margin = new Thickness(0, 0, 8, 8);
            b.Click += delegate
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo { FileName = CommandRunner.ResolveToolPath(exe), Arguments = args, UseShellExecute = true };
                    if (runAsAdmin) psi.Verb = "runas";
                    Process.Start(psi);
                }
                catch (Exception ex) { SetStatus(ex.Message); }
            };
            return b;
        }

        private Button MakeQuickActionBtn(string label, Action act)
        {
            Button b = UiTheme.MakeSecondaryButton(label);
            b.Margin = new Thickness(0, 0, 8, 8);
            b.Click += delegate { act(); };
            return b;
        }

        private static string GetExeKbText()
        {
            try
            {
                string exePath = Process.GetCurrentProcess().MainModule.FileName;
                if (File.Exists(exePath))
                {
                    long kb = (long)Math.Round(new FileInfo(exePath).Length / 1024.0);
                    return kb + " KB";
                }
            }
            catch { }
            return "~309 KB";
        }

        private static string ExportShareableScorePng(SystemHealthReport rep, HardwareSnapshot snap)
        {
            Border card = new Border
            {
                Width = 920,
                Height = 460,
                Background = UiTheme.BgWindow,
                BorderBrush = UiTheme.AccentCyan,
                BorderThickness = new Thickness(2),
                Padding = new Thickness(32),
                FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight
            };

            StackPanel root = new StackPanel();
            root.Children.Add(new TextBlock
            {
                Text = string.Format(
                    Loc.T("⚡ PulseWin11 {0} · KIZILELMA — Sistem Sağlık Karnesi", "⚡ PulseWin11 {0} · KIZILELMA — System Health Card"),
                    SystemExtraTools.AppVersionShort),
                FontSize = 24,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.AccentCyan
            });
            root.Children.Add(new TextBlock
            {
                Text = snap.OsSummary + "  ·  " + snap.CpuName + "  ·  " + snap.GpuSummary,
                FontSize = 13,
                Foreground = UiTheme.TextMuted,
                Margin = new Thickness(0, 6, 0, 22)
            });

            Border scoreBox = new Border
            {
                Background = UiTheme.BgCard,
                BorderBrush = UiTheme.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(22, 18, 22, 18),
                Margin = new Thickness(0, 0, 0, 18)
            };
            StackPanel sbSp = new StackPanel();
            sbSp.Children.Add(new TextBlock
            {
                Text = string.Format(
                    Loc.T("Sistem Sağlık Skoru:  {0} / 100   (Derece: {1})", "System Health Score:  {0} / 100   (Grade: {1})"),
                    rep.OverallScore, rep.Grade),
                FontSize = 30,
                FontWeight = FontWeights.Bold,
                Foreground = UiTheme.Emerald
            });
            sbSp.Children.Add(new TextBlock
            {
                Text = string.Format(
                    Loc.T("Bellek: {0}/100  ·  Termal & C-State: {1}/100  ·  Disk: {2}/100  ·  Güvenlik: {3}/100  ·  Hızlandırma: {4}/100",
                          "Memory: {0}/100  ·  Thermal & C-State: {1}/100  ·  Disk: {2}/100  ·  Security: {3}/100  ·  Tuning: {4}/100"),
                    rep.MemoryScore, rep.ThermalPowerScore, rep.DiskScore, rep.SecurityScore, rep.StartupTweakScore),
                FontSize = 14,
                Foreground = UiTheme.TextPrimary,
                Margin = new Thickness(0, 10, 0, 6)
            });
            sbSp.Children.Add(new TextBlock
            {
                Text = string.Format(
                    Loc.T("Toplam Kazanılan RAM: {0}   ·   Temizlenen Disk Çöpü: {1}   ·   {2}",
                          "Total RAM Reclaimed: {0}   ·   Disk Junk Cleaned: {1}   ·   {2}"),
                    Loc.FormatBytes(StorageManager.Config.TotalRamFreedBytes),
                    Loc.FormatBytes(StorageManager.Config.TotalDiskFreedBytes),
                    AutopilotAndAuditEngine.AutopilotMasterEnabled ? Loc.K("autopilot_on") : Loc.K("autopilot_off")),
                FontSize = 13,
                Foreground = UiTheme.AccentCyan
            });
            scoreBox.Child = sbSp;
            root.Children.Add(scoreBox);

            root.Children.Add(new TextBlock
            {
                Text = string.Format(
                    Loc.T("Ücretsiz & MIT Açık Kaynak ({0} Tek Exe):  github.com/huseyinyalciinn/pulsewin11   ·   @Huseyinyallcin",
                          "Free & MIT Open Source ({0} Single Exe):  github.com/huseyinyalciinn/pulsewin11   ·   @Huseyinyallcin"),
                    GetExeKbText()),
                FontSize = 14,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiTheme.TextPrimary,
                Margin = new Thickness(0, 14, 0, 0)
            });

            card.Child = root;
            card.Measure(new Size(920, 460));
            card.Arrange(new Rect(0, 0, 920, 460));
            card.UpdateLayout();

            string outFile = Path.Combine(StorageManager.BaseDir, "PulseWin11_Skor_Karti.png");
            CaptureElementToPng(card, outFile, 920, 460);
            return outFile;
        }

        public static void CaptureElementToPng(FrameworkElement el, string filePath)
        {
            CaptureElementToPng(el, filePath, 1000, 680);
        }

        public static void CaptureElementToPng(FrameworkElement el, string filePath, int minWidth, int minHeight)
        {
            if (el == null) return;
            int w = Math.Max(minWidth, (int)el.ActualWidth);
            int h = Math.Max(minHeight, (int)el.ActualHeight);
            RenderTargetBitmap rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(el);
            PngBitmapEncoder enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            using (FileStream fs = new FileStream(filePath, FileMode.Create))
            {
                enc.Save(fs);
            }
        }
    }

    public static class Program
    {
        private static bool _uiErrorShown = false;

        [STAThread]
        public static int Main(string[] args)
        {
            NativeMethods.SetProcessDPIAware();
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                AppLog.Write("Unhandled exception: " + e.ExceptionObject);
            };

            bool trayMode = false;
            if (args != null && args.Length > 0)
            {
                string flag = args[0].ToLowerInvariant();
                if (flag == "--tray")
                {
                    trayMode = true;
                }
                else
                {
                    ConsoleHelper.AttachToParentIfNeeded();
                    return RunCommandLine(flag, args);
                }
            }

            // Window and tray modes: only one instance per session.
            if (!SingleInstance.TryAcquire())
            {
                SingleInstance.SignalExistingInstance();
                return 0;
            }

            Application app = new Application();
            app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
            {
                // Log every UI error, keep the window alive, and tell the user once.
                AppLog.Write("UI exception: " + e.Exception);
                e.Handled = true;
                if (_uiErrorShown) return;
                _uiErrorShown = true;
                try
                {
                    System.Windows.MessageBox.Show(
                        Loc.T("Beklenmeyen bir hata oluştu. Ayrıntılar günlük dosyasına yazıldı:\n\n",
                              "An unexpected error occurred. Details were written to the log file:\n\n") + AppLog.LogPath,
                        "PulseWin11", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                catch { }
            };

            MainWindow win = new MainWindow(trayMode);
            SingleInstance.ListenForShowRequests(delegate
            {
                win.Dispatcher.BeginInvoke(new Action(win.BringToFront));
            });
            app.Run(win);
            SingleInstance.Release();
            return 0;
        }

        private static void PrintUsage()
        {
            Console.WriteLine("PulseWin11 " + SystemExtraTools.AppVersionTag);
            Console.WriteLine();
            Console.WriteLine("Usage: PulseWin11.exe [option]");
            Console.WriteLine("  (no option)    Open the main window");
            Console.WriteLine("  --tray         Start minimized to the system tray");
            Console.WriteLine("  --self-audit   Print the 0-100 health score and findings (changes nothing)");
            Console.WriteLine("  --clean-ram    Trim background memory, skipping the foreground app");
            Console.WriteLine("  --clean-disk   Delete temporary files and caches (permanent)");
            Console.WriteLine("  --auto-heal    RAM trim + disk cleanup + recommended tweaks, without asking");
            Console.WriteLine("  --version      Print the version");
            Console.WriteLine("  --help         Show this text");
            Console.WriteLine();
            Console.WriteLine("Exit codes: 0 = done, 2 = unknown option");
        }

        private static int RunCommandLine(string flag, string[] args)
        {
            if (flag == "--selftest" || flag == "--self-audit")
            {
                return RunSelfTest();
            }
            if (flag == "--clean-ram")
            {
                MemoryCleanResult r = MemoryCleanerEngine.CleanMemory(true);
                Console.WriteLine(string.Format("RAM Cleaned: {0}% -> {1}% (+{2})", r.BeforePercent, r.AfterPercent, Loc.FormatBytes(r.GainedBytes)));
                return 0;
            }
            if (flag == "--clean-disk")
            {
                List<DiskCategoryItem> cats = DiskCleanupEngine.BuildCategories();
                int del;
                long freed = DiskCleanupEngine.CleanSelected(cats, out del);
                Console.WriteLine(string.Format("Disk Cleaned: {0} ({1} files)", Loc.FormatBytes(freed), del));
                return 0;
            }
            if (flag == "--auto-heal")
            {
                Console.WriteLine(AutopilotAndAuditEngine.RunOneClickAutoHeal());
                return 0;
            }
            if (flag == "--capture-showcase")
            {
                string outDir = args.Length > 1 ? args[1] : StorageManager.BaseDir;
                string langOverride = args.Length > 2 ? args[2] : null;
                return RunShowcaseCapture(outDir, langOverride);
            }
            if (flag == "--capture-ux-guide")
            {
                string outDir = args.Length > 1 ? args[1] : StorageManager.BaseDir;
                string langOverride = args.Length > 2 ? args[2] : "tr";
                return RunUxGuideCapture(outDir, langOverride);
            }
            if (flag == "--version")
            {
                Console.WriteLine("PulseWin11 " + SystemExtraTools.AppVersionTag);
                return 0;
            }
            if (flag == "--help" || flag == "-h" || flag == "/?")
            {
                PrintUsage();
                return 0;
            }
            Console.WriteLine("Unknown option: " + args[0]);
            Console.WriteLine();
            PrintUsage();
            return 2;
        }

        private static int RunSelfTest()
        {
            Console.WriteLine("=== PulseWin11 " + SystemExtraTools.AppVersionTag + " Autonomous Self-Test ===");
            HardwareMonitor hw = new HardwareMonitor();
            hw.RefreshSlowTelemetrySync();
            System.Threading.Thread.Sleep(250);
            HardwareSnapshot snap = hw.Sample();
            Console.WriteLine("OS: " + snap.OsSummary);
            Console.WriteLine("CPU: " + snap.CpuName + " | Load: " + snap.CpuPercent.ToString("0.0") + "%");
            Console.WriteLine("RAM: " + snap.RamLoadPercent + "% | Used: " + Loc.FormatBytes(snap.UsedRamBytes) + " | Cached: " + Loc.FormatBytes(snap.CachedRamBytes));
            Console.WriteLine("GPU: " + snap.GpuSummary);

            SystemHealthReport health = AutopilotAndAuditEngine.RunComprehensiveSelfAudit(snap);
            Console.WriteLine(string.Format("Health Score: {0}/100 (Grade {1}) | Issues: {2}", health.OverallScore, health.Grade, health.Issues.Count));

            List<AutomationRule> rules = AutopilotAndAuditEngine.LoadOrCreateDefaultRules();
            Console.WriteLine("Programmable Autopilot Rules Loaded: " + rules.Count);
            Console.WriteLine("SELF-AUDIT " + SystemExtraTools.AppVersionTag + " COMPLETE");
            return 0;
        }

        private static int RunShowcaseCapture(string outDir, string langOverride)
        {
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            if (!string.IsNullOrEmpty(langOverride))
            {
                Loc.SetLanguage(langOverride);
            }

            Application app = new Application();
            MainWindow win = new MainWindow(false, true);
            win.EnableShowcaseReadOnlyMode(langOverride);
            int step = 0;
            int waitTicks = 0;

            win.ContentRendered += delegate
            {
                DispatcherTimer seqTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
                seqTimer.Tick += delegate
                {
                    win.OnLiveTimerTickProxy();
                    win.UpdateLayout();
                    FrameworkElement root = win.Content as FrameworkElement;

                    if (step == 0)
                    {
                        waitTicks++;
                        if (win.HasHealthReportReady || waitTicks >= 45)
                        {
                            step = 1;
                            waitTicks = 0;
                        }
                    }
                    else if (step == 1)
                    {
                        MainWindow.CaptureElementToPng(root, Path.Combine(outDir, "01_self_audit_dashboard.png"));
                        win.SwitchTab(1);
                        step = 2;
                        waitTicks = 0;
                    }
                    else if (step == 2)
                    {
                        MainWindow.CaptureElementToPng(root, Path.Combine(outDir, "02_autopilot_programmable_rules.png"));
                        win.SwitchTab(2);
                        step = 3;
                        waitTicks = 0;
                    }
                    else if (step == 3)
                    {
                        waitTicks++;
                        if (win.HasTopRamRowsReady || waitTicks >= 8)
                        {
                            MainWindow.CaptureElementToPng(root, Path.Combine(outDir, "03_smart_ram_guard.png"));
                            win.SwitchTab(3);
                            step = 4;
                            waitTicks = 0;
                        }
                    }
                    else if (step == 4)
                    {
                        MainWindow.CaptureElementToPng(root, Path.Combine(outDir, "04_laptop_thermal_power.png"));
                        seqTimer.Stop();
                        Console.WriteLine("CAPTURED ALL 4 SHOWCASE SCREENSHOTS OK -> " + outDir);
                        win.AllowRealExitAndClose();
                    }
                };
                seqTimer.Start();
            };
            app.Run(win);
            return 0;
        }

        private static int RunUxGuideCapture(string outDir, string langOverride)
        {
            if (!Directory.Exists(outDir)) Directory.CreateDirectory(outDir);
            if (!string.IsNullOrEmpty(langOverride)) Loc.SetLanguage(langOverride);

            Application app = new Application();
            MainWindow win = new MainWindow(false, true);
            win.EnableUxGuidePreviewMode(langOverride);
            int step = 0;

            win.ContentRendered += delegate
            {
                DispatcherTimer seqTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
                seqTimer.Tick += delegate
                {
                    win.OnLiveTimerTickProxy();
                    win.UpdateLayout();
                    FrameworkElement root = win.Content as FrameworkElement;
                    if (step == 0)
                    {
                        step = 1;
                    }
                    else if (step == 1)
                    {
                        MainWindow.CaptureElementToPng(root, Path.Combine(outDir, "ux_01_welcome_guide_and_simple_sidebar.png"));
                        Border fb = win.BuildFeedbackPanel(null);
                        fb.Width = 510;
                        fb.Height = 395;
                        fb.Measure(new Size(510, 395));
                        fb.Arrange(new Rect(0, 0, 510, 395));
                        fb.UpdateLayout();
                        MainWindow.CaptureElementToPng(fb, Path.Combine(outDir, "ux_02_feedback_dialog.png"), 510, 395);
                        seqTimer.Stop();
                        Console.WriteLine("CAPTURED UX GUIDE SCREENSHOTS OK -> " + outDir);
                        win.AllowRealExitAndClose();
                    }
                };
                seqTimer.Start();
            };
            app.Run(win);
            return 0;
        }
    }
}
