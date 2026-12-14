using Entities;
using Repositories;

namespace Services
{
    public class ConstraintService : IConstraintService
    {
        private readonly IConstraintRepository _repository;

        public ConstraintService(IConstraintRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Constraint>> GetAllAsync()
        {
            return await _repository.GetAllAsync();
        }

        public async Task<Constraint?> GetByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Constraint> CreateAsync(Constraint constraint)
        {
            return await _repository.AddAsync(constraint);
        }

        public async Task<Constraint> UpdateAsync(int id, Constraint constraint)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Constraint with id {id} not found.");

            existing.Name = constraint.Name;
            existing.Description = constraint.Description;
            existing.Type = constraint.Type;
            existing.Weight = constraint.Weight;
            existing.IsActive = constraint.IsActive;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity == null)
                throw new KeyNotFoundException($"Constraint with id {id} not found.");

            if (entity.IsBuiltIn)
                throw new InvalidOperationException("Yerleşik (built-in) kısıt silinemez.");

            await _repository.DeleteAsync(id);
        }
    }
}
