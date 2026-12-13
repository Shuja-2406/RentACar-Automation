using System.Collections.Concurrent;
using System.Drawing.Drawing2D;
using System.IO;
using DevExpress.Images;
using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;

namespace RentACar.UI.Theming
{
    public enum ThemePreset
    {
        CarbonRoyalRed,
        RoyalPurpleGold,
        MidnightBlueAmber,
        EmeraldYellow
    }

    public sealed record ThemePalette(
        ThemePreset Preset,
        string ResourceKey,
        Color Primary,
        Color PrimaryDeep,
        Color PrimaryHover,
        Color Accent,
        Color AccentHover,
        Color AccentText,
        Color DarkCanvas,
        Color DarkSurface,
        Color LightCanvas,
        Color LightSurface,
        bool UseCarbonWeave);

    public static class DriveNovaTheme
    {
        public static readonly Color StatusAvailable = Color.FromArgb(16, 185, 129);   // Emerald green
        public static readonly Color StatusRented = Color.FromArgb(59, 130, 246);      // Electric blue
        public static readonly Color StatusReserved = Color.FromArgb(245, 158, 11);    // Warm amber
        public static readonly Color StatusMaintenance = Color.FromArgb(249, 115, 22); // Orange
        public static readonly Color StatusOverdue = Color.FromArgb(225, 29, 72);      // Royal crimson

        public static Color PrimaryPurple => Palette.Primary;
        public static Color DeepPurple => Palette.PrimaryDeep;
        public static Color AccentGold => Palette.Accent;

        private static readonly Dictionary<ThemePreset, ThemePalette> Presets = new()
        {
            [ThemePreset.CarbonRoyalRed] = new(
                ThemePreset.CarbonRoyalRed, "Theme_CarbonRed",
                Primary: Color.FromArgb(200, 16, 46),       // #C8102E Royal Red
                PrimaryDeep: Color.FromArgb(13, 14, 18),    // #0D0E12 Carbon Fibre Black
                PrimaryHover: Color.FromArgb(225, 29, 72),  // #E11D48 Bright Crimson
                Accent: Color.FromArgb(200, 16, 46),        // #C8102E Royal Red CTA
                AccentHover: Color.FromArgb(235, 30, 66),   // #EB1E42 Hover Glow
                AccentText: Color.White,
                DarkCanvas: Color.FromArgb(11, 12, 16),     // #0B0C10 Obsidian Carbon
                DarkSurface: Color.FromArgb(22, 24, 33),    // #161821 Carbon Card
                LightCanvas: Color.FromArgb(244, 244, 247),
                LightSurface: Color.White,
                UseCarbonWeave: true),
            [ThemePreset.RoyalPurpleGold] = new(
                ThemePreset.RoyalPurpleGold, "Theme_Royal",
                Primary: Color.FromArgb(74, 20, 140),
                PrimaryDeep: Color.FromArgb(30, 10, 58),
                PrimaryHover: Color.FromArgb(109, 40, 217),
                Accent: Color.FromArgb(255, 196, 0),
                AccentHover: Color.FromArgb(255, 212, 56),
                AccentText: Color.FromArgb(30, 10, 58),
                DarkCanvas: Color.FromArgb(16, 9, 28),
                DarkSurface: Color.FromArgb(29, 18, 48),
                LightCanvas: Color.FromArgb(245, 243, 250),
                LightSurface: Color.White,
                UseCarbonWeave: false),
            [ThemePreset.MidnightBlueAmber] = new(
                ThemePreset.MidnightBlueAmber, "Theme_Midnight",
                Primary: Color.FromArgb(0, 82, 204),
                PrimaryDeep: Color.FromArgb(12, 18, 34),
                PrimaryHover: Color.FromArgb(37, 99, 235),
                Accent: Color.FromArgb(255, 183, 0),
                AccentHover: Color.FromArgb(255, 202, 52),
                AccentText: Color.FromArgb(12, 18, 34),
                DarkCanvas: Color.FromArgb(10, 15, 28),
                DarkSurface: Color.FromArgb(20, 30, 52),
                LightCanvas: Color.FromArgb(241, 245, 249),
                LightSurface: Color.White,
                UseCarbonWeave: false),
            [ThemePreset.EmeraldYellow] = new(
                ThemePreset.EmeraldYellow, "Theme_Emerald",
                Primary: Color.FromArgb(0, 142, 74),
                PrimaryDeep: Color.FromArgb(8, 36, 24),
                PrimaryHover: Color.FromArgb(16, 175, 96),
                Accent: Color.FromArgb(255, 210, 0),
                AccentHover: Color.FromArgb(255, 224, 60),
                AccentText: Color.FromArgb(8, 36, 24),
                DarkCanvas: Color.FromArgb(9, 20, 15),
                DarkSurface: Color.FromArgb(17, 36, 27),
                LightCanvas: Color.FromArgb(242, 248, 245),
                LightSurface: Color.White,
                UseCarbonWeave: false)
        };

