using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class ConstraintDefinitionService : IConstraintDefinitionService
    {
        private readonly IGenericRepository<ConstraintDefinition> _repository;

        public ConstraintDefinitionService(IGenericRepository<ConstraintDefinition> repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<ConstraintDefinition>> GetAllAsync()
        {
            return await _repository.Query()
                .OrderBy(cd => cd.Category)
                .ThenBy(cd => cd.DefaultType)
                .ThenBy(cd => cd.Code)
                .ToListAsync();
        }

        public async Task<ConstraintDefinition?> GetByIdAsync(int id)
        {
            return await _repository.Query()
                .Include(cd => cd.Instances)
                .FirstOrDefaultAsync(cd => cd.Id == id);
        }

        public async Task<ConstraintDefinition?> GetByCodeAsync(string code)
        {
            return await _repository.Query()
                .FirstOrDefaultAsync(cd => cd.Code == code);
        }

        public async Task<ConstraintDefinition> CreateAsync(ConstraintDefinition definition)
        {
            // Soft-delete pattern: DB-level unique index Code.
            return await _repository.AddOrRestoreAsync(
                definition,
                x => x.Code == definition.Code);
        }

        public async Task<ConstraintDefinition> UpdateAsync(int id, ConstraintDefinition definition)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"ConstraintDefinition with id {id} not found.");

            existing.Code = definition.Code;
            existing.Name = definition.Name;
            existing.Description = definition.Description;
            existing.Scope = definition.Scope;
            existing.DefaultType = definition.DefaultType;
            existing.CanToggle = definition.CanToggle;
            existing.DefaultWeight = definition.DefaultWeight;
            existing.Category = definition.Category;
            existing.ParamSchema = definition.ParamSchema;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            if (!await _repository.ExistsAsync(id))
                throw new KeyNotFoundException($"ConstraintDefinition with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
