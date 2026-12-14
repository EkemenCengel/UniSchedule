using System.Linq.Expressions;
using Entities;

namespace Repositories
{
    public interface IGenericRepository<T> where T : BaseEntity
    {
        Task<IEnumerable<T>> GetAllAsync();
        Task<IEnumerable<T>> GetAllAsync(Expression<Func<T, bool>> predicate);
        Task<T?> GetByIdAsync(int id);
        Task<T> AddAsync(T entity);
        Task<T> UpdateAsync(T entity);
        Task DeleteAsync(int id);
        Task<int> CountAsync();
        Task<int> CountAsync(Expression<Func<T, bool>> predicate);
        Task<bool> ExistsAsync(int id);
        IQueryable<T> Query();

        /// <summary>
        /// Soft-delete + unique-index pattern için güvenli ekleme.
        /// <para>
        /// Önce <paramref name="uniqueKeyMatch"/> ile aktif satır arar — bulursa
        /// <see cref="InvalidOperationException"/> fırlatır (gerçek duplicate).
        /// Sonra soft-deleted (IsDeleted=true) satır arar — bulursa onu undelete edip
        /// <paramref name="entity"/>'den non-key alanları kopyalar (CreatedAt korunur).
        /// Hiçbiri yoksa normal Add yapar.
        /// </para>
        /// <para>
        /// Kullanım: bir entity'nin DB-seviyesinde unique index'i varsa ve soft-deleted
        /// kalıntı yeni INSERT'i bloke edebiliyorsa, CreateAsync içinde bu helper'ı çağır.
        /// </para>
        /// </summary>
        Task<T> AddOrRestoreAsync(T entity, Expression<Func<T, bool>> uniqueKeyMatch);
    }
}
