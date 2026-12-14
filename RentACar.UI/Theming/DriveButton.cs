using System.Drawing.Drawing2D;
using DevExpress.Utils.Svg;

namespace RentACar.UI.Theming
{
    public enum DriveButtonStyle
    {
        Primary,
        Secondary,
        Ghost
    }

    /// <summary>
    /// Anti-aliased, flicker-free rounded button with 60fps smooth hover/press color & glow animation.
    /// Eliminates Win32 Region corner-line artifacts completely.
    /// </summary>
    public class DriveButton : Control
    {
        private DriveButtonStyle _style = DriveButtonStyle.Secondary;
        private int _cornerRadius = 10;
        private SvgImage? _svgIcon;
        private float _hoverT;
        private float _pressT;
        private float _sheenT;
        private bool _isHovered;
        private bool _isPressed;
        private bool _loopActive;

        public DriveButtonStyle ButtonStyle
        {
            get => _style;
            set { _style = value; Invalidate(); }
        }

        public int CornerRadius
        {
            get => _cornerRadius;
            set { _cornerRadius = Math.Max(4, value); Invalidate(); }
        }

        public SvgImage? SvgIcon
        {
            get => _svgIcon;
            set { _svgIcon = value; Invalidate(); }
        }

        public DriveButton()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            Size = new Size(120, 36);
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;

            DriveNovaTheme.ThemeChanged += OnThemeChanged;
        }

        public void FitWidth(int minWidth = 96, int extraPad = 44)
        {
            var flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            var sz = TextRenderer.MeasureText(Text, Font, new Size(600, Math.Max(32, Height)), flags);
            int iconW = _svgIcon != null ? 24 : 0;
            Width = Math.Max(minWidth, sz.Width + iconW + extraPad);
        }

        private void EnsureLoop()
        {
            if (_loopActive) return;
            _loopActive = true;
            MotionHelper.RunLoop(this, dt =>
            {
                float targetHover = _isHovered ? 1f : 0f;
                float targetPress = _isPressed ? 1f : 0f;
                bool changed = false;

                if (Math.Abs(_hoverT - targetHover) > 0.004f)
                {
                    _hoverT = MotionHelper.SmoothLerp(_hoverT, targetHover, 18f, dt);
                    changed = true;
                }
                else _hoverT = targetHover;

                if (Math.Abs(_pressT - targetPress) > 0.004f)
                {
                    _pressT = MotionHelper.SmoothLerp(_pressT, targetPress, 28f, dt);
                    changed = true;
                }
                else _pressT = targetPress;

                if (_style == DriveButtonStyle.Primary && _isHovered && _sheenT < 1.35f)
                {
                    _sheenT += dt * 2.4f;
                    changed = true;
                }
                else if (!_isHovered && _sheenT > 0f)
                {
                    _sheenT = 0f;
                }

                if (changed) Invalidate();
                else _loopActive = false;
                return _loopActive;
            });
        }

        private void OnThemeChanged(object? sender, EventArgs e) => Invalidate();

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovered = true;
            EnsureLoop();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovered = false;
            _isPressed = false;
            EnsureLoop();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _isPressed = true;
                EnsureLoop();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isPressed = false;
            EnsureLoop();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            var pal = DriveNovaTheme.Palette;
            int inset = _pressT > 0.5f ? 2 : 1;
            var rect = new Rectangle(inset, inset, Width - inset * 2 - 1, Height - inset * 2 - 1);
            if (rect.Width <= 4 || rect.Height <= 4) return;

            int radius = Math.Min(_cornerRadius, rect.Height / 2);
            using var path = DriveNovaTheme.CreateRoundedRect(rect, radius);

