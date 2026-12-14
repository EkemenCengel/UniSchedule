using Entities;
using Entities.Enums;

namespace API.DTOs
{
    public record ViolationDto(
        int Id,
        int ScheduleId,
        int ConstraintId,
        int? OfferingId,
        string Description,
        int Penalty,
        ConstraintType Type
    );
}
