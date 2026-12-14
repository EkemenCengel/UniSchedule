using API.Contracts;
using API.DTOs;
using FluentValidation;

namespace API.Validators
{
    public class ScheduleScenarioCreateDtoValidator : AbstractValidator<ScheduleScenarioCreateDto>
    {
        public ScheduleScenarioCreateDtoValidator()
        {
            RuleFor(x => x.TermId).GreaterThan(0);
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Senaryo adı zorunludur.")
                .MaximumLength(200)
                .Must(n => (n ?? string.Empty).Trim().Length >= 5)
                .WithMessage("Senaryo adı en az 5 karakter olmalı.");
        }
    }

    public class ScheduleSolveRequestValidator : AbstractValidator<ScheduleSolveRequest>
    {
        public ScheduleSolveRequestValidator()
        {
            RuleFor(x => x.SemesterId).GreaterThan(0).When(x => x.SemesterId.HasValue);
        }
    }

    public class ValidateMoveRequestValidator : AbstractValidator<ValidateMoveRequest>
    {
        public ValidateMoveRequestValidator()
        {
            RuleFor(x => x.ScheduleId).GreaterThan(0);
            RuleFor(x => x.EntryId).GreaterThan(0);
            RuleFor(x => x.NewTimeSlotId).GreaterThan(0);
            RuleFor(x => x.NewRoomId).GreaterThan(0);
        }
    }
}
