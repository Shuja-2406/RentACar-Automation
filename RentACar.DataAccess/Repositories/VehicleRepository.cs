using Microsoft.EntityFrameworkCore;
using RentACar.DataAccess.Context;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;

namespace RentACar.DataAccess.Repositories
{
    public interface IVehicleRepository : IRepository<Vehicle>
    {
        Task<List<Vehicle>> GetAllWithDetailsAsync(CancellationToken ct = default);
        Task<Vehicle?> GetWithDetailsAsync(int id, CancellationToken ct = default);
        Task<List<Vehicle>> GetAvailableAsync(DateTime start, DateTime end, int? branchId = null, CancellationToken ct = default);
        Task<List<Vehicle>> GetExpiringAlertsAsync(int withinDays = 15, CancellationToken ct = default);
    }

    public class VehicleRepository : Repository<Vehicle>, IVehicleRepository
    {
        public VehicleRepository(AppDbContext db) : base(db) { }

        public async Task<List<Vehicle>> GetAllWithDetailsAsync(CancellationToken ct = default)
        {
            return await _db.Vehicles
                .AsNoTracking()
                .Include(v => v.CarModel).ThenInclude(m => m.Brand)
                .Include(v => v.Category)
                .Include(v => v.Branch)
                .OrderBy(v => v.CarModel.Brand.Name)
                .ThenBy(v => v.CarModel.Name)
                .ToListAsync(ct);
        }

        public async Task<Vehicle?> GetWithDetailsAsync(int id, CancellationToken ct = default)
        {
            return await _db.Vehicles
                .Include(v => v.CarModel).ThenInclude(m => m.Brand)
                .Include(v => v.Category)
                .Include(v => v.Branch)
                .FirstOrDefaultAsync(v => v.Id == id, ct);
        }

        public async Task<List<Vehicle>> GetAvailableAsync(DateTime start, DateTime end, int? branchId = null, CancellationToken ct = default)
        {
            var query = _db.Vehicles
                .AsNoTracking()
                .Include(v => v.CarModel).ThenInclude(m => m.Brand)
                .Include(v => v.Category)
                .Include(v => v.Branch)
                .Where(v => v.Status != VehicleStatus.Maintenance);

            if (branchId.HasValue)
                query = query.Where(v => v.BranchId == branchId.Value);

            return await query
                .Where(v => !v.Reservations.Any(r =>
                    (r.Status == ReservationStatus.Pending || r.Status == ReservationStatus.Confirmed) &&
                    r.StartDate < end && r.EndDate > start))
                .Where(v => !v.Rentals.Any(r =>
                    (r.Status == RentalStatus.Active || r.Status == RentalStatus.Overdue) &&
                    r.PickupDate < end && r.PlannedReturnDate > start))
                .OrderBy(v => v.DailyPrice)
                .ToListAsync(ct);
        }

        public async Task<List<Vehicle>> GetExpiringAlertsAsync(int withinDays = 15, CancellationToken ct = default)
        {
            var limit = DateTime.Today.AddDays(withinDays);
            return await _db.Vehicles
                .AsNoTracking()
                .Include(v => v.CarModel).ThenInclude(m => m.Brand)
                .Where(v => v.InsuranceExpiry <= limit || v.InspectionExpiry <= limit)
                .ToListAsync(ct);
        }
    }
}
