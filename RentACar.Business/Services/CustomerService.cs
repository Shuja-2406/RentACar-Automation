using Microsoft.EntityFrameworkCore;
using RentACar.Business.Exceptions;
using RentACar.DataAccess.Context;
using RentACar.DataAccess.Repositories;
using RentACar.Entities.Models;

namespace RentACar.Business.Services
{
    public interface ICustomerService
    {
        Task<List<Customer>> GetAllAsync(CancellationToken ct = default);
        Task<Customer> SaveAsync(Customer customer, CancellationToken ct = default);
        Task DeleteAsync(int id, CancellationToken ct = default);
        Task SetBlacklistedAsync(int id, bool blacklisted, CancellationToken ct = default);
    }

    public class CustomerService : ICustomerService
    {
        private readonly ICustomerRepository _repo;
        private readonly AppDbContext _db;

        public CustomerService(ICustomerRepository repo, AppDbContext db)
        {
            _repo = repo;
            _db = db;
        }

        public Task<List<Customer>> GetAllAsync(CancellationToken ct = default)
            => _repo.GetAllWithRentalsAsync(ct);

        public async Task<Customer> SaveAsync(Customer customer, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(customer.FirstName) ||
                string.IsNullOrWhiteSpace(customer.LastName) ||
                string.IsNullOrWhiteSpace(customer.LicenseNumber))
                throw new ValidationException("Err_RequiredFields");

            if (customer.Age < 18)
                throw new ValidationException("Err_UnderageCustomer");

            if (customer.Id == 0)
                return await _repo.AddAsync(customer, ct);

            await _repo.UpdateAsync(customer, ct);
            return customer;
        }

        public async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            bool hasRentals = await _db.Rentals.AnyAsync(r => r.CustomerId == id, ct);
            if (hasRentals)
                throw new BusinessRuleException("Err_CustomerHasHistory");

            await _repo.DeleteAsync(id, ct);
        }

        public async Task SetBlacklistedAsync(int id, bool blacklisted, CancellationToken ct = default)
        {
            var customer = await _repo.GetByIdAsync(id, ct)
                ?? throw new NotFoundException("Err_CustomerNotFound");
            customer.IsBlacklisted = blacklisted;
            await _repo.UpdateAsync(customer, ct);
        }
    }
}
