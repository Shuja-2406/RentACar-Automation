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
            _dbOptions = new DbContextOptionsBuilder<AppDbContext>()
                .UseSqlServer(connectionString)
                .Options;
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
