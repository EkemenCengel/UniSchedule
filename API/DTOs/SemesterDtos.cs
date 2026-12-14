using System.ComponentModel.DataAnnotations;
using Entities.Enums;

namespace API.DTOs
{
    public record SemesterDto(
        int Id,
        int Year,
        SemesterPeriod Period,
        string Name,
        bool IsActive,
        DateTime? StartDate,
        DateTime? EndDate
    );

    public class SemesterCreateDto
    {
        [Range(2000, 2100)]
        public int Year { get; set; }

        [Required]
        public SemesterPeriod Period { get; set; }

        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }

    public static class SemesterMapping
    {
        public static SemesterDto ToDto(this Entities.Semester entity)
        {
            return new SemesterDto(
                entity.Id,
                entity.Year,
                entity.Period,
                entity.Name,
                entity.IsActive,
                entity.StartDate,
                entity.EndDate
            );
        }

        public static void UpdateFromDto(this Entities.Semester entity, SemesterCreateDto dto)
        {
            entity.Year = dto.Year;
            entity.Period = dto.Period;
            entity.Name = dto.Name ?? string.Empty;
            entity.IsActive = dto.IsActive;
            entity.StartDate = dto.StartDate;
            entity.EndDate = dto.EndDate;
        }
    }
}
