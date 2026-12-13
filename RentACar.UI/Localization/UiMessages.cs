using DevExpress.XtraEditors;
using RentACar.Entities.Enums;

namespace RentACar.UI.Localization
{
    public static class UiMessages
    {
        public static void ShowInfo(string message)
            => XtraMessageBox.Show(message, LanguageManager.Instance.Get("Dlg_Info"), MessageBoxButtons.OK, MessageBoxIcon.Information);

        public static void ShowError(Exception ex)
            => XtraMessageBox.Show(LanguageManager.Instance.FormatException(ex), LanguageManager.Instance.Get("Dlg_Error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static void ShowError(string message)
            => XtraMessageBox.Show(message, LanguageManager.Instance.Get("Dlg_Error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);

        public static bool ConfirmDelete(string itemName)
            => XtraMessageBox.Show(
                LanguageManager.Instance.Get("Confirm_Delete", itemName),
                LanguageManager.Instance.Get("Dlg_Confirm"),
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) == DialogResult.Yes;

        public static string Translate(this VehicleStatus s) => LanguageManager.Instance.Get($"Status_{s}");
        public static string Translate(this FuelType f) => LanguageManager.Instance.Get($"Fuel_{f}");
        public static string Translate(this TransmissionType t) => LanguageManager.Instance.Get($"Trans_{t}");
        public static string Translate(this RentalStatus r) => LanguageManager.Instance.Get($"Rental_{r}");
        public static string Translate(this UserRole role) => LanguageManager.Instance.Get($"Role_{role}");

        public static string TranslateCategory(string categoryName)
        {
            var key = $"Cat_{categoryName}";
            var val = LanguageManager.Instance.Get(key);
            return val == key ? categoryName : val;
        }
    }
}
