using Entities;

namespace Services
{
    public interface IUniversityService
    {
        Task<IEnumerable<University>> GetAllAsync();
        Task<University?> GetByIdAsync(int id);
        Task<University> CreateAsync(University university);
        Task<University> UpdateAsync(int id, University university);
        Task DeleteAsync(int id);
    }
}
