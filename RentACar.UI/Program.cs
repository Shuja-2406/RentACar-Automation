using System.Drawing.Imaging;
using System.IO;
using Microsoft.Extensions.Configuration;
using RentACar.AI.Services;
using RentACar.Business.Services;
using RentACar.UI.Forms;
using RentACar.UI.Localization;
using RentACar.UI.Reports;
using RentACar.UI.Theming;

namespace RentACar.UI
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.example.json", optional: true)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .Build();

            var connStr = config.GetConnectionString("DefaultConnection")
                ?? "Server=(localdb)\\MSSQLLocalDB;Database=RentACarDb;Trusted_Connection=True;TrustServerCertificate=True;";

            if (args.Contains("--seed-only"))
            {
                DatabaseBootstrapper.InitializeAsync(connStr).GetAwaiter().GetResult();
                return;
            }

            int capIdx = Array.IndexOf(args, "--capture-report-assets");
            if (capIdx >= 0 && capIdx + 1 < args.Length)
            {
                CaptureReportAssets(connStr, config, args[capIdx + 1]);
                return;
            }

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

        private static void CaptureReportAssets(string connStr, IConfiguration config, string outDir)
        {
            Directory.CreateDirectory(outDir);
            ApplicationConfiguration.Initialize();
            DriveNovaTheme.Initialize();
            DatabaseBootstrapper.InitializeAsync(connStr).GetAwaiter().GetResult();

            var services = new AppServices(connStr);

            // 1. Export real DevExpress XtraReports PDFs & PNG previews
            var rentals = services.CreateRentalService().GetAllAsync().GetAwaiter().GetResult();
            if (rentals.Count > 0)
            {
                var contract = new RentalContractReport(rentals[0]);
                contract.CreateDocument();
                contract.ExportToPdf(Path.Combine(outDir, "DriveNova_RentalContract.pdf"));
                contract.ExportToImage(Path.Combine(outDir, "report_contract.png"), ImageFormat.Png);
            }

            var summary = services.CreateDashboardService().GetSummaryAsync().GetAwaiter().GetResult();
            var vehicles = services.CreateVehicleService().GetAllAsync().GetAwaiter().GetResult();
            var monthly = new MonthlyRevenueReport(summary, vehicles);
            monthly.CreateDocument();
            monthly.ExportToPdf(Path.Combine(outDir, "DriveNova_MonthlyRevenue.pdf"));
            monthly.ExportToImage(Path.Combine(outDir, "report_monthly.png"), ImageFormat.Png);

            // 2. Capture real LoginForm screenshot
            using (var login = new LoginForm(services.CreateAuthService()))
            {
                login.Opacity = 1.0;
                login.Show();
                PumpUi(600);
                SaveControlBitmap(login, Path.Combine(outDir, "01_login.png"));
                login.Close();
            }

            // 3. Capture all 12 MainForm modules
            var user = services.CreateAuthService().LoginAsync("Shuja06", "admin123").GetAwaiter().GetResult();
            if (user == null) return;

            var aiService = new CompositeAiService(
                config["AI:GeminiApiKey"] ?? string.Empty,
                config["AI:GeminiModel"] ?? "gemini-3-flash-preview",
                config["AI:OllamaUrl"] ?? "http://localhost:11434",
                config["AI:OllamaModel"] ?? "llama3.2");

            using var main = new MainForm(services, aiService, user);
            main.Opacity = 1.0;
            main.Size = new Size(1440, 880);
            main.Show();
            PumpUi(1500);

            var pages = new (string Key, string File)[]
            {
                ("dashboard", "02_dashboard.png"),
                ("fleet", "03_fleet.png"),
                ("new_rental", "04_new_rental.png"),
                ("returns", "05_vehicle_return.png"),
                ("customers", "07_customers.png"),
                ("maintenance", "08_maintenance.png"),
                ("lookups", "09_lookups.png"),
                ("users", "10_users.png"),
                ("payments", "11_payments.png"),
                ("ai", "12_ai_assistant.png"),
                ("reports", "13_reports.png"),
                ("reservations", "06_reservations.png")
            };

            foreach (var (key, file) in pages)
            {
                main.NavigateTo(key);
                PumpUi(650);
                SaveControlBitmap(main, Path.Combine(outDir, file));
            }
            main.Close();
        }

        private static void PumpUi(int ms)
        {
            var end = DateTime.UtcNow.AddMilliseconds(ms);
            while (DateTime.UtcNow < end)
            {
                Application.DoEvents();
                Thread.Sleep(25);
            }
        }

        private static void SaveControlBitmap(Control ctrl, string path)
        {
            ctrl.Refresh();
            using var bmp = new Bitmap(ctrl.Width, ctrl.Height);
            ctrl.DrawToBitmap(bmp, new Rectangle(0, 0, ctrl.Width, ctrl.Height));
            bmp.Save(path, ImageFormat.Png);
        }
    }
}
