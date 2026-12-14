using Microsoft.Extensions.Configuration;
using RentACar.AI.Services;
using RentACar.Business.Services;
using RentACar.UI.Forms;
using RentACar.UI.Localization;
using RentACar.UI.Theming;

namespace RentACar.UI
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();
            DriveNovaTheme.Initialize();

            Application.ThreadException += (_, e) =>
            {
                DevExpress.XtraEditors.XtraMessageBox.Show(
                    LanguageManager.Instance.FormatException(e.Exception),
                    LanguageManager.Instance.Get("AppTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            };

            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddJsonFile("appsettings.example.json", optional: true)
                .Build();

            var connStr = config.GetConnectionString("DefaultConnection")
                ?? "Server=(localdb)\\MSSQLLocalDB;Database=RentACarDb;Trusted_Connection=True;TrustServerCertificate=True;";

            if (args.Contains("--seed-only"))
            {
                DatabaseBootstrapper.InitializeAsync(connStr).GetAwaiter().GetResult();
                return;
            }

            using (var splash = new SplashForm())
            {
                splash.Show();
                Application.DoEvents();
                try
                {
                    DatabaseBootstrapper.InitializeAsync(connStr).GetAwaiter().GetResult();
                }
                catch (Exception ex)
                {
                    splash.Close();
                    MessageBox.Show(
                        $"Database initialization failed:\n{ex.Message}",
                        "DriveNova",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    return;
                }
                splash.CloseSmoothlyAsync().GetAwaiter().GetResult();
            }

            var services = new AppServices(connStr);
            string geminiKey = Environment.GetEnvironmentVariable("GEMINI_API_KEY")
                               ?? config["AI:GeminiApiKey"]
                               ?? string.Empty;
            var aiService = new CompositeAiService(
                geminiKey,
                config["AI:GeminiModel"] ?? "gemini-2.5-flash",
                config["AI:OllamaUrl"] ?? "http://localhost:11434",
                config["AI:OllamaModel"] ?? "llama3.2");

            using var login = new LoginForm(services.CreateAuthService());
            if (login.ShowDialog() != DialogResult.OK || login.AuthenticatedUser == null)
                return;

            try
            {
                Application.Run(new MainForm(services, aiService, login.AuthenticatedUser));
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Startup error:\n{ex.Message}",
                    "DriveNova",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }
    }
}
