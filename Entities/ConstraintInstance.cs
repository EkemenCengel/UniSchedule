using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("constraint_instance")]
    public class ConstraintInstance : BaseEntity
    {
        public int DefinitionId { get; set; }
        public int TermId { get; set; }
        public int? ScopeEntityId { get; set; }
        public ConstraintType? OverrideType { get; set; }
        public short? OverrideWeight { get; set; }
        public bool IsActive { get; set; } = true;

        [ForeignKey(nameof(DefinitionId))]
        public virtual ConstraintDefinition Definition { get; set; } = null!;

        [ForeignKey(nameof(TermId))]
        public virtual AcademicTerm Term { get; set; } = null!;

        public virtual ICollection<ConstraintParam> Parameters { get; set; } = new List<ConstraintParam>();
        public virtual ICollection<AssignmentViolation> Violations { get; set; } = new List<AssignmentViolation>();
    }
}
