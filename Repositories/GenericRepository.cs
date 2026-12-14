using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories.Data;

namespace Repositories
{
    public class GenericRepository<T> : IGenericRepository<T> where T : BaseEntity
    {
        protected readonly AppDbContext _context;
        protected readonly DbSet<T> _dbSet;

        public GenericRepository(AppDbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        public async Task<IEnumerable<T>> GetAllAsync()
        {
            return await _dbSet.ToListAsync();
        }

        public async Task<IEnumerable<T>> GetAllAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.Where(predicate).ToListAsync();
        }

        public async Task<T?> GetByIdAsync(int id)
        {
            return await _dbSet.FindAsync(id);
        }

        public async Task<T> AddAsync(T entity)
        {
            await _dbSet.AddAsync(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task<T> UpdateAsync(T entity)
        {
            _dbSet.Update(entity);
            await _context.SaveChangesAsync();
            return entity;
        }

        public async Task DeleteAsync(int id)
        {
            var entity = await _dbSet.FindAsync(id);
            if (entity == null) return;

            // Soft delete
            entity.IsDeleted = true;
            _dbSet.Update(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<int> CountAsync()
        {
            return await _dbSet.CountAsync();
        }

        public async Task<int> CountAsync(Expression<Func<T, bool>> predicate)
        {
            return await _dbSet.CountAsync(predicate);
        }

        public async Task<bool> ExistsAsync(int id)
        {
            return await _dbSet.AnyAsync(e => e.Id == id);
        }

        public IQueryable<T> Query()
        {
            return _dbSet.AsQueryable();
        }

        public async Task<T> AddOrRestoreAsync(T entity, Expression<Func<T, bool>> uniqueKeyMatch)
        {
            // 1. Aktif (IsDeleted=false) bir match var mı? Gerçek duplicate.
            var activeMatch = await _dbSet.AnyAsync(uniqueKeyMatch);
            if (activeMatch)
            {
                throw new InvalidOperationException(
                    $"A {typeof(T).Name} with the same unique key already exists.");
            }

            // 2. Soft-deleted match var mı? IgnoreQueryFilters ile bak.
            var softMatch = await _dbSet
                .IgnoreQueryFilters()
                .Where(uniqueKeyMatch)
                .Where(e => e.IsDeleted)
                .FirstOrDefaultAsync();

            if (softMatch != null)
            {
                // Undelete: kalıcı satırı diriltiyoruz; non-key alanları gelen entity'den kopyala.
                // SetValues PK'yi de overwrite etmeye çalışır — gelen entity.Id == 0 ise EF "PK can't
                // be modified" fırlatır. Bunu önlemek için önce gelen entity'nin PK ve audit alanlarını
                // hedef satırınkilere hizala; ardından SetValues sadece content alanlarını yazar.
                entity.Id = softMatch.Id;
                entity.CreatedAt = softMatch.CreatedAt;
                entity.CreatedByUserId = softMatch.CreatedByUserId;
                entity.IsDeleted = false;
                entity.UpdatedAt = DateTime.UtcNow;

                _context.Entry(softMatch).CurrentValues.SetValues(entity);

                await _context.SaveChangesAsync();
                return softMatch;
            }

            // 3. Hiçbiri yoksa: normal Add.
            return await AddAsync(entity);
        }
    }
}
