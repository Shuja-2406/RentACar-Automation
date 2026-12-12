using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using RentACar.DataAccess.Context;
using RentACar.Entities.Common;

namespace RentACar.DataAccess.Repositories
{
    public class Repository<T> : IRepository<T> where T : BaseEntity
    {
        protected readonly AppDbContext _db;
        protected readonly DbSet<T> _set;

        public Repository(AppDbContext db)
        {
            _db = db;
            _set = db.Set<T>();
        }

        public virtual async Task<List<T>> GetAllAsync(CancellationToken ct = default)
            => await _set.AsNoTracking().ToListAsync(ct);

        public virtual async Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
            => await _set.AsNoTracking().Where(predicate).ToListAsync(ct);

        public virtual async Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
            => await _set.FindAsync(new object[] { id }, ct);

        public virtual async Task<T> AddAsync(T entity, CancellationToken ct = default)
        {
            entity.CreatedAt = DateTime.UtcNow;
            await _set.AddAsync(entity, ct);
            await _db.SaveChangesAsync(ct);
            return entity;
        }

        public virtual async Task UpdateAsync(T entity, CancellationToken ct = default)
        {
            entity.UpdatedAt = DateTime.UtcNow;
            _set.Update(entity);
            await _db.SaveChangesAsync(ct);
        }

        public virtual async Task DeleteAsync(int id, CancellationToken ct = default)
        {
            var entity = await _set.FindAsync(new object[] { id }, ct);
            if (entity != null)
            {
                _set.Remove(entity);
                await _db.SaveChangesAsync(ct);
            }
        }

        public virtual async Task<bool> ExistsAsync(int id, CancellationToken ct = default)
            => await _set.AnyAsync(e => e.Id == id, ct);
    }
}
