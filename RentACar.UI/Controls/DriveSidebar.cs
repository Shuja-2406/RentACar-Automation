using System.Drawing.Drawing2D;
using DevExpress.Utils.Svg;
using RentACar.UI.Theming;

namespace RentACar.UI.Controls
{
    /// <summary>
    /// Custom Carbon-Fibre animated sidebar with always-visible DRIVENOVA brand header,
    /// smooth collapse/expand animation, 60fps hover slide, and glowing Royal Red active indicator.
    /// </summary>
    public class DriveSidebar : BufferedPanel
    {
        private readonly BufferedPanel _header;
        private readonly DriveButton _btnToggle;
        private readonly BufferedPanel _scrollHost;
        private readonly List<SidebarEntry> _entries = new();
        private readonly List<SidebarGroupHeader> _groups = new();
        private string _selectedKey = string.Empty;
        private bool _collapsed;
        private float _indicatorY = -1f;
        private float _targetIndicatorY = -1f;
        private bool _indicatorLoopActive;
        private const int ExpandedWidth = 252;
        private const int CollapsedWidth = 72;

        public event EventHandler<string>? ItemSelected;

        public DriveSidebar()
        {
            Dock = DockStyle.Left;
            Width = ExpandedWidth;

            _header = new BufferedPanel { Dock = DockStyle.Top, Height = 74 };
            _header.Paint += PaintHeader;

            _btnToggle = new DriveButton
            {
                Size = new Size(34, 34),
                CornerRadius = 9,
                ButtonStyle = DriveButtonStyle.Ghost,
                Text = "☰",
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                Location = new Point(Width - 46, 20)
            };
            _btnToggle.Click += (_, _) => ToggleCollapse();
            _header.Controls.Add(_btnToggle);

            _scrollHost = new BufferedPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                Padding = new Padding(10, 8, 10, 14)
            };
            _scrollHost.Paint += (_, e) =>
            {
                DriveNovaTheme.PaintCarbonSurface(e.Graphics, _scrollHost.ClientRectangle);
                if (_indicatorY >= 0)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using var laser = new SolidBrush(DriveNovaTheme.Palette.PrimaryHover);
                    e.Graphics.FillRectangle(laser, 3, (int)Math.Round(_indicatorY) + 9, 4, 24);
                }
            };

            Controls.Add(_scrollHost);
            Controls.Add(_header);

