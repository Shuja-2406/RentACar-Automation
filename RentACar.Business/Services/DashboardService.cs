using Microsoft.EntityFrameworkCore;
using RentACar.DataAccess.Context;
using RentACar.Entities.Enums;

namespace RentACar.Business.Services
{
    public record DashboardSummary(
        int TotalVehicles,
        int AvailableVehicles,
        int RentedVehicles,
        int ReservedVehicles,
        int MaintenanceVehicles,
        int OverdueRentalsCount,
        decimal TodayRevenue,
        decimal MonthRevenue,
        IReadOnlyList<MonthlyRevenuePoint> MonthlyRevenue,
        IReadOnlyList<TodayReturnItem> TodayReturns);

    public record MonthlyRevenuePoint(string MonthLabel, decimal Revenue);
    public record TodayReturnItem(int RentalId, string Plate, string VehicleName, string CustomerName, DateTime PlannedReturnDate, bool IsOverdue);

    public interface IDashboardService
    {
        Task<DashboardSummary> GetSummaryAsync(CancellationToken ct = default);
    }

    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _db;

        public DashboardService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<DashboardSummary> GetSummaryAsync(CancellationToken ct = default)
        {
            var today = DateTime.Today;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            var vehicles = await _db.Vehicles.AsNoTracking().ToListAsync(ct);
            int total = vehicles.Count;
            int available = vehicles.Count(v => v.Status == VehicleStatus.Available);
            int rented = vehicles.Count(v => v.Status == VehicleStatus.Rented);
            int reserved = vehicles.Count(v => v.Status == VehicleStatus.Reserved);
            int maintenance = vehicles.Count(v => v.Status == VehicleStatus.Maintenance);

            var activeRentals = await _db.Rentals
                .AsNoTracking()
                .Include(r => r.Customer)
                .Include(r => r.Vehicle).ThenInclude(v => v.CarModel).ThenInclude(m => m.Brand)
                .Where(r => r.Status == RentalStatus.Active || r.Status == RentalStatus.Overdue)
                .ToListAsync(ct);

            int overdueCount = activeRentals.Count(r => r.Status == RentalStatus.Overdue || r.PlannedReturnDate.Date < today);

            decimal todayRev = await _db.Payments
                .Where(p => p.Date.Date == today && p.Type != PaymentType.Refund)
                .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;

            decimal monthRev = await _db.Payments
                .Where(p => p.Date >= monthStart && p.Type != PaymentType.Refund)
                .SumAsync(p => (decimal?)p.Amount, ct) ?? 0m;

            var sixMonthsAgo = monthStart.AddMonths(-5);
            var payments = await _db.Payments
                .AsNoTracking()
                .Where(p => p.Date >= sixMonthsAgo && p.Type != PaymentType.Refund)
                .Select(p => new { p.Date.Year, p.Date.Month, p.Amount })
                .ToListAsync(ct);

            var monthlyPoints = Enumerable.Range(0, 6)
                .Select(i => sixMonthsAgo.AddMonths(i))
                .Select(m => new MonthlyRevenuePoint(
                    m.ToString("MMM yyyy"),
                    payments.Where(p => p.Year == m.Year && p.Month == m.Month).Sum(p => p.Amount)))
                .ToList();

            var todayReturns = activeRentals
                .Where(r => r.PlannedReturnDate.Date <= today.AddDays(1))
                .OrderBy(r => r.PlannedReturnDate)
                .Select(r => new TodayReturnItem(
                    r.Id,
                    r.Vehicle.Plate,
                    $"{r.Vehicle.CarModel.Brand.Name} {r.Vehicle.CarModel.Name}",
                    r.Customer.GetDisplayName(),
                    r.PlannedReturnDate,
                    r.PlannedReturnDate.Date < today || r.Status == RentalStatus.Overdue))
                .ToList();

            return new DashboardSummary(
                total, available, rented, reserved, maintenance, overdueCount,
                todayRev, monthRev, monthlyPoints, todayReturns);
        }
    }
}
