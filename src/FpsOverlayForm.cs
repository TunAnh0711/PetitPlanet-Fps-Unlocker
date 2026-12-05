using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace PetitPlanetFpsUnlocker
{
    /// <summary>
    /// Borderless, background-free FPS HUD. Shows only the measured FPS and the configured target.
    /// Unpinned: draggable anywhere on screen and shows the pin button.
    /// Pinned: locked in place and fully click-through so it never steals a click from the game.
    /// </summary>
    public sealed class FpsOverlayForm : Form
    {
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_LAYERED = 0x00080000;

        private const int GWL_EXSTYLE = -20;
        private const int ULW_ALPHA = 0x00000002;
        private const byte AC_SRC_OVER = 0x00;
        private const byte AC_SRC_ALPHA = 0x01;

        private static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);

        private const int OverlayWidth = 186;
        private const int OverlayHeight = 78;
        private const int PinButtonSize = 20;
        private const int PinButtonRight = 8;
        private const int PinButtonTop = 8;

        private static readonly Color ColorFpsIdle = Color.FromArgb(201, 191, 166);
        private static readonly Color ColorFpsGood = Color.FromArgb(169, 201, 138);
        private static readonly Color ColorFpsMid = Color.FromArgb(224, 164, 92);
        private static readonly Color ColorFpsLow = Color.FromArgb(214, 122, 106);
        private static readonly Color ColorTarget = Color.FromArgb(196, 186, 162);
        private static readonly Color ColorPinIdle = Color.FromArgb(150, 245, 239, 220);
        private static readonly Color ColorPinActive = Color.FromArgb(235, 245, 239, 220);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
            public POINT(int x, int y) { X = x; Y = y; }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SIZE
        {
            public int cx;
            public int cy;
            public SIZE(int cx, int cy) { this.cx = cx; this.cy = cy; }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UpdateLayeredWindow(
            IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize,
            IntPtr hdcSrc, ref POINT pptSrc, int crKey, ref BLENDFUNCTION pblend, int dwFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr hdc, IntPtr hgdiobj);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr hObject);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        private FpsMetrics _metrics = new FpsMetrics();
        private int _targetFps = 120;
        private bool _unlimitedFps;
        private bool _pinned;

        private readonly Font _fontFps;
        private readonly Font _fontUnit;
        private readonly Font _fontTarget;

        private bool _dragging;
        private Point _dragCursorStart;
        private Point _dragWindowStart;
        private bool _pinHovered;

        public event EventHandler OverlayChanged;

        public FpsOverlayForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            Size = new Size(OverlayWidth, OverlayHeight);
            BackColor = Color.Black;

            _fontFps = CozyTheme.CreateDisplayFont(26f);
            _fontUnit = CozyTheme.CreateDisplayFont(9.5f);
            _fontTarget = CozyTheme.CreateDisplayFont(9.5f);
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_TOPMOST | WS_EX_NOACTIVATE;
                if (_pinned)
                    cp.ExStyle |= WS_EX_TRANSPARENT;
                return cp;
            }
        }

        public bool IsPinned
        {
            get { return _pinned; }
        }

        public void SetPinned(bool pinned)
        {
            if (_pinned == pinned)
                return;

            _pinned = pinned;
            _dragging = false;

            if (IsHandleCreated)
            {
                int ex = GetWindowLong(Handle, GWL_EXSTYLE);
                if (pinned)
                    ex |= WS_EX_TRANSPARENT;
                else
                    ex &= ~WS_EX_TRANSPARENT;
                SetWindowLong(Handle, GWL_EXSTYLE, ex);
                SetWindowPos(Handle, HWND_TOPMOST, Left, Top, Width, Height, 0x0010 | 0x0020);
            }

            Render();
            EventHandler h = OverlayChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        /// <summary>Restores a previously saved screen position, clamped to the virtual desktop.</summary>
        public void ApplySavedPosition(int x, int y)
        {
            Rectangle bounds = SystemInformation.VirtualScreen;
            if (x < bounds.Left - OverlayWidth + 60 || y < bounds.Top ||
                x > bounds.Right - 60 || y > bounds.Bottom - 24)
            {
                Location = new Point(bounds.Left + 24, bounds.Top + 24);
                return;
            }

            Location = new Point(x, y);
        }

        public void UpdateDisplay(FpsMetrics metrics, int targetFps, bool unlimitedFps)
        {
            _metrics = metrics ?? new FpsMetrics();
            _targetFps = targetFps;
            _unlimitedFps = unlimitedFps;

            if (Visible)
                Render();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Render();
        }

        private void Render()
        {
            if (!IsHandleCreated || IsDisposed)
                return;

            try
            {
                using (Bitmap bmp = RenderHudBitmap())
                    PushLayeredBitmap(bmp);
            }
            catch (Exception ex)
            {
                DiagLogger.LogException("Overlay", "Render", ex);
            }
        }

        /// <summary>Composes the HUD onto a 32bpp ARGB bitmap (transparent everywhere except the glyphs).</summary>
        internal Bitmap RenderHudBitmap()
        {
            var bmp = new Bitmap(OverlayWidth, OverlayHeight, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.Clear(Color.Transparent);

                Color fpsColor = ResolveFpsColor();
                string fpsText = _metrics.HasRecentFrames
                    ? Math.Round(_metrics.CurrentFps).ToString("0", CultureInfo.InvariantCulture)
                    : "--";
                string targetLine = BuildTargetLine();
                bool etwFailed = !_metrics.IsEtwActive && !string.IsNullOrEmpty(_metrics.ErrorMessage);

                SizeF numberSize = g.MeasureString(fpsText, _fontFps);
                float unitX = 8f + numberSize.Width;

                // Soft drop shadow keeps the glyphs legible over bright game scenery.
                using (var shadow = new SolidBrush(Color.FromArgb(135, 0, 0, 0)))
                {
                    g.DrawString(fpsText, _fontFps, shadow, 10.4f, 3.4f);
                    g.DrawString("FPS", _fontUnit, shadow, unitX + 1.6f, 23.4f);
                    g.DrawString(targetLine, _fontTarget, shadow, 10.4f, 53.4f);
                }

                using (var fpsBrush = new SolidBrush(fpsColor))
                    g.DrawString(fpsText, _fontFps, fpsBrush, 9f, 2f);

                using (var unitBrush = new SolidBrush(Color.FromArgb(225, ColorTarget)))
                    g.DrawString("FPS", _fontUnit, unitBrush, unitX, 22f);

                using (var targetBrush = new SolidBrush(etwFailed ? ColorFpsMid : ColorTarget))
                    g.DrawString(targetLine, _fontTarget, targetBrush, 9f, 52f);

                DrawPinButton(g);
            }

            return bmp;
        }

        private string BuildTargetLine()
        {
            string target = _unlimitedFps ? "MAX" : _targetFps.ToString(CultureInfo.InvariantCulture);
            string line = L10n.T("MỤC TIÊU " + target, "TARGET " + target, "目标 " + target);

            // Tell the user WHY the meter shows "--" instead of a number (no admin rights, ETW session
            // limit reached, provider unavailable) rather than leaving them guessing.
            if (!_metrics.IsEtwActive && !string.IsNullOrEmpty(_metrics.ErrorMessage))
                line += L10n.T(" · ETW LỖI", " · ETW ERR", " · ETW 错误");

            return line;        }

        private void DrawPinButton(Graphics g)
        {
            if (_pinned)
                return;

            float x = OverlayWidth - PinButtonRight - PinButtonSize;
            float y = PinButtonTop;

            using (var b = new SolidBrush(_pinHovered ? ColorPinActive : ColorPinIdle))
                g.FillEllipse(b, x, y, PinButtonSize, PinButtonSize);

            using (var pen = new Pen(CozyTheme.InkPrimary, 1.8f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;

                float cx = x + PinButtonSize / 2f;
                float cy = y + PinButtonSize / 2f;
                g.DrawEllipse(pen, cx - 4.2f, cy - 5.4f, 8.4f, 8.4f);
                g.DrawLine(pen, cx, cy + 3.0f, cx, cy + 6.6f);
            }
        }

        private Color ResolveFpsColor()
        {
            if (!_metrics.HasRecentFrames)
                return ColorFpsIdle;

            if (_unlimitedFps)
                return _metrics.CurrentFps >= 60.0 ? ColorFpsGood : ColorFpsMid;

            if (_targetFps <= 0)
                return ColorFpsIdle;

            double ratio = _metrics.CurrentFps / _targetFps;
            if (ratio >= 0.95)
                return ColorFpsGood;
            if (ratio >= 0.70)
                return ColorFpsMid;
            return ColorFpsLow;
        }

        private void PushLayeredBitmap(Bitmap bmp)
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;

            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = SelectObject(memDc, hBitmap);

                var size = new SIZE(bmp.Width, bmp.Height);
                var srcPoint = new POINT(0, 0);
                var topPoint = new POINT(Left, Top);
                var blend = new BLENDFUNCTION
                {
                    BlendOp = AC_SRC_OVER,
                    BlendFlags = 0,
                    SourceConstantAlpha = 255,
                    AlphaFormat = AC_SRC_ALPHA
                };

                UpdateLayeredWindow(Handle, screenDc, ref topPoint, ref size, memDc, ref srcPoint, 0, ref blend, ULW_ALPHA);
            }
            finally
            {
                if (hBitmap != IntPtr.Zero)
                {
                    SelectObject(memDc, oldBitmap);
                    DeleteObject(hBitmap);
                }
                DeleteDC(memDc);
                ReleaseDC(IntPtr.Zero, screenDc);
            }
        }

        private bool HitPinButton(Point clientPoint)
        {
            if (_pinned)
                return false;

            var pin = new Rectangle(OverlayWidth - PinButtonRight - PinButtonSize, PinButtonTop, PinButtonSize, PinButtonSize);
            return pin.Contains(clientPoint);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (_pinned || e.Button != MouseButtons.Left)
                return;

            if (HitPinButton(e.Location))
            {
                SetPinned(true);
                return;
            }

            _dragging = true;
            _dragCursorStart = Cursor.Position;
            _dragWindowStart = Location;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            bool overPin = HitPinButton(e.Location);
            if (overPin != _pinHovered)
            {
                _pinHovered = overPin;
                Cursor = overPin ? Cursors.Hand : Cursors.SizeAll;
                Render();
            }

            if (!_dragging)
                return;

            Point now = Cursor.Position;
            int newX = _dragWindowStart.X + (now.X - _dragCursorStart.X);
            int newY = _dragWindowStart.Y + (now.Y - _dragCursorStart.Y);
            Location = ClampToVirtualScreen(new Point(newX, newY));
            Render();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!_dragging)
                return;

            _dragging = false;
            EventHandler h = OverlayChanged;
            if (h != null) h(this, EventArgs.Empty);
        }

        private static Point ClampToVirtualScreen(Point p)
        {
            Rectangle bounds = SystemInformation.VirtualScreen;
            int minX = bounds.Left - OverlayWidth + 60;
            int minY = bounds.Top;
            int maxX = bounds.Right - 60;
            int maxY = bounds.Bottom - 24;

            if (p.X < minX) p.X = minX;
            if (p.Y < minY) p.Y = minY;
            if (p.X > maxX) p.X = maxX;
            if (p.Y > maxY) p.Y = maxY;
            return p;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _fontFps.Dispose();
                _fontUnit.Dispose();
                _fontTarget.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
