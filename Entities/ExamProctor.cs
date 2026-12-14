using System.ComponentModel.DataAnnotations.Schema;
using Entities.Enums;

namespace Entities
{
    [Table("exam_proctor")]
    public class ExamProctor : BaseEntity
    {
        public int ExamRoomId { get; set; }
        public int InstructorId { get; set; }
        public ProctorRole Role { get; set; } = ProctorRole.Gozetmen;
        public bool IsAutoAssigned { get; set; } = true;

        [ForeignKey(nameof(ExamRoomId))]
        public virtual ExamRoom ExamRoom { get; set; } = null!;

        [ForeignKey(nameof(InstructorId))]
        public virtual Instructor Instructor { get; set; } = null!;
    }
}
