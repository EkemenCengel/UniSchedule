using System.ComponentModel.DataAnnotations;
using Entities;
using Entities.Enums;

namespace API.DTOs
{
    public record OfferingDto(
        int Id,
        int CourseId,
        string? CourseCode,
        string? CourseName,
        int InstructorId,
        string? InstructorName,
        int StudentGroupId,
        string? StudentGroupCode,
        int SemesterId,
        int WeeklySessionCount,
        int SessionDurationSlots,
        RoomType RequiredRoomType,
        bool MustBeConsecutive,
        int? CourseDepartmentId
    );

    public class OfferingCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Ders seçimi zorunludur.")]
        public int CourseId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Öğretim elemanı seçimi zorunludur.")]
        public int InstructorId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Öğrenci grubu seçimi zorunludur.")]
        public int StudentGroupId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Dönem seçimi zorunludur.")]
        public int SemesterId { get; set; }

        [Range(1, 10)]
        public int WeeklySessionCount { get; set; } = 1;

        [Range(1, 6)]
        public int SessionDurationSlots { get; set; } = 1;

        public RoomType RequiredRoomType { get; set; } = RoomType.Classroom;

        public bool MustBeConsecutive { get; set; }
    }

    public static class OfferingMapping
    {
        public static OfferingDto ToDto(this Offering entity)
        {
            return new OfferingDto(
                entity.Id,
                entity.CourseId,
                entity.Course?.Code,
                entity.Course?.Name,
                entity.InstructorId,
                entity.Instructor?.FullName,
                entity.StudentGroupId,
                entity.StudentGroup?.Code,
                entity.SemesterId,
                entity.WeeklySessionCount,
                entity.SessionDurationSlots,
                entity.RequiredRoomType,
                entity.MustBeConsecutive,
                entity.Course?.DepartmentId
            );
        }

        public static void UpdateFromDto(this Offering entity, OfferingCreateDto dto)
        {
            entity.CourseId = dto.CourseId;
            entity.InstructorId = dto.InstructorId;
            entity.StudentGroupId = dto.StudentGroupId;
            entity.SemesterId = dto.SemesterId;
            entity.WeeklySessionCount = dto.WeeklySessionCount;
            entity.SessionDurationSlots = dto.SessionDurationSlots;
            entity.RequiredRoomType = dto.RequiredRoomType;
            entity.MustBeConsecutive = dto.MustBeConsecutive;
        }
    }
}
