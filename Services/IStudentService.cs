using Entities;

namespace Services
{
    public interface IStudentService
    {
        Task<Student?> AuthenticateAsync(string studentNumber, int departmentId, int year);
        Task<Student?> GetByIdAsync(int id);
        Task<IEnumerable<Student>> GetAllAsync();
        Task<Student> CreateAsync(Student student);
    }
}
