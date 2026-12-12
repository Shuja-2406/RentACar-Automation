using Microsoft.EntityFrameworkCore;
using RentACar.Business.Exceptions;
using RentACar.Business.Pricing;
using RentACar.DataAccess.Context;
using RentACar.DataAccess.Repositories;
using RentACar.Entities.Enums;
using RentACar.Entities.Models;

namespace RentACar.Business.Services
{
    public record CreateRentalRequest(
        int CustomerId,
        int VehicleId,
        int UserId,
        DateTime PickupDate,
        DateTime PlannedReturnDate,
        int FuelOut,
        PaymentMethod PaymentMethod,
        IReadOnlyList<int> ExtraServiceIds,
        int? ReservationId = null);

    public record CompleteRentalResult(
        Rental Rental,
        decimal LateFee,
        decimal FuelCharge,
        bool MaintenanceDue);

    public interface IRentalService
    {
        event EventHandler<Rental>? RentalCompleted;

        Task<List<Rental>> GetAllAsync(CancellationToken ct = default);
        Task<List<Rental>> GetActiveOrOverdueAsync(CancellationToken ct = default);
        Task<List<ExtraService>> GetExtrasAsync(CancellationToken ct = default);
        RentalQuoteResult PreviewQuote(Vehicle vehicle, Customer customer, DateTime start, DateTime end, IReadOnlyList<ExtraService> selectedExtras);
        Task<Rental> StartRentalAsync(CreateRentalRequest request, CancellationToken ct = default);
        Task<CompleteRentalResult> CompleteReturnAsync(int rentalId, int endKm, int fuelIn, DateTime actualReturnDate, PaymentMethod paymentMethod, string? damageDescription = null, decimal damageCost = 0m, string? aiDamageSummary = null, CancellationToken ct = default);
    }

    public class RentalService : IRentalService
    {
        private readonly IRentalRepository _rentalRepo;
        private readonly IVehicleRepository _vehicleRepo;
        private readonly AppDbContext _db;
        private readonly PricingStrategyFactory _pricingFactory;

        public event EventHandler<Rental>? RentalCompleted;

        public RentalService(
            IRentalRepository rentalRepo,
            IVehicleRepository vehicleRepo,
            AppDbContext db,
            PricingStrategyFactory pricingFactory)
        {
            _rentalRepo = rentalRepo;
            _vehicleRepo = vehicleRepo;
            _db = db;
            _pricingFactory = pricingFactory;
        }

        public Task<List<Rental>> GetAllAsync(CancellationToken ct = default)
            => _rentalRepo.GetAllWithDetailsAsync(ct);

        public Task<List<Rental>> GetActiveOrOverdueAsync(CancellationToken ct = default)
            => _rentalRepo.GetActiveOrOverdueAsync(ct);

        public Task<List<ExtraService>> GetExtrasAsync(CancellationToken ct = default)
            => _db.ExtraServices.AsNoTracking().OrderBy(e => e.Name).ToListAsync(ct);

        public RentalQuoteResult PreviewQuote(
            Vehicle vehicle, Customer customer, DateTime start, DateTime end, IReadOnlyList<ExtraService> selectedExtras)
        {
            decimal extrasDaily = selectedExtras.Sum(e => e.PricePerDay);
            var strategy = _pricingFactory.GetStrategy(start, end);
            return strategy.Calculate(new RentalQuoteRequest(
                vehicle.DailyPrice, start, end, customer.GetDiscountRate(), extrasDaily));
        }

