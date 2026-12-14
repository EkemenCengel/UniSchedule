using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class ProgramService : IProgramService
    {
        private readonly IGenericRepository<AcademicProgram> _repository;

        public ProgramService(IGenericRepository<AcademicProgram> repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<AcademicProgram>> GetAllAsync()
        {
            return await _repository.Query()
                .Include(p => p.Department)
                .Include(p => p.Curricula)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .ToListAsync();
        }

        public async Task<IEnumerable<AcademicProgram>> GetByDepartmentAsync(int departmentId)
        {
            return await _repository.Query()
                .Include(p => p.Curricula)
                .Where(p => p.DepartmentId == departmentId)
                .OrderByDescending(p => p.CreatedAt)
                .ThenByDescending(p => p.Id)
                .ToListAsync();
        }

        public async Task<AcademicProgram?> GetByIdAsync(int id)
        {
            return await _repository.Query()
                .Include(p => p.Department)
                .Include(p => p.Curricula)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        public async Task<AcademicProgram> CreateAsync(AcademicProgram program)
        {
            // Soft-delete pattern: DB-level unique index (DepartmentId, Name, DegreeLevel).
            return await _repository.AddOrRestoreAsync(
                program,
                x => x.DepartmentId == program.DepartmentId
                  && x.Name == program.Name
                  && x.DegreeLevel == program.DegreeLevel);
        }

        public async Task<AcademicProgram> UpdateAsync(int id, AcademicProgram program)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"Program with id {id} not found.");

            existing.Name = program.Name;
            existing.DegreeLevel = program.DegreeLevel;
            existing.DepartmentId = program.DepartmentId;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            if (!await _repository.ExistsAsync(id))
                throw new KeyNotFoundException($"Program with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
