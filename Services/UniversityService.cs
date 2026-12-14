using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class UniversityService : IUniversityService
    {
        private readonly IGenericRepository<University> _repository;

        public UniversityService(IGenericRepository<University> repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<University>> GetAllAsync()
        {
            return await _repository.Query()
                .Include(u => u.Faculties)
                .OrderBy(u => u.Name)
                .ToListAsync();
        }

        public async Task<University?> GetByIdAsync(int id)
        {
            return await _repository.Query()
                .Include(u => u.Faculties)
                .FirstOrDefaultAsync(u => u.Id == id);
        }

        public async Task<University> CreateAsync(University university)
        {
            // Soft-delete pattern: DB-level unique index Code.
            return await _repository.AddOrRestoreAsync(
                university,
                x => x.Code == university.Code);
        }

        public async Task<University> UpdateAsync(int id, University university)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"University with id {id} not found.");

            existing.Name = university.Name;
            existing.Code = university.Code;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            if (!await _repository.ExistsAsync(id))
                throw new KeyNotFoundException($"University with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
