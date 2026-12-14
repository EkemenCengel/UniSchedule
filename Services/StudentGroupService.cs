using Entities;
using Repositories;

namespace Services
{
    public class StudentGroupService : IStudentGroupService
    {
        private readonly IStudentGroupRepository _repository;

        public StudentGroupService(IStudentGroupRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<StudentGroup>> GetAllAsync()
        {
            return await _repository.GetAllWithDepartmentAsync();
        }

        public async Task<StudentGroup?> GetByIdAsync(int id)
        {
            return await _repository.GetDetailAsync(id);
        }

        public async Task<StudentGroup> CreateAsync(StudentGroup group)
        {
            return await _repository.AddAsync(group);
        }

        public async Task<StudentGroup> UpdateAsync(int id, StudentGroup group)
        {
            var existing = await _repository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException($"Student group with id {id} not found.");

            existing.Code = group.Code;
            existing.Name = group.Name;
            existing.Year = group.Year;
            existing.StudentCount = group.StudentCount;
            existing.DepartmentId = group.DepartmentId;

            return await _repository.UpdateAsync(existing);
        }

        public async Task DeleteAsync(int id)
        {
            var exists = await _repository.ExistsAsync(id);
            if (!exists)
                throw new KeyNotFoundException($"Student group with id {id} not found.");

            await _repository.DeleteAsync(id);
        }
    }
}
