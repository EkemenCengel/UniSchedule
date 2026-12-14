using Microsoft.EntityFrameworkCore;
using Entities;
using Repositories.Data;

namespace Repositories
{
    public class StudentRepository : GenericRepository<Student>, IStudentRepository
    {
        public StudentRepository(AppDbContext context) : base(context) { }

        public async Task<Student?> FindForLoginAsync(string studentNumber, int departmentId, int year)
        {
            // StudentNumber unique — önce numarayı bul, sonra dept+year doğrula.
            // Bu yöntemle audit log'da hangi numarayla denendiği bilinir.
            return await _dbSet
                .Include(s => s.StudentGroup)
                .Where(s => s.StudentNumber == studentNumber
                            && s.StudentGroup != null
                            && s.StudentGroup.DepartmentId == departmentId
                            && s.StudentGroup.Year == year)
                .FirstOrDefaultAsync();
        }

        public async Task<IEnumerable<Student>> GetAllWithGroupAsync()
        {
            return await _dbSet
                .Include(s => s.StudentGroup)
                    .ThenInclude(g => g!.Department)
                .OrderBy(s => s.StudentNumber)
                .ToListAsync();
        }

        public async Task<Student?> GetDetailAsync(int id)
        {
            return await _dbSet
                .Include(s => s.StudentGroup)
                    .ThenInclude(g => g!.Department)
                .FirstOrDefaultAsync(s => s.Id == id);
        }
    }
}