            Color bg, fg, border;
            if (_style == DriveButtonStyle.Primary)
            {
                bg = Lerp(pal.Accent, pal.AccentHover, _hoverT);
                if (_pressT > 0.01f) bg = Lerp(bg, pal.PrimaryDeep, _pressT * 0.25f);
                fg = pal.AccentText;
                border = Lerp(pal.Accent, Color.FromArgb(255, 255, 255), _hoverT * 0.35f);
            }
            else if (_style == DriveButtonStyle.Secondary)
            {
                Color baseBg = DriveNovaTheme.SurfaceColor;
                Color hoverBg = DriveNovaTheme.IsDark ? Color.FromArgb(36, 40, 54) : Color.FromArgb(240, 241, 248);
                bg = Lerp(baseBg, hoverBg, _hoverT);
                fg = DriveNovaTheme.TextColor;
                border = Lerp(DriveNovaTheme.BorderColor, pal.PrimaryHover, _hoverT);
            }
            else // Ghost
            {
                Color baseBg = Color.FromArgb(35, 255, 255, 255);
                Color hoverBg = pal.Primary;
                bg = Lerp(baseBg, hoverBg, _hoverT);
                fg = Color.White;
                border = Lerp(Color.FromArgb(80, 255, 255, 255), pal.PrimaryHover, _hoverT);
            }

            if (!Enabled)
            {
                bg = Color.FromArgb(120, bg);
                fg = Color.FromArgb(140, fg);
            }

            // Subtle hover glow ring for Primary
            if (_style == DriveButtonStyle.Primary && _hoverT > 0.05f)
            {
                using var glowPen = new Pen(Color.FromArgb((int)(95 * _hoverT), pal.AccentHover), 2.5f);
                g.DrawPath(glowPen, path);
            }

            using (var fill = new SolidBrush(bg))
                g.FillPath(fill, path);

            // Subtle top specular highlight + animated hover sheen sweep on Primary
            if (_style == DriveButtonStyle.Primary)
            {
                var topRect = new Rectangle(rect.X, rect.Y, rect.Width, rect.Height / 2);
                using var shine = new LinearGradientBrush(topRect, Color.FromArgb(40, 255, 255, 255), Color.Transparent, 90f);
                g.SetClip(path);
                g.FillRectangle(shine, topRect);

                if (_sheenT > 0.01f && _sheenT < 1.30f)
                {
                    float sx = rect.X - 60f + (rect.Width + 120f) * _sheenT;
                    using var sheen = new LinearGradientBrush(
                        new RectangleF(sx, rect.Y, 64f, rect.Height),
                        Color.Transparent,
                        Color.FromArgb(75, 255, 255, 255),
                        20f);
                    sheen.SetBlendTriangularShape(0.5f);
                    g.FillRectangle(sheen, sx, rect.Y, 64f, rect.Height);
                }
                g.ResetClip();
            }

            using (var pen = new Pen(border, _style == DriveButtonStyle.Secondary ? 1.25f : 1f))
                g.DrawPath(pen, path);

            // Icon + centered text (never swallows '&')
            var textFlags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;
            var textSize = TextRenderer.MeasureText(g, Text, Font, rect.Size, textFlags);

            int iconW = _svgIcon != null ? 16 : 0;
            int gap = (_svgIcon != null && !string.IsNullOrEmpty(Text)) ? 7 : 0;
            int totalW = iconW + gap + textSize.Width;
            int startX = rect.X + Math.Max(8, (rect.Width - totalW) / 2);

            if (_svgIcon != null)
            {
                var bmp = DriveNovaTheme.RenderSvgCached(_svgIcon, 16);
                if (bmp != null) g.DrawImage(bmp, startX, rect.Y + (rect.Height - 16) / 2, 16, 16);
                startX += 16 + gap;
            }

            var textRect = new Rectangle(startX, rect.Y, rect.Right - startX - 4, rect.Height);
            TextRenderer.DrawText(g, Text, Font, textRect, fg, textFlags);
        }

        private static Color Lerp(Color a, Color b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return Color.FromArgb(
                (int)(a.A + (b.A - a.A) * t),
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                DriveNovaTheme.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }
    }
}
