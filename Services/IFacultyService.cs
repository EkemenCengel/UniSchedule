using Entities;

namespace Services
{
    public interface IFacultyService
    {
        Task<IEnumerable<Faculty>> GetAllAsync();
        Task<Faculty?> GetByIdAsync(int id);
        Task<Faculty> CreateAsync(Faculty faculty);
        Task<Faculty> UpdateAsync(int id, Faculty faculty);
        Task DeleteAsync(int id);
    }
}
