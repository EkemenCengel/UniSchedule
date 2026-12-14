using Entities;

namespace Repositories
{
    public interface ICourseRepository : IGenericRepository<Course>
    {
        Task<IEnumerable<Course>> GetAllWithDepartmentAsync();
        Task<Course?> GetDetailAsync(int id);
    }
}
