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
        RoyalPurpleGold,
        MidnightBlueAmber,
        EmeraldYellow,
        CrimsonChampagne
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
        Color LightSurface);

    public static class DriveNovaTheme
    {
        // Semantic status colors (consistent across all themes)
        public static readonly Color StatusAvailable = Color.FromArgb(0, 166, 81);     // #00A651 (Europcar green)
        public static readonly Color StatusRented = Color.FromArgb(0, 108, 228);       // #006CE4 (Rentalcars blue)
        public static readonly Color StatusReserved = Color.FromArgb(255, 183, 0);     // #FFB700 (Rentalcars amber)
        public static readonly Color StatusMaintenance = Color.FromArgb(249, 115, 22); // #F97316
        public static readonly Color StatusOverdue = Color.FromArgb(210, 59, 56);      // #D23B38 (Obilet red)

        // Legacy static aliases kept for compatibility
        public static Color PrimaryPurple => Palette.Primary;
        public static Color DeepPurple => Palette.PrimaryDeep;
        public static Color AccentGold => Palette.Accent;

        private static readonly Dictionary<ThemePreset, ThemePalette> Presets = new()
        {
            [ThemePreset.RoyalPurpleGold] = new(
                ThemePreset.RoyalPurpleGold, "Theme_Royal",
                Primary: Color.FromArgb(74, 20, 140),       // #4A148C
                PrimaryDeep: Color.FromArgb(46, 10, 87),    // #2E0A57
                PrimaryHover: Color.FromArgb(94, 35, 168),
                Accent: Color.FromArgb(255, 196, 0),        // #FFC400
                AccentHover: Color.FromArgb(255, 210, 48),
                AccentText: Color.FromArgb(46, 10, 87),
                DarkCanvas: Color.FromArgb(20, 10, 36),     // #140A24
                DarkSurface: Color.FromArgb(36, 21, 57),    // #241539
                LightCanvas: Color.FromArgb(245, 243, 250), // #F5F3FA
                LightSurface: Color.White),
            [ThemePreset.MidnightBlueAmber] = new(
                ThemePreset.MidnightBlueAmber, "Theme_Midnight",
                Primary: Color.FromArgb(0, 59, 149),        // #003B95
                PrimaryDeep: Color.FromArgb(15, 23, 42),    // #0F172A
                PrimaryHover: Color.FromArgb(0, 82, 204),
                Accent: Color.FromArgb(255, 183, 0),        // #FFB700
                AccentHover: Color.FromArgb(255, 200, 50),
                AccentText: Color.FromArgb(15, 23, 42),
                DarkCanvas: Color.FromArgb(11, 18, 32),
                DarkSurface: Color.FromArgb(22, 33, 56),
                LightCanvas: Color.FromArgb(241, 245, 249),
                LightSurface: Color.White),
            [ThemePreset.EmeraldYellow] = new(
                ThemePreset.EmeraldYellow, "Theme_Emerald",
                Primary: Color.FromArgb(0, 128, 64),        // #008040
                PrimaryDeep: Color.FromArgb(6, 58, 36),     // #063A24
                PrimaryHover: Color.FromArgb(0, 153, 77),
                Accent: Color.FromArgb(255, 210, 0),        // #FFD200
                AccentHover: Color.FromArgb(255, 224, 60),
                AccentText: Color.FromArgb(6, 58, 36),
                DarkCanvas: Color.FromArgb(10, 24, 18),
                DarkSurface: Color.FromArgb(18, 42, 31),
                LightCanvas: Color.FromArgb(242, 248, 245),
                LightSurface: Color.White),
            [ThemePreset.CrimsonChampagne] = new(
                ThemePreset.CrimsonChampagne, "Theme_Crimson",
                Primary: Color.FromArgb(185, 38, 43),       // #B9262B
                PrimaryDeep: Color.FromArgb(72, 14, 20),    // #480E14
                PrimaryHover: Color.FromArgb(210, 59, 56),  // #D23B38
                Accent: Color.FromArgb(245, 196, 81),       // #F5C451
                AccentHover: Color.FromArgb(250, 212, 115),
                AccentText: Color.FromArgb(72, 14, 20),
                DarkCanvas: Color.FromArgb(26, 12, 15),
                DarkSurface: Color.FromArgb(46, 21, 26),
                LightCanvas: Color.FromArgb(250, 244, 244),
                LightSurface: Color.White)
        };

        private static readonly ConcurrentDictionary<string, Image?> ImageCache = new(StringComparer.OrdinalIgnoreCase);

        public static ThemePreset CurrentPreset { get; private set; } = ThemePreset.RoyalPurpleGold;
        public static bool IsDark { get; private set; }
        public static ThemePalette Palette => Presets[CurrentPreset];

        public static Color CanvasColor => IsDark ? Palette.DarkCanvas : Palette.LightCanvas;
        public static Color SurfaceColor => IsDark ? Palette.DarkSurface : Palette.LightSurface;
        public static Color TextColor => IsDark ? Color.White : Color.FromArgb(26, 26, 46);
        public static Color MutedTextColor => IsDark ? Color.FromArgb(184, 174, 203) : Color.FromArgb(93, 104, 110);
        public static Color BorderColor => IsDark ? Color.FromArgb(66, 48, 96) : Color.FromArgb(228, 224, 236);

        public static string ToHex(Color c) => $"#{c.R:X2}{c.G:X2}{c.B:X2}";

        public static event EventHandler? ThemeChanged;

        public static void Initialize()
        {
            WindowsFormsSettings.ForceDirectXPaint();
            WindowsFormsSettings.EnableFormSkins();
            WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);
            Apply(ThemePreset.RoyalPurpleGold, dark: false);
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
                        SetSvgColor(svgPal, "Primary Background 100", ControlPaint.Light(pal.Primary, 0.75f));
                        SetSvgColor(svgPal, "Secondary Background 0", pal.Primary);
                        SetSvgColor(svgPal, "Secondary Background -100", pal.PrimaryHover);
                        SetSvgColor(svgPal, "Secondary Background -200", pal.PrimaryDeep);
                    }
                }
                LookAndFeelHelper.ForceDefaultLookAndFeelChanged();
            }
            catch
            {
                // Skin palette override is best-effort; custom controls use Palette directly
            }
        }

        private static void SetSvgColor(SvgPalette palette, string name, Color color)
        {
            var existing = palette.Colors.FirstOrDefault(c => c.Name == name);
            if (existing != null)
                existing.Value = color;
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
            btn.Appearance.ForeColor = IsDark ? Color.White : pal.Primary;
            btn.Appearance.BorderColor = pal.Primary;
            btn.Appearance.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseBorderColor = true;
            btn.Appearance.Options.UseFont = true;
            btn.LookAndFeel.UseDefaultLookAndFeel = false;
            btn.LookAndFeel.Style = LookAndFeelStyle.Flat;
            btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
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
    }
}
