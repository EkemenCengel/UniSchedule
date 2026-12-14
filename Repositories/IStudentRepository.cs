using Entities;

namespace Repositories
{
    public interface IStudentRepository : IGenericRepository<Student>
    {
        /// <summary>
        /// Öğrenci numarası + dept + yıl üçlüsünü doğrular. Eşleşme bulunursa StudentGroup ile birlikte döner.
        /// </summary>
        Task<Student?> FindForLoginAsync(string studentNumber, int departmentId, int year);

        /// <summary>UI listesi (StudentGroup ile birlikte).</summary>
        Task<IEnumerable<Student>> GetAllWithGroupAsync();

        Task<Student?> GetDetailAsync(int id);
    }
}
