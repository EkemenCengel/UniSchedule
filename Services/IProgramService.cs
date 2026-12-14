using Entities;

namespace Services
{
    public interface IProgramService
    {
        Task<IEnumerable<AcademicProgram>> GetAllAsync();
        Task<IEnumerable<AcademicProgram>> GetByDepartmentAsync(int departmentId);
        Task<AcademicProgram?> GetByIdAsync(int id);
        Task<AcademicProgram> CreateAsync(AcademicProgram program);
        Task<AcademicProgram> UpdateAsync(int id, AcademicProgram program);
        Task DeleteAsync(int id);
    }
}
