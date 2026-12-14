using Entities;

namespace Repositories
{
    public interface IStudentGroupRepository : IGenericRepository<StudentGroup>
    {
        Task<IEnumerable<StudentGroup>> GetAllWithDepartmentAsync();
        Task<StudentGroup?> GetDetailAsync(int id);
    }
}
