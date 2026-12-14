using Entities;
using Repositories;

namespace Services
{
    public class SemesterService : ISemesterService
    {
        private readonly ISemesterRepository _repository;

        public SemesterService(ISemesterRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Semester>> GetAllAsync()
        {
            return await _repository.GetAllOrderedAsync();
        }

        public async Task<Semester?> GetActiveAsync()
        {
            return await _repository.GetActiveAsync();
        }

        public async Task<Semester?> GetByIdAsync(int id)
        {
            return await _repository.GetByIdAsync(id);
        }

        public async Task<Semester> CreateAsync(Semester semester)
        {
            return await _repository.AddAsync(semester);
        }

        public async Task<Semester> UpdateAsync(int id, Semester semester)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Semester with id {id} not found.");

            existing.Year = semester.Year;
            existing.Period = semester.Period;
            existing.Name = semester.Name;
            existing.IsActive = semester.IsActive;
            existing.StartDate = semester.StartDate;
            existing.EndDate = semester.EndDate;

            // Eğer aktif seçildiyse diğer aktifleri pasif yap
            if (semester.IsActive)
            {
                var all = await _repository.GetAllAsync();
                foreach (var s in all)
                {
                    if (s.Id != existing.Id && s.IsActive)
                    {
                        s.IsActive = false;
                        await _repository.UpdateAsync(s);
                    }
                }
            }

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Semester with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
