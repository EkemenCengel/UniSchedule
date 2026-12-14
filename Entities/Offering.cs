using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    public class Offering : BaseEntity
    {
        public int CourseId { get; set; }
        public int InstructorId { get; set; }
        public int StudentGroupId { get; set; }
        public int TermId { get; set; }

        [Range(1, 10)]
        public int WeeklySessionCount { get; set; } = 1;

        [Range(1, 6)]
        public int SessionDurationSlots { get; set; } = 1;

        public RoomType RequiredRoomType { get; set; } = RoomType.Classroom;

        public bool MustBeConsecutive { get; set; }

        [MaxLength(10)]
        public string? SectionLabel { get; set; }

        [Range(0, 2000)]
        public int ExpectedEnrollment { get; set; }

        [MaxLength(20)]
        public string SessionPattern { get; set; } = string.Empty;

        public bool IsFixedTime { get; set; }

        [MaxLength(20)]
        public string SnapCourseCode { get; set; } = string.Empty;

        [MaxLength(200)]
        public string SnapCourseName { get; set; } = string.Empty;

        public int SnapTotalHours { get; set; }
        public int SnapTheoryHours { get; set; }
        public int SnapLabHours { get; set; }

        [ForeignKey(nameof(CourseId))]
        public virtual Course Course { get; set; } = null!;

        [ForeignKey(nameof(InstructorId))]
        public virtual Instructor Instructor { get; set; } = null!;

        [ForeignKey(nameof(StudentGroupId))]
        public virtual StudentGroup StudentGroup { get; set; } = null!;

        [NotMapped]
        public int SemesterId
        {
            get => TermId;
            set => TermId = value;
        }

        [ForeignKey(nameof(TermId))]
        public virtual AcademicTerm Semester { get; set; } = null!;

        [NotMapped]
        public AcademicTerm Term
        {
            get => Semester;
            set => Semester = value;
        }

        public virtual ICollection<ScheduleEntry> ScheduleEntries { get; set; } = new List<ScheduleEntry>();
        public virtual ICollection<OfferingSession> Sessions { get; set; } = new List<OfferingSession>();
        public virtual ICollection<OfferingGroup> Groups { get; set; } = new List<OfferingGroup>();
        public virtual ICollection<OfferingInstructor> Instructors { get; set; } = new List<OfferingInstructor>();
        public virtual ICollection<Exam> Exams { get; set; } = new List<Exam>();
    }
}
