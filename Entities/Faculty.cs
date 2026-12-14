using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    [Table("faculty")]
    public class Faculty : BaseEntity
    {
        public int UniversityId { get; set; }

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [ForeignKey(nameof(UniversityId))]
        public virtual University University { get; set; } = null!;

        public virtual ICollection<Department> Departments { get; set; } = new List<Department>();
        public virtual ICollection<Room> Rooms { get; set; } = new List<Room>();
    }
}
