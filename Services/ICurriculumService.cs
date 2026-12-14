using Entities;

namespace Services
{
    public interface ICurriculumService
    {
        Task<IEnumerable<Curriculum>> GetAllAsync();
        Task<IEnumerable<Curriculum>> GetByProgramAsync(int programId);
        Task<Curriculum?> GetByIdAsync(int id);
        Task<Curriculum> CreateAsync(Curriculum curriculum);
        Task<Curriculum> UpdateAsync(int id, Curriculum curriculum);
        Task DeleteAsync(int id);
    }
}
