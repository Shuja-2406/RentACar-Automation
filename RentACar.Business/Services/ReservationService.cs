using Microsoft.EntityFrameworkCore;
using RentACar.Business.Exceptions;
using RentACar.DataAccess.Context;
using RentACar.DataAccess.Repositories;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;

namespace RentACar.Business.Services
{
    public interface IReservationService
    {
        Task<List<Reservation>> GetAllWithDetailsAsync(CancellationToken ct = default);
        Task<Reservation> CreateAsync(int customerId, int vehicleId, int pickupBranchId, int returnBranchId, DateTime start, DateTime end, CancellationToken ct = default);
        Task RescheduleAsync(int reservationId, int vehicleId, DateTime newStart, DateTime newEnd, CancellationToken ct = default);
        Task CancelAsync(int reservationId, CancellationToken ct = default);
    }

    public class ReservationService : IReservationService
    {
        private readonly AppDbContext _db;
        private readonly IRentalRepository _rentalRepo;

        public ReservationService(AppDbContext db, IRentalRepository rentalRepo)
        {
            _db = db;
            _rentalRepo = rentalRepo;
        }

        public async Task<List<Reservation>> GetAllWithDetailsAsync(CancellationToken ct = default)
        {
            return await _db.Reservations
                .AsNoTracking()
                .Include(r => r.Customer)
                .Include(r => r.Vehicle).ThenInclude(v => v.CarModel).ThenInclude(m => m.Brand)
                .Include(r => r.PickupBranch)
                .Include(r => r.ReturnBranch)
                .OrderByDescending(r => r.StartDate)
                .ToListAsync(ct);
        }

        public async Task<Reservation> CreateAsync(
            int customerId, int vehicleId, int pickupBranchId, int returnBranchId,
            DateTime start, DateTime end, CancellationToken ct = default)
        {
            if (end <= start)
                throw new ValidationException("Err_InvalidDateRange");

            var customer = await _db.Customers.FindAsync(new object[] { customerId }, ct)
                ?? throw new NotFoundException("Err_CustomerNotFound");
            if (customer.IsBlacklisted)
                throw new BusinessRuleException("Err_CustomerBlacklisted");

            var vehicle = await _db.Vehicles.Include(v => v.Category).FirstOrDefaultAsync(v => v.Id == vehicleId, ct)
                ?? throw new NotFoundException("Err_VehicleNotFound");

            if (vehicle.Status == VehicleStatus.Maintenance)
                throw new VehicleNotAvailableException(vehicle.Plate);

            if (await _rentalRepo.HasOverlapAsync(vehicleId, start, end, ct: ct))
                throw new VehicleNotAvailableException(vehicle.Plate);

            var res = new Reservation
            {
                CustomerId = customerId,
                VehicleId = vehicleId,
                PickupBranchId = pickupBranchId,
                ReturnBranchId = returnBranchId,
                StartDate = start,
                EndDate = end,
                Status = ReservationStatus.Confirmed
            };

            if (vehicle.Status == VehicleStatus.Available)
                vehicle.Status = VehicleStatus.Reserved;

            await _db.Reservations.AddAsync(res, ct);
            await _db.SaveChangesAsync(ct);
            return res;
        }

        public async Task RescheduleAsync(int reservationId, int vehicleId, DateTime newStart, DateTime newEnd, CancellationToken ct = default)
        {
            if (newEnd <= newStart)
                throw new ValidationException("Err_InvalidDateRange");

            var res = await _db.Reservations.FindAsync(new object[] { reservationId }, ct)
                ?? throw new NotFoundException("Err_RentalNotFound");

            var vehicle = await _db.Vehicles.FindAsync(new object[] { vehicleId }, ct)
                ?? throw new NotFoundException("Err_VehicleNotFound");

            if (await _rentalRepo.HasOverlapAsync(vehicleId, newStart, newEnd, excludeReservationId: reservationId, ct: ct))
                throw new VehicleNotAvailableException(vehicle.Plate);

            res.VehicleId = vehicleId;
            res.StartDate = newStart;
            res.EndDate = newEnd;
            res.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
        }

        public async Task CancelAsync(int reservationId, CancellationToken ct = default)
        {
            var res = await _db.Reservations.Include(r => r.Vehicle).FirstOrDefaultAsync(r => r.Id == reservationId, ct)
                ?? throw new NotFoundException("Err_RentalNotFound");

            res.Status = ReservationStatus.Cancelled;
            res.UpdatedAt = DateTime.UtcNow;
            if (res.Vehicle.Status == VehicleStatus.Reserved)
                res.Vehicle.Status = VehicleStatus.Available;
            await _db.SaveChangesAsync(ct);
        }
    }
}
