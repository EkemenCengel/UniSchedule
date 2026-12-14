using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    public class Course : BaseEntity
    {
        [Required]
        [MaxLength(20)]
        public string Code { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        public int? CurriculumId { get; set; }
        public int DepartmentId { get; set; }

        [Range(1, 8)]
        public int YearLevel { get; set; }

        public SemesterPeriod SemesterType { get; set; } = SemesterPeriod.Guz;

        [Range(0, 20)]
        public int TotalHours { get; set; }

        [Range(0, 20)]
        public int TheoryHours { get; set; }

        [Range(0, 20)]
        public int LabHours { get; set; }

        public RoomType? RequiredRoomType { get; set; }

        public bool IsShared { get; set; }

        public bool IsElective { get; set; }

        [NotMapped]
        public int HoursTheory
        {
            get => TheoryHours;
            set => TheoryHours = value;
        }

        [NotMapped]
        public int HoursLab
        {
            get => LabHours;
            set => LabHours = value;
        }

        [NotMapped]
        public bool RequiresLab
        {
            get => RequiredRoomType == RoomType.Lab || LabHours > 0;
            set
            {
                if (value && RequiredRoomType is null)
                {
                    RequiredRoomType = RoomType.Lab;
                }
            }
        }

        [ForeignKey(nameof(CurriculumId))]
        public virtual Curriculum? Curriculum { get; set; }

        [ForeignKey(nameof(DepartmentId))]
        public virtual Department? Department { get; set; }

        public virtual ICollection<Offering> Offerings { get; set; } = new List<Offering>();
        public virtual ICollection<CourseDepartment> CourseDepartments { get; set; } = new List<CourseDepartment>();
        public virtual ICollection<CourseEquivalence> PrimaryEquivalences { get; set; } = new List<CourseEquivalence>();
        public virtual ICollection<CourseEquivalence> SecondaryEquivalences { get; set; } = new List<CourseEquivalence>();
    }
}