        public async Task<Rental> StartRentalAsync(CreateRentalRequest request, CancellationToken ct = default)
        {
            if (request.PlannedReturnDate <= request.PickupDate)
                throw new ValidationException("Err_InvalidDateRange");

            var customer = await _db.Customers.FindAsync(new object[] { request.CustomerId }, ct)
                ?? throw new NotFoundException("Err_CustomerNotFound");

            if (customer.IsBlacklisted)
                throw new BusinessRuleException("Err_CustomerBlacklisted");

            var vehicle = await _vehicleRepo.GetWithDetailsAsync(request.VehicleId, ct)
                ?? throw new NotFoundException("Err_VehicleNotFound");

            if (vehicle.Status == VehicleStatus.Maintenance)
                throw new VehicleNotAvailableException(vehicle.Plate);

            if (customer.Age < vehicle.Category.MinDriverAge)
                throw new BusinessRuleException("Err_DriverTooYoung", vehicle.Category.MinDriverAge);

            if (customer.LicenseYears < vehicle.Category.MinLicenseYears)
                throw new BusinessRuleException("Err_InsufficientLicenseYears", vehicle.Category.MinLicenseYears);

            bool overlap = await _rentalRepo.HasOverlapAsync(
                vehicle.Id, request.PickupDate, request.PlannedReturnDate,
                excludeReservationId: request.ReservationId, ct: ct);

            if (overlap)
                throw new VehicleNotAvailableException(vehicle.Plate);

            var extras = await _db.ExtraServices
                .Where(e => request.ExtraServiceIds.Contains(e.Id))
                .ToListAsync(ct);

            var quote = PreviewQuote(vehicle, customer, request.PickupDate, request.PlannedReturnDate, extras);

            var rental = new Rental
            {
                ReservationId = request.ReservationId,
                CustomerId = customer.Id,
                VehicleId = vehicle.Id,
                UserId = request.UserId,
                PickupDate = request.PickupDate,
                PlannedReturnDate = request.PlannedReturnDate,
                StartKm = vehicle.Mileage,
                FuelOut = Math.Clamp(request.FuelOut, 0, 100),
                DailyRate = vehicle.DailyPrice,
                ExtrasTotal = quote.ExtrasTotal,
                LateFee = 0m,
                TotalAmount = quote.TotalAmount,
                Status = RentalStatus.Active
            };

            foreach (var extra in extras)
            {
                rental.RentalExtras.Add(new RentalExtra
                {
                    ExtraServiceId = extra.Id,
                    Quantity = quote.Days,
                    UnitPrice = extra.PricePerDay
                });
            }

            rental.Payments.Add(new Payment
            {
                Amount = quote.TotalAmount,
                Date = DateTime.UtcNow,
                Method = request.PaymentMethod,
                Type = PaymentType.Rental
            });

            vehicle.Status = VehicleStatus.Rented;
            vehicle.UpdatedAt = DateTime.UtcNow;

            if (request.ReservationId.HasValue)
            {
                var res = await _db.Reservations.FindAsync(new object[] { request.ReservationId.Value }, ct);
                if (res != null)
                    res.Status = ReservationStatus.Converted;
            }

            await _db.Rentals.AddAsync(rental, ct);
            await _db.SaveChangesAsync(ct);
            return rental;
        }

        public async Task<CompleteRentalResult> CompleteReturnAsync(
            int rentalId, int endKm, int fuelIn, DateTime actualReturnDate, PaymentMethod paymentMethod,
            string? damageDescription = null, decimal damageCost = 0m, string? aiDamageSummary = null,
            CancellationToken ct = default)
        {
            var rental = await _rentalRepo.GetWithDetailsAsync(rentalId, ct)
                ?? throw new NotFoundException("Err_RentalNotFound");

            if (rental.Status == RentalStatus.Completed)
                throw new BusinessRuleException("Err_RentalAlreadyCompleted");

            if (endKm < rental.StartKm)
                throw new ValidationException("Err_InvalidReturnKm", rental.StartKm);

            int extraDays = Math.Max(0, (int)Math.Ceiling((actualReturnDate.Date - rental.PlannedReturnDate.Date).TotalDays));
            decimal lateFee = Math.Round(extraDays * rental.DailyRate * 1.5m, 2);

            int missingFuel = Math.Max(0, rental.FuelOut - Math.Clamp(fuelIn, 0, 100));
            decimal fuelCharge = Math.Round(missingFuel * 12m, 2); // 12 TL per missing %

            rental.ActualReturnDate = actualReturnDate;
            rental.EndKm = endKm;
            rental.FuelIn = Math.Clamp(fuelIn, 0, 100);
            rental.LateFee = lateFee + fuelCharge;
            rental.TotalAmount += rental.LateFee + damageCost;
            rental.Status = RentalStatus.Completed;
            rental.UpdatedAt = DateTime.UtcNow;

            if (rental.LateFee > 0)
            {
                rental.Payments.Add(new Payment
                {
                    Amount = rental.LateFee,
                    Date = DateTime.UtcNow,
                    Method = paymentMethod,
                    Type = PaymentType.Penalty
                });
            }

            if (!string.IsNullOrWhiteSpace(damageDescription))
            {
                rental.DamageReports.Add(new DamageReport
                {
                    Description = damageDescription.Trim(),
                    EstimatedCost = damageCost,
                    AiSummary = aiDamageSummary
                });
            }

            rental.Vehicle.Mileage = endKm;
            rental.Vehicle.Status = VehicleStatus.Available;
            rental.Vehicle.UpdatedAt = DateTime.UtcNow;

            var lastMaintKm = await _db.Maintenances
                .Where(m => m.VehicleId == rental.VehicleId)
                .OrderByDescending(m => m.Km)
                .Select(m => (int?)m.Km)
                .FirstOrDefaultAsync(ct) ?? 0;

            bool maintenanceDue = (endKm - lastMaintKm) >= 10_000;

            await _db.SaveChangesAsync(ct);
            RentalCompleted?.Invoke(this, rental);

            return new CompleteRentalResult(rental, lateFee, fuelCharge, maintenanceDue);
        }
    }
}
