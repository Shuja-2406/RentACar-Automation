using Microsoft.EntityFrameworkCore;
using RentACar.DataAccess.Context;
using RentACar.Entities.Models;

namespace RentACar.DataAccess.Repositories
{
    public interface ICustomerRepository : IRepository<Customer>
    {
        Task<List<Customer>> GetAllWithRentalsAsync(CancellationToken ct = default);
    }

    public class CustomerRepository : Repository<Customer>, ICustomerRepository
    {
        public CustomerRepository(AppDbContext db) : base(db) { }

        public async Task<List<Customer>> GetAllWithRentalsAsync(CancellationToken ct = default)
        {
            return await _db.Customers
                .AsNoTracking()
                .Include(c => c.Rentals)
                .ThenInclude(r => r.Vehicle).ThenInclude(v => v.CarModel).ThenInclude(m => m.Brand)
                .OrderBy(c => c.FirstName)
                .ThenBy(c => c.LastName)
                .ToListAsync(ct);
        }
    }
}
