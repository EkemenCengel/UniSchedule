using Entities;

namespace Services
{
    public interface IStudentGroupService
    {
        Task<IEnumerable<StudentGroup>> GetAllAsync();
        Task<StudentGroup?> GetByIdAsync(int id);
        Task<StudentGroup> CreateAsync(StudentGroup group);
        Task<StudentGroup> UpdateAsync(int id, StudentGroup group);
        Task DeleteAsync(int id);
    }
}
