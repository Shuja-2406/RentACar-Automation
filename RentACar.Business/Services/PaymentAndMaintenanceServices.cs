using Microsoft.EntityFrameworkCore;
using RentACar.Business.Exceptions;
using RentACar.DataAccess.Context;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;

namespace RentACar.Business.Services
{
    public interface IPaymentService
    {
        Task<List<Payment>> GetAllWithDetailsAsync(CancellationToken ct = default);
    }

    public class PaymentService : IPaymentService
    {
        private readonly AppDbContext _db;
        public PaymentService(AppDbContext db) => _db = db;

        public async Task<List<Payment>> GetAllWithDetailsAsync(CancellationToken ct = default)
        {
            return await _db.Payments
                .AsNoTracking()
                .Include(p => p.Rental).ThenInclude(r => r.Customer)
                .Include(p => p.Rental).ThenInclude(r => r.Vehicle).ThenInclude(v => v.CarModel).ThenInclude(m => m.Brand)
                .OrderByDescending(p => p.Date)
                .ToListAsync(ct);
        }
    }

    public interface IMaintenanceService
    {
        Task<List<Maintenance>> GetAllWithDetailsAsync(CancellationToken ct = default);
        Task<Maintenance> StartMaintenanceAsync(int vehicleId, string type, string description, decimal cost, CancellationToken ct = default);
        Task CompleteMaintenanceAsync(int maintenanceId, CancellationToken ct = default);
    }

    public class MaintenanceService : IMaintenanceService
    {
        private readonly AppDbContext _db;
        public MaintenanceService(AppDbContext db) => _db = db;

        public async Task<List<Maintenance>> GetAllWithDetailsAsync(CancellationToken ct = default)
        {
            return await _db.Maintenances
                .AsNoTracking()
                .Include(m => m.Vehicle).ThenInclude(v => v.CarModel).ThenInclude(cm => cm.Brand)
                .OrderByDescending(m => m.StartDate)
                .ToListAsync(ct);
        }

        public async Task<Maintenance> StartMaintenanceAsync(int vehicleId, string type, string description, decimal cost, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(type))
                throw new ValidationException("Err_RequiredFields");

            var vehicle = await _db.Vehicles.FindAsync(new object[] { vehicleId }, ct)
                ?? throw new NotFoundException("Err_VehicleNotFound");

            var m = new Maintenance
            {
                VehicleId = vehicleId,
                Type = type.Trim(),
                Description = description.Trim(),
                StartDate = DateTime.Today,
                Cost = Math.Max(0, cost),
                Km = vehicle.Mileage
            };
            vehicle.Status = VehicleStatus.Maintenance;
            vehicle.UpdatedAt = DateTime.UtcNow;

            await _db.Maintenances.AddAsync(m, ct);
            await _db.SaveChangesAsync(ct);
            return m;
        }

        public async Task CompleteMaintenanceAsync(int maintenanceId, CancellationToken ct = default)
        {
            var m = await _db.Maintenances.Include(x => x.Vehicle).FirstOrDefaultAsync(x => x.Id == maintenanceId, ct)
                ?? throw new NotFoundException("Err_VehicleNotFound");

            m.EndDate = DateTime.Today;
            m.UpdatedAt = DateTime.UtcNow;
            if (m.Vehicle.Status == VehicleStatus.Maintenance)
                m.Vehicle.Status = VehicleStatus.Available;
            await _db.SaveChangesAsync(ct);
        }
    }
}
