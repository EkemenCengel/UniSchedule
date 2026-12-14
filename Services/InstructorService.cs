using Entities;
using Repositories;

namespace Services
{
    public class InstructorService : IInstructorService
    {
        private readonly IInstructorRepository _repository;

        public InstructorService(IInstructorRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Instructor>> GetAllAsync()
        {
            return await _repository.GetAllWithDepartmentAsync();
        }

        public async Task<Instructor?> GetByIdAsync(int id)
        {
            return await _repository.GetDetailAsync(id);
        }

        public async Task<Instructor> CreateAsync(Instructor instructor)
        {
            // Soft-delete + unique-index pattern: Instructor.Email DB-level unique index'e sahip.
            // Eski bir kayıt soft-deleted ise INSERT "Duplicate entry" 500 üretirdi; AddOrRestoreAsync
            // soft-deleted kalıntıyı diriltip günceller, gerçek aktif duplicate'i ise friendly
            // InvalidOperationException ile reddeder (middleware → 400).
            return await _repository.AddOrRestoreAsync(instructor, x => x.Email == instructor.Email);
        }

        public async Task<Instructor> UpdateAsync(int id, Instructor instructor)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Instructor with id {id} not found.");

            existing.Title = instructor.Title;
            existing.FirstName = instructor.FirstName;
            existing.LastName = instructor.LastName;
            existing.Email = instructor.Email;
            existing.DepartmentId = instructor.DepartmentId;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Instructor with id {id} not found.");

            await _repository.DeleteAsync(id);
        }

        public async Task<IEnumerable<InstructorAvailability>> GetAvailabilityAsync(int instructorId)
        {
            return await _repository.GetAvailabilityAsync(instructorId);
        }

        public async Task SetAvailabilityAsync(int instructorId, IEnumerable<InstructorAvailability> slots)
        {
            await _repository.ReplaceAvailabilityAsync(instructorId, slots);
        }
    }
}