            DriveNovaTheme.ThemeChanged += OnThemeChanged;
        }

        private void OnThemeChanged(object? sender, EventArgs e)
        {
            _header.Invalidate();
            _scrollHost.Invalidate();
            foreach (var g in _groups) g.Invalidate();
            foreach (var item in _entries) item.Invalidate();
        }

        private void PaintHeader(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            DriveNovaTheme.PaintCarbonSurface(g, _header.ClientRectangle, addCrimsonEdgeGlow: true);

            if (!_collapsed)
            {
                using var titleFont = new Font("Bahnschrift SemiBold Condensed", 20f, FontStyle.Bold);
                using var subFont = new Font("Segoe UI", 7.5f, FontStyle.Bold);
                TextRenderer.DrawText(g, "DRIVENOVA", titleFont, new Point(16, 13), Color.White, TextFormatFlags.NoPrefix);
                TextRenderer.DrawText(g, "CARBON · ROYAL EDITION", subFont, new Point(17, 46), DriveNovaTheme.Palette.PrimaryHover, TextFormatFlags.NoPrefix);
            }
        }

        public void ToggleCollapse()
        {
            _collapsed = !_collapsed;
            int startW = Width;
            int targetW = _collapsed ? CollapsedWidth : ExpandedWidth;

            foreach (var grp in _groups) grp.Visible = !_collapsed;
            foreach (var item in _entries) item.SetCollapsed(_collapsed);
            _btnToggle.Location = new Point((_collapsed ? CollapsedWidth : ExpandedWidth) - (_collapsed ? 53 : 46), 20);

            MotionHelper.Animate(this, 180, p =>
            {
                Width = (int)Math.Round(startW + (targetW - startW) * p);
                _header.Invalidate();
            });
        }

        public SidebarGroupHeader AddGroup(string text)
        {
            var grp = new SidebarGroupHeader { Text = text };
            _groups.Add(grp);
            _scrollHost.Controls.Add(grp);
            grp.BringToFront();
            return grp;
        }

        public SidebarEntry AddItem(string key, string text, string svgUri)
        {
            var entry = new SidebarEntry(key, text, DriveNovaTheme.GetSvg(svgUri));
            entry.Click += (_, _) =>
            {
                SelectKey(key);
                ItemSelected?.Invoke(this, key);
            };
            _entries.Add(entry);
            _scrollHost.Controls.Add(entry);
            entry.BringToFront();
            return entry;
        }

        public void SelectKey(string key)
        {
            _selectedKey = key;
            SidebarEntry? active = null;
            foreach (var e in _entries)
            {
                bool match = string.Equals(e.Key, key, StringComparison.OrdinalIgnoreCase);
                e.IsSelected = match;
                if (match) active = e;
            }

            if (active != null)
            {
                _targetIndicatorY = active.Top;
                if (_indicatorY < 0) _indicatorY = _targetIndicatorY;
                else if (!_indicatorLoopActive)
                {
                    _indicatorLoopActive = true;
                    MotionHelper.RunLoop(_scrollHost, dt =>
                    {
                        if (Math.Abs(_indicatorY - _targetIndicatorY) > 0.4f)
                        {
                            _indicatorY = MotionHelper.SmoothLerp(_indicatorY, _targetIndicatorY, 18f, dt);
                            _scrollHost.Invalidate(new Rectangle(0, 0, 12, _scrollHost.Height));
                            return true;
                        }
                        _indicatorY = _targetIndicatorY;
                        _scrollHost.Invalidate(new Rectangle(0, 0, 12, _scrollHost.Height));
                        _indicatorLoopActive = false;
                        return false;
                    });
                }
            }
        }

        public string? GetText(string key)
            => _entries.FirstOrDefault(e => string.Equals(e.Key, key, StringComparison.OrdinalIgnoreCase))?.Text;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                DriveNovaTheme.ThemeChanged -= OnThemeChanged;
            base.Dispose(disposing);
        }

        public sealed class SidebarGroupHeader : Control
        {
            public SidebarGroupHeader()
            {
                Dock = DockStyle.Top;
                Height = 30;
                DoubleBuffered = true;
                SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
                BackColor = Color.Transparent;
                Font = new Font("Segoe UI", 7.8f, FontStyle.Bold);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                TextRenderer.DrawText(
                    g, Text.ToUpperInvariant(), Font,
                    new Rectangle(12, 10, Width - 16, 18),
                    Color.FromArgb(135, 145, 168),
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            }
        }

        public sealed class SidebarEntry : Control
        {
            private readonly SvgImage? _icon;
            private bool _selected;
            private bool _hovered;
            private bool _pressed;
            private bool _collapsed;
            private float _hoverT;
            private float _selectT;
            private bool _loopActive;

            public string Key { get; }

            public bool IsSelected
            {
                get => _selected;
                set
                {
                    if (_selected == value) return;
                    _selected = value;
                    EnsureLoop();
                    Invalidate();
                }
            }

            public SidebarEntry(string key, string text, SvgImage? icon)
            {
                Key = key;
                Text = text;
                _icon = icon;
                Dock = DockStyle.Top;
                Height = 42;
                Cursor = Cursors.Hand;
                DoubleBuffered = true;
                SetStyle(
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.UserPaint |
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.SupportsTransparentBackColor,
                    true);
                BackColor = Color.Transparent;
            }

            private void EnsureLoop()
            {
                if (_loopActive) return;
                _loopActive = true;
                MotionHelper.RunLoop(this, dt =>
                {
                    float tH = _hovered ? 1f : 0f;
                    float tS = _selected ? 1f : 0f;
                    bool changed = false;

                    if (Math.Abs(_hoverT - tH) > 0.004f) { _hoverT = MotionHelper.SmoothLerp(_hoverT, tH, 20f, dt); changed = true; }
                    else _hoverT = tH;

                    if (Math.Abs(_selectT - tS) > 0.004f) { _selectT = MotionHelper.SmoothLerp(_selectT, tS, 16f, dt); changed = true; }
                    else _selectT = tS;

                    if (changed) Invalidate();
                    else _loopActive = false;
                    return _loopActive;
                });
            }

            public void SetCollapsed(bool collapsed)
            {
                _collapsed = collapsed;
                Invalidate();
            }

            protected override void OnMouseEnter(EventArgs e)
            {
                base.OnMouseEnter(e);
                _hovered = true;
                EnsureLoop();
            }

            protected override void OnMouseLeave(EventArgs e)
            {
                base.OnMouseLeave(e);
                _hovered = false;
                _pressed = false;
                EnsureLoop();
            }

            protected override void OnMouseDown(MouseEventArgs e)
            {
                base.OnMouseDown(e);
                if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); }
            }

            protected override void OnMouseUp(MouseEventArgs e)
            {
                base.OnMouseUp(e);
                _pressed = false;
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

                var pal = DriveNovaTheme.Palette;
                var pillRect = new Rectangle(2, 3, Width - 5, Height - 7);
                if (pillRect.Width <= 4 || pillRect.Height <= 4) return;

                using var path = DriveNovaTheme.CreateRoundedRect(pillRect, 10);

                // Hover background
                if (_hoverT > 0.02f && _selectT < 0.99f)
                {
                    using var hb = new SolidBrush(Color.FromArgb((int)(28 * _hoverT), 255, 255, 255));
                    g.FillPath(hb, path);
                    using var hp = new Pen(Color.FromArgb((int)(85 * _hoverT), pal.PrimaryHover), 1f);
                    g.DrawPath(hp, path);
                }

                // Active Royal Red gradient pill + bright left indicator bar
                if (_selectT > 0.02f)
                {
                    int alpha = (int)(245 * _selectT);
                    using var grad = new LinearGradientBrush(
                        pillRect,
                        Color.FromArgb(alpha, pal.Primary),
                        Color.FromArgb((int)(195 * _selectT), pal.PrimaryHover),
                        0f);
                    g.FillPath(grad, path);

                    // Glowing accent pill on far left
                    int barH = (int)(20 * _selectT);
                    using var barBrush = new SolidBrush(Color.White);
                    g.FillRectangle(barBrush, pillRect.X + 3, pillRect.Y + (pillRect.Height - barH) / 2, 3, barH);
                }

                if (_pressed)
                {
                    using var pb = new SolidBrush(Color.FromArgb(25, 0, 0, 0));
                    g.FillPath(pb, path);
                }

                // Smooth 5px horizontal slide on hover!
                int slideX = _collapsed ? 0 : (int)Math.Round(5f * _hoverT);
                int iconX = _collapsed ? (Width - 18) / 2 : 16 + slideX;

                if (_icon != null)
                {
                    var bmp = DriveNovaTheme.RenderSvgCached(_icon, 18);
                    if (bmp != null) g.DrawImage(bmp, iconX, (Height - 18) / 2, 18, 18);
                }

                if (!_collapsed)
                {
                    var textColor = _selectT > 0.5f
                        ? Color.White
                        : Color.FromArgb(255, (int)(210 + 45 * _hoverT), (int)(215 + 40 * _hoverT), (int)(228 + 27 * _hoverT));
                    using var f = new Font("Segoe UI", 9.5f, _selected ? FontStyle.Bold : FontStyle.Regular);
                    var textRect = new Rectangle(44 + slideX, 0, Width - 52 - slideX, Height);
                    TextRenderer.DrawText(g, Text, f, textRect, textColor,
                        TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                }
            }

            protected override void Dispose(bool disposing)
            {
                base.Dispose(disposing);
            }
        }
    }
}
