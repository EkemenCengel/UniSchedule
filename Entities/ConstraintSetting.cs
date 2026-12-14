using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Entities
{
    public class ConstraintSetting : BaseEntity
    {
        public int SemesterId { get; set; }

        [Range(1, 16)]
        public int MaxDailyHours { get; set; } = 8;

        public TimeSpan? LunchBreakStart { get; set; }

        public TimeSpan? LunchBreakEnd { get; set; }

        public DateTime? AvailabilityStart { get; set; }

        public DateTime? AvailabilityEnd { get; set; }

        [Range(10, 3600)]
        public int DefaultSolveTimeout { get; set; } = 120;

        [ForeignKey(nameof(SemesterId))]
        public virtual Semester Semester { get; set; } = null!;
    }
}
