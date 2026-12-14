using System.ComponentModel.DataAnnotations;

namespace API.Contracts
{
    public class CreateUserRequest
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = string.Empty;

        public int? DepartmentId { get; set; }
        public int? InstructorId { get; set; }
    }

    public class UpdateUserRequest
    {
        [Required]
        public string DisplayName { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Role { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
        public int? DepartmentId { get; set; }
        public int? InstructorId { get; set; }
    }

    public record UserContract(
        string Id,
        string Username,
        string Email,
        string DisplayName,
        string Role,
        IReadOnlyList<string> Roles,
        bool IsActive,
        int? UniversityId,
        int? FacultyId,
        int? DepartmentId,
        int? InstructorId
    );

    public record RoleContract(string Name);
}
