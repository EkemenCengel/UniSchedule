using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    public class Department : BaseEntity
    {
        [Required]
        [MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        public int? FacultyId { get; set; }

        [NotMapped]
        public string Faculty
        {
            get => FacultyEntity?.Name ?? string.Empty;
            set { }
        }

        [ForeignKey(nameof(FacultyId))]
        public virtual Faculty? FacultyEntity { get; set; }

        public virtual ICollection<Course> Courses { get; set; } = new List<Course>();
        public virtual ICollection<Instructor> Instructors { get; set; } = new List<Instructor>();
        public virtual ICollection<StudentGroup> StudentGroups { get; set; } = new List<StudentGroup>();
        public virtual ICollection<AcademicProgram> Programs { get; set; } = new List<AcademicProgram>();
        public virtual ICollection<CourseDepartment> CourseDepartments { get; set; } = new List<CourseDepartment>();
    }
}
