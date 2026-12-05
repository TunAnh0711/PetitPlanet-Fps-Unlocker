using System;
using System.Collections.Generic;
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
            using (GraphicsPath path = CozyTheme.CreateRoundedRectPath(rect, _cornerRadius * CozyTheme.DpiScale(this)))
            {
                using (var fill = new SolidBrush(_cardColor))
                    g.FillPath(fill, path);

                if (_borderColor.A > 0)
                {
                    using (var pen = new Pen(_borderColor, 1f))
                        g.DrawPath(pen, path);
                }
            }

            base.OnPaint(e);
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
            using (GraphicsPath path = CozyTheme.CreateRoundedRectPath(rect, _cornerRadius * CozyTheme.DpiScale(this)))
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
                    float bs = CozyTheme.DpiScale(this);
                    float badgeD = Math.Min(Height - 10f * bs, 24f * bs);
                    if (badgeD < 14f * bs) badgeD = Math.Min(Height - 4f * bs, 14f * bs);
                    float badgeX = 7f * bs;
                    float badgeY = (Height - badgeD) / 2f;

                    using (var badgeBrush = new SolidBrush(Color.FromArgb(Enabled ? 245 : 190, 239, 220)))
                        g.FillEllipse(badgeBrush, badgeX, badgeY, badgeD, badgeD);

                    DrawGlyph(g, badgeX, badgeY, badgeD, Enabled ? CozyTheme.InkPrimary : Color.FromArgb(120, 110, 98));

                    float textX = badgeX + badgeD + 6f * bs;
                    float textW = Width - textX - 10f * bs;
                    if (textW < 8f) textW = 8f;

                    using (var sfNear = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                        g.DrawString(Text, Font, brush, new RectangleF(textX, 0f, textW, Height), sfNear);
                }
                else
                {
                    float pad = 6f * CozyTheme.DpiScale(this);
                    using (var sfCenter = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                        g.DrawString(Text, Font, brush, new RectangleF(pad, 0f, Math.Max(0f, Width - pad * 2f), Height), sfCenter);
                }
            }
        }

        private void DrawGlyph(Graphics g, float x, float y, float d, Color color)
        {
            if (_glyph == PillGlyph.None && _icon != null)
            {
                int sz = (int)Math.Max(10f * CozyTheme.DpiScale(this), d - 8f * CozyTheme.DpiScale(this));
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

            float s = CozyTheme.DpiScale(this);
            float trackInset = 1f * s;
            RectangleF trackRect = new RectangleF(trackInset, trackInset, Math.Max(2f, Width - trackInset * 2f), Math.Max(2f, Height - trackInset * 2f));
            Color trackColor = !Enabled
                ? Color.FromArgb(196, 186, 162)
                : (_checked ? (_hovered ? CozyTheme.PillDarkHover : _onColor) : CozyTheme.ToggleOffTrack);

            using (GraphicsPath path = CozyTheme.CreateRoundedRectPath(trackRect, trackRect.Height / 2f))
            using (var brush = new SolidBrush(trackColor))
            {
                g.FillPath(brush, path);
            }

            float knobPad = 3.5f * s;
            float knobSize = Math.Max(4f, Height - knobPad * 2f);
            float knobX = _checked ? (Width - knobSize - knobPad) : knobPad;
            float knobY = (Height - knobSize) / 2f;

            using (var shadow = new SolidBrush(Color.FromArgb(30, 40, 32, 24)))
                g.FillEllipse(shadow, knobX, knobY + 1f * s, knobSize, knobSize);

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

        private float PadPx
        {
            get { return 12f * CozyTheme.DpiScale(this); }
        }

        private void UpdateValueFromMouse(int mouseX)
        {
            int pad = (int)Math.Round(PadPx);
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

            float pad = PadPx;
            float s = CozyTheme.DpiScale(this);
            float trackH = 9f * s;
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

            float thumbD = ((_dragging || _hovered) && Enabled ? 22f : 20f) * s;
            float thumbX = pad + fillW - thumbD / 2f;
            float thumbY = (Height - thumbD) / 2f;

            using (var shadow = new SolidBrush(Color.FromArgb(38, 60, 48, 36)))
                g.FillEllipse(shadow, thumbX, thumbY + 1.5f * s, thumbD, thumbD);

            using (var cream = new SolidBrush(Color.FromArgb(245, 239, 220)))
                g.FillEllipse(cream, thumbX, thumbY, thumbD, thumbD);

            using (var ring = new Pen(activeColor, 2.6f * s))
                g.DrawEllipse(ring, thumbX + 1.3f * s, thumbY + 1.3f * s, thumbD - 2.6f * s, thumbD - 2.6f * s);
        }
    }

    /// <summary>
    /// Circular rail navigation button; active state is a cream disc with dark glyph.
    /// </summary>
    internal sealed partial class CozyNavButton : Control
    {
        private bool _active;
        private bool _hovered;
        private Image _icon;
        private string _glyph;
        private NavGlyph _navGlyph;

        /// <summary>Vector icon drawn with the same rounded stroke weight as the other rail buttons.</summary>
        public NavGlyph NavIcon
        {
            get { return _navGlyph; }
            set { _navGlyph = value; Invalidate(); }
        }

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

            float circleInset = 2f * CozyTheme.DpiScale(this);
            RectangleF circle = new RectangleF(circleInset, circleInset, Math.Max(2f, Width - circleInset * 2f), Math.Max(2f, Height - circleInset * 2f));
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
                int sz = CozyTheme.Scale(20, this);
                g.DrawImage(_icon, (Width - sz) / 2f, (Height - sz) / 2f, sz, sz);
            }
            else if (_navGlyph != NavGlyph.None)
            {
                DrawNavGlyph(g, _navGlyph, _active ? CozyTheme.InkPrimary : CozyTheme.InkOnDark);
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

    internal enum NavGlyph
    {
        None = 0,
        Gear = 1,
        Shortcut = 2
    }

    internal sealed partial class CozyNavButton
    {
        private void DrawNavGlyph(Graphics g, NavGlyph glyph, Color color)
        {
            float s = CozyTheme.DpiScale(this);
            float cx = Width / 2f;
            float cy = Height / 2f;
            float r = 9f * s;

            using (var pen = new Pen(color, 2.2f * s))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;

                if (glyph == NavGlyph.Gear)
                {
                    // Eight teeth around a ring, plus the centre hole.
                    for (int i = 0; i < 8; i++)
                    {
                        double a = i * Math.PI / 4.0;
                        float ca = (float)Math.Cos(a);
                        float sa = (float)Math.Sin(a);
                        g.DrawLine(pen, cx + ca * r * 0.72f, cy + sa * r * 0.72f, cx + ca * r, cy + sa * r);
                    }
                    g.DrawEllipse(pen, cx - r * 0.72f, cy - r * 0.72f, r * 1.44f, r * 1.44f);
                    using (var hole = new Pen(color, 1.8f * s))
                        g.DrawEllipse(hole, cx - r * 0.26f, cy - r * 0.26f, r * 0.52f, r * 0.52f);
                }
                else if (glyph == NavGlyph.Shortcut)
                {
                    // "Open in new" arrow.
                    g.DrawLines(pen, new PointF[]
                    {
                        new PointF(cx - r * 0.62f, cy + r * 0.62f),
                        new PointF(cx + r * 0.62f, cy - r * 0.62f)
                    });
                    g.DrawLines(pen, new PointF[]
                    {
                        new PointF(cx + r * 0.02f, cy - r * 0.62f),
                        new PointF(cx + r * 0.62f, cy - r * 0.62f),
                        new PointF(cx + r * 0.62f, cy - r * 0.02f)
                    });
                }
            }
        }
    }

    /// <summary>
    /// Rounded cream field that hosts a native input (ComboBox, NumericUpDown, TextBox) so its
    /// square Win32 border never shows against the rounded dialog cards. The panel's BackColor
    /// matches the parent card, so only the rounded fill is visible.
    /// </summary>
    internal sealed class CozyField : Panel
    {
        private Color _fillColor = CozyTheme.FieldFill;
        private int _radius = 9;

        public Color FillColor
        {
            get { return _fillColor; }
            set { _fillColor = value; ApplyBackColorToChildren(); Invalidate(); }
        }

        public CozyField()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            BackColor = CozyTheme.CardWhite;
            Padding = new Padding(9, 4, 9, 4);
        }

        /// <summary>
        /// Hosts an input inside a new rounded field sized for it (dimensions in 96-DPI pixels).
        /// Layout is authored at 96 DPI and scaled once by the form's AutoScaleMode, so this
        /// method must never apply DPI scaling itself or the field would be scaled twice.
        /// </summary>
        public static CozyField Host(Control input, int width96, int height96)
        {
            var field = new CozyField();
            const int padX = 9;
            const int padY = 4;

            field.Padding = new Padding(padX, padY, padX, padY);
            field.ClientSize = new Size(width96, height96);

            var textBox = input as TextBoxBase;
            if (textBox != null)
                textBox.BorderStyle = BorderStyle.None;

            var numeric = input as NumericUpDown;
            if (numeric != null)
            {
                numeric.BorderStyle = BorderStyle.None;
                numeric.AutoSize = false;
            }

            input.BackColor = field._fillColor;
            input.Location = new Point(padX, padY);
            input.Size = new Size(Math.Max(8, field.ClientSize.Width - padX * 2), Math.Max(8, field.ClientSize.Height - padY * 2));
            field.Controls.Add(input);
            return field;
        }

        /// <summary>Hosts an input inside a new rounded field placed at the given 96-DPI position.</summary>
        public static CozyField Host(Control input, int width96, int height96, int x96, int y96)
        {
            CozyField field = Host(input, width96, height96);
            field.Location = new Point(x96, y96);
            return field;
        }

        private void ApplyBackColorToChildren()
        {
            for (int i = 0; i < Controls.Count; i++)
                Controls[i].BackColor = _fillColor;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (GraphicsPath path = CozyTheme.CreateRoundedRectPath(rect, _radius * CozyTheme.DpiScale(this)))
            {
                using (var fill = new SolidBrush(_fillColor))
                    g.FillPath(fill, path);
                using (var pen = new Pen(CozyTheme.CardBorder, 1f))
                    g.DrawPath(pen, path);
            }
        }
    }

    /// <summary>
    /// Deterministic DPI-scaled layout geometry for <see cref="CozyToggleCard"/>.
    /// </summary>
    internal sealed class CozyToggleCardLayout
    {
        public float DpiScale { get; private set; }
        public int ToggleInset { get; private set; }
        public Point ToggleLocation { get; private set; }
        public RectangleF BadgeIconRect { get; private set; }
        public RectangleF TitleRect { get; private set; }
        public RectangleF SubtitleRect { get; private set; }

        public static CozyToggleCardLayout Compute(float dpiScale, int width, int height, int toggleWidth, bool hasBadge)
        {
            float s = (dpiScale <= 0f || float.IsNaN(dpiScale) || float.IsInfinity(dpiScale)) ? 1f : dpiScale;
            int inset = (int)Math.Round(14f * s);
            Point toggleLocation = new Point(width - toggleWidth - inset, inset);
            RectangleF badgeRect = hasBadge
                ? new RectangleF(13f * s, 12f * s, 22f * s, 22f * s)
                : RectangleF.Empty;
            float leftX = hasBadge ? (41f * s) : (14f * s);
            float titleW = Math.Max(0f, width - leftX - 62f * s);
            RectangleF titleRect = new RectangleF(leftX, 13f * s, titleW, 24f * s);
            RectangleF subRect = new RectangleF(14f * s, 42f * s, Math.Max(0f, width - 28f * s), Math.Max(0f, height - 48f * s));

            return new CozyToggleCardLayout
            {
                DpiScale = s,
                ToggleInset = inset,
                ToggleLocation = toggleLocation,
                BadgeIconRect = badgeRect,
                TitleRect = titleRect,
                SubtitleRect = subRect
            };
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
            _toggle.Resize += delegate { PositionToggle(); };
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

        private void PositionToggle()
        {
            if (_toggle == null)
                return;

            CozyToggleCardLayout layout = CozyToggleCardLayout.Compute(
                CozyTheme.DpiScale(this), Width, Height, _toggle.Width, _badgeIcon != null);
            if (_toggle.Location != layout.ToggleLocation)
                _toggle.Location = layout.ToggleLocation;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            PositionToggle();
        }

        protected override void OnLayout(LayoutEventArgs levent)
        {
            base.OnLayout(levent);
            PositionToggle();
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

            CozyToggleCardLayout layout = CozyToggleCardLayout.Compute(
                CozyTheme.DpiScale(this), Width, Height, _toggle != null ? _toggle.Width : 0, _badgeIcon != null);

            if (_badgeIcon != null && layout.BadgeIconRect.Width > 0f && layout.BadgeIconRect.Height > 0f)
            {
                g.DrawImage(_badgeIcon, layout.BadgeIconRect);
            }

            if (_titleFont != null && layout.TitleRect.Width > 0f && layout.TitleRect.Height > 0f)
            {
                using (var tb = new SolidBrush(_titleColor))
                using (var sfTitle = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                {
                    g.DrawString(_title, _titleFont, tb, layout.TitleRect, sfTitle);
                }
            }

            if (_subFont != null && !string.IsNullOrEmpty(_subtitle) && layout.SubtitleRect.Width > 0f && layout.SubtitleRect.Height > 0f)
            {
                using (var sb = new SolidBrush(_subColor))
                using (var sfSub = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Near, Trimming = StringTrimming.EllipsisCharacter })
                {
                    g.DrawString(_subtitle, _subFont, sb, layout.SubtitleRect, sfSub);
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

    /// <summary>
    /// Rounded cream picker that replaces a native ComboBox: the closed box is drawn entirely with
    /// the dialog palette (native combos always paint their own square frame and ignore BackColor
    /// under visual styles), and the choices open in a cream context menu.
    /// </summary>
    internal sealed class CozyDropdown : Control
    {
        private readonly List<string> _items = new List<string>();
        private int _selectedIndex = -1;
        private bool _hovered;
        private ContextMenuStrip _menu;
        private Font _menuFont;
        private int _radius = 9;

        public event EventHandler SelectedIndexChanged;

        public CozyDropdown()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Size = new Size(160, 36);
            Cursor = Cursors.Hand;
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int clamped = _items.Count == 0 ? -1 : Math.Max(0, Math.Min(_items.Count - 1, value));
                if (clamped == _selectedIndex)
                    return;

                _selectedIndex = clamped;
                Invalidate();
                EventHandler handler = SelectedIndexChanged;
                if (handler != null)
                    handler(this, EventArgs.Empty);
            }
        }

        public string SelectedText
        {
            get
            {
                return _selectedIndex >= 0 && _selectedIndex < _items.Count ? _items[_selectedIndex] : string.Empty;
            }
        }

        public void SetItems(IEnumerable<string> items)
        {
            _items.Clear();
            if (items != null)
                _items.AddRange(items);

            if (_selectedIndex >= _items.Count)
                _selectedIndex = _items.Count - 1;

            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left && Enabled)
                ShowMenu();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float s = CozyTheme.DpiScale(this);
            RectangleF rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);

            using (GraphicsPath path = CozyTheme.CreateRoundedRectPath(rect, _radius * s))
            {
                using (var fill = new SolidBrush(_hovered && Enabled ? Color.White : CozyTheme.FieldFill))
                    g.FillPath(fill, path);
                using (var pen = new Pen(CozyTheme.CardBorder, 1f))
                    g.DrawPath(pen, path);
            }

            float chevronRight = Width - 13f * s;
            float chevronMidY = Height / 2f;
            using (var pen = new Pen(Enabled ? CozyTheme.InkSecondary : CozyTheme.InkMuted, 1.7f * s))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLines(pen, new PointF[]
                {
                    new PointF(chevronRight - 4.5f * s, chevronMidY - 2.2f * s),
                    new PointF(chevronRight, chevronMidY + 2.4f * s),
                    new PointF(chevronRight + 4.5f * s, chevronMidY - 2.2f * s)
                });
            }

            using (var sf = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            using (var brush = new SolidBrush(Enabled ? CozyTheme.InkPrimary : CozyTheme.InkMuted))
            {
                float textLeft = 11f * s;
                RectangleF textRect = new RectangleF(textLeft, 0, Math.Max(8f, Width - textLeft - 26f * s), Height);
                g.DrawString(SelectedText, Font, brush, textRect, sf);
            }
        }

        private void ShowMenu()
        {
            if (_items.Count == 0)
                return;

            DisposeMenu();

            if (_menuFont == null)
                _menuFont = CozyTheme.CreateDisplayFont(9.4f);

            var menu = new ContextMenuStrip
            {
                ShowImageMargin = false,
                ShowCheckMargin = true,
                BackColor = CozyTheme.FieldFill,
                ForeColor = CozyTheme.InkPrimary,
                Font = _menuFont,
                Renderer = new CozyMenuRenderer(),
                Padding = new Padding(0, 4, 0, 4)
            };

            for (int i = 0; i < _items.Count; i++)
            {
                int index = i;
                var item = new ToolStripMenuItem(_items[i])
                {
                    Checked = i == _selectedIndex,
                    ForeColor = CozyTheme.InkPrimary
                };
                item.Click += delegate { SelectedIndex = index; };
                menu.Items.Add(item);
            }

            _menu = menu;
            menu.Show(this, new Point(0, Height + 2));
        }

        private void DisposeMenu()
        {
            if (_menu == null)
                return;

            _menu.Dispose();
            _menu = null;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeMenu();
                if (_menuFont != null) { _menuFont.Dispose(); _menuFont = null; }
            }
            base.Dispose(disposing);
        }

        /// <summary>Cream palette for the drop-down list; the stock renderer would paint it white.</summary>
        private sealed class CozyMenuRenderer : ToolStripProfessionalRenderer
        {
            public CozyMenuRenderer() : base(new CozyMenuColors())
            {
                RoundedEdges = false;
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                // The honey highlight is light, so the stock white "selected" text would vanish.
                e.TextColor = CozyTheme.InkPrimary;
                base.OnRenderItemText(e);
            }
        }

        private sealed class CozyMenuColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return CozyTheme.FieldFill; } }
            public override Color MenuBorder { get { return CozyTheme.CardBorder; } }
            public override Color MenuItemBorder { get { return CozyTheme.PastelHoney; } }
            public override Color MenuItemSelected { get { return CozyTheme.PastelHoney; } }
            public override Color MenuItemSelectedGradientBegin { get { return CozyTheme.PastelHoney; } }
            public override Color MenuItemSelectedGradientEnd { get { return CozyTheme.PastelHoney; } }
            public override Color ImageMarginGradientBegin { get { return CozyTheme.FieldFill; } }
            public override Color ImageMarginGradientMiddle { get { return CozyTheme.FieldFill; } }
            public override Color ImageMarginGradientEnd { get { return CozyTheme.FieldFill; } }
            public override Color CheckBackground { get { return CozyTheme.FieldFill; } }
            public override Color CheckSelectedBackground { get { return CozyTheme.PastelHoney; } }
            public override Color CheckPressedBackground { get { return CozyTheme.PastelHoney; } }
        }
    }
}
