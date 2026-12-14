using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    [Table("schedule_assignment")]
    public class ScheduleAssignment : BaseEntity
    {
        public int ScenarioId { get; set; }
        public int OfferingId { get; set; }
        public int TimeSlotId { get; set; }
        public int RoomId { get; set; }
        public byte SessionIndex { get; set; }
        public bool IsManualOverride { get; set; }

        [ForeignKey(nameof(ScenarioId))]
        public virtual ScheduleScenario Scenario { get; set; } = null!;

        [ForeignKey(nameof(OfferingId))]
        public virtual Offering Offering { get; set; } = null!;

        [ForeignKey(nameof(TimeSlotId))]
        public virtual TimeSlot TimeSlot { get; set; } = null!;

        [ForeignKey(nameof(RoomId))]
        public virtual Room Room { get; set; } = null!;

        public virtual ICollection<AssignmentViolation> Violations { get; set; } = new List<AssignmentViolation>();
    }
}
