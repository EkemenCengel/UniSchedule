using API.Contracts;
using FluentValidation;

namespace API.Validators
{
    public class LoginRequestValidator : AbstractValidator<LoginRequest>
    {
        public LoginRequestValidator()
        {
            RuleFor(x => x.Username).NotEmpty().WithMessage("Kullanıcı adı gereklidir.").MaximumLength(100);
            RuleFor(x => x.Password).NotEmpty().WithMessage("Şifre gereklidir.").MaximumLength(200);
        }
    }

    // Ortak güçlü-parola kuralı — backend ASP.NET Identity politikasıyla aynı (min 8 + büyük/küçük/rakam).
    // Böylece zayıf parola, Identity'ye düşmeden tutarlı ve Türkçe bir 400 ile reddedilir. (Denetim: AUTH-04)
    internal static class PasswordRules
    {
        public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
            rule
                .NotEmpty().WithMessage("Şifre gereklidir.")
                .MinimumLength(8).WithMessage("Şifre en az 8 karakter olmalıdır.")
                .Matches("[A-Z]").WithMessage("Şifre en az 1 büyük harf içermelidir.")
                .Matches("[a-z]").WithMessage("Şifre en az 1 küçük harf içermelidir.")
                .Matches("[0-9]").WithMessage("Şifre en az 1 rakam içermelidir.");
    }

    public class ChangePasswordRequestValidator : AbstractValidator<ChangePasswordRequest>
    {
        public ChangePasswordRequestValidator()
        {
            RuleFor(x => x.CurrentPassword).NotEmpty().WithMessage("Mevcut şifre gereklidir.");
            RuleFor(x => x.NewPassword).StrongPassword();
        }
    }

    public class ForgotPasswordRequestValidator : AbstractValidator<ForgotPasswordRequest>
    {
        public ForgotPasswordRequestValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("E-posta gereklidir.")
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.");
        }
    }

    public class ResetPasswordRequestValidator : AbstractValidator<ResetPasswordRequest>
    {
        public ResetPasswordRequestValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("E-posta gereklidir.")
                .EmailAddress().WithMessage("Geçerli bir e-posta adresi giriniz.");
            RuleFor(x => x.Token).NotEmpty().WithMessage("Sıfırlama belirteci gereklidir.");
            RuleFor(x => x.NewPassword).StrongPassword();
        }
    }

    public class StudentLoginRequestValidator : AbstractValidator<StudentLoginRequest>
    {
        public StudentLoginRequestValidator()
        {
            RuleFor(x => x.StudentNumber).NotEmpty().WithMessage("Öğrenci numarası gereklidir.").MaximumLength(20);
            RuleFor(x => x.DepartmentId).GreaterThan(0).WithMessage("Bölüm seçimi gereklidir.");
            RuleFor(x => x.Year).InclusiveBetween(1, 8).WithMessage("Sınıf 1-8 arasında olmalıdır.");
        }
    }
}
