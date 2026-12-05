using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// Advanced settings dialog in the Petit Planet dialog language:
    /// dark wood shell, cream cards, brown pill actions.
    /// Layout is authored at 96 DPI; <see cref="AutoScaleMode.Dpi"/> scales it on high-DPI monitors.
    /// </summary>
    public sealed class SettingsForm : Form
    {
        private readonly AppConfig _config;
        private readonly List<Font> _ownedFonts = new List<Font>();

        private CozyToggleSwitch _tglAutoAttach;
        private CozyToggleSwitch _tglOverlayPin;
        private NumericUpDown _numBgFps;
        private CozyDropdown _ddPriority;
        private CozyDropdown _ddHotkeyOverlay;
        private CozyDropdown _ddHotkeyPin;
        private readonly List<int> _hotkeyOverlayCodes = new List<int>();
        private readonly List<int> _hotkeyPinCodes = new List<int>();

        private CozyToggleSwitch _tglBorderless;
        private CozyToggleSwitch _tglFullscreen;
        private CozyDropdown _ddMonitor;
        private CozyToggleSwitch _tglCustomRes;
        private NumericUpDown _numWidth;
        private NumericUpDown _numHeight;
        private TextBox _txtLaunchArgs;

        private CozyToggleSwitch _tglMinLaunch;
        private CozyToggleSwitch _tglMinClose;
        private CozyToggleSwitch _tglExitOnExit;
        private CozyDropdown _ddLanguage;

        private Point _dragStart;
        private bool _dragging;

        public bool LanguageChanged { get; private set; }

        public SettingsForm(AppConfig config)
        {
            _config = config;
            CozyTheme.EnsureInitialized();
            DoubleBuffered = true;

            // Design-time DPI is 96; WinForms rescales every child control once on load.
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;

            InitializeComponent();
            LoadValues();
        }

        private Font TrackFont(Font font)
        {
            _ownedFonts.Add(font);
            return font;
        }

        private void InitializeComponent()
        {
            Text = L10n.T("Cài đặt nâng cao", "Advanced Settings", "高级设置");
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(600, 716);
            BackColor = CozyTheme.ShellBg;
            Font = TrackFont(CozyTheme.CreateDisplayFont(9.0f));

            int pad = 20;
            int w = ClientSize.Width - pad * 2;

            // Draggable header bar
            var headerPanel = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(ClientSize.Width, 56),
                BackColor = CozyTheme.ShellBg
            };
            headerPanel.MouseDown += OnHeaderMouseDown;
            headerPanel.MouseMove += OnHeaderMouseMove;
            headerPanel.MouseUp += OnHeaderMouseUp;
            Controls.Add(headerPanel);

            var lblHeader = new Label
            {
                Text = L10n.T("Cài đặt nâng cao", "Advanced Settings", "高级设置"),
                Font = TrackFont(CozyTheme.CreateDisplayFont(15f)),
                ForeColor = CozyTheme.InkOnDark,
                Location = new Point(pad, 13),
                AutoSize = true,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            lblHeader.MouseDown += OnHeaderMouseDown;
            lblHeader.MouseMove += OnHeaderMouseMove;
            lblHeader.MouseUp += OnHeaderMouseUp;
            headerPanel.Controls.Add(lblHeader);

            var btnCloseX = new CozyButton
            {
                Text = "×",
                Font = TrackFont(CozyTheme.CreateDisplayFont(12f)),
                FillColor = Color.FromArgb(58, 245, 239, 220),
                HoverColor = CozyTheme.CoralSoft,
                ForeColor = CozyTheme.InkOnDark,
                BorderColor = Color.Transparent,
                CornerRadius = 16,
                Location = new Point(ClientSize.Width - pad - 32, 12),
                Size = new Size(32, 32)
            };
            btnCloseX.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            headerPanel.Controls.Add(btnCloseX);

            int y = 62;

            // ---------------------------------------------------------------
            // Card 1: Performance, Overlay, hotkeys & Auto-Attach
            // ---------------------------------------------------------------
            var cardPerf = new CozyCard
            {
                CardColor = CozyTheme.CardWhite,
                CornerRadius = 22,
                Location = new Point(pad, y),
                Size = new Size(w, 212)
            };
            Controls.Add(cardPerf);

            AddSectionTitle(cardPerf, L10n.T("Hiệu năng, Overlay & Phím tắt", "Performance, Overlay & Hotkeys", "性能、悬浮窗与快捷键"), 18, 12);

            AddSettingLabel(cardPerf, L10n.T("Tự động gắn khi mở game qua HoYoPlay", "Auto-attach to externally launched game", "自动附加 HoYoPlay 启动的游戏"), 18, 46);
            _tglAutoAttach = new CozyToggleSwitch { Location = new Point(310, 44) };
            cardPerf.Controls.Add(_tglAutoAttach);

            AddSettingLabel(cardPerf, L10n.T("FPS nền (Power Save):", "Background FPS (Power Save):", "后台省电帧率:"), 18, 84);
            _numBgFps = CreateCozyNumeric(AppConfig.MinBackgroundFps, AppConfig.MaxBackgroundFps, 1, 10f);
            cardPerf.Controls.Add(CozyField.Host(_numBgFps, 90, 36, 250, 75));

            AddSettingLabel(cardPerf, L10n.T("Ghim Overlay (xuyên chuột):", "Pin Overlay (click-through):", "锁定悬浮窗（鼠标穿透）:"), 18, 122);
            _tglOverlayPin = new CozyToggleSwitch { Location = new Point(310, 120) };
            cardPerf.Controls.Add(_tglOverlayPin);

            // Global hotkeys: two compact pickers on one row. 140 px fits the widest caption
            // ("Ctrl + Shift + O") beside the chevron without truncation.
            AddSettingLabel(cardPerf, L10n.T("Phím tắt:", "Hotkeys:", "快捷键:"), 18, 160);
            AddSettingLabel(cardPerf, L10n.T("Overlay", "Overlay", "悬浮窗"), 96, 160);
            _ddHotkeyOverlay = CreateCozyDropdown(154, 151, 140);
            cardPerf.Controls.Add(_ddHotkeyOverlay);
            AddSettingLabel(cardPerf, L10n.T("Ghim", "Pin", "锁定"), 302, 160);
            _ddHotkeyPin = CreateCozyDropdown(346, 151, 140);
            cardPerf.Controls.Add(_ddHotkeyPin);

            var lblPrioMini = new Label
            {
                Text = L10n.T("Ưu tiên CPU:", "CPU Priority:", "进程优先级:"),
                Font = TrackFont(CozyTheme.CreateDisplayFont(9f)),
                ForeColor = CozyTheme.InkSecondary,
                Location = new Point(378, 46),
                AutoSize = true,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            cardPerf.Controls.Add(lblPrioMini);

            _ddPriority = CreateCozyDropdown(372, 75, 162);
            _ddPriority.SetItems(new string[]
            {
                "Realtime", "High", "Above Normal", "Normal", "Below Normal", "Low"
            });
            cardPerf.Controls.Add(_ddPriority);
            y += 224;

            // ---------------------------------------------------------------
            // Card 2: Launch & Display Options
            // ---------------------------------------------------------------
            var cardDisplay = new CozyCard
            {
                CardColor = CozyTheme.CardWhite,
                CornerRadius = 22,
                Location = new Point(pad, y),
                Size = new Size(w, 204)
            };
            Controls.Add(cardDisplay);

            AddSectionTitle(cardDisplay, L10n.T("Khởi chạy & Hiển thị", "Launch & Display", "启动与显示选项"), 18, 12);

            AddSettingLabel(cardDisplay, L10n.T("Không viền (-popupwindow)", "Borderless (-popupwindow)", "无边框窗口"), 18, 46);
            _tglBorderless = new CozyToggleSwitch { Location = new Point(250, 44) };
            _tglBorderless.CheckedChanged += OnDisplayToggleChanged;
            cardDisplay.Controls.Add(_tglBorderless);

            AddSettingLabel(cardDisplay, L10n.T("Toàn màn hình", "Fullscreen", "全屏模式"), 330, 46);
            _tglFullscreen = new CozyToggleSwitch { Location = new Point(w - 58, 44) };
            _tglFullscreen.CheckedChanged += OnDisplayToggleChanged;
            cardDisplay.Controls.Add(_tglFullscreen);

            AddSettingLabel(cardDisplay, L10n.T("Màn hình (-monitor):", "Monitor (-monitor):", "目标显示器:"), 18, 84);
            _ddMonitor = CreateCozyDropdown(210, 75, 156);
            var monitors = new List<string>();
            monitors.Add(L10n.T("Mặc định", "Default", "默认"));
            for (int m = 1; m <= 8; m++)
                monitors.Add(string.Format("Monitor {0}", m));
            _ddMonitor.SetItems(monitors);
            cardDisplay.Controls.Add(_ddMonitor);

            AddSettingLabel(cardDisplay, L10n.T("Độ phân giải cửa sổ:", "Custom Windowed Size:", "自定义窗口尺寸:"), 18, 122);
            _tglCustomRes = new CozyToggleSwitch { Location = new Point(210, 120) };
            _tglCustomRes.CheckedChanged += OnDisplayToggleChanged;
            cardDisplay.Controls.Add(_tglCustomRes);

            _numWidth = CreateCozyNumeric(GameDisplayService.MinResolution, GameDisplayService.MaxResolution, 10, 9.4f);
            cardDisplay.Controls.Add(CozyField.Host(_numWidth, 90, 36, 266, 113));

            var lblX = new Label
            {
                Text = "×",
                Location = new Point(362, 121),
                AutoSize = true,
                ForeColor = CozyTheme.InkSecondary,
                BackColor = Color.Transparent
            };
            cardDisplay.Controls.Add(lblX);

            _numHeight = CreateCozyNumeric(GameDisplayService.MinResolution, GameDisplayService.MaxResolution, 10, 9.4f);
            cardDisplay.Controls.Add(CozyField.Host(_numHeight, 90, 36, 382, 113));

            AddSettingLabel(cardDisplay, L10n.T("Tham số thêm:", "Extra Args:", "附加参数:"), 18, 160);
            _txtLaunchArgs = new TextBox
            {
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = CozyTheme.CardWhite,
                ForeColor = CozyTheme.InkPrimary,
                Font = TrackFont(CozyTheme.CreateDisplayFont(9.4f))
            };
            cardDisplay.Controls.Add(CozyField.Host(_txtLaunchArgs, w - 168, 36, 150, 151));
            y += 216;

            // ---------------------------------------------------------------
            // Card 3: Tray, auto-exit & language
            // ---------------------------------------------------------------
            var cardGeneral = new CozyCard
            {
                CardColor = CozyTheme.CardWhite,
                CornerRadius = 22,
                Location = new Point(pad, y),
                Size = new Size(w, 156)
            };
            Controls.Add(cardGeneral);

            AddSectionTitle(cardGeneral, L10n.T("Khay hệ thống, tự thoát & ngôn ngữ", "Tray, Auto-Exit & Language", "托盘、自动退出与语言"), 18, 12);

            AddSettingLabel(cardGeneral, L10n.T("Thu nhỏ khi mở game", "Minimize on launch", "启动后最小化"), 18, 46);
            _tglMinLaunch = new CozyToggleSwitch { Location = new Point(250, 44) };
            cardGeneral.Controls.Add(_tglMinLaunch);

            AddSettingLabel(cardGeneral, L10n.T("Ẩn khay khi bấm Đóng", "Hide to tray on close", "关闭时隐藏托盘"), 18, 82);
            _tglMinClose = new CozyToggleSwitch { Location = new Point(250, 80) };
            cardGeneral.Controls.Add(_tglMinClose);

            AddSettingLabel(cardGeneral, L10n.T("Tự thoát tool khi tắt game", "Exit tool when the game closes", "游戏退出时自动关闭工具"), 18, 118);
            _tglExitOnExit = new CozyToggleSwitch { Location = new Point(250, 116) };
            cardGeneral.Controls.Add(_tglExitOnExit);

            var lblLang = new Label
            {
                Text = L10n.T("Ngôn ngữ / Language:", "Language:", "界面语言:"),
                Font = TrackFont(CozyTheme.CreateDisplayFont(9.4f)),
                ForeColor = CozyTheme.InkPrimary,
                Location = new Point(350, 46),
                AutoSize = true,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            cardGeneral.Controls.Add(lblLang);

            _ddLanguage = CreateCozyDropdown(344, 75, 198);
            _ddLanguage.SetItems(new string[]
            {
                "Tiếng Việt (vi)",
                "English (en)",
                "简体中文 (zh)"
            });
            cardGeneral.Controls.Add(_ddLanguage);
            y += 168;

            // ---------------------------------------------------------------
            // Footer action buttons (reference style: Hủy / OK)
            // ---------------------------------------------------------------
            var btnCancel = new CozyButton
            {
                Text = L10n.T("Hủy", "Cancel", "取消"),
                Font = TrackFont(CozyTheme.CreateDisplayFont(11f)),
                FillColor = Color.FromArgb(58, 245, 239, 220),
                HoverColor = Color.FromArgb(96, 245, 239, 220),
                ForeColor = CozyTheme.InkOnDark,
                BorderColor = Color.Transparent,
                Glyph = PillGlyph.Cross,
                CornerRadius = 19,
                Location = new Point(ClientSize.Width - pad - 104, y),
                Size = new Size(104, 38)
            };
            btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(btnCancel);

            var btnSave = new CozyButton
            {
                Text = L10n.T("Lưu", "Save", "保存"),
                Font = TrackFont(CozyTheme.CreateDisplayFont(11f)),
                FillColor = CozyTheme.PillDark,
                HoverColor = CozyTheme.PillDarkHover,
                ForeColor = CozyTheme.InkOnDark,
                Glyph = PillGlyph.Check,
                CornerRadius = 19,
                Location = new Point(ClientSize.Width - pad - 232, y),
                Size = new Size(118, 38)
            };
            btnSave.Click += OnSaveClick;
            Controls.Add(btnSave);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Applied after auto-scaling so the radius matches the final window size.
            CozyTheme.ApplyRoundedRegion(this, 26);
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            CozyTheme.ApplyRoundedRegion(this, 26);
        }

        private void AddSectionTitle(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Font = TrackFont(CozyTheme.CreateDisplayFont(10.5f)),
                ForeColor = CozyTheme.InkPrimary,
                Location = new Point(x, y),
                AutoSize = true,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            });
        }

        private void AddSettingLabel(Control parent, string text, int x, int y)
        {
            parent.Controls.Add(new Label
            {
                Text = text,
                Font = TrackFont(CozyTheme.CreateDisplayFont(9f)),
                ForeColor = CozyTheme.InkPrimary,
                Location = new Point(x, y),
                AutoSize = true,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            });
        }

        /// <summary>Rounded cream picker in the dialog palette (see <see cref="CozyDropdown"/>).</summary>
        private CozyDropdown CreateCozyDropdown(int x, int y, int width)
        {
            return new CozyDropdown
            {
                Location = new Point(x, y),
                Size = new Size(width, 36),
                Font = TrackFont(CozyTheme.CreateDisplayFont(9.4f))
            };
        }

        private NumericUpDown CreateCozyNumeric(int min, int max, int increment, float sizePt)
        {
            return new NumericUpDown
            {
                Minimum = min,
                Maximum = max,
                Increment = increment,
                TextAlign = HorizontalAlignment.Center,
                Font = TrackFont(CozyTheme.CreateDisplayFont(sizePt))
            };
        }

        private void LoadValues()
        {
            _tglAutoAttach.Checked = _config.AutoAttach;
            _tglOverlayPin.Checked = _config.OverlayPinned;
            _numBgFps.Value = AppConfig.ClampBackgroundFps(_config.BackgroundFps);
            _ddPriority.SelectedIndex = AppConfig.ClampPriority(_config.ProcessPriority);
            FillHotkeyDropdown(_ddHotkeyOverlay, _hotkeyOverlayCodes, _config.HotkeyToggleOverlay);
            FillHotkeyDropdown(_ddHotkeyPin, _hotkeyPinCodes, _config.HotkeyTogglePin);

            _tglBorderless.Checked = _config.BorderlessWindow && !_config.FullscreenMode;
            _tglFullscreen.Checked = _config.FullscreenMode;
            _ddMonitor.SelectedIndex = AppConfig.ClampMonitorIndex(_config.MonitorIndex);
            _tglCustomRes.Checked = _config.UseCustomResolution && !_config.FullscreenMode;
            _numWidth.Value = AppConfig.ClampResolution(_config.CustomWidth, 1920);
            _numHeight.Value = AppConfig.ClampResolution(_config.CustomHeight, 1080);
            _txtLaunchArgs.Text = _config.LaunchArgs ?? string.Empty;

            _tglMinLaunch.Checked = _config.MinimizeOnLaunch;
            _tglMinClose.Checked = _config.MinimizeToTrayOnClose;
            _tglExitOnExit.Checked = _config.ExitOnGameExit;

            string lang = L10n.NormalizeLanguage(_config.Language);
            if (lang == L10n.LangVi) _ddLanguage.SelectedIndex = 0;
            else if (lang == L10n.LangZh) _ddLanguage.SelectedIndex = 2;
            else _ddLanguage.SelectedIndex = 1;

            UpdateResolutionControls();
        }

        /// <summary>
        /// Fills a picker with the supported hotkeys. The caption list is parallel to
        /// <paramref name="codes"/>, so the selected index maps back to the packed key code.
        /// </summary>
        private static void FillHotkeyDropdown(CozyDropdown dropdown, List<int> codes, int current)
        {
            codes.Clear();
            var captions = new List<string>();
            int normalized = Hotkeys.Normalize(current);

            for (int i = 0; i < Hotkeys.Supported.Length; i++)
            {
                int code = Hotkeys.Supported[i];
                codes.Add(code);
                captions.Add(code == Hotkeys.None
                    ? L10n.T("Tắt", "Off", "关闭")
                    : Hotkeys.Describe(code));
            }

            dropdown.SetItems(captions);
            int index = codes.IndexOf(normalized);
            dropdown.SelectedIndex = index >= 0 ? index : 0;
        }

        private static int SelectedHotkey(CozyDropdown dropdown, List<int> codes)
        {
            int index = dropdown.SelectedIndex;
            return index >= 0 && index < codes.Count ? codes[index] : Hotkeys.None;
        }

        private void OnDisplayToggleChanged(object sender, EventArgs e)
        {
            if (sender == _tglFullscreen && _tglFullscreen.Checked)
            {
                _tglBorderless.Checked = false;
                _tglCustomRes.Checked = false;
            }
            else if (sender == _tglBorderless && _tglBorderless.Checked)
            {
                _tglFullscreen.Checked = false;
            }
            else if (sender == _tglCustomRes && _tglCustomRes.Checked)
            {
                _tglFullscreen.Checked = false;
            }

            UpdateResolutionControls();
        }

        private void UpdateResolutionControls()
        {
            bool allowCustom = !_tglFullscreen.Checked;
            _tglCustomRes.Enabled = allowCustom;
            bool enableDim = allowCustom && _tglCustomRes.Checked;
            _numWidth.Enabled = enableDim;
            _numHeight.Enabled = enableDim;
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            int hotOverlay = SelectedHotkey(_ddHotkeyOverlay, _hotkeyOverlayCodes);
            int hotPin = SelectedHotkey(_ddHotkeyPin, _hotkeyPinCodes);

            // Windows registers a hotkey once, so a shared key would leave one action dead.
            if (Hotkeys.IsConflict(hotOverlay, hotPin))
            {
                MessageBox.Show(
                    this,
                    L10n.T(
                        "Hai hành động không được dùng chung một phím: ",
                        "The two actions cannot share one hotkey: ",
                        "两个动作不能共用同一个按键：") + Hotkeys.Describe(hotOverlay),
                    L10n.T("Phím tắt toàn cục", "Global hotkeys", "全局快捷键"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            _config.AutoAttach = _tglAutoAttach.Checked;
            _config.OverlayPinned = _tglOverlayPin.Checked;
            _config.BackgroundFps = (int)_numBgFps.Value;
            _config.ProcessPriority = _ddPriority.SelectedIndex >= 0 ? _ddPriority.SelectedIndex : AppConfig.DefaultProcessPriority;
            _config.HotkeyToggleOverlay = hotOverlay;
            _config.HotkeyTogglePin = hotPin;
            _config.BorderlessWindow = _tglBorderless.Checked;
            _config.FullscreenMode = _tglFullscreen.Checked;
            _config.MonitorIndex = _ddMonitor.SelectedIndex >= 0 ? _ddMonitor.SelectedIndex : 0;
            _config.UseCustomResolution = _tglCustomRes.Checked && !_tglFullscreen.Checked;
            _config.CustomWidth = (int)_numWidth.Value;
            _config.CustomHeight = (int)_numHeight.Value;
            _config.LaunchArgs = _txtLaunchArgs.Text.Trim();
            _config.MinimizeOnLaunch = _tglMinLaunch.Checked;
            _config.MinimizeToTrayOnClose = _tglMinClose.Checked;
            _config.ExitOnGameExit = _tglExitOnExit.Checked;

            string newLang = L10n.LangEn;
            if (_ddLanguage.SelectedIndex == 0) newLang = L10n.LangVi;
            else if (_ddLanguage.SelectedIndex == 2) newLang = L10n.LangZh;

            LanguageChanged = !string.Equals(_config.Language, newLang, StringComparison.OrdinalIgnoreCase);
            _config.Language = newLang;
            _config.LanguageChosen = true;
            L10n.CurrentLanguage = newLang;
            DialogResult = DialogResult.OK;
            Close();
        }

        private void OnHeaderMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { _dragging = true; _dragStart = e.Location; }
        }

        private void OnHeaderMouseMove(object sender, MouseEventArgs e)
        {
            if (_dragging) { Location = new Point(Left + e.X - _dragStart.X, Top + e.Y - _dragStart.Y); }
        }

        private void OnHeaderMouseUp(object sender, MouseEventArgs e) { _dragging = false; }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = CozyTheme.CreateRoundedRectPath(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 26f * CozyTheme.DpiScale(this)))
            using (var pen = new Pen(Color.FromArgb(64, 245, 239, 220), 1.5f))
                e.Graphics.DrawPath(pen, p);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                for (int i = 0; i < _ownedFonts.Count; i++)
                    _ownedFonts[i].Dispose();
                _ownedFonts.Clear();
            }
            base.Dispose(disposing);
        }
    }
}