        private static readonly ConcurrentDictionary<string, Image?> ImageCache = new(StringComparer.OrdinalIgnoreCase);
        private static readonly ConcurrentDictionary<(SvgImage, int), Image> SvgBitmapCache = new();
        private static Bitmap? _carbonTile;

        public static ThemePreset CurrentPreset { get; private set; } = ThemePreset.CarbonRoyalRed;
        public static bool IsDark { get; private set; } = true;
        public static ThemePalette Palette => Presets[CurrentPreset];

        public static Color CanvasColor => IsDark ? Palette.DarkCanvas : Palette.LightCanvas;
        public static Color SurfaceColor => IsDark ? Palette.DarkSurface : Palette.LightSurface;
        public static Color ElevatedColor => IsDark ? Color.FromArgb(30, 33, 44) : Color.FromArgb(248, 248, 252);
        public static Color TextColor => IsDark ? Color.FromArgb(248, 250, 252) : Color.FromArgb(20, 22, 32);
        public static Color MutedTextColor => IsDark ? Color.FromArgb(152, 162, 182) : Color.FromArgb(93, 104, 110);
        public static Color BorderColor => IsDark ? Color.FromArgb(44, 48, 64) : Color.FromArgb(224, 226, 234);

        public static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        public static event EventHandler? ThemeChanged;

        public static void Initialize()
        {
            WindowsFormsSettings.ForceDirectXPaint();
            WindowsFormsSettings.EnableFormSkins();
            WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);
            Apply(ThemePreset.CarbonRoyalRed, dark: true);
        }

        public static void Apply(ThemePreset preset, bool dark)
        {
            CurrentPreset = preset;
            IsDark = dark;

            UserLookAndFeel.Default.SetSkinStyle(
                SkinStyle.WXI,
                dark ? SkinSvgPalette.WXI.Darkness : SkinSvgPalette.WXI.Calmness);

            ApplyPaletteOverrides(Presets[preset]);
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }

        public static void SetPreset(ThemePreset preset) => Apply(preset, IsDark);
        public static void ToggleDark() => Apply(CurrentPreset, !IsDark);
        public static void Toggle() => ToggleDark();

        private static void ApplyPaletteOverrides(ThemePalette pal)
        {
            try
            {
                var skin = CommonSkins.GetSkin(UserLookAndFeel.Default);
                foreach (var key in skin.SvgPalettes.Keys.OfType<SvgPaletteKey>().ToList())
                {
                    if (skin.SvgPalettes[key] is SvgPalette svgPal)
                    {
                        SetSvgColor(svgPal, "Primary Background 0", pal.Primary);
                        SetSvgColor(svgPal, "Primary Background -100", pal.PrimaryHover);
                        SetSvgColor(svgPal, "Primary Background -200", pal.PrimaryDeep);
                        SetSvgColor(svgPal, "Primary Background 100", ControlPaint.Light(pal.Primary, 0.55f));
                        SetSvgColor(svgPal, "Secondary Background 0", pal.Primary);
                        SetSvgColor(svgPal, "Secondary Background -100", pal.PrimaryHover);
                        SetSvgColor(svgPal, "Secondary Background -200", pal.PrimaryDeep);
                    }
                }
                LookAndFeelHelper.ForceDefaultLookAndFeelChanged();
            }
            catch
            {
                // Best-effort skin palette sync
            }
        }

        private static void SetSvgColor(SvgPalette palette, string name, Color color)
        {
            var existing = palette.Colors.FirstOrDefault(c => c.Name == name);
            if (existing != null)
                existing.Value = color;
        }

        /// <summary>
        /// Paints a subtle motorsport diagonal carbon-fibre weave background when the active theme uses carbon weave.
        /// </summary>
        public static void PaintCarbonSurface(Graphics g, Rectangle rect, bool addCrimsonEdgeGlow = false)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;

            var pal = Palette;
            if (pal.UseCarbonWeave)
            {
                using var tb = new TextureBrush(GetCarbonTile(), WrapMode.Tile);
                g.FillRectangle(tb, rect);
            }
            else
            {
                using var grad = new LinearGradientBrush(rect, pal.PrimaryDeep, pal.Primary, 135f);
                g.FillRectangle(grad, rect);
            }

