using Entities;

namespace Repositories
{
    public interface IInstructorRepository : IGenericRepository<Instructor>
    {
        Task<IEnumerable<Instructor>> GetAllWithDepartmentAsync();
        Task<Instructor?> GetDetailAsync(int id);
        Task<IEnumerable<InstructorAvailability>> GetAvailabilityAsync(int instructorId);
        Task ReplaceAvailabilityAsync(int instructorId, IEnumerable<InstructorAvailability> slots);
    }
}
