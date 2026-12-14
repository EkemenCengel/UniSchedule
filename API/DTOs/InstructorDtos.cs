using System.ComponentModel.DataAnnotations;
using Entities;

namespace API.DTOs
{
    public record InstructorDto(
        int Id,
        string Title,
        string FirstName,
        string LastName,
        string Email,
        int DepartmentId,
        string? DepartmentName,
        string FullName
    );

    public class InstructorCreateDto
    {
        [MaxLength(50)]
        public string Title { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required, MaxLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required, EmailAddress, MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        // Bölüm ZORUNLU: öğretim elemanı bir bölüme (dolayısıyla fakülte→üniversiteye) bağlı olmalı.
        // [Required] non-nullable int için no-op olduğundan (0 değeri geçer ve FK hatası verir),
        // Range ile 0/seçilmemiş durum temiz bir doğrulama mesajıyla reddedilir.
        [Range(1, int.MaxValue, ErrorMessage = "Bölüm seçimi zorunludur.")]
        public int DepartmentId { get; set; }
    }

    public static class InstructorMapping
    {
        public static InstructorDto ToDto(this Instructor entity)
        {
            return new InstructorDto(
                entity.Id,
                entity.Title,
                entity.FirstName,
                entity.LastName,
                entity.Email,
                entity.DepartmentId,
                entity.Department?.Name,
                entity.FullName
            );
        }

        public static void UpdateFromDto(this Instructor entity, InstructorCreateDto dto)
        {
            entity.Title = dto.Title;
            entity.FirstName = dto.FirstName;
            entity.LastName = dto.LastName;
            entity.Email = dto.Email;
            entity.DepartmentId = dto.DepartmentId;
        }
    }
}
