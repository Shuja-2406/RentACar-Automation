using System.Globalization;
using DevExpress.XtraGrid.Views.Grid;

namespace RentACar.UI.Localization
{
    public enum CurrencyCode
    {
        TRY,
        USD
    }

    /// <summary>
    /// Live application-wide currency switcher (default: Turkish Lira ₺, toggleable to US Dollar $).
    /// All database values are stored in TRY and converted/formatted dynamically on the fly.
    /// </summary>
    public sealed class AppCurrency
    {
        public static AppCurrency Instance { get; } = new();

        public const decimal UsdToTryRate = 35.0m;

        public CurrencyCode Current { get; private set; } = CurrencyCode.TRY;
        public bool IsUsd => Current == CurrencyCode.USD;
        public string Symbol => IsUsd ? "$" : "₺";
        public string Code => IsUsd ? "USD" : "TRY";

        public event EventHandler? CurrencyChanged;

        private AppCurrency() { }

        public void SetCurrency(CurrencyCode code)
        {
            if (Current == code) return;
            Current = code;
            CurrencyChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ToggleCurrency() => SetCurrency(IsUsd ? CurrencyCode.TRY : CurrencyCode.USD);

        public decimal ConvertFromTry(decimal tryAmount)
        {
            return IsUsd ? Math.Round(tryAmount / UsdToTryRate, 2) : tryAmount;
        }

        public string Format(decimal tryAmount, bool showDecimals = false)
        {
            decimal val = ConvertFromTry(tryAmount);
            string fmt = showDecimals ? "#,##0.00" : "#,##0";
            return $"{Symbol}{val.ToString(fmt, CultureInfo.InvariantCulture)}";
        }

        public string FormatPerDay(decimal tryAmount, string perDaySuffix)
        {
            return $"{Format(tryAmount)} {perDaySuffix}";
        }

        /// <summary>
        /// Attaches live TRY/USD formatting to the specified numeric columns of a DevExpress GridView.
        /// Automatically refreshes when the user switches currency and cleans up on control disposal.
        /// </summary>
        public void AttachGridCurrency(GridView view, params string[] fieldNames)
        {
            var set = new HashSet<string>(fieldNames, StringComparer.OrdinalIgnoreCase);

            view.CustomColumnDisplayText += (_, e) =>
            {
                if (e.Column != null && set.Contains(e.Column.FieldName) && e.Value != null)
                {
                    if (decimal.TryParse(Convert.ToString(e.Value, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal amt))
                    {
                        e.DisplayText = Format(amt);
                    }
                }
            };

            void OnCurrencyChanged(object? s, EventArgs ev)
            {
                if (view.GridControl != null && !view.GridControl.IsDisposed)
                    view.RefreshData();
            }

            CurrencyChanged += OnCurrencyChanged;
            if (view.GridControl != null)
            {
                view.GridControl.Disposed += (_, _) => CurrencyChanged -= OnCurrencyChanged;
            }
        }
    }
}
