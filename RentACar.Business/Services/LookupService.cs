using Microsoft.EntityFrameworkCore;
using RentACar.Business.Exceptions;
using RentACar.DataAccess.Context;
using RentACar.Entities.Common;
using RentACar.Entities.Models;

namespace RentACar.Business.Services
{
    public interface ILookupService
    {
        Task<List<T>> GetAllAsync<T>(CancellationToken ct = default) where T : BaseEntity;
        Task<T> SaveAsync<T>(T entity, CancellationToken ct = default) where T : BaseEntity;
        Task DeleteAsync<T>(int id, CancellationToken ct = default) where T : BaseEntity;
    }

    public class LookupService : ILookupService
    {
        private readonly AppDbContext _db;

        public LookupService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<List<T>> GetAllAsync<T>(CancellationToken ct = default) where T : BaseEntity
            => await _db.Set<T>().AsNoTracking().OrderBy(e => e.Id).ToListAsync(ct);

        public async Task<T> SaveAsync<T>(T entity, CancellationToken ct = default) where T : BaseEntity
        {
            if (entity.Id == 0)
            {
                entity.CreatedAt = DateTime.UtcNow;
                await _db.Set<T>().AddAsync(entity, ct);
            }
            else
            {
                entity.UpdatedAt = DateTime.UtcNow;
                _db.Set<T>().Update(entity);
            }

            try
            {
                await _db.SaveChangesAsync(ct);
                return entity;
            }
            catch (DbUpdateException)
            {
                throw new BusinessRuleException("Err_Database");
            }
        }

        public async Task DeleteAsync<T>(int id, CancellationToken ct = default) where T : BaseEntity
        {
            var entity = await _db.Set<T>().FindAsync(new object[] { id }, ct);
            if (entity == null) return;

            _db.Set<T>().Remove(entity);
            try
            {
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                throw new BusinessRuleException("Err_InUse");
            }
        }
    }
}
