using System.ComponentModel.DataAnnotations;
using Entities;

namespace API.DTOs
{
    public record ConstraintSettingDto(
        int Id,
        int SemesterId,
        int MaxDailyHours,
        TimeSpan? LunchBreakStart,
        TimeSpan? LunchBreakEnd,
        DateTime? AvailabilityStart,
        DateTime? AvailabilityEnd,
        int DefaultSolveTimeout
    );

    public class ConstraintSettingCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Dönem seçimi zorunludur.")]
        public int SemesterId { get; set; }

        [Range(1, 16)]
        public int MaxDailyHours { get; set; } = 8;

        public TimeSpan? LunchBreakStart { get; set; }
        public TimeSpan? LunchBreakEnd { get; set; }
        public DateTime? AvailabilityStart { get; set; }
        public DateTime? AvailabilityEnd { get; set; }

        [Range(10, 3600)]
        public int DefaultSolveTimeout { get; set; } = 120;
    }

    public static class ConstraintSettingMapping
    {
        public static ConstraintSettingDto ToDto(this ConstraintSetting entity)
        {
            return new ConstraintSettingDto(
                entity.Id,
                entity.SemesterId,
                entity.MaxDailyHours,
                entity.LunchBreakStart,
                entity.LunchBreakEnd,
                entity.AvailabilityStart,
                entity.AvailabilityEnd,
                entity.DefaultSolveTimeout
            );
        }

        public static void UpdateFromDto(this ConstraintSetting entity, ConstraintSettingCreateDto dto)
        {
            entity.SemesterId = dto.SemesterId;
            entity.MaxDailyHours = dto.MaxDailyHours;
            entity.LunchBreakStart = dto.LunchBreakStart;
            entity.LunchBreakEnd = dto.LunchBreakEnd;
            entity.AvailabilityStart = dto.AvailabilityStart;
            entity.AvailabilityEnd = dto.AvailabilityEnd;
            entity.DefaultSolveTimeout = dto.DefaultSolveTimeout;
        }
    }
}
