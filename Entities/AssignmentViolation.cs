using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("assignment_violation")]
    public class AssignmentViolation : BaseEntity
    {
        public int AssignmentId { get; set; }
        public int DefinitionId { get; set; }
        public int? InstanceId { get; set; }
        public ConstraintType ViolationType { get; set; } = ConstraintType.Hard;
        public int PenaltyScore { get; set; }
        public string? Description { get; set; }

        [ForeignKey(nameof(AssignmentId))]
        public virtual ScheduleAssignment Assignment { get; set; } = null!;

        [ForeignKey(nameof(DefinitionId))]
        public virtual ConstraintDefinition Definition { get; set; } = null!;

        [ForeignKey(nameof(InstanceId))]
        public virtual ConstraintInstance? Instance { get; set; }
    }
}
