using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    public class Violation : BaseEntity
    {
        public int? ScheduleId { get; set; }
        public int ConstraintId { get; set; }
        public int? OfferingId { get; set; }
        public int? AssignmentId { get; set; }
        public int? ConstraintInstanceId { get; set; }

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        public int Penalty { get; set; }

        public ConstraintType Type { get; set; }

        [ForeignKey(nameof(ScheduleId))]
        public virtual Schedule? Schedule { get; set; }

        [ForeignKey(nameof(ConstraintId))]
        public virtual Constraint Constraint { get; set; } = null!;

        [ForeignKey(nameof(OfferingId))]
        public virtual Offering? Offering { get; set; }

        [ForeignKey(nameof(AssignmentId))]
        public virtual ScheduleEntry? Assignment { get; set; }

        [ForeignKey(nameof(ConstraintInstanceId))]
        public virtual ConstraintInstance? ConstraintInstance { get; set; }
    }
}
