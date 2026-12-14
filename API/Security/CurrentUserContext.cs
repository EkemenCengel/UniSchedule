using System.Security.Claims;

namespace API.Security
{
    public interface ICurrentUserContext
    {
        string? UserId { get; }
        string? Username { get; }
        string? Role { get; }
        int? DepartmentId { get; }
        int? InstructorId { get; }
        // Sweep #12 — Student rolü için claim'ler. ApplicationUser olmayan, şifresiz Student kayıtları
        // için JWT'ye doğrudan student_id / student_group_id koyulur.
        int? StudentId { get; }
        int? StudentGroupId { get; }
        string? StudentNumber { get; }
        bool IsAdmin();
        bool IsDepartmentCoordinator();
        /// <summary>Backward-compatible alias for IsDepartmentCoordinator().</summary>
        bool IsDepartmentHead();
        bool IsInstructor();
        bool IsAssistant();
        bool IsStudent();
        // Cross-department: Root ve SuperAdmin bütün bölümleri görür/yönetir.
        // Diğer roller (DepartmentCoordinator, Instructor, Assistant, Student) kendi DepartmentId'sine kısıtlanır.
        bool IsCrossDepartmentScope();
    }

    public class CurrentUserContext : ICurrentUserContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public CurrentUserContext(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

        public string? UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? User?.FindFirstValue(ClaimTypes.Name) ?? User?.FindFirstValue("sub");
        public string? Username => User?.FindFirstValue(ClaimTypes.Name) ?? User?.FindFirstValue("unique_name");
        public string? Role => User?.FindFirstValue(ClaimTypes.Role);

        public int? DepartmentId
        {
            get
            {
                var value = User?.FindFirstValue("department_id");
                return int.TryParse(value, out var id) ? id : null;
            }
        }

        public int? InstructorId
        {
            get
            {
                var value = User?.FindFirstValue("instructor_id");
                return int.TryParse(value, out var id) ? id : null;
            }
        }

        public int? StudentId
        {
            get
            {
                var value = User?.FindFirstValue("student_id");
                return int.TryParse(value, out var id) ? id : null;
            }
        }

        public int? StudentGroupId
        {
            get
            {
                var value = User?.FindFirstValue("student_group_id");
                return int.TryParse(value, out var id) ? id : null;
            }
        }

        public string? StudentNumber => User?.FindFirstValue("student_number");

        public bool IsAdmin() => Role == AppRoles.Root || Role == AppRoles.SuperAdmin;
        public bool IsDepartmentCoordinator() => Role == AppRoles.DepartmentCoordinator;
        /// <inheritdoc/>
        public bool IsDepartmentHead() => IsDepartmentCoordinator();
        public bool IsInstructor() => Role == AppRoles.Instructor;
        public bool IsAssistant() => Role == AppRoles.Assistant;
        public bool IsStudent() => Role == AppRoles.Student;
        public bool IsCrossDepartmentScope() => Role == AppRoles.Root || Role == AppRoles.SuperAdmin;
    }
}

