using Entities;
using Repositories;

namespace Services
{
    public class StudentService : IStudentService
    {
        private readonly IStudentRepository _repository;

        public StudentService(IStudentRepository repository)
        {
            _repository = repository;
        }

        /// <summary>
        /// Sweep #12 — şifresiz öğrenci girişi.
        /// Kimlik StudentNumber + DepartmentId + Year üçlüsünün eşleşmesiyle doğrulanır.
        /// Üçü de doğru değilse null döner; AuthController bunu generic bir 401 olarak çevirir.
        /// </summary>
        public Task<Student?> AuthenticateAsync(string studentNumber, int departmentId, int year)
        {
            return _repository.FindForLoginAsync(studentNumber, departmentId, year);
        }

        public Task<Student?> GetByIdAsync(int id) => _repository.GetDetailAsync(id);

        public Task<IEnumerable<Student>> GetAllAsync() => _repository.GetAllWithGroupAsync();

        public Task<Student> CreateAsync(Student student) => _repository.AddAsync(student);
    }
}
