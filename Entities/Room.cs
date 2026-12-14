using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    public class Room : BaseEntity
    {
        [MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Range(1, 1000)]
        public int Capacity { get; set; }

        public RoomType RoomType { get; set; } = RoomType.Classroom;

        [MaxLength(100)]
        public string Building { get; set; } = string.Empty;

        public int? FacultyId { get; set; }

        [MaxLength(20)]
        public string RoomNumber { get; set; } = string.Empty;

        [Range(0, 1000)]
        public int CapacityLecture { get; set; }

        [Range(0, 1000)]
        public int CapacityExam { get; set; }

        [MaxLength(100)]
        public string? Campus { get; set; }

        public int? FloorNumber { get; set; }

        public bool IsActive { get; set; } = true;

        [ForeignKey(nameof(FacultyId))]
        public virtual Faculty? Faculty { get; set; }

        public virtual ICollection<ScheduleEntry> ScheduleEntries { get; set; } = new List<ScheduleEntry>();
        public virtual ICollection<RoomFeature> Features { get; set; } = new List<RoomFeature>();
        public virtual ICollection<ScheduleAssignment> ScenarioAssignments { get; set; } = new List<ScheduleAssignment>();
        public virtual ICollection<ExamRoom> ExamRooms { get; set; } = new List<ExamRoom>();
    }
}
