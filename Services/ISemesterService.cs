using Entities;

namespace Services
{
    public interface ISemesterService
    {
        Task<IEnumerable<Semester>> GetAllAsync();
        Task<Semester?> GetActiveAsync();
        Task<Semester?> GetByIdAsync(int id);
        Task<Semester> CreateAsync(Semester semester);
        Task<Semester> UpdateAsync(int id, Semester semester);
        Task DeleteAsync(int id);
    }
}
