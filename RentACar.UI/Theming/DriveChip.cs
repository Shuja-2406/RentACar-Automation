using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;
using DevExpress.Utils.Svg;

namespace RentACar.UI.Theming
{
    /// <summary>
    /// Anti-aliased pill chip / toggle button with 60fps smooth hover, press, and active-state animations.
    /// Supports radio-group behavior (GroupIndex > 0) and independent toggle behavior (GroupIndex == 0).
    /// </summary>
    public class DriveChip : Control
    {
        private bool _checked;
        private int _groupIndex;
        private SvgImage? _svgIcon;
        private float _hoverT;
        private float _activeT;
        private float _pressT;
        private bool _isHovered;
        private bool _isPressed;
        private bool _loopActive;

        public event EventHandler? CheckedChanged;

        public int GroupIndex
        {
            get => _groupIndex;
            set => _groupIndex = value;
        }

        public SvgImage? SvgIcon
        {
            get => _svgIcon;
            set { _svgIcon = value; RecalcWidth(); Invalidate(); }
        }

        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked == value) return;
                _checked = value;
                if (_checked && _groupIndex > 0 && Parent != null)
                {
                    foreach (Control sibling in Parent.Controls)
                    {
                        if (sibling is DriveChip other && other != this && other.GroupIndex == _groupIndex && other.Checked)
                            other.Checked = false;
                    }
                }
                EnsureLoop();
                CheckedChanged?.Invoke(this, EventArgs.Empty);
                Invalidate();
            }
        }

        [AllowNull]
        public override string Text
        {
            get => base.Text ?? string.Empty;
            set
            {
                base.Text = value ?? string.Empty;
                RecalcWidth();
                Invalidate();
            }
        }

        public DriveChip()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            Height = 32;
            Margin = new Padding(0, 0, 8, 0);
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;

            DriveNovaTheme.ThemeChanged += OnThemeChanged;
        }

        private void EnsureLoop()
        {
            if (_loopActive) return;
            _loopActive = true;
            MotionHelper.RunLoop(this, dt =>
            {
                float tHover = _isHovered ? 1f : 0f;
                float tActive = _checked ? 1f : 0f;
                float tPress = _isPressed ? 1f : 0f;
                bool changed = false;

                if (Math.Abs(_hoverT - tHover) > 0.004f) { _hoverT = MotionHelper.SmoothLerp(_hoverT, tHover, 20f, dt); changed = true; }
                else _hoverT = tHover;

                if (Math.Abs(_activeT - tActive) > 0.004f) { _activeT = MotionHelper.SmoothLerp(_activeT, tActive, 18f, dt); changed = true; }
                else _activeT = tActive;

                if (Math.Abs(_pressT - tPress) > 0.004f) { _pressT = MotionHelper.SmoothLerp(_pressT, tPress, 28f, dt); changed = true; }
                else _pressT = tPress;

                if (changed) Invalidate();
                else _loopActive = false;
                return _loopActive;
            });
        }

        private void OnThemeChanged(object? sender, EventArgs e) => Invalidate();

        public void RecalcWidth()
        {
            var flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix;
            var sz = TextRenderer.MeasureText(Text, Font, new Size(450, Math.Max(28, Height)), flags);
            int iconPart = _svgIcon != null ? 22 : 0;
            Width = Math.Max(68, sz.Width + iconPart + 34);
        }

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
            if (_isPressed && e.Button == MouseButtons.Left)
            {
                _isPressed = false;
                if (ClientRectangle.Contains(e.Location))
                {
                    if (_groupIndex > 0)
                        Checked = true;
                    else
                        Checked = !Checked;
                }
                EnsureLoop();
            }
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

            int radius = rect.Height / 2;
            using var path = DriveNovaTheme.CreateRoundedRect(rect, radius);

            Color idleBg = DriveNovaTheme.SurfaceColor;
            Color hoverBg = DriveNovaTheme.IsDark ? Color.FromArgb(34, 38, 52) : Color.FromArgb(236, 238, 246);
            Color activeBg = pal.Primary;
            Color activeHoverBg = pal.PrimaryHover;

            Color bgIdleToHover = Lerp(idleBg, hoverBg, _hoverT);
            Color bgActiveToHover = Lerp(activeBg, activeHoverBg, _hoverT);
            Color bg = Lerp(bgIdleToHover, bgActiveToHover, _activeT);

            Color fg = Lerp(DriveNovaTheme.MutedTextColor, DriveNovaTheme.TextColor, _hoverT);
            fg = Lerp(fg, Color.White, _activeT);

            Color border = Lerp(DriveNovaTheme.BorderColor, pal.PrimaryHover, Math.Max(_hoverT * 0.85f, _activeT));

            // Soft crimson outer halo when active or hovered
            float glowStrength = Math.Max(_activeT * 0.55f, _hoverT * 0.35f);
            if (glowStrength > 0.05f)
            {
                using var glowPen = new Pen(Color.FromArgb((int)(105 * glowStrength), pal.PrimaryHover), 2.2f);
                g.DrawPath(glowPen, path);
            }

            using (var fill = new SolidBrush(bg))
                g.FillPath(fill, path);

            if (_activeT > 0.05f)
            {
                var topRect = new Rectangle(rect.X, rect.Y, rect.Width, rect.Height / 2);
                using var shine = new LinearGradientBrush(topRect, Color.FromArgb((int)(34 * _activeT), 255, 255, 255), Color.Transparent, 90f);
                g.SetClip(path);
                g.FillRectangle(shine, topRect);
                g.ResetClip();
            }

            using (var pen = new Pen(border, 1.2f))
                g.DrawPath(pen, path);

            var flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter;
            var textSize = TextRenderer.MeasureText(g, Text, Font, rect.Size, flags);
            int iconW = _svgIcon != null ? 15 : 0;
            int gap = (_svgIcon != null && !string.IsNullOrEmpty(Text)) ? 6 : 0;
            int totalW = iconW + gap + textSize.Width;
            int startX = rect.X + Math.Max(10, (rect.Width - totalW) / 2);

            if (_svgIcon != null)
            {
                var bmp = DriveNovaTheme.RenderSvgCached(_svgIcon, 15);
                if (bmp != null) g.DrawImage(bmp, startX, rect.Y + (rect.Height - 15) / 2, 15, 15);
                startX += 15 + gap;
            }

            var textRect = new Rectangle(startX, rect.Y, rect.Right - startX - 4, rect.Height);
            TextRenderer.DrawText(g, Text, Font, textRect, fg, flags);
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
