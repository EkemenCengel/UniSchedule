using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    [Table("course_department")]
    public class CourseDepartment : BaseEntity
    {
        public int CourseId { get; set; }
        public int DepartmentId { get; set; }

        [ForeignKey(nameof(CourseId))]
        public virtual Course Course { get; set; } = null!;

        [ForeignKey(nameof(DepartmentId))]
        public virtual Department Department { get; set; } = null!;
    }
}
