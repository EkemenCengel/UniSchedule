using Entities;

namespace Repositories
{
    public interface IDepartmentRepository : IGenericRepository<Department>
    {
        Task<IEnumerable<Department>> GetAllWithRelationsAsync();
        Task<Department?> GetDetailAsync(int id);
    }
}
