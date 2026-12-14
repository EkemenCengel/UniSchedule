using Microsoft.AspNetCore.Identity;

namespace Repositories.Identity
{
    public class ApplicationUser : IdentityUser
    {
        public string DisplayName { get; set; } = string.Empty;
        public int? UniversityId { get; set; }
        public int? FacultyId { get; set; }
        public int? DepartmentId { get; set; }
        public int? ProgramId { get; set; }
        public int? CurriculumId { get; set; }
        public int? InstructorId { get; set; }
        public bool IsActive { get; set; } = true;
    }
}
