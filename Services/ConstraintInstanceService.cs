using Entities;
using Microsoft.EntityFrameworkCore;
using Repositories;

namespace Services
{
    public class ConstraintInstanceService : IConstraintInstanceService
    {
        private readonly IGenericRepository<ConstraintInstance> _repository;

        public ConstraintInstanceService(IGenericRepository<ConstraintInstance> repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<ConstraintInstance>> GetAllAsync()
        {
            return await _repository.Query()
                .Include(ci => ci.Definition)
                .Include(ci => ci.Term)
                .Include(ci => ci.Parameters)
                .OrderBy(ci => ci.Term.Name)
                .ThenBy(ci => ci.Definition.Code)
                .ToListAsync();
        }

        public async Task<IEnumerable<ConstraintInstance>> GetByTermAsync(int termId)
        {
            return await _repository.Query()
                .Include(ci => ci.Definition)
                .Include(ci => ci.Parameters)
                .Where(ci => ci.TermId == termId)
                .OrderBy(ci => ci.Definition.Code)
                .ToListAsync();
        }

        public async Task<ConstraintInstance?> GetByIdAsync(int id)
        {
            return await _repository.Query()
                .Include(ci => ci.Definition)
                .Include(ci => ci.Term)
                .Include(ci => ci.Parameters)
                .FirstOrDefaultAsync(ci => ci.Id == id);
        }

        public async Task<ConstraintInstance> CreateAsync(ConstraintInstance instance)
        {
            return await _repository.AddAsync(instance);
        }

        public async Task<ConstraintInstance> CreateWithParametersAsync(ConstraintInstance instance, IEnumerable<ConstraintParam> parameters)
        {
            foreach (var p in parameters)
            {
                instance.Parameters.Add(p); // InstanceId EF tarafından navigation üzerinden bağlanır
            }
            return await _repository.AddAsync(instance); // tek SaveChanges -> atomik
        }

        public async Task<ConstraintInstance> UpdateAsync(int id, ConstraintInstance instance)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"ConstraintInstance with id {id} not found.");

            existing.ScopeEntityId = instance.ScopeEntityId;
            existing.OverrideType = instance.OverrideType;
            existing.OverrideWeight = instance.OverrideWeight;
            existing.IsActive = instance.IsActive;

            return await _repository.UpdateAsync(existing);
        }

        public async Task ToggleActiveAsync(int id)
        {
            var existing = await _repository.GetByIdAsync(id)
                ?? throw new KeyNotFoundException($"ConstraintInstance with id {id} not found.");

            existing.IsActive = !existing.IsActive;
            await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            if (!await _repository.ExistsAsync(id))
                throw new KeyNotFoundException($"ConstraintInstance with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
