using System.ComponentModel.DataAnnotations;
using Entities;

namespace API.DTOs
{
    public record CourseDto(
        int Id,
        string Code,
        string Name,
        int HoursTheory,
        int HoursLab,
        bool RequiresLab,
        int DepartmentId,
        string? DepartmentName
    );

    public class CourseCreateDto
    {
        [Required, MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Range(0, 10)]
        public int HoursTheory { get; set; }

        [Range(0, 10)]
        public int HoursLab { get; set; }

        public bool RequiresLab { get; set; }

        // Bölüm ZORUNLU (fakülte→üniversite zinciri). Range, seçilmemiş (0) durumu reddeder.
        [Range(1, int.MaxValue, ErrorMessage = "Bölüm seçimi zorunludur.")]
        public int DepartmentId { get; set; }
    }

    public static class CourseMapping
    {
        public static CourseDto ToDto(this Course entity)
        {
            return new CourseDto(
                entity.Id,
                entity.Code,
                entity.Name,
                entity.HoursTheory,
                entity.HoursLab,
                entity.RequiresLab,
                entity.DepartmentId,
                entity.Department?.Name
            );
        }

        public static void UpdateFromDto(this Course entity, CourseCreateDto dto)
        {
            entity.Code = dto.Code;
            entity.Name = dto.Name;
            entity.HoursTheory = dto.HoursTheory;
            entity.HoursLab = dto.HoursLab;
            entity.RequiresLab = dto.RequiresLab;
            entity.DepartmentId = dto.DepartmentId;
        }
    }
}
