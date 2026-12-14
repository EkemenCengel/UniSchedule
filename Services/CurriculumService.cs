using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class CurriculumService : ICurriculumService
    {
        private readonly IGenericRepository<Curriculum> _repository;

        public CurriculumService(IGenericRepository<Curriculum> repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Curriculum>> GetAllAsync()
        {
            return await _repository.Query()
                .Include(c => c.Program)
                    .ThenInclude(p => p.Department)
                .Include(c => c.Courses)
                .Include(c => c.StudentGroups)
                .OrderBy(c => c.Program.Name)
                .ThenByDescending(c => c.StartYear)
                .ToListAsync();
        }

        public async Task<IEnumerable<Curriculum>> GetByProgramAsync(int programId)
        {
            return await _repository.Query()
                .Include(c => c.Courses)
                .Include(c => c.StudentGroups)
                .Where(c => c.ProgramId == programId)
                .OrderByDescending(c => c.StartYear)
                .ToListAsync();
        }

        public async Task<Curriculum?> GetByIdAsync(int id)
        {
            return await _repository.Query()
                .Include(c => c.Program)
                    .ThenInclude(p => p.Department)
                .Include(c => c.Courses)
                .Include(c => c.StudentGroups)
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<Curriculum> CreateAsync(Curriculum curriculum)
        {
            // Soft-delete pattern: DB-level unique index (ProgramId, Name).
            return await _repository.AddOrRestoreAsync(
                curriculum,
                x => x.ProgramId == curriculum.ProgramId && x.Name == curriculum.Name);
        }

        public async Task<Curriculum> UpdateAsync(int id, Curriculum curriculum)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Curriculum with id {id} not found.");

            existing.Name = curriculum.Name;
            existing.StartYear = curriculum.StartYear;
            existing.IsActive = curriculum.IsActive;
            existing.ProgramId = curriculum.ProgramId;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            if (!await _repository.ExistsAsync(id))
                throw new KeyNotFoundException($"Curriculum with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
