using Entities;

namespace Services
{
    public interface ICourseDepartmentService
    {
        Task<IEnumerable<CourseDepartment>> GetAllAsync();
        Task<IEnumerable<CourseDepartment>> GetByCourseAsync(int courseId);
        Task<CourseDepartment> CreateAsync(CourseDepartment entity);
        Task DeleteAsync(int id);
    }
}
