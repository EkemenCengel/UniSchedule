using Entities;

namespace Services
{
    public interface ICourseEquivalenceService
    {
        Task<IEnumerable<CourseEquivalence>> GetAllAsync();
        Task<IEnumerable<CourseEquivalence>> GetByCourseAsync(int courseId);
        Task<CourseEquivalence> CreateAsync(CourseEquivalence entity);
        Task DeleteAsync(int id);
    }
}
