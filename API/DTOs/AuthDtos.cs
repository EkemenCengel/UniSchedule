using System.ComponentModel.DataAnnotations;

namespace API.DTOs
{
    public class LoginRequestDto
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public record CurrentUserDto(
        string Id,
        string Username,
        string DisplayName,
        string Role,
        IReadOnlyList<string> Roles,
        int? UniversityId,
        int? FacultyId,
        int? DepartmentId,
        int? InstructorId
    );

    public record LoginResponseDto(string AccessToken, DateTime ExpiresAt, CurrentUserDto User);
}
