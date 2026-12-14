using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class FacultyService : IFacultyService
    {
        private readonly IGenericRepository<Faculty> _repository;

        public FacultyService(IGenericRepository<Faculty> repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Faculty>> GetAllAsync()
        {
            return await _repository.Query()
                .Include(f => f.University)
                .Include(f => f.Departments)
                .OrderBy(f => f.Name)
                .ToListAsync();
        }

        public async Task<Faculty?> GetByIdAsync(int id)
        {
            return await _repository.Query()
                .Include(f => f.University)
                .Include(f => f.Departments)
                .Include(f => f.Rooms)
                .FirstOrDefaultAsync(f => f.Id == id);
        }

        public async Task<Faculty> CreateAsync(Faculty faculty)
        {
            // Soft-delete pattern: DB-level unique index (UniversityId, Code).
            return await _repository.AddOrRestoreAsync(
                faculty,
                x => x.UniversityId == faculty.UniversityId && x.Code == faculty.Code);
        }

        public async Task<Faculty> UpdateAsync(int id, Faculty faculty)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Faculty with id {id} not found.");

            existing.Name = faculty.Name;
            existing.Code = faculty.Code;
            existing.UniversityId = faculty.UniversityId;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            if (!await _repository.ExistsAsync(id))
                throw new KeyNotFoundException($"Faculty with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
