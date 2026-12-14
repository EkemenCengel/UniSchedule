using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    [Table("university")]
    public class University : BaseEntity
    {
        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        public virtual ICollection<Faculty> Faculties { get; set; } = new List<Faculty>();
        public virtual ICollection<AcademicTerm> AcademicTerms { get; set; } = new List<AcademicTerm>();
    }
}
