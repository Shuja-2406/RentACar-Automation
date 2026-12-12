using Microsoft.EntityFrameworkCore;
using RentACar.DataAccess.Context;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;

namespace RentACar.DataAccess.Repositories
{
    public interface IRentalRepository : IRepository<Rental>
    {
        Task<List<Rental>> GetAllWithDetailsAsync(CancellationToken ct = default);
        Task<Rental?> GetWithDetailsAsync(int id, CancellationToken ct = default);
        Task<List<Rental>> GetActiveOrOverdueAsync(CancellationToken ct = default);
        Task<bool> HasOverlapAsync(int vehicleId, DateTime start, DateTime end, int? excludeRentalId = null, int? excludeReservationId = null, CancellationToken ct = default);
    }

    public class RentalRepository : Repository<Rental>, IRentalRepository
    {
        public RentalRepository(AppDbContext db) : base(db) { }

        public async Task<List<Rental>> GetAllWithDetailsAsync(CancellationToken ct = default)
        {
            return await _db.Rentals
                .AsNoTracking()
                .Include(r => r.Customer)
                .Include(r => r.Vehicle).ThenInclude(v => v.CarModel).ThenInclude(m => m.Brand)
                .Include(r => r.User)
                .Include(r => r.Payments)
                .OrderByDescending(r => r.PickupDate)
                .ToListAsync(ct);
        }

        public async Task<Rental?> GetWithDetailsAsync(int id, CancellationToken ct = default)
        {
            return await _db.Rentals
                .Include(r => r.Customer)
                .Include(r => r.Vehicle).ThenInclude(v => v.CarModel).ThenInclude(m => m.Brand)
                .Include(r => r.Vehicle).ThenInclude(v => v.Category)
                .Include(r => r.RentalExtras).ThenInclude(re => re.ExtraService)
                .Include(r => r.Payments)
                .Include(r => r.DamageReports)
                .FirstOrDefaultAsync(r => r.Id == id, ct);
        }

        public async Task<List<Rental>> GetActiveOrOverdueAsync(CancellationToken ct = default)
        {
            return await _db.Rentals
                .AsNoTracking()
                .Include(r => r.Customer)
                .Include(r => r.Vehicle).ThenInclude(v => v.CarModel).ThenInclude(m => m.Brand)
                .Where(r => r.Status == RentalStatus.Active || r.Status == RentalStatus.Overdue)
                .OrderBy(r => r.PlannedReturnDate)
                .ToListAsync(ct);
        }

        public async Task<bool> HasOverlapAsync(
            int vehicleId, DateTime start, DateTime end,
            int? excludeRentalId = null, int? excludeReservationId = null, CancellationToken ct = default)
        {
            bool rentalConflict = await _db.Rentals.AnyAsync(r =>
                r.VehicleId == vehicleId &&
                (excludeRentalId == null || r.Id != excludeRentalId) &&
                (r.Status == RentalStatus.Active || r.Status == RentalStatus.Overdue) &&
                r.PickupDate < end && r.PlannedReturnDate > start, ct);

            if (rentalConflict) return true;

            bool reservationConflict = await _db.Reservations.AnyAsync(res =>
                res.VehicleId == vehicleId &&
                (excludeReservationId == null || res.Id != excludeReservationId) &&
                (res.Status == ReservationStatus.Pending || res.Status == ReservationStatus.Confirmed) &&
                res.StartDate < end && res.EndDate > start, ct);

            return reservationConflict;
        }
    }
}
