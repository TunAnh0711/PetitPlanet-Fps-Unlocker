using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>Vector glyph drawn inside the cream icon badge of a pill button.</summary>
    internal enum PillGlyph
    {
        None = 0,
        Cross = 1,
        Check = 2,
        Pin = 3,
        Arrow = 4
    }

    /// <summary>
    /// Cream card panel with soft anti-aliased corners, matching the in-game dialog card.
    /// </summary>
    internal class CozyCard : Panel
    {
        private Color _cardColor = CozyTheme.CardWhite;
        private Color _borderColor = Color.Transparent;
        private int _cornerRadius = 24;

        public Color CardColor
        {
            get { return _cardColor; }
            set { _cardColor = value; Invalidate(); }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set { _borderColor = value; Invalidate(); }
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = value; Invalidate(); }
        }

        public CozyCard()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color parentBg = Parent != null && Parent.BackColor != Color.Transparent
                ? Parent.BackColor
                : CozyTheme.ShellBg;
            using (var b = new SolidBrush(parentBg))
                e.Graphics.FillRectangle(b, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = CozyTheme.CreateRoundedRectPath(rect, _cornerRadius))
            {
                using (var fill = new SolidBrush(_cardColor))
                    g.FillPath(fill, path);

                if (_borderColor.A > 0)
                {
                    using (var pen = new Pen(_borderColor, 1f))
                        g.DrawPath(pen, path);
                }
            }
        }
    }

    /// <summary>
    /// Dark brown pill button with cream caption and an optional cream icon badge,
    /// mirroring the "Hủy" / "OK" buttons of the Petit Planet dialog.
    /// </summary>
    internal sealed class CozyButton : Control
    {
        private Color _fillColor = CozyTheme.PillDark;
        private Color _hoverColor = CozyTheme.PillDarkHover;
        private Color _disabledColor = Color.FromArgb(150, 140, 122);
        private Color _borderColor = Color.Transparent;
        private int _cornerRadius = 22;
        private bool _hovered;
        private bool _pressed;
        private Image _icon;
        private PillGlyph _glyph = PillGlyph.None;
        private bool _showBadge;

        public Color FillColor
        {
            get { return _fillColor; }
            set { _fillColor = value; Invalidate(); }
        }

        public Color HoverColor
        {
            get { return _hoverColor; }
            set { _hoverColor = value; Invalidate(); }
        }

        public Color DisabledColor
        {
            get { return _disabledColor; }
            set { _disabledColor = value; Invalidate(); }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set { _borderColor = value; Invalidate(); }
        }

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = value; Invalidate(); }
        }

        public Image IconImage
        {
            get { return _icon; }
            set { _icon = value; Invalidate(); }
        }

        public PillGlyph Glyph
        {
            get { return _glyph; }
            set { _glyph = value; Invalidate(); }
        }

        /// <summary>Draws the cream circular badge on the left, as in the reference dialog.</summary>
        public bool ShowBadge
        {
            get { return _showBadge; }
            set { _showBadge = value; Invalidate(); }
        }

        public CozyButton()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = CozyTheme.InkOnDark;
            Cursor = Cursors.Hand;
        }

        protected override void OnTextChanged(EventArgs e)
        {
            base.OnTextChanged(e);
            Invalidate();
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            base.OnEnabledChanged(e);
            Cursor = Enabled ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            _pressed = false;
            Invalidate();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _pressed = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            Color bg = !Enabled
                ? _disabledColor
                : (_pressed ? CozyTheme.PillDarkPressed : (_hovered ? _hoverColor : _fillColor));

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = CozyTheme.CreateRoundedRectPath(rect, _cornerRadius))
            {
                using (var fill = new SolidBrush(bg))
                    g.FillPath(fill, path);

                if (_borderColor.A > 0)
                {
                    using (var pen = new Pen(_borderColor, 1f))
                        g.DrawPath(pen, path);
                }
            }

            Color textCol = Enabled ? ForeColor : Color.FromArgb(238, 232, 214);
            bool hasBadge = _showBadge || _glyph != PillGlyph.None || _icon != null;

            using (var brush = new SolidBrush(textCol))
            {
                if (hasBadge)
                {
                    float badgeD = Math.Min(Height - 10f, 24f);
                    if (badgeD < 14f) badgeD = Math.Min(Height - 4f, 14f);
                    float badgeX = 7f;
                    float badgeY = (Height - badgeD) / 2f;

                    using (var badgeBrush = new SolidBrush(Color.FromArgb(Enabled ? 245 : 190, 239, 220)))
                        g.FillEllipse(badgeBrush, badgeX, badgeY, badgeD, badgeD);

                    DrawGlyph(g, badgeX, badgeY, badgeD, Enabled ? CozyTheme.InkPrimary : Color.FromArgb(120, 110, 98));

                    float textX = badgeX + badgeD + 6f;
                    float textW = Width - textX - 10f;
                    if (textW < 8f) textW = 8f;

                    using (var sfNear = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                        g.DrawString(Text, Font, brush, new RectangleF(textX, 0f, textW, Height), sfNear);
                }
                else
                {
                    using (var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                        g.DrawString(Text, Font, brush, new RectangleF(6f, 0f, Width - 12f, Height), sfCenter);
                }
            }
        }

        private void DrawGlyph(Graphics g, float x, float y, float d, Color color)
        {
            if (_glyph == PillGlyph.None && _icon != null)
            {
                int sz = (int)Math.Max(10f, d - 8f);
                g.DrawImage(_icon, x + (d - sz) / 2f, y + (d - sz) / 2f, sz, sz);
                return;
            }

            float pad = d * 0.32f;
            float x0 = x + pad;
            float y0 = y + pad;
            float x1 = x + d - pad;
            float y1 = y + d - pad;

            using (var pen = new Pen(color, Math.Max(1.8f, d * 0.11f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                switch (_glyph)
                {
                    case PillGlyph.Cross:
                        g.DrawLine(pen, x0, y0, x1, y1);
                        g.DrawLine(pen, x1, y0, x0, y1);
                        break;

                    case PillGlyph.Check:
                        g.DrawLines(pen, new PointF[]
                        {
                            new PointF(x0, y + d * 0.52f),
                            new PointF(x + d * 0.44f, y1),
                            new PointF(x1, y0 + d * 0.06f)
                        });
                        break;

                    case PillGlyph.Pin:
                        float cx = x + d / 2f;
                        g.DrawEllipse(pen, cx - d * 0.20f, y + d * 0.22f, d * 0.40f, d * 0.40f);
                        g.DrawLine(pen, cx, y + d * 0.62f, cx, y + d * 0.80f);
                        break;

                    case PillGlyph.Arrow:
                        g.DrawLine(pen, x0, y + d / 2f, x1, y + d / 2f);
                        g.DrawLine(pen, x + d * 0.52f, y0 + d * 0.08f, x1, y + d / 2f);
                        g.DrawLine(pen, x + d * 0.52f, y1 - d * 0.08f, x1, y + d / 2f);
                        break;
                }
            }
        }
    }

    /// <summary>
    /// Rounded toggle switch in the wood/cream palette (replaces rigid WinForms checkboxes).
    /// </summary>
    internal sealed class CozyToggleSwitch : Control
    {
        private bool _checked;
        private Color _onColor = CozyTheme.PillDark;
        private bool _hovered;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                    EventHandler handler = CheckedChanged;
                    if (handler != null)
                        handler(this, EventArgs.Empty);
                }
            }
        }

        public Color OnColor
        {
            get { return _onColor; }
            set { _onColor = value; Invalidate(); }
        }

        public CozyToggleSwitch()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(42, 23);
            Cursor = Cursors.Hand;
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Enabled)
                Checked = !Checked;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            RectangleF trackRect = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            Color trackColor = !Enabled
                ? Color.FromArgb(196, 186, 162)
                : (_checked ? (_hovered ? CozyTheme.PillDarkHover : _onColor) : CozyTheme.ToggleOffTrack);

            using (GraphicsPath path = CozyTheme.CreateRoundedRectPath(trackRect, (Height - 2f) / 2f))
            using (var brush = new SolidBrush(trackColor))
            {
                g.FillPath(brush, path);
            }

            float knobSize = Height - 7f;
            float knobX = _checked ? (Width - knobSize - 3.5f) : 3.5f;
            float knobY = 3.5f;

            using (var shadow = new SolidBrush(Color.FromArgb(30, 40, 32, 24)))
                g.FillEllipse(shadow, knobX, knobY + 1f, knobSize, knobSize);

            using (var knobBrush = new SolidBrush(_checked ? Color.FromArgb(245, 239, 220) : Color.FromArgb(252, 250, 242)))
                g.FillEllipse(knobBrush, knobX, knobY, knobSize, knobSize);
        }
    }

    /// <summary>
    /// Cream FPS slider with a dark wood progress fill and a cream thumb, matching the dialog language.
    /// </summary>
    internal sealed class CozySlider : Control
    {
        private int _min = 30;
        private int _max = 360;
        private int _value = 120;
        private bool _dragging;
        private bool _hovered;

        public event EventHandler ValueChanged;
        public event EventHandler ValueCommitted;

        public int Minimum
        {
            get { return _min; }
            set { _min = value; Invalidate(); }
        }

        public int Maximum
        {
            get { return _max; }
            set { _max = value; Invalidate(); }
        }

        public int Value
        {
            get { return _value; }
            set
            {
                int clamped = value < _min ? _min : (value > _max ? _max : value);
                if (_value != clamped)
                {
                    _value = clamped;
                    Invalidate();
                    EventHandler h = ValueChanged;
                    if (h != null) h(this, EventArgs.Empty);
                }
            }
        }

        public CozySlider()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor | ControlStyles.Selectable, true);
            BackColor = Color.Transparent;
            Size = new Size(260, 30);
            Cursor = Cursors.Hand;
        }

        private void UpdateValueFromMouse(int mouseX)
        {
            int pad = 12;
            int usable = Math.Max(1, Width - pad * 2);
            double ratio = (double)(mouseX - pad) / usable;
            if (ratio < 0.0) ratio = 0.0;
            if (ratio > 1.0) ratio = 1.0;
            int val = _min + (int)Math.Round(ratio * (_max - _min));
            Value = val;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!Enabled || e.Button != MouseButtons.Left)
                return;
            Focus();
            _dragging = true;
            UpdateValueFromMouse(e.X);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging && Enabled)
                UpdateValueFromMouse(e.X);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging)
            {
                _dragging = false;
                EventHandler h = ValueCommitted;
                if (h != null) h(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _hovered = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _hovered = false;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            int pad = 12;
            float trackH = 9f;
            float trackY = (Height - trackH) / 2f;
            float trackW = Math.Max(10f, Width - pad * 2f);

            RectangleF trackBg = new RectangleF(pad, trackY, trackW, trackH);
            using (GraphicsPath p = CozyTheme.CreateRoundedRectPath(trackBg, trackH / 2f))
            using (var b = new SolidBrush(Color.FromArgb(214, 203, 172)))
                g.FillPath(b, p);

            double ratio = _max > _min ? (double)(_value - _min) / (_max - _min) : 0.0;
            float fillW = (float)(trackW * ratio);
            Color activeColor = Enabled ? CozyTheme.PillDark : Color.FromArgb(160, 148, 128);

            if (fillW > 2f)
            {
                RectangleF fillRect = new RectangleF(pad, trackY, fillW, trackH);
                using (GraphicsPath p = CozyTheme.CreateRoundedRectPath(fillRect, trackH / 2f))
                using (var b = new SolidBrush(activeColor))
                    g.FillPath(b, p);
            }

            float thumbD = (_dragging || _hovered) && Enabled ? 22f : 20f;
            float thumbX = pad + fillW - thumbD / 2f;
            float thumbY = (Height - thumbD) / 2f;

            using (var shadow = new SolidBrush(Color.FromArgb(38, 60, 48, 36)))
                g.FillEllipse(shadow, thumbX, thumbY + 1.5f, thumbD, thumbD);

            using (var cream = new SolidBrush(Color.FromArgb(245, 239, 220)))
                g.FillEllipse(cream, thumbX, thumbY, thumbD, thumbD);

            using (var ring = new Pen(activeColor, 2.6f))
                g.DrawEllipse(ring, thumbX + 1.3f, thumbY + 1.3f, thumbD - 2.6f, thumbD - 2.6f);
        }
    }

    /// <summary>
    /// Circular rail navigation button; active state is a cream disc with dark glyph.
    /// </summary>
    internal sealed class CozyNavButton : Control
    {
        private bool _active;
        private bool _hovered;
        private Image _icon;
        private string _glyph;

        public bool IsActive
        {
            get { return _active; }
            set { _active = value; Invalidate(); }
        }

        public Image IconImage
        {
            get { return _icon; }
            set { _icon = value; Invalidate(); }
        }

        public string Glyph
        {
            get { return _glyph; }
            set { _glyph = value; Invalidate(); }
        }

        public CozyNavButton()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(44, 44);
            Cursor = Cursors.Hand;
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            RectangleF circle = new RectangleF(2f, 2f, Width - 4f, Height - 4f);
            if (_active)
            {
                using (var b = new SolidBrush(Color.FromArgb(241, 235, 215)))
                    g.FillEllipse(b, circle);
            }
            else if (_hovered)
            {
                using (var b = new SolidBrush(Color.FromArgb(94, 81, 71)))
                    g.FillEllipse(b, circle);
            }

            if (_icon != null)
            {
                int sz = 20;
                g.DrawImage(_icon, (Width - sz) / 2f, (Height - sz) / 2f, sz, sz);
            }
            else if (!string.IsNullOrEmpty(_glyph))
            {
                Color col = _active ? CozyTheme.InkPrimary : CozyTheme.InkOnDark;
                using (var f = new Font("Segoe UI Symbol", 13f, FontStyle.Regular))
                using (var b = new SolidBrush(col))
                using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(_glyph, f, b, new RectangleF(0, 0, Width, Height), sf);
                }
            }
        }
    }

    /// <summary>
    /// Clickable cream mini-card with title, subtitle, optional badge icon and a toggle switch.
    /// </summary>
    internal sealed class CozyToggleCard : CozyCard
    {
        private readonly CozyToggleSwitch _toggle;
        private string _title = string.Empty;
        private string _subtitle = string.Empty;
        private Image _badgeIcon;
        private Color _titleColor = CozyTheme.InkPrimary;
        private Color _subColor = CozyTheme.InkSecondary;
        private Font _titleFont;
        private Font _subFont;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _toggle.Checked; }
            set { _toggle.Checked = value; Invalidate(); }
        }

        public bool ToggleEnabled
        {
            get { return _toggle.Enabled; }
            set { _toggle.Enabled = value; Invalidate(); }
        }

        public string Title
        {
            get { return _title; }
            set { _title = value ?? string.Empty; Invalidate(); }
        }

        public string Subtitle
        {
            get { return _subtitle; }
            set { _subtitle = value ?? string.Empty; Invalidate(); }
        }

        public Image BadgeIcon
        {
            get { return _badgeIcon; }
            set { _badgeIcon = value; Invalidate(); }
        }

        public Color ToggleOnColor
        {
            get { return _toggle.OnColor; }
            set { _toggle.OnColor = value; }
        }

        public CozyToggleCard()
        {
            CornerRadius = 22;
            Cursor = Cursors.Hand;

            _toggle = new CozyToggleSwitch();
            _toggle.CheckedChanged += delegate(object s, EventArgs e)
            {
                Invalidate();
                EventHandler h = CheckedChanged;
                if (h != null) h(this, EventArgs.Empty);
            };
            Controls.Add(_toggle);
            RefreshFonts();
        }

        public void RefreshFonts()
        {
            DisposeFonts();
            _titleFont = CozyTheme.CreateDisplayFont(10.5f);
            _subFont = CozyTheme.CreateDisplayFont(8.4f);
            Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (_toggle != null)
            {
                _toggle.Location = new Point(Width - _toggle.Width - 14, 14);
            }
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (_toggle.Enabled)
                _toggle.Checked = !_toggle.Checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;

            int leftX = 14;
            if (_badgeIcon != null)
            {
                g.DrawImage(_badgeIcon, 13, 12, 22, 22);
                leftX = 41;
            }

            if (_titleFont != null)
            {
                using (var tb = new SolidBrush(_titleColor))
                {
                    g.DrawString(_title, _titleFont, tb, new RectangleF(leftX, 13f, Width - leftX - 62f, 24f),
                        new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap });
                }
            }

            if (_subFont != null && !string.IsNullOrEmpty(_subtitle))
            {
                using (var sb = new SolidBrush(_subColor))
                {
                    g.DrawString(_subtitle, _subFont, sb, new RectangleF(14f, 42f, Width - 28f, Height - 48f),
                        new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter });
                }
            }
        }

        private void DisposeFonts()
        {
            if (_titleFont != null) { _titleFont.Dispose(); _titleFont = null; }
            if (_subFont != null) { _subFont.Dispose(); _subFont = null; }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                DisposeFonts();
            base.Dispose(disposing);
        }
    }
}
