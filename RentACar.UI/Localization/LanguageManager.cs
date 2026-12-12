using System.Globalization;
using System.Resources;
using RentACar.Business.Exceptions;

namespace RentACar.UI.Localization
{
    public interface ILocalizable
    {
        void ApplyLanguage();
    }

    public sealed class LanguageManager
    {
        private static readonly Lazy<LanguageManager> _instance = new(() => new LanguageManager());
        public static LanguageManager Instance => _instance.Value;

        private readonly ResourceManager _rm = new("RentACar.UI.Resources.Strings", typeof(LanguageManager).Assembly);

        public CultureInfo CurrentCulture { get; private set; } = new("en-US");
        public bool IsTurkish => CurrentCulture.Name.StartsWith("tr", StringComparison.OrdinalIgnoreCase);

        public event EventHandler? LanguageChanged;

        private LanguageManager() { }

        public void SetLanguage(string cultureName)
        {
            var culture = new CultureInfo(cultureName);
            CurrentCulture = culture;
            Thread.CurrentThread.CurrentUICulture = culture;
            Thread.CurrentThread.CurrentCulture = culture;
            CultureInfo.DefaultThreadCurrentUICulture = culture;
            CultureInfo.DefaultThreadCurrentCulture = culture;
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }

        public void ToggleLanguage() => SetLanguage(IsTurkish ? "en-US" : "tr-TR");

        public string Get(string key, params object[] args)
        {
            string? value = _rm.GetString(key, CurrentCulture);
            if (string.IsNullOrEmpty(value))
                return key;
            return args.Length > 0 ? string.Format(CurrentCulture, value, args) : value;
        }

        public string FormatException(Exception ex)
        {
            if (ex is AppException appEx)
                return Get(appEx.ResourceKey, appEx.Args);
            if (ex is ArgumentException argEx && argEx.Message.StartsWith("Err_"))
                return Get(argEx.Message);
            return ex.Message;
        }
    }
}