            if (addCrimsonEdgeGlow)
            {
                using var glow = new LinearGradientBrush(
                    new Rectangle(rect.X, rect.Bottom - 4, rect.Width, 4),
                    pal.Primary,
                    Color.FromArgb(40, pal.PrimaryHover),
                    0f);
                g.FillRectangle(glow, rect.X, rect.Bottom - 3, rect.Width, 3);
            }
        }

        private static Bitmap GetCarbonTile()
        {
            if (_carbonTile != null) return _carbonTile;
            var bmp = new Bitmap(12, 12);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(14, 15, 20));
                using var darkCell = new SolidBrush(Color.FromArgb(22, 24, 32));
                using var hiCell = new SolidBrush(Color.FromArgb(30, 33, 44));
                g.FillRectangle(darkCell, 0, 0, 6, 6);
                g.FillRectangle(hiCell, 0, 0, 6, 2);
                g.FillRectangle(darkCell, 6, 6, 6, 6);
                g.FillRectangle(hiCell, 6, 6, 6, 2);
            }
            _carbonTile = bmp;
            return bmp;
        }

        public static void StyleGoldPrimaryButton(SimpleButton btn)
        {
            var pal = Palette;
            btn.Appearance.BackColor = pal.Accent;
            btn.Appearance.ForeColor = pal.AccentText;
            btn.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseFont = true;
            btn.AppearanceHovered.BackColor = pal.AccentHover;
            btn.AppearanceHovered.ForeColor = pal.AccentText;
            btn.AppearanceHovered.Options.UseBackColor = true;
            btn.AppearanceHovered.Options.UseForeColor = true;
            btn.LookAndFeel.UseDefaultLookAndFeel = false;
            btn.LookAndFeel.Style = LookAndFeelStyle.Flat;
            btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        }

        public static void StyleSecondaryButton(SimpleButton btn)
        {
            var pal = Palette;
            btn.Appearance.BackColor = SurfaceColor;
            btn.Appearance.ForeColor = IsDark ? Color.FromArgb(238, 240, 246) : pal.Primary;
            btn.Appearance.BorderColor = IsDark ? Color.FromArgb(62, 67, 86) : pal.Primary;
            btn.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseBorderColor = true;
            btn.Appearance.Options.UseFont = true;
            btn.AppearanceHovered.BackColor = IsDark ? Color.FromArgb(36, 40, 54) : Color.FromArgb(244, 244, 248);
            btn.AppearanceHovered.BorderColor = pal.Primary;
            btn.AppearanceHovered.Options.UseBackColor = true;
            btn.AppearanceHovered.Options.UseBorderColor = true;
            btn.LookAndFeel.UseDefaultLookAndFeel = false;
            btn.LookAndFeel.Style = LookAndFeelStyle.Flat;
            btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        }

        public static void StylePillChip(CheckButton chip)
        {
            var pal = Palette;
            bool on = chip.Checked;
            chip.LookAndFeel.UseDefaultLookAndFeel = false;
            chip.LookAndFeel.Style = LookAndFeelStyle.Flat;
            chip.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
            chip.Appearance.BackColor = on ? pal.Primary : SurfaceColor;
            chip.Appearance.ForeColor = on ? Color.White : TextColor;
            chip.Appearance.BorderColor = on ? pal.Primary : BorderColor;
            chip.Appearance.Font = new Font("Segoe UI", 9f, on ? FontStyle.Bold : FontStyle.Regular);
            chip.Appearance.Options.UseBackColor = true;
            chip.Appearance.Options.UseForeColor = true;
            chip.Appearance.Options.UseBorderColor = true;
            chip.Appearance.Options.UseFont = true;
            chip.AppearanceHovered.BackColor = on ? pal.PrimaryHover : ElevatedColor;
            chip.AppearanceHovered.BorderColor = pal.Primary;
            chip.AppearanceHovered.ForeColor = on ? Color.White : TextColor;
            chip.AppearanceHovered.Options.UseBackColor = true;
            chip.AppearanceHovered.Options.UseBorderColor = true;
            chip.AppearanceHovered.Options.UseForeColor = true;
        }

        public static void ApplyRoundedRegion(Control control, int radius)
        {
            if (control.Width <= 0 || control.Height <= 0) return;
            using var path = CreateRoundedRect(new Rectangle(0, 0, control.Width, control.Height), radius);
            control.Region = new Region(path);
        }

        public static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            int d = Math.Max(2, radius * 2);
            var path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Image? LoadAssetImage(string fileName)
        {
            return ImageCache.GetOrAdd(fileName, name =>
            {
                string path = Path.Combine(AppContext.BaseDirectory, "Assets", "Images", name);
                if (!File.Exists(path)) return null;
                using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                using var img = Image.FromStream(fs);
                return new Bitmap(img);
            });
        }

        public static SvgImage? GetSvg(string uri)
        {
            try { return ImageResourceCache.Default.GetSvgImage(uri); }
            catch { return null; }
        }

        public static Image? RenderSvgCached(SvgImage? svg, int size)
        {
            if (svg == null) return null;
            return SvgBitmapCache.GetOrAdd((svg, size), key => key.Item1.Render(new Size(key.Item2, key.Item2), null));
        }
    }
}
