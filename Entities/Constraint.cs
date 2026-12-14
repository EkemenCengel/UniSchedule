using System.ComponentModel.DataAnnotations;
using Entities.Enums;

namespace Entities
{
    public class Constraint : BaseEntity
    {
        [Required]
        [MaxLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(2000)]
        public string Description { get; set; } = string.Empty;

        public ConstraintType Type { get; set; }

        public ConstraintScope Scope { get; set; } = ConstraintScope.Department;

        public bool CanToggle { get; set; }

        [Range(1, 1000)]
        public int Weight { get; set; } = 50;

        public ConstraintCategory Category { get; set; } = ConstraintCategory.Schedule;

        public bool IsActive { get; set; } = true;

        public bool IsBuiltIn { get; set; }

        public string? ParamSchema { get; set; }

        public virtual ICollection<Violation> Violations { get; set; } = new List<Violation>();
        public virtual ICollection<ConstraintInstance> Instances { get; set; } = new List<ConstraintInstance>();
    }
}
