using System.ComponentModel.DataAnnotations;
using Entities;
using Entities.Enums;

namespace API.DTOs
{
    public record ExamProctorDto(int Id, int InstructorId, string InstructorName, string Role, bool IsAutoAssigned);

    public record ExamRoomDto(
        int Id,
        int RoomId,
        string RoomCode,
        short AllocatedStudents,
        IEnumerable<ExamProctorDto> Proctors
    );

    public record ExamSessionDto(
        int Id,
        int ExamId,
        int? ScenarioId,
        DateOnly ExamDate,
        int TimeSlotId,
        IEnumerable<ExamRoomDto> Rooms
    );

    public record ExamDto(
        int Id,
        int OfferingId,
        string CourseCode,
        string CourseName,
        string ExamType,
        short DurationMinutes,
        byte RequiredSlots,
        bool SpecialRoomReq,
        IEnumerable<ExamSessionDto> Sessions
    );

    public class ExamCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Açılan ders seçimi zorunludur.")]
        public int OfferingId { get; set; }

        [Required]
        public ExamType ExamType { get; set; } = ExamType.Vize;

        [Required, Range(30, 300)]
        public short DurationMinutes { get; set; } = 90;

        [Required, Range(1, 5)]
        public byte RequiredSlots { get; set; } = 1;

        public bool SpecialRoomReq { get; set; }
    }

    public class ExamSessionCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Sınav seçimi zorunludur.")]
        public int ExamId { get; set; }

        // Sweep #16: Manuel session yaratırken null gönderilebilir.
        // Solver-generated session'lar zaten kendi scenario'sunu set eder.
        public int? ScenarioId { get; set; }

        [Required]
        public DateOnly ExamDate { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Zaman dilimi seçimi zorunludur.")]
        public int TimeSlotId { get; set; }
    }

    public class ExamRoomCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Sınav oturumu seçimi zorunludur.")]
        public int ExamSessionId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Derslik seçimi zorunludur.")]
        public int RoomId { get; set; }

        [Required, Range(1, 500)]
        public short AllocatedStudents { get; set; }
    }

    public class ExamProctorCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Sınav dersliği seçimi zorunludur.")]
        public int ExamRoomId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Öğretim elemanı seçimi zorunludur.")]
        public int InstructorId { get; set; }

        [Required]
        public ProctorRole Role { get; set; } = ProctorRole.Gozetmen;

        public bool IsAutoAssigned { get; set; } = false;
    }

    public static class ExamMapping
    {
        public static ExamDto ToDto(this Exam entity)
        {
            return new ExamDto(
                entity.Id,
                entity.OfferingId,
                entity.Offering?.Course?.Code ?? string.Empty,
                entity.Offering?.Course?.Name ?? string.Empty,
                entity.ExamType.ToString(),
                entity.DurationMinutes,
                entity.RequiredSlots,
                entity.SpecialRoomReq,
                entity.Sessions?.Select(s => s.ToDto()) ?? Enumerable.Empty<ExamSessionDto>()
            );
        }

        public static ExamSessionDto ToDto(this ExamSession entity)
        {
            return new ExamSessionDto(
                entity.Id,
                entity.ExamId,
                entity.ScenarioId,
                entity.ExamDate,
                entity.TimeSlotId,
                entity.Rooms?.Select(r => r.ToDto()) ?? Enumerable.Empty<ExamRoomDto>()
            );
        }

        public static ExamRoomDto ToDto(this ExamRoom entity)
        {
            return new ExamRoomDto(
                entity.Id,
                entity.RoomId,
                entity.Room?.RoomNumber ?? string.Empty,
                entity.AllocatedStudents,
                entity.Proctors?.Select(p => p.ToDto()) ?? Enumerable.Empty<ExamProctorDto>()
            );
        }

        public static ExamProctorDto ToDto(this ExamProctor entity)
        {
            return new ExamProctorDto(
                entity.Id,
                entity.InstructorId,
                entity.Instructor != null
                    ? $"{entity.Instructor.FirstName} {entity.Instructor.LastName}"
                    : string.Empty,
                entity.Role.ToString(),
                entity.IsAutoAssigned
            );
        }

        public static void UpdateFromDto(this Exam entity, ExamCreateDto dto)
        {
            entity.OfferingId = dto.OfferingId;
            entity.ExamType = dto.ExamType;
            entity.DurationMinutes = dto.DurationMinutes;
            entity.RequiredSlots = dto.RequiredSlots;
            entity.SpecialRoomReq = dto.SpecialRoomReq;
        }
    }
}
