using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories;

namespace Services
{
    public class DepartmentService : IDepartmentService
    {
        private readonly IDepartmentRepository _repository;

        public DepartmentService(IDepartmentRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<Department>> GetAllAsync()
        {
            return await _repository.GetAllWithRelationsAsync();
        }

        public async Task<Department?> GetByIdAsync(int id)
        {
            return await _repository.GetDetailAsync(id);
        }

        public async Task<Department> CreateAsync(Department department)
        {
            // Soft-delete pattern: DB-level unique index (FacultyId, Code) var. Soft-deleted
            // satır INSERT'i bloke ediyordu. AddOrRestoreAsync soft-deleted match'i diriltir,
            // aktif duplicate'i 400 ile reddeder.
            return await _repository.AddOrRestoreAsync(
                department,
                x => x.FacultyId == department.FacultyId && x.Code == department.Code);
        }

        public async Task<Department> UpdateAsync(int id, Department department)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Department with id {id} not found.");

            existing.Code = department.Code;
            existing.Name = department.Name;
            // FacultyId ile bağla (eski existing.Faculty = ... no-op olduğu için fakülte
            // güncellemesi sessizce kayboluyordu — gizli bug düzeltmesi).
            existing.FacultyId = department.FacultyId;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Department with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
