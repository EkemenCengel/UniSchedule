using API.DTOs;
using FluentValidation;

namespace API.Validators
{
    public class TimeSlotCreateDtoValidator : AbstractValidator<TimeSlotCreateDto>
    {
        public TimeSlotCreateDtoValidator()
        {
            RuleFor(x => x.SlotOrder).InclusiveBetween(1, 20).WithMessage("Slot sırası 1-20 arasında olmalıdır.");
            // Alanlar-arası kural: başlangıç < bitiş. (Denetim: VAL-CROSSFIELD)
            RuleFor(x => x)
                .Must(x => x.StartTime < x.EndTime)
                .WithName("StartTime")
                .WithMessage("Başlangıç saati bitiş saatinden önce olmalıdır.");
        }
    }
}
