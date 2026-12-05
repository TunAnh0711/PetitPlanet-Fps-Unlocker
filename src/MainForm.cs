using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// Cozy botanical Bento dashboard for Petit Planet FPS Unlocker (CN & Global).
    /// Features embedded Poppins / HanWangMingBlack typography, official Petit Planet artwork & mascot,
    /// smooth rounded controls, external VSync control, Auto-Attach, Power Save, and real DXGI ETW FPS Overlay.
    /// </summary>
    public sealed class MainForm : Form
    {
        private static readonly int[] PresetFpsValues = new int[] { 60, 90, 120, 144, 165, 240 };

        private readonly AppConfig _config;
        private readonly FpsUnlockerEngine _engine;
        private readonly Dictionary<int, CozyButton> _presetButtons = new Dictionary<int, CozyButton>();
        private readonly List<Font> _ownedFonts = new List<Font>();
        private const int WM_HOTKEY = 0x0312;
        private const int HotkeyIdToggleOverlay = 1;
        private const int HotkeyIdTogglePin = 2;
        private const int MaxCustomResAttempts = 5;
        private int _customResAttempts;

        // Left navigation rail
        private Panel _railPanel;
        private CozyNavButton _navHome;
        private CozyNavButton _navSettings;
        private CozyNavButton _navOverlay;
        private CozyNavButton _navShortcut;

        // Top cozy header
        private Label _lblBrandTitle;
        private Label _lblBrandSub;
        private CozyButton _btnLangCycle;
        private CozyButton _btnWinMin;
        private CozyButton _btnWinClose;

        // Left Bento column: FPS card
        private CozyCard _cardFps;
        private Label _lblFpsHeader;
        private Label _lblFpsBig;
        private Label _lblFpsUnit;
        private CozyField _numFpsField;
        private NumericUpDown _numFps;
        private CozySlider _sliderFps;

        // Left Bento column: 2x2 cozy toggle cards
        private CozyToggleCard _cardUnlimited;
        private CozyToggleCard _cardVSync;
        private CozyToggleCard _cardPowerSave;
        private CozyToggleCard _cardOverlay;

        // Right Bento column: Hero game & launch card
        private CozyCard _cardHero;
        private Panel _heroArtBox;
        private Label _lblPathCaption;
        private Label _lblPathPill;
        private CozyButton _btnAutoDetect;
        private CozyButton _btnBrowse;
        private CozyButton _btnLaunch;

        // Right Bento column: Engine & live status card
        private CozyCard _cardEngine;
        private Label _lblUnityVer;
        private Label _lblFpsRvaBadge;
        private Label _lblVSyncRvaBadge;
        private Label _lblLiveStatus;

        // System tray
        private NotifyIcon _trayIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _trayStatusItem;
        private ToolStripMenuItem _trayShowItem;
        private ToolStripMenuItem _trayLaunchItem;
        private ToolStripMenuItem _trayFpsSubMenu;
        private ToolStripMenuItem _trayUnlimitedItem;
        private ToolStripMenuItem _trayVSyncItem;
        private ToolStripMenuItem _trayPowerSaveItem;
        private ToolStripMenuItem _trayOverlayItem;
        private ToolStripMenuItem _traySettingsItem;
        private ToolStripMenuItem _trayShortcutItem;
        private ToolStripMenuItem _trayOverlayPinItem;
        private ToolStripMenuItem _trayOverlayResetItem;
        private ToolStripMenuItem _trayDetachItem;
        private ToolStripMenuItem _trayExitItem;

        private Icon _customAppIcon;
        private ToolTip _toolTip;
        private System.Windows.Forms.Timer _fpsSaveTimer;
        private System.Windows.Forms.Timer _pollExitTimer;
        private System.Windows.Forms.Timer _autoAttachTimer;
        private System.Windows.Forms.Timer _customResTimer;
        private System.Windows.Forms.Timer _overlayTimer;

        private EtwFpsMonitor _etwMonitor;
        private FpsOverlayForm _overlayForm;

        private bool _forceExit;
        private bool _updatingFpsControls;
        private bool _loadingUi;
        private bool _isLaunching;
        private bool _configDirty;
        private int _engineInfoRequestSeq;
        private uint _skippedAttachPid;
        private int _autoAttachScanBusy;
        private string _heroStatusText = "Sẵn sàng";
        private Color _heroStatusColor = CozyTheme.MeadowGreen;

        private bool _draggingWindow;
        private Point _dragStart;
        private bool _hasLoaded;
        internal bool SuppressRuntimeTimersForScreenshot;

        internal CozyField FpsInputField { get { return _numFpsField; } }
        internal NumericUpDown FpsNumericControl { get { return _numFps; } }

        public MainForm()
        {
            CozyTheme.EnsureInitialized();

            string configWarning;
            _config = AppConfig.Load(out configWarning);
            L10n.CurrentLanguage = _config.Language;

            if (string.IsNullOrWhiteSpace(_config.GamePath) || !File.Exists(_config.GamePath))
            {
                string detected = GameLocator.FindBestInstallation();
                if (!string.IsNullOrEmpty(detected))
                    _config.GamePath = detected;
            }

            _engine = new FpsUnlockerEngine();
            SyncConfigToEngine();
            _engine.StatusChanged += OnEngineStatusChanged;
            _engine.StateChanged += OnEngineStateChanged;
            _engine.GameExited += OnEngineGameExited;

            // Design-time DPI is 96; WinForms rescales the fixed-pixel layout once on load.
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;

            InitializeComponent();
            InitializeTray();
            ApplyLocalizedTexts();
            LoadConfigToUi();

            if (!string.IsNullOrEmpty(configWarning))
            {
                DiagLogger.LogConfigEvent("Load", true, configWarning);
                UpdateStatus(configWarning, isError: false, isWarning: true);
            }
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            _hasLoaded = true;
            UpdateBigFpsDisplay();

            // Applied after auto-scaling so the radius matches the final window size.
            CozyTheme.ApplyRoundedRegion(this, 26);

            if (SuppressRuntimeTimersForScreenshot)
            {
                if (_trayIcon != null)
                    _trayIcon.Visible = false;
                return;
            }
            RefreshEngineInfo();
            if (_autoAttachTimer != null && _config.AutoAttach)
                _autoAttachTimer.Start();
            ApplyOverlayEnabledState();
            ApplyHotkeys();
            UpdateDetachTrayItem(_engine.State);
        }

        private void SyncConfigToEngine()
        {
            _engine.TargetFps = _config.TargetFps;
            _engine.UnlimitedFps = _config.UnlimitedFps;
            _engine.DisableVSync = _config.DisableVSync;
            _engine.PowerSave = _config.PowerSave;
            _engine.BackgroundFps = _config.BackgroundFps;
            _engine.ProcessPriority = _config.ProcessPriority;
        }

        private Font TrackFont(Font font)
        {
            _ownedFonts.Add(font);
            return font;
        }

        // Localized label fonts are created once per (language, size) and shared for the whole
        // form lifetime. Rebuilding Fonts on every language switch used to accumulate GDI+ font
        // handles, and disposing the previous round mid-session left a control measuring text
        // with a dead Font (ArgumentException in MeasureString) — WinForms keeps internal
        // references that outlive the Font assignment. A bounded cache fixes the leak without
        // any mid-session disposal.
        private readonly Dictionary<string, Font> _localizedFontCache = new Dictionary<string, Font>(StringComparer.Ordinal);

        private Font GetLocalizedFont(float sizePt)
        {
            string key = L10n.CurrentLanguage + "|" + sizePt.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
            Font cached;
            if (!_localizedFontCache.TryGetValue(key, out cached))
            {
                cached = CozyTheme.CreateDisplayFont(sizePt);
                _localizedFontCache[key] = cached;
            }
            return cached;
        }

        private void InitializeComponent()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(840, 560);
            BackColor = CozyTheme.ShellBg;
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            Font = TrackFont(CozyTheme.CreateBodyFont(9.0f));

            // =========================================================
            // 1. Slim Left Navigation Rail (inspired by Bento Dashboard)
            // =========================================================
            _railPanel = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(68, ClientSize.Height),
                BackColor = CozyTheme.RailBg
            };
            _railPanel.Paint += OnRailPaint;
            _railPanel.MouseDown += OnWindowDragMouseDown;
            _railPanel.MouseMove += OnWindowDragMouseMove;
            _railPanel.MouseUp += OnWindowDragMouseUp;
            Controls.Add(_railPanel);

            _navHome = new CozyNavButton
            {
                Location = new Point(12, 118),
                IsActive = true,
                IconImage = CozyTheme.GetAssetImage("tab_home.png")
            };
            _navHome.Click += (s, e) => { _navHome.IsActive = true; };
            _railPanel.Controls.Add(_navHome);

            _navSettings = new CozyNavButton
            {
                Location = new Point(12, 174),
                IsActive = false,
                NavIcon = NavGlyph.Gear
            };
            _navSettings.Click += OnSettingsClick;
            _railPanel.Controls.Add(_navSettings);

            _navOverlay = new CozyNavButton
            {
                Location = new Point(12, 230),
                IsActive = false,
                IconImage = CozyTheme.GetAssetImage("star_gold.png")
            };
            _navOverlay.Click += (s, e) => { _cardOverlay.Checked = !_cardOverlay.Checked; };
            _railPanel.Controls.Add(_navOverlay);

            _navShortcut = new CozyNavButton
            {
                Location = new Point(12, 286),
                IsActive = false,
                NavIcon = NavGlyph.Shortcut
            };
            _navShortcut.Click += OnCreateShortcutClick;
            _railPanel.Controls.Add(_navShortcut);

            _btnLangCycle = new CozyButton
            {
                Text = "VI",
                Font = TrackFont(CozyTheme.CreateDisplayFont(8.5f)),
                FillColor = CozyTheme.PastelSage,
                HoverColor = CozyTheme.PastelHoney,
                ForeColor = CozyTheme.InkPrimary,
                CornerRadius = 12,
                Location = new Point(13, ClientSize.Height - 54),
                Size = new Size(42, 30)
            };
            _btnLangCycle.Click += OnCycleLanguageClick;
            _railPanel.Controls.Add(_btnLangCycle);

            // =========================================================
            // 2. Cozy Top Header Bar (Logo + Title + Window Controls)
            // =========================================================
            var headerDrag = new Panel
            {
                Location = new Point(68, 0),
                Size = new Size(ClientSize.Width - 68, 76),
                BackColor = CozyTheme.ShellBg
            };
            headerDrag.Paint += OnHeaderPaint;
            headerDrag.MouseDown += OnWindowDragMouseDown;
            headerDrag.MouseMove += OnWindowDragMouseMove;
            headerDrag.MouseUp += OnWindowDragMouseUp;
            Controls.Add(headerDrag);

            _lblBrandTitle = new Label
            {
                Location = new Point(144, 9),
                AutoSize = true,
                ForeColor = CozyTheme.InkOnDark,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _lblBrandTitle.MouseDown += OnWindowDragMouseDown;
            _lblBrandTitle.MouseMove += OnWindowDragMouseMove;
            _lblBrandTitle.MouseUp += OnWindowDragMouseUp;
            headerDrag.Controls.Add(_lblBrandTitle);

            _lblBrandSub = new Label
            {
                Location = new Point(146, 44),
                AutoSize = true,
                ForeColor = Color.FromArgb(178, 245, 239, 220),
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _lblBrandSub.MouseDown += OnWindowDragMouseDown;
            _lblBrandSub.MouseMove += OnWindowDragMouseMove;
            _lblBrandSub.MouseUp += OnWindowDragMouseUp;
            headerDrag.Controls.Add(_lblBrandSub);

            _btnWinMin = new CozyButton
            {
                Text = "—",
                Font = TrackFont(CozyTheme.CreateDisplayFont(10f)),
                FillColor = Color.FromArgb(58, 245, 239, 220),
                HoverColor = Color.FromArgb(96, 245, 239, 220),
                ForeColor = CozyTheme.InkOnDark,
                BorderColor = Color.Transparent,
                CornerRadius = 16,
                Location = new Point(headerDrag.Width - 88, 20),
                Size = new Size(32, 32)
            };
            _btnWinMin.Click += (s, e) => { WindowState = FormWindowState.Minimized; };
            headerDrag.Controls.Add(_btnWinMin);

            _btnWinClose = new CozyButton
            {
                Text = "×",
                Font = TrackFont(CozyTheme.CreateDisplayFont(12f)),
                FillColor = Color.FromArgb(58, 245, 239, 220),
                HoverColor = CozyTheme.CoralSoft,
                ForeColor = CozyTheme.InkOnDark,
                BorderColor = Color.Transparent,
                CornerRadius = 16,
                Location = new Point(headerDrag.Width - 48, 20),
                Size = new Size(32, 32)
            };
            _btnWinClose.Click += (s, e) => Close();
            headerDrag.Controls.Add(_btnWinClose);

            // =========================================================
            // 3. Left Bento Column: FPS Control Card (Soft Sage)
            // =========================================================
            int leftX = 86;
            int leftW = 430;

            _cardFps = new CozyCard
            {
                CardColor = CozyTheme.PastelSage,
                CornerRadius = 22,
                Location = new Point(leftX, 82),
                Size = new Size(leftW, 200)
            };
            _cardFps.Paint += OnFpsCardDecorPaint;
            Controls.Add(_cardFps);

            _lblFpsHeader = new Label
            {
                Location = new Point(18, 14),
                AutoSize = true,
                ForeColor = CozyTheme.MeadowGreenDark,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _cardFps.Controls.Add(_lblFpsHeader);

            _lblFpsBig = new Label
            {
                Text = "120",
                Font = TrackFont(CozyTheme.CreateDisplayFont(26f)),
                ForeColor = CozyTheme.InkPrimary,
                Location = new Point(14, 34),
                AutoSize = true,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _cardFps.Controls.Add(_lblFpsBig);

            _lblFpsUnit = new Label
            {
                Text = "FPS",
                Font = TrackFont(CozyTheme.CreateDisplayFont(10f)),
                ForeColor = CozyTheme.MeadowGreenDark,
                Location = new Point(110, 60),
                AutoSize = true,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _cardFps.Controls.Add(_lblFpsUnit);

            _numFps = new NumericUpDown
            {
                Minimum = AppConfig.MinFps,
                Maximum = AppConfig.MaxFps,
                Increment = 5,
                ForeColor = CozyTheme.InkPrimary,
                Font = TrackFont(CozyTheme.CreateDisplayFont(10f)),
                TextAlign = HorizontalAlignment.Center
            };
            _numFps.ValueChanged += (s, e) =>
            {
                if (!_updatingFpsControls && !_loadingUi)
                    SetTargetFps((int)_numFps.Value, save: true);
            };
            _numFps.Leave += (s, e) => { CommitPendingFpsInput(); FlushPendingConfigSave(); };
            _numFpsField = CozyField.Host(_numFps, 90, 36, leftW - 104, 45);
            // Match _cardFps.CardColor so the rounded pill's outer corners blend seamlessly into the sage card.
            _numFpsField.BackColor = CozyTheme.PastelSage;
            _cardFps.Controls.Add(_numFpsField);

            _sliderFps = new CozySlider
            {
                Minimum = AppConfig.MinFps,
                Maximum = AppConfig.MaxFps,
                Location = new Point(10, 102),
                Size = new Size(leftW - 20, 32)
            };
            _sliderFps.ValueChanged += (s, e) =>
            {
                if (!_updatingFpsControls && !_loadingUi)
                    SetTargetFps(_sliderFps.Value, save: true);
            };
            _sliderFps.ValueCommitted += (s, e) => { CommitPendingFpsInput(); FlushPendingConfigSave(); };
            _cardFps.Controls.Add(_sliderFps);

            int chipW = 54;
            int chipGap = 7;
            int chipX = 16;
            foreach (int preset in PresetFpsValues)
            {
                int presetVal = preset;
                var chip = new CozyButton
                {
                    Text = presetVal.ToString(CultureInfo.InvariantCulture),
                    Font = TrackFont(CozyTheme.CreateDisplayFont(9.6f)),
                    FillColor = CozyTheme.CardWhite,
                    HoverColor = CozyTheme.PastelHoney,
                    ForeColor = CozyTheme.InkPrimary,
                    CornerRadius = 14,
                    Location = new Point(chipX, 148),
                    Size = new Size(chipW, 34)
                };
                chip.Click += (s, e) =>
                {
                    if (_cardUnlimited.Checked)
                        _cardUnlimited.Checked = false;
                    SetTargetFps(presetVal, save: true);
                    CommitPendingFpsInput();
                    FlushPendingConfigSave();
                };
                _cardFps.Controls.Add(chip);
                _presetButtons[presetVal] = chip;
                chipX += chipW + chipGap;
            }

            // =========================================================
            // 4. Left Bento Column: 2x2 Pastel Toggle Cards
            // =========================================================
            int cardW = 209;
            int cardH = 96;
            int row1Y = 294;
            int row2Y = 402;

            _cardUnlimited = new CozyToggleCard
            {
                CardColor = CozyTheme.PastelBlush,
                ToggleOnColor = CozyTheme.PillDark,
                Location = new Point(leftX, row1Y),
                Size = new Size(cardW, cardH)
            };
            _cardUnlimited.CheckedChanged += OnUnlimitedCheckedChanged;
            Controls.Add(_cardUnlimited);

            _cardVSync = new CozyToggleCard
            {
                CardColor = CozyTheme.PastelHoney,
                ToggleOnColor = CozyTheme.PillDark,
                Location = new Point(leftX + cardW + 12, row1Y),
                Size = new Size(cardW, cardH)
            };
            _cardVSync.CheckedChanged += OnDisableVSyncCheckedChanged;
            Controls.Add(_cardVSync);

            _cardPowerSave = new CozyToggleCard
            {
                CardColor = CozyTheme.PastelSky,
                ToggleOnColor = CozyTheme.PillDark,
                Location = new Point(leftX, row2Y),
                Size = new Size(cardW, cardH)
            };
            _cardPowerSave.CheckedChanged += OnPowerSaveCheckedChanged;
            Controls.Add(_cardPowerSave);

            _cardOverlay = new CozyToggleCard
            {
                CardColor = CozyTheme.PastelLavender,
                ToggleOnColor = CozyTheme.PillDark,
                BadgeIcon = CozyTheme.GetAssetImage("star_gold.png"),
                Location = new Point(leftX + cardW + 12, row2Y),
                Size = new Size(cardW, cardH)
            };
            _cardOverlay.CheckedChanged += OnShowOverlayCheckedChanged;
            Controls.Add(_cardOverlay);

            // =========================================================
            // 5. Right Bento Column: Hero Artwork & Launch Card
            // =========================================================
            int rightX = 528;
            int rightW = 296;

            _cardHero = new CozyCard
            {
                CardColor = CozyTheme.CardWhite,
                BorderColor = CozyTheme.CardBorder,
                CornerRadius = 22,
                Location = new Point(rightX, 82),
                Size = new Size(rightW, 300)
            };
            Controls.Add(_cardHero);

            _heroArtBox = new Panel
            {
                Location = new Point(10, 10),
                Size = new Size(rightW - 20, 126),
                BackColor = Color.Transparent
            };
            _heroArtBox.Paint += OnHeroArtPaint;
            _cardHero.Controls.Add(_heroArtBox);

            _lblPathCaption = new Label
            {
                Location = new Point(14, 144),
                AutoSize = true,
                ForeColor = CozyTheme.InkSecondary,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _cardHero.Controls.Add(_lblPathCaption);

            _lblPathPill = new Label
            {
                Location = new Point(14, 165),
                Size = new Size(rightW - 28, 24),
                ForeColor = CozyTheme.InkPrimary,
                BackColor = CozyTheme.PastelCream,
                TextAlign = ContentAlignment.MiddleLeft,
                AutoEllipsis = true,
                Padding = new Padding(6, 0, 6, 0),
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _cardHero.Controls.Add(_lblPathPill);

            int smallBtnW = (rightW - 36) / 2;
            _btnAutoDetect = new CozyButton
            {
                FillColor = CozyTheme.PastelHoney,
                HoverColor = Color.FromArgb(250, 232, 174),
                ForeColor = CozyTheme.InkPrimary,
                CornerRadius = 12,
                Location = new Point(14, 198),
                Size = new Size(smallBtnW, 32)
            };
            _btnAutoDetect.Click += OnAutoDetectClick;
            _cardHero.Controls.Add(_btnAutoDetect);

            _btnBrowse = new CozyButton
            {
                FillColor = CozyTheme.PastelCream,
                HoverColor = Color.FromArgb(234, 231, 220),
                ForeColor = CozyTheme.InkPrimary,
                CornerRadius = 12,
                Location = new Point(14 + smallBtnW + 8, 198),
                Size = new Size(smallBtnW, 32)
            };
            _btnBrowse.Click += OnBrowseClick;
            _cardHero.Controls.Add(_btnBrowse);

            _btnLaunch = new CozyButton
            {
                FillColor = CozyTheme.PillDark,
                HoverColor = CozyTheme.PillDarkHover,
                ForeColor = CozyTheme.InkOnDark,
                Glyph = PillGlyph.Check,
                ShowBadge = true,
                CornerRadius = 24,
                Location = new Point(14, 242),
                Size = new Size(rightW - 28, 46)
            };
            _btnLaunch.Click += OnLaunchClick;
            _cardHero.Controls.Add(_btnLaunch);

            // =========================================================
            // 6. Right Bento Column: Engine & Live Status Card
            // =========================================================
            _cardEngine = new CozyCard
            {
                CardColor = CozyTheme.CardWhite,
                BorderColor = CozyTheme.CardBorder,
                CornerRadius = 20,
                Location = new Point(rightX, 394),
                Size = new Size(rightW, 108)
            };
            _cardEngine.Paint += OnEngineCardDecorPaint;
            Controls.Add(_cardEngine);

            _lblUnityVer = new Label
            {
                Location = new Point(14, 12),
                Size = new Size(rightW - 54, 22),
                ForeColor = CozyTheme.InkPrimary,
                BackColor = Color.Transparent,
                AutoEllipsis = true,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _cardEngine.Controls.Add(_lblUnityVer);

            _lblFpsRvaBadge = new Label
            {
                Location = new Point(14, 38),
                Size = new Size(126, 22),
                BackColor = CozyTheme.PastelSage,
                ForeColor = CozyTheme.MeadowGreenDark,
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = true,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _cardEngine.Controls.Add(_lblFpsRvaBadge);

            _lblVSyncRvaBadge = new Label
            {
                Location = new Point(148, 38),
                Size = new Size(132, 22),
                BackColor = CozyTheme.PastelHoney,
                ForeColor = CozyTheme.SunnyGoldDark,
                TextAlign = ContentAlignment.MiddleCenter,
                AutoEllipsis = true,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _cardEngine.Controls.Add(_lblVSyncRvaBadge);

            _lblLiveStatus = new Label
            {
                Location = new Point(14, 68),
                Size = new Size(rightW - 28, 22),
                ForeColor = CozyTheme.MeadowGreenDark,
                BackColor = Color.Transparent,
                AutoEllipsis = true,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _cardEngine.Controls.Add(_lblLiveStatus);

            _toolTip = new ToolTip
            {
                AutoPopDelay = 12000,
                InitialDelay = 300,
                ReshowDelay = 150,
                ShowAlways = true
            };

            _fpsSaveTimer = new System.Windows.Forms.Timer { Interval = 400 };
            _fpsSaveTimer.Tick += (s, e) => FlushPendingConfigSave();

            _pollExitTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            _pollExitTimer.Tick += OnPollExitTimerTick;

            _autoAttachTimer = new System.Windows.Forms.Timer { Interval = 1500 };
            _autoAttachTimer.Tick += OnAutoAttachTimerTick;

            _customResTimer = new System.Windows.Forms.Timer { Interval = 3000 };
            _customResTimer.Tick += OnCustomResTimerTick;

            _overlayTimer = new System.Windows.Forms.Timer { Interval = 250 };
            _overlayTimer.Tick += OnOverlayTimerTick;
        }

        private void OnRailPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            float scale = CozyTheme.DpiScale(_railPanel);

            // Right subtle divider line
            using (var pen = new Pen(Color.FromArgb(38, 245, 239, 220), 1f))
                g.DrawLine(pen, _railPanel.Width - 1, 0, _railPanel.Width - 1, _railPanel.Height);

            // Cute Aqibao mascot badge at top of rail
            RectangleF halo = MainFormDecorLayout.ComputeRailMascotHalo(scale, _railPanel.Width);
            using (var b = new SolidBrush(Color.FromArgb(241, 235, 215)))
                g.FillEllipse(b, halo);

            Image mascot = CozyTheme.GetAssetImage("aqibao.png");
            if (mascot != null)
            {
                RectangleF mascotRect = MainFormDecorLayout.ComputeRailMascotImageRect(scale, _railPanel.Width, mascot.Width, mascot.Height);
                if (mascotRect.Width > 0f && mascotRect.Height > 0f)
                    g.DrawImage(mascot, mascotRect);
            }
        }

        private void OnHeaderPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Control header = sender as Control;
            float scale = CozyTheme.DpiScale(header ?? (Control)this);
            int headerWidth = header != null ? header.Width : Math.Max(0, ClientSize.Width - _railPanel.Width);

            RectangleF badgeRect = MainFormDecorLayout.ComputeHeaderLogoBadgeRect(scale, headerWidth);
            if (badgeRect.Width > 0f && badgeRect.Height > 0f)
            {
                float badgeRadius = MainFormDecorLayout.ComputeHeaderLogoBadgeRadius(scale);
                using (GraphicsPath badgePath = CozyTheme.CreateRoundedRectPath(badgeRect, badgeRadius))
                using (var badgeBrush = new SolidBrush(CozyTheme.CardWhite))
                    g.FillPath(badgeBrush, badgePath);
            }

            Image logo = CozyTheme.GetAssetImage("logo_petit.png");
            if (logo != null)
            {
                RectangleF logoRect = MainFormDecorLayout.ComputeHeaderLogoRect(scale, headerWidth, logo.Width, logo.Height);
                if (logoRect.Width > 0f && logoRect.Height > 0f)
                    g.DrawImage(logo, logoRect);
            }
        }

        private void OnFpsCardDecorPaint(object sender, PaintEventArgs e)
        {
            Image star = CozyTheme.GetAssetImage("star_mint.png");
            if (star != null)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                RectangleF starRect = MainFormDecorLayout.ComputeFpsCardStarRect(CozyTheme.DpiScale(_cardFps), _cardFps.Width);
                if (starRect.Width > 0f && starRect.Height > 0f)
                    e.Graphics.DrawImage(star, starRect);
            }
        }

        private void OnEngineCardDecorPaint(object sender, PaintEventArgs e)
        {
            Image star = CozyTheme.GetAssetImage("star_gold.png");
            if (star != null)
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                RectangleF starRect = MainFormDecorLayout.ComputeEngineCardStarRect(CozyTheme.DpiScale(_cardEngine), _cardEngine.Width);
                if (starRect.Width > 0f && starRect.Height > 0f)
                    e.Graphics.DrawImage(star, starRect);
            }
        }

        private void OnHeroArtPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF bounds = new RectangleF(0f, 0f, _heroArtBox.Width, _heroArtBox.Height);
            if (bounds.Width <= 0f || bounds.Height <= 0f)
                return;

            float scale = CozyTheme.DpiScale(_heroArtBox);
            float clipRadius = MainFormDecorLayout.ComputeHeroClipRadius(scale);
            using (GraphicsPath clip = CozyTheme.CreateRoundedRectPath(bounds, clipRadius))
            {
                g.SetClip(clip);
                Image hero = CozyTheme.GetAssetImage("hero_card.png");
                if (hero != null)
                {
                    g.DrawImage(hero, bounds);
                }
                else
                {
                    using (var b = new SolidBrush(CozyTheme.PastelSage))
                        g.FillRectangle(b, bounds);
                }

                // Subtle bottom vignette for warmth
                RectangleF vignette = MainFormDecorLayout.ComputeHeroVignetteRect(scale, _heroArtBox.Width, _heroArtBox.Height);
                if (vignette.Width > 0f && vignette.Height > 0f)
                {
                    using (var grad = new LinearGradientBrush(
                        vignette,
                        Color.FromArgb(0, 24, 34, 48),
                        Color.FromArgb(110, 24, 34, 48),
                        LinearGradientMode.Vertical))
                    {
                        g.FillRectangle(grad, vignette);
                    }
                }

                // Floating cozy status pill at top-left
                using (Font pillFont = CozyTheme.CreateSemiBoldFont(7.8f))
                {
                    SizeF ts = g.MeasureString(_heroStatusText, pillFont);
                    RectangleF pill = MainFormDecorLayout.ComputeHeroStatusPillRect(scale, _heroArtBox.Width, ts.Width);
                    float pillRadius = MainFormDecorLayout.ComputeHeroStatusPillRadius(scale);
                    RectangleF dot = MainFormDecorLayout.ComputeHeroStatusDotRect(scale, pill);
                    RectangleF textRect = MainFormDecorLayout.ComputeHeroStatusTextRect(scale, pill);

                    if (pill.Width > 0f && pill.Height > 0f)
                    {
                        using (GraphicsPath pp = CozyTheme.CreateRoundedRectPath(pill, pillRadius))
                        using (var pb = new SolidBrush(Color.FromArgb(236, 255, 255, 255)))
                            g.FillPath(pb, pp);

                        using (var dotBrush = new SolidBrush(_heroStatusColor))
                            g.FillEllipse(dotBrush, dot);

                        if (textRect.Width > 0f)
                        {
                            using (var tb = new SolidBrush(CozyTheme.InkPrimary))
                            using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                                g.DrawString(_heroStatusText, pillFont, tb, textRect, sf);
                        }
                    }
                }

                g.ResetClip();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            float outlineRadius = MainFormDecorLayout.ComputeWindowOutlineRadius(CozyTheme.DpiScale(this));
            using (GraphicsPath p = CozyTheme.CreateRoundedRectPath(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), outlineRadius))
            using (var pen = new Pen(Color.FromArgb(64, 245, 239, 220), 1.5f))
                e.Graphics.DrawPath(pen, p);
        }

        private void OnWindowDragMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _draggingWindow = true;
                _dragStart = Cursor.Position;
            }
        }

        private void OnWindowDragMouseMove(object sender, MouseEventArgs e)
        {
            if (_draggingWindow)
            {
                Point cur = Cursor.Position;
                Location = new Point(Left + (cur.X - _dragStart.X), Top + (cur.Y - _dragStart.Y));
                _dragStart = cur;
            }
        }

        private void OnWindowDragMouseUp(object sender, MouseEventArgs e)
        {
            _draggingWindow = false;
        }

        private void OnCycleLanguageClick(object sender, EventArgs e)
        {
            string cur = L10n.CurrentLanguage;
            string next = cur == L10n.LangVi ? L10n.LangEn : (cur == L10n.LangEn ? L10n.LangZh : L10n.LangVi);
            _config.Language = next;
            L10n.CurrentLanguage = next;
            ApplyLocalizedTexts();
            SaveConfigSafely();
        }

        private void OnCreateShortcutClick(object sender, EventArgs e)
        {
            string createdPath;
            string error;
            if (ShortcutService.TryCreateDesktopShortcut(_config.GamePath, out createdPath, out error))
            {
                UpdateStatus(
                    L10n.T("Đã tạo lối tắt ngoài Desktop.", "Desktop shortcut created.", "已创建桌面快捷方式。"),
                    isError: false,
                    isWarning: false);

                if (_trayIcon != null)
                {
                    _trayIcon.ShowBalloonTip(
                        2500,
                        "Petit Planet FPS Unlocker",
                        L10n.T(
                            "Đã tạo lối tắt ngoài Desktop với logo Petit Planet.",
                            "Desktop shortcut created with the Petit Planet logo.",
                            "已在桌面创建带《星布谷地》图标的快捷方式。"),
                        ToolTipIcon.Info);
                }
                return;
            }

            string message = L10n.T(
                "Không tạo được lối tắt ngoài Desktop: ",
                "Could not create the desktop shortcut: ",
                "无法创建桌面快捷方式：") + (error ?? string.Empty);

            UpdateStatus(message, isError: true, isWarning: false);
            MessageBox.Show(this, message, L10n.T("Lỗi", "Error", "错误"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        private void InitializeTray()
        {
            _trayMenu = new ContextMenuStrip();

            _trayStatusItem = new ToolStripMenuItem { Enabled = false };
            _trayMenu.Items.Add(_trayStatusItem);
            _trayMenu.Items.Add(new ToolStripSeparator());

            _trayShowItem = new ToolStripMenuItem(string.Empty, null, (s, e) => RestoreFromTray());
            _trayShowItem.Font = TrackFont(new Font(_trayShowItem.Font.FontFamily.Name, _trayShowItem.Font.Size, FontStyle.Bold));
            _trayMenu.Items.Add(_trayShowItem);

            _trayLaunchItem = new ToolStripMenuItem(string.Empty, null, OnLaunchClick);
            _trayMenu.Items.Add(_trayLaunchItem);

            _trayFpsSubMenu = new ToolStripMenuItem();
            foreach (int preset in PresetFpsValues)
            {
                int val = preset;
                _trayFpsSubMenu.DropDownItems.Add(val + " FPS", null, (s, e) =>
                {
                    if (_cardUnlimited.Checked)
                        _cardUnlimited.Checked = false;
                    SetTargetFps(val, save: true);
                    CommitPendingFpsInput();
                    FlushPendingConfigSave();
                });
            }
            _trayFpsSubMenu.DropDownItems.Add(new ToolStripSeparator());
            _trayUnlimitedItem = new ToolStripMenuItem(string.Empty, null, (s, e) => { _cardUnlimited.Checked = !_cardUnlimited.Checked; });
            _trayFpsSubMenu.DropDownItems.Add(_trayUnlimitedItem);
            _trayMenu.Items.Add(_trayFpsSubMenu);

            _trayVSyncItem = new ToolStripMenuItem(string.Empty, null, (s, e) =>
            {
                if (!_cardUnlimited.Checked)
                    _cardVSync.Checked = !_cardVSync.Checked;
            });
            _trayMenu.Items.Add(_trayVSyncItem);

            _trayPowerSaveItem = new ToolStripMenuItem(string.Empty, null, (s, e) => { _cardPowerSave.Checked = !_cardPowerSave.Checked; });
            _trayMenu.Items.Add(_trayPowerSaveItem);

            _trayOverlayItem = new ToolStripMenuItem(string.Empty, null, (s, e) => { _cardOverlay.Checked = !_cardOverlay.Checked; });
            _trayMenu.Items.Add(_trayOverlayItem);

            _trayOverlayPinItem = new ToolStripMenuItem(string.Empty, null, OnTrayOverlayPinClick);
            _trayMenu.Items.Add(_trayOverlayPinItem);

            _trayOverlayResetItem = new ToolStripMenuItem(string.Empty, null, OnTrayOverlayResetClick);
            _trayMenu.Items.Add(_trayOverlayResetItem);

            _trayDetachItem = new ToolStripMenuItem(string.Empty, null, OnTrayDetachClick);
            _trayMenu.Items.Add(_trayDetachItem);

            _traySettingsItem = new ToolStripMenuItem(string.Empty, null, OnSettingsClick);
            _trayMenu.Items.Add(_traySettingsItem);

            _trayShortcutItem = new ToolStripMenuItem(string.Empty, null, OnCreateShortcutClick);
            _trayMenu.Items.Add(_trayShortcutItem);

            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayExitItem = new ToolStripMenuItem(string.Empty, null, (s, e) => { _forceExit = true; Close(); });
            _trayMenu.Items.Add(_trayExitItem);

            _trayIcon = new NotifyIcon
            {
                Text = "Petit Planet FPS Unlocker",
                Icon = SystemIcons.Application,
                ContextMenuStrip = _trayMenu,
                Visible = true
            };
            _trayIcon.DoubleClick += (s, e) => RestoreFromTray();
        }

        private void ApplyLocalizedTexts()
        {
            // Fonts are created per language (iCiel Pony for vi/en, a CJK face for zh) and come
            // from a bounded cache shared for the form's lifetime — see _localizedFontCache.
            Text = L10n.T("Petit Planet FPS Unlocker", "Petit Planet FPS Unlocker", "星布谷地 帧率解锁工具");

            _lblBrandTitle.Font = GetLocalizedFont(15.5f);
            _lblBrandSub.Font = GetLocalizedFont(8.4f);
            _lblFpsHeader.Font = GetLocalizedFont(9.6f);
            _lblPathCaption.Font = GetLocalizedFont(8.4f);
            _lblPathPill.Font = GetLocalizedFont(8.2f);
            _btnAutoDetect.Font = GetLocalizedFont(8.8f);
            _btnBrowse.Font = GetLocalizedFont(8.8f);
            _btnLaunch.Font = GetLocalizedFont(9.6f);
            _lblUnityVer.Font = GetLocalizedFont(8.4f);
            _lblFpsRvaBadge.Font = GetLocalizedFont(8.2f);
            _lblVSyncRvaBadge.Font = GetLocalizedFont(8.2f);
            _lblLiveStatus.Font = GetLocalizedFont(8.2f);

            _cardUnlimited.RefreshFonts();
            _cardVSync.RefreshFonts();
            _cardPowerSave.RefreshFonts();
            _cardOverlay.RefreshFonts();

            _lblBrandTitle.Text = L10n.T("Petit Planet FPS", "Petit Planet FPS", "星布谷地 帧率解锁");
            _lblBrandSub.Text = L10n.T(
                "CN & Global · External Memory · Không inject DLL",
                "CN & Global · 100% External Memory · Zero Injection",
                "CN & Global · 纯外部内存读写 · 无 DLL 注入");

            _btnLangCycle.Text = L10n.CurrentLanguage == L10n.LangVi ? "VI" : (L10n.CurrentLanguage == L10n.LangZh ? "中" : "EN");

            _lblFpsHeader.Text = L10n.T(
                "Mục tiêu FPS (chỉnh mượt realtime)",
                "Target Frame Rate (live adjustable)",
                "目标帧率（游戏运行中实时生效）");

            _cardUnlimited.Title = L10n.T("Không giới hạn", "Unlimited FPS", "不限帧模式");
            _cardUnlimited.Subtitle = L10n.T("Mở tối đa (-1), tự tắt VSync", "Removes cap (-1) & VSync", "解除上限 (-1) 并关闭同步");

            _cardVSync.Title = L10n.T("Tắt VSync", "Disable VSync", "关闭垂直同步");
            _cardVSync.Subtitle = L10n.T("Ép vSyncCount = 0 ngoài RAM", "External QualitySettings=0", "外部内存强制关闭 VSync");

            _cardPowerSave.Title = L10n.T("Tiết kiệm nền", "Power Save", "后台省电模式");
            _cardPowerSave.Subtitle = L10n.T(
                string.Format("Hạ xuống {0} FPS khi Alt-Tab", _config.BackgroundFps),
                string.Format("Drops to {0} FPS in background", _config.BackgroundFps),
                string.Format("切出游戏自动降至 {0} FPS", _config.BackgroundFps));

            _cardOverlay.Title = L10n.T("Overlay FPS", "Real FPS HUD", "真帧率悬浮窗");
            _cardOverlay.Subtitle = L10n.T("Đo FPS thật qua DXGI ETW", "Cute live DXGI ETW overlay", "DXGI ETW 实时真帧率");

            _lblPathCaption.Text = L10n.T("Đường dẫn game (PetitPlanet.exe)", "Game Path (PetitPlanet.exe)", "游戏路径 (PetitPlanet.exe)");
            _btnAutoDetect.Text = L10n.T("Tự tìm", "Detect", "自动查找");
            _btnBrowse.Text = L10n.T("Chọn...", "Browse...", "浏览...");

            _toolTip.SetToolTip(_navHome, L10n.T("Bảng điều khiển FPS", "FPS Dashboard", "帧率主面板"));
            _toolTip.SetToolTip(_navSettings, L10n.T("Cài đặt nâng cao", "Advanced Settings", "高级设置"));
            _toolTip.SetToolTip(_navOverlay, L10n.T("Bật / tắt Overlay đo FPS thật", "Toggle Real FPS Overlay", "开关实时帧率悬浮窗"));
            _toolTip.SetToolTip(_navShortcut, L10n.T("Tạo lối tắt ngoài Desktop (logo Petit Planet)", "Create Desktop Shortcut (Petit Planet logo)", "创建桌面快捷方式（星布谷地图标）"));
            _toolTip.SetToolTip(_btnLangCycle, L10n.T("Đổi ngôn ngữ (VI / EN / ZH)", "Switch Language (VI / EN / ZH)", "切换界面语言"));

            if (_trayShowItem != null)
            {
                _trayShowItem.Text = L10n.T("Mở cửa sổ chính", "Show Window", "显示主窗口");
                _trayLaunchItem.Text = L10n.T("Khởi chạy && Mở khóa", "Launch && Unlock", "启动游戏并解锁");
                _trayFpsSubMenu.Text = L10n.T("Đổi nhanh FPS", "Quick FPS", "快捷切换帧率");
                _trayUnlimitedItem.Text = L10n.T("Không giới hạn (Unlimited)", "Unlimited FPS", "不限帧 (Unlimited)");
                _trayVSyncItem.Text = L10n.T("Tắt VSync (External)", "Disable VSync", "关闭垂直同步");
                _trayPowerSaveItem.Text = L10n.T("Tiết kiệm điện khi ở nền", "Background Power Save", "后台省电模式");
                _trayOverlayItem.Text = L10n.T("Overlay đo FPS thật (DXGI)", "Real FPS Overlay (DXGI)", "实时真帧率悬浮窗 (DXGI)");
                _traySettingsItem.Text = L10n.T("Cài đặt nâng cao...", "Settings...", "高级设置...");
                _trayShortcutItem.Text = L10n.T("Tạo lối tắt ngoài Desktop", "Create Desktop Shortcut", "创建桌面快捷方式");
                bool overlayPinned = _config.OverlayPinned;
                _trayOverlayPinItem.Text = overlayPinned
                    ? L10n.T("Bỏ ghim Overlay (cho phép kéo)", "Unpin Overlay (allow dragging)", "取消锁定悬浮窗（允许拖动）")
                    : L10n.T("Ghim Overlay (xuyên chuột)", "Pin Overlay (click-through)", "锁定悬浮窗（鼠标穿透）");
                _trayOverlayResetItem.Text = L10n.T("Đặt lại vị trí Overlay", "Reset Overlay Position", "重置悬浮窗位置");
                _trayExitItem.Text = L10n.T("Thoát chương trình", "Exit", "退出程序");
            }

            ApplyEngineState(_engine.State);
            SyncTrayCheckStates();
            UpdateBigFpsDisplay();
            UpdateDetachTrayItem(_engine.State);

        }

        private void SyncTrayCheckStates()
        {
            if (_trayUnlimitedItem != null) _trayUnlimitedItem.Checked = _config.UnlimitedFps;
            if (_trayVSyncItem != null) _trayVSyncItem.Checked = _config.DisableVSync || _config.UnlimitedFps;
            if (_trayPowerSaveItem != null) _trayPowerSaveItem.Checked = _config.PowerSave;
            if (_trayOverlayItem != null) _trayOverlayItem.Checked = _config.ShowFpsOverlay;
            if (_trayOverlayPinItem != null) _trayOverlayPinItem.Checked = _config.OverlayPinned;
            if (_navOverlay != null) _navOverlay.IsActive = _config.ShowFpsOverlay;
        }

        private void LoadConfigToUi()
        {
            _loadingUi = true;
            try
            {
                UpdatePathDisplay(_config.GamePath);
                _cardUnlimited.Checked = _config.UnlimitedFps;
                _cardVSync.Checked = _config.DisableVSync || _config.UnlimitedFps;
                _cardPowerSave.Checked = _config.PowerSave;
                _cardOverlay.Checked = _config.ShowFpsOverlay;
                SetTargetFps(_config.TargetFps, save: false);
                UpdateUnlimitedControlsState();
                UpdateAppIconFromGame();
                UpdateStatus(L10n.T("Sẵn sàng", "Ready", "就绪"), isError: false, isWarning: false);
            }
            finally
            {
                _loadingUi = false;
            }
        }

        private void UpdatePathDisplay(string fullPath)
        {
            if (string.IsNullOrWhiteSpace(fullPath))
            {
                _lblPathPill.Text = L10n.T("Chưa chọn PetitPlanet.exe", "Select PetitPlanet.exe", "尚未选择 PetitPlanet.exe");
                _toolTip.SetToolTip(_lblPathPill, string.Empty);
                return;
            }

            string display = fullPath;
            try
            {
                string dir = Path.GetDirectoryName(fullPath);
                string parentName = string.IsNullOrEmpty(dir) ? string.Empty : Path.GetFileName(dir);
                if (!string.IsNullOrEmpty(parentName))
                    display = parentName + "\\" + Path.GetFileName(fullPath);
            }
            catch
            {
            }

            _lblPathPill.Text = display;
            _toolTip.SetToolTip(_lblPathPill, fullPath);
        }

        private float CurrentLayoutScale()
        {
            // Before OnLoad, WinForms has not run PerformAutoScale() yet, so child control
            // bounds are still in 96-DPI design pixels. Scaling dynamic Locations early would
            // cause PerformAutoScale() to scale them a second time.
            if (!_hasLoaded)
                return 1f;

            return CozyTheme.DpiScale(this);
        }

        private void UpdateBigFpsDisplay()
        {
            float scale = CurrentLayoutScale();
            if (_config.UnlimitedFps)
            {
                _lblFpsBig.Text = "\u221E";
                _lblFpsUnit.Text = "MAX";
                _lblFpsUnit.Location = MainFormDecorLayout.ComputeFpsUnitLocation(scale, true, 1);
            }
            else
            {
                string fpsText = _config.TargetFps.ToString(CultureInfo.InvariantCulture);
                _lblFpsBig.Text = fpsText;
                _lblFpsUnit.Text = "FPS";
                _lblFpsUnit.Location = MainFormDecorLayout.ComputeFpsUnitLocation(scale, false, fpsText.Length);
            }
        }

        private void UpdateUnlimitedControlsState()
        {
            bool unlimited = _cardUnlimited.Checked;
            _sliderFps.Enabled = !unlimited;
            _numFps.Enabled = !unlimited;
            _cardVSync.ToggleEnabled = !unlimited;
            if (unlimited && !_cardVSync.Checked)
            {
                bool prev = _loadingUi;
                _loadingUi = true;
                _cardVSync.Checked = true;
                _loadingUi = prev;
            }
            HighlightActivePresetButton(unlimited ? -1 : _config.TargetFps);
            UpdateBigFpsDisplay();
            SyncTrayCheckStates();
        }

        private void OnUnlimitedCheckedChanged(object sender, EventArgs e)
        {
            if (_loadingUi) return;

            _config.UnlimitedFps = _cardUnlimited.Checked;
            if (!_config.UnlimitedFps)
            {
                bool prev = _loadingUi;
                _loadingUi = true;
                _cardVSync.Checked = _config.DisableVSync;
                _loadingUi = prev;
            }

            _engine.UnlimitedFps = _config.UnlimitedFps;
            _engine.DisableVSync = _config.DisableVSync;
            UpdateUnlimitedControlsState();
            SaveConfigSafely();
        }

        private void OnDisableVSyncCheckedChanged(object sender, EventArgs e)
        {
            if (_loadingUi) return;

            _config.DisableVSync = _cardVSync.Checked;
            _engine.DisableVSync = _config.DisableVSync;
            SyncTrayCheckStates();
            SaveConfigSafely();
        }

        private void OnPowerSaveCheckedChanged(object sender, EventArgs e)
        {
            if (_loadingUi) return;

            _config.PowerSave = _cardPowerSave.Checked;
            _engine.PowerSave = _config.PowerSave;
            SyncTrayCheckStates();
            SaveConfigSafely();
        }

        private void OnShowOverlayCheckedChanged(object sender, EventArgs e)
        {
            if (_loadingUi) return;

            _config.ShowFpsOverlay = _cardOverlay.Checked;
            SyncTrayCheckStates();
            ApplyOverlayEnabledState();
            SaveConfigSafely();
        }

        private void ApplyOverlayEnabledState()
        {
            if (_config.ShowFpsOverlay)
            {
                if (_etwMonitor == null)
                    _etwMonitor = new EtwFpsMonitor();
                _etwMonitor.Start();

                if (_overlayForm == null || _overlayForm.IsDisposed)
                {
                    _overlayForm = new FpsOverlayForm();
                    _overlayForm.OverlayChanged += OnOverlayChanged;

                    if (_config.OverlayX != int.MinValue && _config.OverlayY != int.MinValue)
                        _overlayForm.ApplySavedPosition(_config.OverlayX, _config.OverlayY);
                    else
                        _overlayForm.ApplySavedPosition(int.MinValue, int.MinValue);

                    _overlayForm.SetPinned(_config.OverlayPinned);
                }

                // Settings can change the pin state while the HUD already exists. The tray and hotkey
                // paths call SetPinned directly, so this is where the rest of the UI catches up.
                if (_overlayForm.IsPinned != _config.OverlayPinned)
                    _overlayForm.SetPinned(_config.OverlayPinned);

                UpdateOverlayNow();
                if (!_overlayForm.Visible)
                    _overlayForm.Show();

                if (_overlayTimer != null && !_overlayTimer.Enabled)
                    _overlayTimer.Start();
            }
            else
            {
                if (_overlayTimer != null && _overlayTimer.Enabled)
                    _overlayTimer.Stop();

                if (_overlayForm != null && !_overlayForm.IsDisposed && _overlayForm.Visible)
                    _overlayForm.Hide();

                if (_etwMonitor != null)
                    _etwMonitor.Stop();
            }
        }

        private void OnOverlayTimerTick(object sender, EventArgs e)
        {
            UpdateOverlayNow();
        }

        private void UpdateOverlayNow()
        {
            if (!_config.ShowFpsOverlay || _overlayForm == null || _overlayForm.IsDisposed)
                return;

            uint activePid = _engine.ActiveProcessId;
            if (activePid == 0)
            {
                uint runningPid;
                string runningPath;
                if (GameLocator.TryFindRunningGame(out runningPid, out runningPath))
                    activePid = runningPid;
            }

            if (_etwMonitor != null)
                _etwMonitor.TargetProcessId = activePid;

            FpsMetrics metrics = _etwMonitor != null ? _etwMonitor.GetCurrentMetrics() : new FpsMetrics();

            bool powerSaveActive = false;
            if (_config.PowerSave && activePid != 0)
            {
                IntPtr fg = NativeMethods.GetForegroundWindow();
                if (fg != IntPtr.Zero)
                {
                    uint fgPid;
                    NativeMethods.GetWindowThreadProcessId(fg, out fgPid);
                    if (fgPid != 0 && fgPid != activePid)
                        powerSaveActive = true;
                }
            }

            int shownTarget = powerSaveActive ? _config.BackgroundFps : _config.TargetFps;
            bool unlimited = _config.UnlimitedFps && !powerSaveActive;

            _overlayForm.UpdateDisplay(metrics, shownTarget, unlimited);
        }

        private void OnOverlayChanged(object sender, EventArgs e)
        {
            if (_overlayForm == null || _overlayForm.IsDisposed)
                return;

            _config.OverlayPinned = _overlayForm.IsPinned;

            if (!_overlayForm.IsPinned)
            {
                _config.OverlayX = _overlayForm.Left;
                _config.OverlayY = _overlayForm.Top;
            }

            _configDirty = true;
            if (_fpsSaveTimer != null)
            {
                _fpsSaveTimer.Stop();
                _fpsSaveTimer.Start();
            }
        }

        private bool SaveConfigSafely()
        {
            string saveErr;
            if (_config.Save(out saveErr))
            {
                _configDirty = false;
                return true;
            }

            if (string.IsNullOrEmpty(saveErr))
                saveErr = L10n.T("Lưu cấu hình thất bại.", "Failed to save configuration.", "保存配置失败。");

            DiagLogger.LogConfigEvent("Save", false, saveErr);
            UpdateStatus(saveErr, isError: false, isWarning: true);
            return false;
        }

        private bool FlushPendingConfigSave()
        {
            if (_fpsSaveTimer != null) _fpsSaveTimer.Stop();
            if (!_configDirty) return true;
            return SaveConfigSafely();
        }

        private void ApplyGamePath(string path)
        {
            if (AppConfig.IsSafePathString(path))
            {
                _config.GamePath = path;
                SaveConfigSafely();
            }
            UpdatePathDisplay(_config.GamePath);
            RefreshEngineInfo();
            UpdateAppIconFromGame();
        }

        private void UpdateAppIconFromGame()
        {
            Icon newIcon = null;
            try
            {
                if (!string.IsNullOrEmpty(_config.GamePath) &&
                    AppConfig.IsSafePathString(_config.GamePath) &&
                    File.Exists(_config.GamePath))
                {
                    newIcon = Icon.ExtractAssociatedIcon(_config.GamePath);
                }
            }
            catch
            {
                newIcon = null;
            }

            Icon oldIcon = _customAppIcon;
            _customAppIcon = newIcon;
            Icon displayIcon = newIcon != null ? newIcon : SystemIcons.Application;
            Icon = displayIcon;
            if (_trayIcon != null) _trayIcon.Icon = displayIcon;
            if (oldIcon != null) oldIcon.Dispose();
        }

        private void SetTargetFps(int fps, bool save)
        {
            int clamped = AppConfig.ClampFps(fps);
            _updatingFpsControls = true;
            try
            {
                _sliderFps.Value = clamped;
                _numFps.Value = clamped;
            }
            finally
            {
                _updatingFpsControls = false;
            }

            bool changed = _engine.TargetFps != clamped;
            _engine.TargetFps = clamped;
            _config.TargetFps = clamped;
            UpdateBigFpsDisplay();
            HighlightActivePresetButton(_config.UnlimitedFps ? -1 : clamped);

            if (save)
            {
                _configDirty = true;
                if (_fpsSaveTimer != null)
                {
                    _fpsSaveTimer.Stop();
                    _fpsSaveTimer.Start();
                }
            }

            if (changed && !_config.UnlimitedFps && _engine.IsRunning && _engine.IsInitialized)
            {
                UpdateStatus(
                    L10n.T(string.Format("Đang áp dụng {0} FPS...", clamped), string.Format("Applying {0} FPS...", clamped), string.Format("正在应用 {0} FPS...", clamped)),
                    isError: false,
                    isWarning: false);
            }
        }

        private void HighlightActivePresetButton(int currentFps)
        {
            foreach (var kv in _presetButtons)
            {
                bool active = kv.Key == currentFps;
                kv.Value.FillColor = active ? CozyTheme.PillDark : CozyTheme.CardWhite;
                kv.Value.HoverColor = active ? CozyTheme.PillDarkHover : CozyTheme.PastelHoney;
                kv.Value.ForeColor = active ? CozyTheme.InkOnDark : CozyTheme.InkPrimary;
            }
        }

        private void RefreshEngineInfo()
        {
            int reqSeq = Interlocked.Increment(ref _engineInfoRequestSeq);
            string gamePath = (_config.GamePath ?? string.Empty).Trim();

            if (string.IsNullOrEmpty(gamePath))
            {
                SetEngineBadges(L10n.T("Chưa chọn game", "Game not selected", "未选择游戏"), "FPS: --", "VSync: --", false);
                return;
            }

            SetEngineBadges(L10n.T("Đang kiểm tra Unity...", "Inspecting Unity...", "正在检查引擎..."), "FPS: ...", "VSync: ...", true);

            ThreadPool.QueueUserWorkItem(delegate
            {
                string verLabel;
                string fpsBadge;
                string vsyncBadge;
                bool ok;
                ComputeEngineInfo(gamePath, out verLabel, out fpsBadge, out vsyncBadge, out ok);

                InvokeOnUiThread(delegate
                {
                    if (reqSeq != Thread.VolatileRead(ref _engineInfoRequestSeq))
                        return;
                    SetEngineBadges(verLabel, fpsBadge, vsyncBadge, ok);
                });
            });
        }

        private void SetEngineBadges(string unityLabel, string fpsBadge, string vsyncBadge, bool ok)
        {
            _lblUnityVer.Text = unityLabel;
            _lblUnityVer.ForeColor = ok ? CozyTheme.InkPrimary : CozyTheme.CoralSoft;
            _lblFpsRvaBadge.Text = fpsBadge;
            _lblVSyncRvaBadge.Text = vsyncBadge;
            _toolTip.SetToolTip(_lblUnityVer, unityLabel);
        }

        private static void ComputeEngineInfo(string gamePath, out string verLabel, out string fpsBadge, out string vsyncBadge, out bool ok)
        {
            verLabel = "Unity";
            fpsBadge = "FPS: N/A";
            vsyncBadge = "VSync: N/A";
            ok = false;

            string canonicalPath;
            string pathErr;
            if (!FpsUnlockerEngine.ValidateGameExecutablePath(gamePath, out canonicalPath, out pathErr))
            {
                verLabel = pathErr ?? "Invalid path";
                return;
            }

            string gameDir = Path.GetDirectoryName(canonicalPath);
            string unityDll = Path.Combine(gameDir, "UnityPlayer.dll");
            uint rva;
            uint imageSize;
            VSyncLayout vsyncLayout;
            string ver;
            bool isVerifiedVersion;
            string err;
            if (FpsUnlockerEngine.ResolveFpsAndVSyncRva(unityDll, out rva, out imageSize, out vsyncLayout, out ver, out isVerifiedVersion, out err))
            {
                verLabel = string.Format("Unity {0}", ver);
                fpsBadge = string.Format("FPS 0x{0:X}", rva);
                vsyncBadge = (vsyncLayout != null && vsyncLayout.IsValid)
                    ? string.Format("VSync 0x{0:X}", vsyncLayout.QualitySettingsRva)
                    : "VSync N/A";
                ok = true;
            }
            else
            {
                verLabel = err ?? "Pattern mismatch";
            }
        }

        private void OnAutoDetectClick(object sender, EventArgs e)
        {
            string detected = GameLocator.FindBestInstallation();
            if (!string.IsNullOrEmpty(detected))
            {
                ApplyGamePath(detected);
                UpdateStatus(L10n.T("Đã tự tìm thấy cài đặt game.", "Detected Petit Planet install.", "已自动检测到游戏路径。"), isError: false, isWarning: false);
            }
            else
            {
                MessageBox.Show(
                    this,
                    L10n.T("Không tìm thấy Petit Planet qua HoYoPlay. Vui lòng chọn thủ công PetitPlanet.exe.",
                           "Could not detect Petit Planet via HoYoPlay. Please browse manually.",
                           "未能检测到游戏路径，请手动选择 PetitPlanet.exe。"),
                    L10n.T("Tự tìm", "Detect", "自动查找"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        private bool PromptSelectGameExe()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = L10n.T("Chọn file PetitPlanet.exe", "Select PetitPlanet.exe", "选择 PetitPlanet.exe");
                dlg.Filter = "PetitPlanet.exe|PetitPlanet.exe|Executable (*.exe)|*.exe";

                string currentPath = (_config.GamePath ?? string.Empty).Trim();
                if (!string.IsNullOrEmpty(currentPath) && AppConfig.IsSafePathString(currentPath))
                {
                    try
                    {
                        string dir = Path.GetDirectoryName(currentPath);
                        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                            dlg.InitialDirectory = dir;
                    }
                    catch { }
                }

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    ApplyGamePath(dlg.FileName);
                    return true;
                }
            }
            return false;
        }

        private void OnBrowseClick(object sender, EventArgs e)
        {
            PromptSelectGameExe();
        }

        private void OnSettingsClick(object sender, EventArgs e)
        {
            CommitPendingFpsInput();
            FlushPendingConfigSave();

            using (var dlg = new SettingsForm(_config))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    SyncConfigToEngine();
                    SaveConfigSafely();
                    ApplyLocalizedTexts();
                    RefreshEngineInfo();
                    UpdateOverlayNow();
                    ApplyOverlayEnabledState();
                    ApplyHotkeys();

                    // Resolution changed mid-session: resize now, then keep re-applying like after a launch.
                    if (StartCustomResolutionReapply() && _engine.State == EngineState.Monitoring)
                        ApplyCustomResolutionNow();

                    if (_autoAttachTimer != null)
                    {
                        if (_config.AutoAttach && !_autoAttachTimer.Enabled) _autoAttachTimer.Start();
                        else if (!_config.AutoAttach && _autoAttachTimer.Enabled) _autoAttachTimer.Stop();
                    }
                }
            }
        }

        private void CommitPendingFpsInput()
        {
            int typedFps;
            int target = int.TryParse(_numFps.Text.Trim(), out typedFps)
                ? AppConfig.ClampFps(typedFps)
                : AppConfig.ClampFps((int)_numFps.Value);

            if (target != _config.TargetFps || (int)_numFps.Value != target || _sliderFps.Value != target)
                SetTargetFps(target, save: true);
        }

        private void SetLaunchControlsState(bool canLaunch, string buttonText, Color backColor)
        {
            _btnLaunch.Enabled = canLaunch;
            _btnLaunch.Text = buttonText;
            _btnLaunch.FillColor = backColor;
            _btnLaunch.HoverColor = canLaunch ? CozyTheme.PillDarkHover : backColor;
            _btnLaunch.Glyph = canLaunch ? PillGlyph.Check : PillGlyph.Arrow;
            _btnLaunch.ShowBadge = true;

            if (_trayLaunchItem != null)
                _trayLaunchItem.Enabled = canLaunch;
        }

        private void ApplyEngineState(EngineState state)
        {
            switch (state)
            {
                case EngineState.Launching:
                case EngineState.Initializing:
                case EngineState.Monitoring:
                    if (_pollExitTimer != null && _pollExitTimer.Enabled) _pollExitTimer.Stop();
                    SetLaunchControlsState(
                        canLaunch: false,
                        buttonText: _engine.IsAttachedSession
                            ? L10n.T("Đã gắn vào game (Đang chạy)", "Attached · Unlocking Active", "已附加 · 正在实时解锁")
                            : L10n.T("Đang chạy (Chỉnh FPS trực tiếp)", "Running · Adjust Live", "运行中 · 可实时调帧"),
                        backColor: CozyTheme.PillDark);
                    StartCustomResolutionReapply();
                    break;

                case EngineState.MonitoringError:
                    SetLaunchControlsState(
                        canLaunch: false,
                        buttonText: L10n.T("Game đang chạy (Đã dừng)", "Game Running (Stopped)", "游戏运行中（已停止）"),
                        backColor: CozyTheme.CoralSoft);
                    if (_pollExitTimer != null && !_pollExitTimer.Enabled) _pollExitTimer.Start();
                    if (_customResTimer != null && _customResTimer.Enabled) _customResTimer.Stop();
                    break;

                case EngineState.Idle:
                case EngineState.UserStopped:
                case EngineState.GameExited:
                    if (_pollExitTimer != null && _pollExitTimer.Enabled) _pollExitTimer.Stop();
                    if (_customResTimer != null && _customResTimer.Enabled) _customResTimer.Stop();
                    SetLaunchControlsState(
                        canLaunch: true,
                        buttonText: L10n.T("Khởi chạy & Mở khóa FPS", "Launch & Unlock FPS", "启动游戏并解锁帧率"),
                        backColor: CozyTheme.PillDark);
                    break;

                case EngineState.Disposing:
                case EngineState.Disposed:
                    if (_pollExitTimer != null && _pollExitTimer.Enabled) _pollExitTimer.Stop();
                    if (_autoAttachTimer != null && _autoAttachTimer.Enabled) _autoAttachTimer.Stop();
                    if (_customResTimer != null && _customResTimer.Enabled) _customResTimer.Stop();
                    break;
            }

            UpdateDetachTrayItem(state);
        }

        private void OnPollExitTimerTick(object sender, EventArgs e)
        {
            if (_engine.CheckTrackedProcessExited() && _pollExitTimer != null)
                _pollExitTimer.Stop();
        }

        /// <summary>
        /// Some game builds re-apply their saved display settings from the registry a few seconds
        /// after the title screen appears, overriding -screen-width/-screen-height. The resize is
        /// therefore re-applied several times, for both launch and Auto-Attach sessions.
        /// </summary>
        private bool StartCustomResolutionReapply()
        {
            if (_customResTimer == null || !_config.UseCustomResolution || _config.FullscreenMode)
                return false;

            _customResAttempts = 0;
            _customResTimer.Stop();
            _customResTimer.Start();
            return true;
        }

        private void ApplyCustomResolutionNow()
        {
            uint pid = _engine.ActiveProcessId;
            if (pid != 0 && _config.UseCustomResolution && !_config.FullscreenMode)
                GameDisplayService.TryResizeGameWindow(pid, _config.CustomWidth, _config.CustomHeight);
        }

        private void OnCustomResTimerTick(object sender, EventArgs e)
        {
            if (_customResTimer == null)
                return;

            EngineState state = _engine.State;
            if (state != EngineState.Monitoring && state != EngineState.Initializing && state != EngineState.Launching)
            {
                _customResTimer.Stop();
                return;
            }

            if (state != EngineState.Monitoring)
                return; // still loading; do not burn attempts yet

            ApplyCustomResolutionNow();

            if (++_customResAttempts >= MaxCustomResAttempts)
                _customResTimer.Stop();
        }

        /// <summary>Tray: stop unlocking while keeping the game alive, or attach again afterwards.</summary>
        private void OnTrayDetachClick(object sender, EventArgs e)
        {
            EngineState state = _engine.State;
            if (state == EngineState.Monitoring || state == EngineState.Initializing)
            {
                uint pid = _engine.ActiveProcessId;
                if (pid != 0)
                    _skippedAttachPid = pid; // Auto-Attach must not immediately grab the same process again

                _engine.StopMonitoring();
                UpdateStatus(
                    L10n.T("Đã dừng mở khóa — game vẫn chạy, VSync đã được khôi phục.",
                           "Unlocking stopped — the game keeps running and VSync was restored.",
                           "已停止解锁 — 游戏继续运行，垂直同步已恢复。"),
                    isError: false,
                    isWarning: true);
                UpdateDetachTrayItem(_engine.State);
                return;
            }

            // Re-attach to the game that is still running.
            _skippedAttachPid = 0;
            uint runningPid;
            string runningPath;
            if (GameLocator.TryFindRunningGame(out runningPid, out runningPath))
            {
                TryAttachToDiscoveredGame(runningPid, runningPath);
                UpdateDetachTrayItem(_engine.State);
            }
        }

        private void UpdateDetachTrayItem(EngineState state)
        {
            if (_trayDetachItem == null)
                return;

            bool active = state == EngineState.Monitoring || state == EngineState.Initializing;
            _trayDetachItem.Enabled = active || _skippedAttachPid != 0;
            _trayDetachItem.Text = active
                ? L10n.T("Dừng mở khóa (giữ game chạy)", "Stop unlocking (keep game running)", "停止解锁（游戏保持运行）")
                : L10n.T("Gắn lại vào game đang chạy", "Re-attach to the running game", "重新附加到运行中的游戏");
        }

        private void OnTrayOverlayPinClick(object sender, EventArgs e)
        {
            bool currentlyPinned = _overlayForm != null && !_overlayForm.IsDisposed && _overlayForm.IsPinned;
            SetOverlayPinned(!currentlyPinned);
        }

        private void SetOverlayPinned(bool pinned)
        {
            _config.OverlayPinned = pinned;
            if (_overlayForm != null && !_overlayForm.IsDisposed)
                _overlayForm.SetPinned(pinned); // raises OverlayChanged, which saves the config
            else
                SaveConfigSafely();

            SyncTrayCheckStates();
            ApplyLocalizedTexts();
        }

        private void OnTrayOverlayResetClick(object sender, EventArgs e)
        {
            if (_overlayForm != null && !_overlayForm.IsDisposed)
                _overlayForm.ApplySavedPosition(int.MinValue, int.MinValue);

            _config.OverlayX = int.MinValue;
            _config.OverlayY = int.MinValue;
            SaveConfigSafely();
        }

        // -------------------------------------------------------------------
        // Global hotkeys
        // -------------------------------------------------------------------
        private void ApplyHotkeys()
        {
            if (!IsHandleCreated || IsDisposed)
                return;

            NativeMethods.UnregisterHotKey(Handle, HotkeyIdToggleOverlay);
            NativeMethods.UnregisterHotKey(Handle, HotkeyIdTogglePin);

            int overlayCode = Hotkeys.Normalize(_config.HotkeyToggleOverlay);
            int pinCode = Hotkeys.Normalize(_config.HotkeyTogglePin);
            var problems = new List<string>();

            if (!TryRegisterHotkey(overlayCode, HotkeyIdToggleOverlay, problems))
                DiagLogger.LogWarning("Hotkey", "RegisterHotKey failed for overlay toggle.");

            if (Hotkeys.IsConflict(overlayCode, pinCode))
            {
                // Windows registers a key once, so the second registration would fail exactly like
                // "taken by another app". Keep the key on the overlay toggle and say what happened.
                problems.Add(L10n.T(
                    "Hai hành động dùng chung một phím — chỉ giữ phím cho Overlay: ",
                    "Both actions shared one key — kept it on the overlay toggle: ",
                    "两个动作共用了同一个按键 — 已仅保留给悬浮窗开关：") + Hotkeys.Describe(overlayCode));
            }
            else if (!TryRegisterHotkey(pinCode, HotkeyIdTogglePin, problems))
            {
                DiagLogger.LogWarning("Hotkey", "RegisterHotKey failed for pin toggle.");
            }

            if (problems.Count > 0)
                UpdateStatus(string.Join(" · ", problems.ToArray()), isError: false, isWarning: true);
        }

        private bool TryRegisterHotkey(int code, int id, List<string> problems)
        {
            uint modifiers;
            int vk;
            if (!Hotkeys.TryDecode(code, out modifiers, out vk))
                return true; // disabled is not a failure

            bool ok = NativeMethods.RegisterHotKey(Handle, id, modifiers | Hotkeys.ModNoRepeat, (uint)vk);
            if (!ok)
            {
                problems.Add(L10n.T(
                    "Phím tắt đang bị ứng dụng khác chiếm: ",
                    "A hotkey is already taken by another app: ",
                    "快捷键已被其他程序占用：") + Hotkeys.Describe(code));
            }
            return ok;
        }

        private void ReleaseHotkeys()
        {
            if (!IsHandleCreated)
                return;

            NativeMethods.UnregisterHotKey(Handle, HotkeyIdToggleOverlay);
            NativeMethods.UnregisterHotKey(Handle, HotkeyIdTogglePin);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HotkeyIdToggleOverlay)
                {
                    if (!_loadingUi)
                        _cardOverlay.Checked = !_cardOverlay.Checked;
                    return;
                }
                if (id == HotkeyIdTogglePin)
                {
                    bool currentlyPinned = _overlayForm != null && !_overlayForm.IsDisposed && _overlayForm.IsPinned;
                    SetOverlayPinned(!currentlyPinned);
                    return;
                }
            }
            base.WndProc(ref m);
        }

        private void OnAutoAttachTimerTick(object sender, EventArgs e)
        {
            if (!_config.AutoAttach || _isLaunching || _engine.IsRunning)
                return;

            EngineState state = _engine.State;
            if (state != EngineState.Idle && state != EngineState.GameExited && state != EngineState.UserStopped)
                return;

            if (Interlocked.CompareExchange(ref _autoAttachScanBusy, 1, 0) != 0)
                return;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    uint runningPid;
                    string runningPath;
                    if (!GameLocator.TryFindRunningGame(out runningPid, out runningPath))
                    {
                        _skippedAttachPid = 0;
                        return;
                    }

                    if (runningPid == 0 || runningPid == _skippedAttachPid)
                        return;

                    InvokeOnUiThread(delegate { TryAttachToDiscoveredGame(runningPid, runningPath); });
                }
                finally
                {
                    Interlocked.Exchange(ref _autoAttachScanBusy, 0);
                }
            });
        }

        private void TryAttachToDiscoveredGame(uint pid, string exePath)
        {
            if (_isLaunching || _engine.IsRunning) return;

            _isLaunching = true;
            try
            {
                if (string.IsNullOrWhiteSpace(_config.GamePath) || !File.Exists(_config.GamePath))
                    ApplyGamePath(exePath);

                SyncConfigToEngine();

                bool requiresConfirmation;
                string err;
                bool ok = _engine.AttachToRunningGame(pid, exePath, false, out requiresConfirmation, out err);

                if (!ok && requiresConfirmation)
                {
                    RestoreFromTray();
                    if (PromptSignatureConfirmation(err) != DialogResult.Yes)
                    {
                        _skippedAttachPid = pid;
                        UpdateStatus(L10n.T("Đã hủy gắn tiến trình.", "Attach cancelled.", "已取消附加。"), isError: false, isWarning: true);
                        return;
                    }
                    ok = _engine.AttachToRunningGame(pid, exePath, true, out requiresConfirmation, out err);
                }

                if (!ok)
                {
                    _skippedAttachPid = pid;
                    UpdateStatus(err, isError: true, isWarning: false);
                    return;
                }

                ApplyEngineState(_engine.State);
            }
            finally
            {
                _isLaunching = false;
            }
        }

        private DialogResult PromptSignatureConfirmation(string err)
        {
            string prompt = string.Format(
                "{0}\n\n{1}",
                err,
                L10n.T(
                    "Chỉ bấm 'Yes' nếu bạn chắc chắn PetitPlanet.exe và UnityPlayer.dll là file gốc tin cậy (chỉ áp dụng phiên này).",
                    "Only click 'Yes' if you are sure PetitPlanet.exe and UnityPlayer.dll are genuine (this session only).",
                    "仅当您确认 PetitPlanet.exe 与 UnityPlayer.dll 为可信原版文件时选择“是”（仅本次有效）。"));

            return MessageBox.Show(
                this,
                prompt,
                L10n.T("Xác nhận chữ ký số", "Authenticode Confirmation", "数字签名确认"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);
        }

        private void OnLaunchClick(object sender, EventArgs e)
        {
            EngineState currentState = _engine.State;
            if (_isLaunching || _engine.IsRunning ||
                currentState == EngineState.Launching ||
                currentState == EngineState.Initializing ||
                currentState == EngineState.Monitoring)
            {
                RestoreFromTray();
                return;
            }

            if (currentState == EngineState.MonitoringError && !_engine.CheckTrackedProcessExited())
            {
                RestoreFromTray();
                ApplyEngineState(EngineState.MonitoringError);
                MessageBox.Show(this,
                    L10n.T("Tiến trình game trước vẫn đang chạy. Hãy tắt game trước khi mở lại.",
                           "Previous game instance is still running. Exit the game first.",
                           "上次启动的游戏进程仍在运行，请先关闭游戏。"),
                    L10n.T("Cảnh báo", "Warning", "提示"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            uint runningPid;
            string runningPath;
            if (GameLocator.TryFindRunningGame(out runningPid, out runningPath))
            {
                _skippedAttachPid = 0;
                TryAttachToDiscoveredGame(runningPid, runningPath);
                return;
            }

            _isLaunching = true;
            try
            {
                CommitPendingFpsInput();

                string path = (_config.GamePath ?? string.Empty).Trim();
                if (string.IsNullOrEmpty(path) || !AppConfig.IsSafePathString(path) || !File.Exists(path))
                {
                    RestoreFromTray();
                    if (!PromptSelectGameExe())
                        return;
                }

                _configDirty = true;
                FlushPendingConfigSave();
                SyncConfigToEngine();

                string composedArgs = GameDisplayService.ComposeLaunchArguments(_config);
                bool requiresConfirmation;
                string err;
                bool ok = _engine.StartGameAndUnlock(_config.GamePath, composedArgs, false, out requiresConfirmation, out err);

                if (!ok && requiresConfirmation)
                {
                    RestoreFromTray();
                    if (PromptSignatureConfirmation(err) != DialogResult.Yes)
                    {
                        UpdateStatus(L10n.T("Đã hủy khởi chạy.", "Launch cancelled.", "已取消启动。"), isError: false, isWarning: true);
                        return;
                    }
                    ok = _engine.StartGameAndUnlock(_config.GamePath, composedArgs, true, out requiresConfirmation, out err);
                }

                if (!ok)
                {
                    UpdateStatus(err, isError: true, isWarning: false);
                    MessageBox.Show(this, err, L10n.T("Khởi chạy thất bại", "Launch Failed", "启动失败"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                ApplyEngineState(_engine.State);

                if (_config.MinimizeOnLaunch)
                    HideToTray(showBalloon: true);
            }
            finally
            {
                _isLaunching = false;
            }
        }

        private void InvokeOnUiThread(Action action)
        {
            if (action == null || IsDisposed || Disposing || !IsHandleCreated) return;
            try
            {
                BeginInvoke((Action)(delegate { if (!IsDisposed && !Disposing) action(); }));
            }
            catch { }
        }

        private void OnEngineStatusChanged(string message, bool isError)
        {
            InvokeOnUiThread(delegate { UpdateStatus(message, isError, isWarning: false); });
        }

        private void OnEngineStateChanged(EngineState state)
        {
            InvokeOnUiThread(delegate { ApplyEngineState(_engine.State); });
        }

        private void OnEngineGameExited()
        {
            InvokeOnUiThread(delegate
            {
                _skippedAttachPid = 0;
                if (_engine.State == EngineState.GameExited)
                    ApplyEngineState(EngineState.GameExited);

                if (_config.ExitOnGameExit)
                {
                    DiagLogger.LogInfo("App", "Game exited; ExitOnGameExit enabled, closing tool.");
                    _forceExit = true;
                    Close();
                }
            });
        }

        private void UpdateStatus(string message, bool isError, bool isWarning)
        {
            _lblLiveStatus.Text = message;
            _heroStatusText = message.Length > 22 ? message.Substring(0, 22) + "…" : message;

            if (isError)
            {
                _lblLiveStatus.ForeColor = CozyTheme.CoralSoft;
                _heroStatusColor = CozyTheme.CoralSoft;
            }
            else if (isWarning)
            {
                _lblLiveStatus.ForeColor = CozyTheme.SunnyGoldDark;
                _heroStatusColor = CozyTheme.SunnyGold;
            }
            else
            {
                _lblLiveStatus.ForeColor = CozyTheme.MeadowGreenDark;
                _heroStatusColor = CozyTheme.MeadowGreen;
            }

            if (_heroArtBox != null) _heroArtBox.Invalidate();
            if (_toolTip != null) _toolTip.SetToolTip(_lblLiveStatus, message);
            if (_trayStatusItem != null) _trayStatusItem.Text = message;
            if (_trayIcon != null)
            {
                string tip = "Petit Planet FPS - " + message;
                _trayIcon.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
            }
        }

        internal void ConfigurePreviewStateForScreenshot(string gamePath, string langCode)
        {
            _loadingUi = true;
            try
            {
                _config.Language = langCode;
                L10n.CurrentLanguage = langCode;
                _config.GamePath = gamePath;
                _config.TargetFps = 144;
                _config.UnlimitedFps = false;
                _config.DisableVSync = true;
                _config.PowerSave = true;
                _config.BackgroundFps = 10;
                _config.ShowFpsOverlay = true;

                ApplyLocalizedTexts();
                UpdatePathDisplay(gamePath);
                _cardUnlimited.Checked = false;
                _cardVSync.Checked = true;
                _cardPowerSave.Checked = true;
                _cardOverlay.Checked = true;
                SetTargetFps(144, save: false);
                SyncTrayCheckStates();

                Interlocked.Increment(ref _engineInfoRequestSeq);
                SetEngineBadges("Unity 2022.3.43f1 (Global)", "FPS 0x1E01E60", "VSync 0x1EBF6A8", true);
                UpdateStatus(
                    L10n.T("144 FPS · VSync OFF", "144 FPS · VSync OFF", "144 FPS · VSync OFF"),
                    isError: false,
                    isWarning: false);
            }
            finally
            {
                _loadingUi = false;
            }
        }

        private void HideToTray(bool showBalloon)
        {
            Hide();
            ShowInTaskbar = false;
            if (showBalloon && _trayIcon != null)
            {
                _trayIcon.ShowBalloonTip(
                    2000,
                    "Petit Planet FPS Unlocker",
                    L10n.T("Đã thu nhỏ xuống khay hệ thống.", "Minimized to system tray.", "已最小化到系统托盘。"),
                    ToolTipIcon.Info);
            }
        }

        private void RestoreFromTray()
        {
            Show();
            ShowInTaskbar = true;
            WindowState = FormWindowState.Normal;
            Activate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (WindowState == FormWindowState.Minimized)
                HideToTray(showBalloon: false);
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            CozyTheme.ApplyRoundedRegion(this, 26);
            UpdateBigFpsDisplay();
            Invalidate(true);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_forceExit && e.CloseReason == CloseReason.UserClosing && _config.MinimizeToTrayOnClose)
            {
                e.Cancel = true;
                HideToTray(showBalloon: true);
                return;
            }

            CommitPendingFpsInput();
            FlushPendingConfigSave();
            ReleaseHotkeys();

            if (_trayIcon != null) _trayIcon.Visible = false;
            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_engine != null)
                {
                    _engine.StatusChanged -= OnEngineStatusChanged;
                    _engine.StateChanged -= OnEngineStateChanged;
                    _engine.GameExited -= OnEngineGameExited;
                    _engine.Dispose();
                }

                DisposeTimer(ref _fpsSaveTimer);
                DisposeTimer(ref _pollExitTimer);
                DisposeTimer(ref _autoAttachTimer);
                DisposeTimer(ref _customResTimer);
                DisposeTimer(ref _overlayTimer);

                if (_etwMonitor != null) { _etwMonitor.Dispose(); _etwMonitor = null; }
                if (_overlayForm != null) { if (!_overlayForm.IsDisposed) _overlayForm.Dispose(); _overlayForm = null; }
                if (_toolTip != null) { _toolTip.Dispose(); _toolTip = null; }
                if (_trayIcon != null) { _trayIcon.Visible = false; _trayIcon.Dispose(); _trayIcon = null; }
                if (_trayMenu != null) { _trayMenu.Dispose(); _trayMenu = null; }
                if (_customAppIcon != null) { _customAppIcon.Dispose(); _customAppIcon = null; }

                for (int i = 0; i < _ownedFonts.Count; i++)
                    _ownedFonts[i].Dispose();
                _ownedFonts.Clear();

                foreach (KeyValuePair<string, Font> cached in _localizedFontCache)
                    cached.Value.Dispose();
                _localizedFontCache.Clear();
            }

            base.Dispose(disposing);
        }

        private static void DisposeTimer(ref System.Windows.Forms.Timer timer)
        {
            if (timer != null)
            {
                timer.Stop();
                timer.Dispose();
                timer = null;
            }
        }
    }

    /// <summary>
    /// Pure, deterministic DPI-scaled layout geometry for hand-drawn decorations and
    /// dynamically positioned elements in <see cref="MainForm"/>.
    /// </summary>
    internal sealed class MainFormDecorLayout
    {
        public const int DefaultLogoWidth = 584;
        public const int DefaultLogoHeight = 224;
        public const int DefaultMascotWidth = 120;
        public const int DefaultMascotHeight = 87;

        public float DpiScale { get; private set; }
        public RectangleF RailMascotHalo { get; private set; }
        public float RailMascotMaxSize { get; private set; }
        public RectangleF RailMascotImage { get; private set; }
        public RectangleF HeaderLogoBadge { get; private set; }
        public float HeaderLogoBadgeRadius { get; private set; }
        public RectangleF HeaderLogo { get; private set; }
        public RectangleF FpsCardStar { get; private set; }
        public RectangleF EngineCardStar { get; private set; }
        public float HeroClipRadius { get; private set; }
        public RectangleF HeroVignette { get; private set; }
        public RectangleF HeroStatusPill { get; private set; }
        public float HeroStatusPillRadius { get; private set; }
        public RectangleF HeroStatusDot { get; private set; }
        public RectangleF HeroStatusText { get; private set; }
        public float WindowOutlineRadius { get; private set; }
        public Point FpsUnitLocationUnlimited { get; private set; }
        public Point FpsUnitLocationTwoDigit { get; private set; }
        public Point FpsUnitLocationThreeDigit { get; private set; }

        private static float NormalizeScale(float dpiScale)
        {
            if (dpiScale <= 0f || float.IsNaN(dpiScale) || float.IsInfinity(dpiScale))
                return 1f;
            return dpiScale;
        }

        internal static MainFormDecorLayout Compute(
            float dpiScale,
            int railWidth,
            int headerWidth,
            int fpsCardWidth,
            int engineCardWidth,
            int heroWidth,
            int heroHeight,
            float pillTextWidth)
        {
            float s = NormalizeScale(dpiScale);
            RectangleF pill = ComputeHeroStatusPillRect(s, heroWidth, pillTextWidth);

            return new MainFormDecorLayout
            {
                DpiScale = s,
                RailMascotHalo = ComputeRailMascotHalo(s, railWidth),
                RailMascotMaxSize = ComputeRailMascotMaxSize(s),
                RailMascotImage = ComputeRailMascotImageRect(s, railWidth, DefaultMascotWidth, DefaultMascotHeight),
                HeaderLogoBadge = ComputeHeaderLogoBadgeRect(s, headerWidth),
                HeaderLogoBadgeRadius = ComputeHeaderLogoBadgeRadius(s),
                HeaderLogo = ComputeHeaderLogoRect(s, headerWidth, DefaultLogoWidth, DefaultLogoHeight),
                FpsCardStar = ComputeFpsCardStarRect(s, fpsCardWidth),
                EngineCardStar = ComputeEngineCardStarRect(s, engineCardWidth),
                HeroClipRadius = ComputeHeroClipRadius(s),
                HeroVignette = ComputeHeroVignetteRect(s, heroWidth, heroHeight),
                HeroStatusPill = pill,
                HeroStatusPillRadius = ComputeHeroStatusPillRadius(s),
                HeroStatusDot = ComputeHeroStatusDotRect(s, pill),
                HeroStatusText = ComputeHeroStatusTextRect(s, pill),
                WindowOutlineRadius = ComputeWindowOutlineRadius(s),
                FpsUnitLocationUnlimited = ComputeFpsUnitLocation(s, true, 1),
                FpsUnitLocationTwoDigit = ComputeFpsUnitLocation(s, false, 2),
                FpsUnitLocationThreeDigit = ComputeFpsUnitLocation(s, false, 3)
            };
        }

        internal static RectangleF ComputeRailMascotHalo(float dpiScale, int railWidth)
        {
            float s = NormalizeScale(dpiScale);
            float haloSize = 44f * s;
            float haloX = (railWidth - haloSize) / 2f;
            float haloY = 18f * s;
            return new RectangleF(haloX, haloY, haloSize, haloSize);
        }

        internal static float ComputeRailMascotMaxSize(float dpiScale)
        {
            return 36f * NormalizeScale(dpiScale);
        }

        internal static RectangleF ComputeRailMascotImageRect(float dpiScale, int railWidth, int imageWidth, int imageHeight)
        {
            float s = NormalizeScale(dpiScale);
            RectangleF halo = ComputeRailMascotHalo(s, railWidth);
            float maxBox = ComputeRailMascotMaxSize(s);

            if (imageWidth <= 0 || imageHeight <= 0)
                return new RectangleF(halo.X + (halo.Width - maxBox) / 2f, halo.Y + (halo.Height - maxBox) / 2f, maxBox, maxBox);

            float fit = Math.Min(maxBox / imageWidth, maxBox / imageHeight);
            float mw = imageWidth * fit;
            float mh = imageHeight * fit;
            return new RectangleF(halo.X + (halo.Width - mw) / 2f, halo.Y + (halo.Height - mh) / 2f, mw, mh);
        }

        internal static RectangleF ComputeHeaderLogoBadgeRect(float dpiScale, int headerWidth)
        {
            float s = NormalizeScale(dpiScale);
            float x = 16f * s;
            float y = 14f * s;
            float w = 116f * s;
            float h = 48f * s;
            if (headerWidth > 0 && x + w > headerWidth)
                w = Math.Max(0f, headerWidth - x);
            return new RectangleF(x, y, w, h);
        }

        internal static float ComputeHeaderLogoBadgeRadius(float dpiScale)
        {
            return 14f * NormalizeScale(dpiScale);
        }

        internal static RectangleF ComputeHeaderLogoRect(float dpiScale, int headerWidth, int logoWidth, int logoHeight)
        {
            float s = NormalizeScale(dpiScale);
            RectangleF badge = ComputeHeaderLogoBadgeRect(s, headerWidth);
            float padX = 8f * s;
            float padY = 6f * s;
            float innerW = Math.Max(0f, badge.Width - padX * 2f);
            float innerH = Math.Max(0f, badge.Height - padY * 2f);
            if (innerW <= 0f || innerH <= 0f)
                return new RectangleF(badge.X, badge.Y, 0f, 0f);

            int srcW = logoWidth > 0 ? logoWidth : DefaultLogoWidth;
            int srcH = logoHeight > 0 ? logoHeight : DefaultLogoHeight;
            float fit = Math.Min(innerW / srcW, innerH / srcH);
            float drawW = srcW * fit;
            float drawH = srcH * fit;
            return new RectangleF(
                badge.X + (badge.Width - drawW) / 2f,
                badge.Y + (badge.Height - drawH) / 2f,
                drawW,
                drawH);
        }

        internal static RectangleF ComputeFpsCardStarRect(float dpiScale, int fpsCardWidth)
        {
            float s = NormalizeScale(dpiScale);
            float size = 34f * s;
            return new RectangleF(fpsCardWidth - 144f * s, 14f * s, size, size);
        }

        internal static RectangleF ComputeEngineCardStarRect(float dpiScale, int engineCardWidth)
        {
            float s = NormalizeScale(dpiScale);
            float size = 24f * s;
            return new RectangleF(engineCardWidth - 36f * s, 8f * s, size, size);
        }

        internal static float ComputeHeroClipRadius(float dpiScale)
        {
            return 16f * NormalizeScale(dpiScale);
        }

        internal static RectangleF ComputeHeroVignetteRect(float dpiScale, int heroWidth, int heroHeight)
        {
            float s = NormalizeScale(dpiScale);
            float w = Math.Max(0f, (float)heroWidth);
            float h = Math.Min(Math.Max(0f, (float)heroHeight), 40f * s);
            return new RectangleF(0f, Math.Max(0f, heroHeight - h), w, h);
        }

        internal static RectangleF ComputeHeroStatusPillRect(float dpiScale, int heroWidth, float pillTextWidth)
        {
            float s = NormalizeScale(dpiScale);
            float margin = 8f * s;
            float height = 22f * s;
            float maxWidth = Math.Max(0f, heroWidth - margin * 2f);
            float desiredWidth = Math.Max(0f, pillTextWidth) + 24f * s;
            float width = Math.Min(maxWidth, desiredWidth);
            return new RectangleF(margin, margin, width, height);
        }

        internal static float ComputeHeroStatusPillRadius(float dpiScale)
        {
            return 11f * NormalizeScale(dpiScale);
        }

        internal static RectangleF ComputeHeroStatusDotRect(float dpiScale, RectangleF pillRect)
        {
            float s = NormalizeScale(dpiScale);
            float dotSize = 8f * s;
            float dotX = pillRect.X + 7f * s;
            float dotY = pillRect.Y + (pillRect.Height - dotSize) / 2f;
            return new RectangleF(dotX, dotY, dotSize, dotSize);
        }

        internal static RectangleF ComputeHeroStatusTextRect(float dpiScale, RectangleF pillRect)
        {
            float s = NormalizeScale(dpiScale);
            float textX = pillRect.X + 18f * s;
            float textW = Math.Max(0f, pillRect.Width - 22f * s);
            return new RectangleF(textX, pillRect.Y, textW, pillRect.Height);
        }

        internal static float ComputeWindowOutlineRadius(float dpiScale)
        {
            return 26f * NormalizeScale(dpiScale);
        }

        internal static Point ComputeFpsUnitLocation(float dpiScale, bool unlimitedFps, int digitCount)
        {
            float s = NormalizeScale(dpiScale);
            int x96 = unlimitedFps ? 62 : (digitCount >= 3 ? 110 : 84);
            int y96 = 60;
            return new Point((int)Math.Round(x96 * s), (int)Math.Round(y96 * s));
        }
    }
}
