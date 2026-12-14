using System.ComponentModel.DataAnnotations;

namespace API.Contracts
{
    public class LoginRequest
    {
        [Required]
        public string Username { get; set; } = string.Empty;

        [Required]
        public string Password { get; set; } = string.Empty;
    }

    public class ChangePasswordRequest
    {
        [Required]
        public string CurrentPassword { get; set; } = string.Empty;

        [Required]
        [MinLength(8, ErrorMessage = "Şifre en az 8 karakter olmalı.")]
        public string NewPassword { get; set; } = string.Empty;
    }

    public class ForgotPasswordRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordRequest
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;

        [Required]
        [MinLength(8, ErrorMessage = "Şifre en az 8 karakter olmalı.")]
        public string NewPassword { get; set; } = string.Empty;
    }

    public record CurrentUserContract(
        string Id,
        string Username,
        string DisplayName,
        string Role,
        IReadOnlyList<string> Roles,
        int? UniversityId,
        int? FacultyId,
        int? DepartmentId,
        int? InstructorId,
        // Sweep #12 — Student rolü için. Diğer roller için null.
        int? StudentId = null,
        int? StudentGroupId = null,
        string? StudentNumber = null
    );

    public record LoginResponseContract(
        string AccessToken,
        DateTime ExpiresAt,
        CurrentUserContract User
    );

    /// <summary>
    /// Sweep #12 — şifresiz öğrenci girişi. Üç bilgi (numara + bölüm + sınıf) eşleşmeli.
    /// </summary>
    public class StudentLoginRequest
    {
        [Required]
        [MaxLength(20)]
        public string StudentNumber { get; set; } = string.Empty;

        [Required]
        [Range(1, int.MaxValue, ErrorMessage = "Bölüm seçimi gereklidir.")]
        public int DepartmentId { get; set; }

        [Required]
        [Range(1, 8, ErrorMessage = "Sınıf 1-8 arası olmalıdır.")]
        public int Year { get; set; }
    }
}
