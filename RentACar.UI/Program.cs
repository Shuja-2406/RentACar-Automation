using Microsoft.Extensions.Configuration;
using RentACar.Business.Services;

namespace RentACar.UI
{
    internal static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            ApplicationConfiguration.Initialize();

            var config = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                .AddJsonFile("appsettings.example.json", optional: true)
                .Build();

            var connStr = config.GetConnectionString("DefaultConnection")
                ?? "Server=(localdb)\\MSSQLLocalDB;Database=RentACarDb;Trusted_Connection=True;TrustServerCertificate=True;";

            try
            {
                DatabaseBootstrapper.InitializeAsync(connStr).GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Database initialization failed:\n{ex.Message}",
                    "DriveNova Rent a Car",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            if (args.Contains("--seed-only"))
                return;

            Application.Run(new Form1());
        }
    }
}
