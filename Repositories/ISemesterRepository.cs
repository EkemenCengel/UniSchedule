using Entities;
using Entities.Enums;

namespace Repositories
{
    public interface ISemesterRepository : IGenericRepository<Semester>
    {
        Task<IEnumerable<Semester>> GetAllOrderedAsync();
        Task<Semester?> GetActiveAsync();
    }
}
