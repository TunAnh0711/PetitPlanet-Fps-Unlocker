using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// First-run language chooser, shown before the main window.
    /// Styled after the in-game "Nhắc Nhở" dialog: dark wood shell, cream card, brown pills.
    /// </summary>
    public sealed class LanguageForm : Form
    {
        private readonly List<Font> _ownedFonts = new List<Font>();
        private readonly AppConfig _config;

        private CozyCard _card;
        private Label _lblTitle;
        private Label _lblSubtitle;
        private CozyButton _btnVi;
        private CozyButton _btnEn;
        private CozyButton _btnZh;

        private bool _dragging;
        private Point _dragCursorStart;
        private Point _dragWindowStart;

        public string SelectedLanguage { get; private set; }

        public LanguageForm()
        {
            CozyTheme.EnsureInitialized();
            string loadWarning;
            _config = AppConfig.Load(out loadWarning);
            SelectedLanguage = L10n.NormalizeLanguage(_config.Language);

            // Design-time DPI is 96; WinForms rescales the fixed-pixel layout once on load.
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;

            InitializeComponent();
            ApplyTexts();
        }

        private Font TrackFont(Font font)
        {
            _ownedFonts.Add(font);
            return font;
        }

        private void InitializeComponent()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(452, 336);
            BackColor = CozyTheme.ShellBg;
            DoubleBuffered = true;
            ShowInTaskbar = true;
            Text = "Petit Planet FPS Unlocker";

            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);

            // Whole shell is draggable.
            MouseDown += OnShellMouseDown;
            MouseMove += OnShellMouseMove;
            MouseUp += OnShellMouseUp;

            _lblTitle = new Label
            {
                Location = new Point(0, 20),
                Size = new Size(ClientSize.Width, 34),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = CozyTheme.InkOnDark,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _lblTitle.MouseDown += OnShellMouseDown;
            _lblTitle.MouseMove += OnShellMouseMove;
            _lblTitle.MouseUp += OnShellMouseUp;
            Controls.Add(_lblTitle);

            _card = new CozyCard
            {
                CardColor = CozyTheme.CardWhite,
                CornerRadius = 24,
                Location = new Point(18, 66),
                Size = new Size(ClientSize.Width - 36, 252)
            };
            Controls.Add(_card);

            _lblSubtitle = new Label
            {
                Location = new Point(0, 16),
                Size = new Size(_card.Width, 30),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = CozyTheme.InkSecondary,
                BackColor = Color.Transparent,
                UseCompatibleTextRendering = true,
                UseMnemonic = false
            };
            _card.Controls.Add(_lblSubtitle);

            int btnW = _card.Width - 64;
            int btnH = 52;
            int startY = 56;
            int gap = 12;

            _btnVi = CreateLanguageButton("Tiếng Việt", new Point(32, startY), new Size(btnW, btnH));
            _btnVi.Click += (s, e) => Choose(L10n.LangVi);
            _card.Controls.Add(_btnVi);

            _btnEn = CreateLanguageButton("English", new Point(32, startY + btnH + gap), new Size(btnW, btnH));
            _btnEn.Click += (s, e) => Choose(L10n.LangEn);
            _card.Controls.Add(_btnEn);

            _btnZh = CreateLanguageButton("简体中文", new Point(32, startY + (btnH + gap) * 2), new Size(btnW, btnH));
            // Chinese must not fall back to a different typeface than the Latin options.
            _btnZh.Font = TrackFont(CozyTheme.CreateChineseFont(13f, true));
            _btnZh.Click += (s, e) => Choose(L10n.LangZh);
            _card.Controls.Add(_btnZh);

            AcceptButton = null;
            CancelButton = null;
        }

        private CozyButton CreateLanguageButton(string text, Point location, Size size)
        {
            return new CozyButton
            {
                Text = text,
                Glyph = PillGlyph.Check,
                ShowBadge = false,
                FillColor = CozyTheme.PillDark,
                HoverColor = CozyTheme.PillDarkHover,
                ForeColor = CozyTheme.InkOnDark,
                CornerRadius = size.Height / 2,
                Location = location,
                Size = size,
                Font = TrackFont(CozyTheme.CreateDisplayFont(13f))
            };
        }

        private void ApplyTexts()
        {
            _lblTitle.Text = "PETIT PLANET FPS UNLOCKER";
            _lblTitle.Font = TrackFont(CozyTheme.CreateDisplayFont(16f));
            _lblSubtitle.Font = TrackFont(CozyTheme.CreateDisplayFont(9.5f));

            // Neutral tri-lingual prompt: no language is assumed before the user picks one.
            _lblSubtitle.Text = "Chọn ngôn ngữ  ·  Choose your language  ·  选择语言";

            HighlightCurrent();
        }

        private void HighlightCurrent()
        {
            CozyButton active = null;
            if (SelectedLanguage == L10n.LangVi) active = _btnVi;
            else if (SelectedLanguage == L10n.LangZh) active = _btnZh;
            else active = _btnEn;

            CozyButton[] all = new CozyButton[] { _btnVi, _btnEn, _btnZh };
            for (int i = 0; i < all.Length; i++)
            {
                bool isActive = ReferenceEquals(all[i], active);
                all[i].ShowBadge = false;
                all[i].Glyph = isActive ? PillGlyph.Check : PillGlyph.None;
                all[i].FillColor = isActive ? CozyTheme.PillDarkHover : CozyTheme.PillDark;
                all[i].Invalidate();
            }
        }

        private void Choose(string lang)
        {
            SelectedLanguage = L10n.NormalizeLanguage(lang);
            L10n.CurrentLanguage = SelectedLanguage;

            _config.Language = SelectedLanguage;
            _config.LanguageChosen = true;

            string error;
            if (!_config.Save(out error))
                DiagLogger.LogConfigEvent("Save", false, error);

            DiagLogger.LogInfo("App", "Language selected: " + SelectedLanguage);

            DialogResult = DialogResult.OK;
            Close();
        }

        private void OnShellMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left)
                return;
            _dragging = true;
            _dragCursorStart = Cursor.Position;
            _dragWindowStart = Location;
        }

        private void OnShellMouseMove(object sender, MouseEventArgs e)
        {
            if (!_dragging)
                return;
            Point now = Cursor.Position;
            Location = new Point(
                _dragWindowStart.X + (now.X - _dragCursorStart.X),
                _dragWindowStart.Y + (now.Y - _dragCursorStart.Y));
        }

        private void OnShellMouseUp(object sender, MouseEventArgs e)
        {
            _dragging = false;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // Applied after auto-scaling so the radius matches the final window size.
            CozyTheme.ApplyRoundedRegion(this, 28);
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            base.OnDpiChanged(e);
            CozyTheme.ApplyRoundedRegion(this, 28);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath p = CozyTheme.CreateRoundedRectPath(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), 28f * CozyTheme.DpiScale(this)))
            using (var pen = new Pen(Color.FromArgb(70, 245, 239, 220), 1.4f))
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
