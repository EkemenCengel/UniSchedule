using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("constraint_definition")]
    public class ConstraintDefinition : BaseEntity
    {
        [Required]
        [MaxLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public ConstraintScope Scope { get; set; } = ConstraintScope.University;

        public ConstraintType DefaultType { get; set; } = ConstraintType.Hard;

        public bool CanToggle { get; set; }

        public short? DefaultWeight { get; set; }

        public ConstraintCategory Category { get; set; } = ConstraintCategory.Schedule;

        public string? ParamSchema { get; set; }

        public virtual ICollection<ConstraintInstance> Instances { get; set; } = new List<ConstraintInstance>();
    }
}
