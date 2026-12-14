using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("schedule_scenario")]
    public class ScheduleScenario : BaseEntity
    {
        public int TermId { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        public ScheduleStatus Status { get; set; } = ScheduleStatus.Draft;
        public int? TotalPenalty { get; set; }
        public int? HardViolations { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public bool Locked { get; set; }

        [ForeignKey(nameof(TermId))]
        public virtual AcademicTerm Term { get; set; } = null!;

        public virtual ICollection<ScheduleAssignment> Assignments { get; set; } = new List<ScheduleAssignment>();
        public virtual ICollection<ExamSession> ExamSessions { get; set; } = new List<ExamSession>();
        public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
    }
}
