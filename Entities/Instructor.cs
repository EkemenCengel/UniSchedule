using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    public class Instructor : BaseEntity
    {
        [MaxLength(50)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string LastName { get; set; } = string.Empty;

        [MaxLength(200)]
        public string Email { get; set; } = string.Empty;

        [MaxLength(450)]
        public string? ApplicationUserId { get; set; }

        public int DepartmentId { get; set; }

        public InstructorTitle? InstructorTitle { get; set; }

        [Range(0, 80)]
        public int MaxWeeklyHours { get; set; } = 40;

        public bool CanProctor { get; set; }

        public bool IsActive { get; set; } = true;

        [ForeignKey(nameof(DepartmentId))]
        public virtual Department Department { get; set; } = null!;

        public virtual ICollection<Offering> Offerings { get; set; } = new List<Offering>();
        public virtual ICollection<InstructorAvailability> Availabilities { get; set; } = new List<InstructorAvailability>();
        public virtual ICollection<InstructorUnavailability> Unavailabilities { get; set; } = new List<InstructorUnavailability>();
        public virtual ICollection<InstructorPreference> Preferences { get; set; } = new List<InstructorPreference>();
        public virtual ICollection<OfferingInstructor> OfferingInstructors { get; set; } = new List<OfferingInstructor>();
        public virtual ICollection<ExamProctor> ExamProctors { get; set; } = new List<ExamProctor>();

        [NotMapped]
        public string FullName => string.Join(' ', new[] { Title, FirstName, LastName }.Where(x => !string.IsNullOrWhiteSpace(x)));
    }
}
