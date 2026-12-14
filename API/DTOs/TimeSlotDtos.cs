using System.ComponentModel.DataAnnotations;
using Entities;

namespace API.DTOs
{
    public record TimeSlotDto(
        int Id,
        DayOfWeek DayOfWeek,
        TimeSpan StartTime,
        TimeSpan EndTime,
        int SlotOrder
    );

    public class TimeSlotCreateDto
    {
        [Required]
        public DayOfWeek DayOfWeek { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Range(1, 20)]
        public int SlotOrder { get; set; }
    }

    public static class TimeSlotMapping
    {
        public static TimeSlotDto ToDto(this TimeSlot entity)
        {
            return new TimeSlotDto(
                entity.Id,
                entity.DayOfWeek,
                entity.StartTime,
                entity.EndTime,
                entity.SlotOrder
            );
        }

        public static void UpdateFromDto(this TimeSlot entity, TimeSlotCreateDto dto)
        {
            entity.DayOfWeek = dto.DayOfWeek;
            entity.StartTime = dto.StartTime;
            entity.EndTime = dto.EndTime;
            entity.SlotOrder = dto.SlotOrder;
        }
    }
}
