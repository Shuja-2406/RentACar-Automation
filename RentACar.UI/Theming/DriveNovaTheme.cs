using DevExpress.LookAndFeel;
using DevExpress.Skins;
using DevExpress.XtraEditors;

namespace RentACar.UI.Theming
{
    public static class DriveNovaTheme
    {
        // DriveNova Palette (Carwiz Purple + Gold, Europcar Green, Rentalcars Blue, Obilet Red)
        public static readonly Color PrimaryPurple = Color.FromArgb(74, 20, 140);      // #4A148C
        public static readonly Color DeepPurple = Color.FromArgb(46, 10, 87);         // #2E0A57
        public static readonly Color DarkCanvas = Color.FromArgb(20, 10, 36);         // #140A24
        public static readonly Color DarkSurface = Color.FromArgb(36, 21, 57);        // #241539
        public static readonly Color LightCanvas = Color.FromArgb(245, 243, 250);     // #F5F3FA
        public static readonly Color AccentGold = Color.FromArgb(255, 196, 0);        // #FFC400
        public static readonly Color StatusAvailable = Color.FromArgb(0, 166, 81);    // #00A651
        public static readonly Color StatusRented = Color.FromArgb(0, 108, 228);      // #006CE4
        public static readonly Color StatusReserved = Color.FromArgb(255, 183, 0);    // #FFB700
        public static readonly Color StatusMaintenance = Color.FromArgb(249, 115, 22);// #F97316
        public static readonly Color StatusOverdue = Color.FromArgb(210, 59, 56);     // #D23B38

        public static bool IsDark { get; private set; }
        public static event EventHandler? ThemeChanged;

        public static void Initialize()
        {
            WindowsFormsSettings.ForceDirectXPaint();
            WindowsFormsSettings.EnableFormSkins();
            WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);
            Apply(dark: false);
        }

        public static void Apply(bool dark)
        {
            IsDark = dark;
            UserLookAndFeel.Default.SetSkinStyle(
                SkinStyle.WXI,
                dark ? SkinSvgPalette.WXI.Darkness : SkinSvgPalette.WXI.Calmness);
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }

        public static void Toggle() => Apply(!IsDark);

        public static void StyleGoldPrimaryButton(SimpleButton btn)
        {
            btn.Appearance.BackColor = AccentGold;
            btn.Appearance.ForeColor = DeepPurple;
            btn.Appearance.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
            btn.Appearance.Options.UseBackColor = true;
            btn.Appearance.Options.UseForeColor = true;
            btn.Appearance.Options.UseFont = true;
            btn.LookAndFeel.UseDefaultLookAndFeel = false;
            btn.LookAndFeel.Style = LookAndFeelStyle.Flat;
            btn.ButtonStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        }
    }
}
