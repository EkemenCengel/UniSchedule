using API.DTOs;
using FluentValidation;

namespace API.Validators
{
    public class ProgramCreateDtoValidator : AbstractValidator<ProgramCreateDto>
    {
        public ProgramCreateDtoValidator()
        {
            RuleFor(x => x.DepartmentId).GreaterThan(0);
            RuleFor(x => x.Name)
                .NotEmpty().WithMessage("Program adı zorunludur.")
                .MaximumLength(200)
                .Must(n => (n ?? string.Empty).Trim().Length >= 5)
                .WithMessage("Program adı en az 5 karakter olmalı.");
        }
    }
}
