using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    [Table("constraint_param")]
    public class ConstraintParam : BaseEntity
    {
        public int InstanceId { get; set; }

        [Required]
        [MaxLength(50)]
        public string ParamKey { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string ParamValue { get; set; } = string.Empty;

        [ForeignKey(nameof(InstanceId))]
        public virtual ConstraintInstance Instance { get; set; } = null!;
    }
}
