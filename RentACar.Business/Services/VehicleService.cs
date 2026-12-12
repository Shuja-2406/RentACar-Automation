using Microsoft.EntityFrameworkCore;
using RentACar.Business.Exceptions;
using RentACar.DataAccess.Context;
using RentACar.DataAccess.Repositories;
using RentACar.Entities.Models;

namespace RentACar.Business.Services
{
    public interface IVehicleService
    {
        Task<List<Vehicle>> GetAllAsync(CancellationToken ct = default);
        Task<List<Vehicle>> GetAvailableAsync(DateTime start, DateTime end, int? branchId = null, CancellationToken ct = default);
        Task<List<Vehicle>> GetExpiringAlertsAsync(int withinDays = 15, CancellationToken ct = default);
        Task<Vehicle> SaveAsync(Vehicle vehicle, CancellationToken ct = default);
        Task DeleteAsync(int id, CancellationToken ct = default);
        Task<List<Brand>> GetBrandsAsync(CancellationToken ct = default);
        Task<List<CarModel>> GetModelsAsync(int? brandId = null, CancellationToken ct = default);
        Task<List<Category>> GetCategoriesAsync(CancellationToken ct = default);
        Task<List<Branch>> GetBranchesAsync(CancellationToken ct = default);
    }

    public class VehicleService : IVehicleService
    {
        private readonly IVehicleRepository _repo;
        private readonly AppDbContext _db;

        public VehicleService(IVehicleRepository repo, AppDbContext db)
        {
            _repo = repo;
            _db = db;
        }

        public Task<List<Vehicle>> GetAllAsync(CancellationToken ct = default)
            => _repo.GetAllWithDetailsAsync(ct);

        public Task<List<Vehicle>> GetAvailableAsync(DateTime start, DateTime end, int? branchId = null, CancellationToken ct = default)
            => _repo.GetAvailableAsync(start, end, branchId, ct);

        public Task<List<Vehicle>> GetExpiringAlertsAsync(int withinDays = 15, CancellationToken ct = default)
            => _repo.GetExpiringAlertsAsync(withinDays, ct);

        public async Task<Vehicle> SaveAsync(Vehicle vehicle, CancellationToken ct = default)
        {
            bool plateExists = await _db.Vehicles.AnyAsync(v => v.Plate == vehicle.Plate && v.Id != vehicle.Id, ct);
            if (plateExists)
                throw new BusinessRuleException("Err_DuplicatePlate", vehicle.Plate);

            if (vehicle.Id == 0)
                return await _repo.AddAsync(vehicle, ct);

            await _repo.UpdateAsync(vehicle, ct);
            return vehicle;
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            bool hasRentals = await _db.Rentals.AnyAsync(r => r.VehicleId == id, ct);
            if (hasRentals)
                throw new BusinessRuleException("Err_VehicleHasHistory");

            await _repo.DeleteAsync(id, ct);
        }

        public Task<List<Brand>> GetBrandsAsync(CancellationToken ct = default)
            => _db.Brands.AsNoTracking().OrderBy(b => b.Name).ToListAsync(ct);

        public Task<List<CarModel>> GetModelsAsync(int? brandId = null, CancellationToken ct = default)
        {
            var q = _db.CarModels.AsNoTracking().Include(m => m.Brand).AsQueryable();
            if (brandId.HasValue) q = q.Where(m => m.BrandId == brandId.Value);
            return q.OrderBy(m => m.Name).ToListAsync(ct);
        }

        public Task<List<Category>> GetCategoriesAsync(CancellationToken ct = default)
            => _db.Categories.AsNoTracking().OrderBy(c => c.BaseDailyRate).ToListAsync(ct);

        public Task<List<Branch>> GetBranchesAsync(CancellationToken ct = default)
            => _db.Branches.AsNoTracking().OrderBy(b => b.Name).ToListAsync(ct);
    }
}
