using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    public class Schedule : BaseEntity
    {
        public int SemesterId { get; set; }

        public ScheduleStatus Status { get; set; } = ScheduleStatus.Draft;

        public bool IsFeasible { get; set; }

        public int HardViolations { get; set; }

        public int SoftScore { get; set; }

        public double SolveDuration { get; set; }

        public DateTime? PublishedAt { get; set; }

        [MaxLength(200)]
        public string? Name { get; set; }

        public int? TotalPenalty { get; set; }

        [MaxLength(450)]
        public string? CreatedBy { get; set; }

        [MaxLength(450)]
        public string? UpdatedBy { get; set; }

        public DateTime? ApprovedAt { get; set; }

        public bool Locked { get; set; }

        [ForeignKey(nameof(SemesterId))]
        public virtual Semester Semester { get; set; } = null!;

        public virtual ICollection<ScheduleEntry> Entries { get; set; } = new List<ScheduleEntry>();
        public virtual ICollection<Violation> Violations { get; set; } = new List<Violation>();
    }
}
