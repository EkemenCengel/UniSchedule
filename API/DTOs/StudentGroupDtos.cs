using System.ComponentModel.DataAnnotations;
using Entities;

namespace API.DTOs
{
    public record StudentGroupDto(
        int Id,
        string Code,
        string Name,
        int Year,
        int StudentCount,
        int DepartmentId,
        string? DepartmentName
    );

    public class StudentGroupCreateDto
    {
        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Range(1, 4)]
        public int Year { get; set; }

        [Range(1, 500)]
        public int StudentCount { get; set; }

        // Bölüm ZORUNLU (fakülte→üniversite zinciri). Range, seçilmemiş (0) durumu reddeder.
        [Range(1, int.MaxValue, ErrorMessage = "Bölüm seçimi zorunludur.")]
        public int DepartmentId { get; set; }
    }

    public static class StudentGroupMapping
    {
        public static StudentGroupDto ToDto(this StudentGroup entity)
        {
            return new StudentGroupDto(
                entity.Id,
                entity.Code,
                entity.Name,
                entity.Year,
                entity.StudentCount,
                entity.DepartmentId,
                entity.Department?.Name
            );
        }

        public static void UpdateFromDto(this StudentGroup entity, StudentGroupCreateDto dto)
        {
            entity.Code = dto.Code;
            entity.Name = dto.Name;
            entity.Year = dto.Year;
            entity.StudentCount = dto.StudentCount;
            entity.DepartmentId = dto.DepartmentId;
        }
    }
}
