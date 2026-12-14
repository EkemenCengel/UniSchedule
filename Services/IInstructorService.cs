using Entities;

namespace Services
{
    public interface IInstructorService
    {
        Task<IEnumerable<Instructor>> GetAllAsync();
        Task<Instructor?> GetByIdAsync(int id);
        Task<Instructor> CreateAsync(Instructor instructor);
        Task<Instructor> UpdateAsync(int id, Instructor instructor);
        Task DeleteAsync(int id);
        Task<IEnumerable<InstructorAvailability>> GetAvailabilityAsync(int instructorId);
        Task SetAvailabilityAsync(int instructorId, IEnumerable<InstructorAvailability> slots);
    }
}
