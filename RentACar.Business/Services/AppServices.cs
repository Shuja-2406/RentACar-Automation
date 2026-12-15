using Microsoft.EntityFrameworkCore;
using RentACar.Business.Pricing;
using RentACar.DataAccess.Context;
using RentACar.DataAccess.Repositories;

namespace RentACar.Business.Services
{
    /// <summary>
    /// Centralizes DbContext & service creation so RentACar.UI never references DataAccess directly.
    /// </summary>
    public class AppServices
    {
        private readonly DbContextOptions<AppDbContext> _dbOptions;

        public AppServices(string connectionString)
        {
            var builder = new DbContextOptionsBuilder<AppDbContext>();
            if (IsSqlite(connectionString))
                builder.UseSqlite(ResolveSqlitePath(connectionString));
            else
                builder.UseSqlServer(connectionString);
            _dbOptions = builder.Options;
        }

        internal static bool IsSqlite(string connStr)
            => connStr.Contains(".db", StringComparison.OrdinalIgnoreCase)
               || (connStr.Contains("Data Source=", StringComparison.OrdinalIgnoreCase)
                   && !connStr.Contains("Server=", StringComparison.OrdinalIgnoreCase));

        internal static string ResolveSqlitePath(string connStr)
        {
            const string prefix = "Data Source=";
            if (connStr.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                string path = connStr[prefix.Length..].Trim().TrimEnd(';');
                if (!Path.IsPathRooted(path))
                    return $"Data Source={Path.Combine(AppContext.BaseDirectory, path)}";
            }
            return connStr;
        }

        private AppDbContext CreateDb() => new(_dbOptions);

        public IAuthService CreateAuthService() => new AuthService(CreateDb());

        public IVehicleService CreateVehicleService()
        {
            var db = CreateDb();
            return new VehicleService(new VehicleRepository(db), db);
        }

        public ICustomerService CreateCustomerService()
        {
            var db = CreateDb();
            return new CustomerService(new CustomerRepository(db), db);
        }

        public IRentalService CreateRentalService()
        {
            var db = CreateDb();
            return new RentalService(
                new RentalRepository(db),
                new VehicleRepository(db),
                db,
                new PricingStrategyFactory());
        }

        public IDashboardService CreateDashboardService() => new DashboardService(CreateDb());

        public ILookupService CreateLookupService() => new LookupService(CreateDb());

        public IReservationService CreateReservationService()
        {
            var db = CreateDb();
            return new ReservationService(db, new RentalRepository(db));
        }

        public IPaymentService CreatePaymentService() => new PaymentService(CreateDb());

        public IMaintenanceService CreateMaintenanceService() => new MaintenanceService(CreateDb());
    }
}
