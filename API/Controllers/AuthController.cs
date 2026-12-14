using API.Contracts;
using API.Security;
using API.Services;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Repositories.Data;
using Repositories.Identity;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ITokenService _tokenService;
        private readonly ICurrentUserContext _currentUser;
        private readonly ILogger<AuthController> _logger;
        private readonly IWebHostEnvironment _env;
        private readonly IActivityLogService _audit;
        private readonly IStudentService _studentService;
        private readonly AppDbContext _dbContext;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            ITokenService tokenService,
            ICurrentUserContext currentUser,
            ILogger<AuthController> logger,
            IWebHostEnvironment env,
            IActivityLogService audit,
            IStudentService studentService,
            AppDbContext dbContext)
        {
            _userManager = userManager;
            _tokenService = tokenService;
            _currentUser = currentUser;
            _logger = logger;
            _env = env;
            _audit = audit;
            _studentService = studentService;
            _dbContext = dbContext;
        }

        // IP adresini X-Forwarded-For varsa oradan al (proxy arkasında), yoksa RemoteIp.
        private string? GetClientIp()
        {
            var forwarded = Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrWhiteSpace(forwarded))
            {
                return forwarded.Split(',')[0].Trim();
            }
            return HttpContext.Connection.RemoteIpAddress?.ToString();
        }

        [AllowAnonymous]
        [HttpPost("login")]
        // Önceki #7: Rate limiter "login" policy'si — per-IP dakikada 5 deneme.
        // Brute-force koruması; 6. deneme 429 Too Many Requests döner.
        [EnableRateLimiting("login")]
        public async Task<ActionResult<LoginResponseContract>> Login([FromBody] LoginRequest request)
        {
            var ip = GetClientIp();
            var user = await _userManager.FindByNameAsync(request.Username) ?? await _userManager.FindByEmailAsync(request.Username);
            if (user == null || !user.IsActive)
            {
                await _audit.LogAsync(new ActivityLogEntry
                {
                    ActivityType = "auth-login-failed",
                    EntityType = "Auth",
                    Message = $"Failed login attempt for username '{request.Username}' (user not found or inactive).",
                    Username = request.Username,
                    Severity = "Warning",
                    IpAddress = ip,
                    Success = false,
                });
                return Unauthorized(new ApiErrorContract("Kullanıcı adı veya şifre hatalı."));
            }

            // Hesap kilitleme (SEC-04): çok sayıda hatalı denemeden sonra hesap geçici olarak kilitlenir.
            // Per-IP rate limit'e ek bir savunma katmanıdır.
            if (await _userManager.IsLockedOutAsync(user))
            {
                await _audit.LogAsync(new ActivityLogEntry
                {
                    ActivityType = "auth-login-lockout",
                    EntityType = "Auth",
                    Message = $"Login blocked for '{user.UserName}' (account temporarily locked).",
                    UserId = user.Id,
                    Username = user.UserName,
                    DepartmentId = user.DepartmentId,
                    Severity = "Warning",
                    IpAddress = ip,
                    Success = false,
                });
                return Unauthorized(new ApiErrorContract("Hesap, çok sayıda hatalı denemeden dolayı geçici olarak kilitlendi. Lütfen birkaç dakika sonra tekrar deneyin."));
            }

            var valid = await _userManager.CheckPasswordAsync(user, request.Password);
            if (!valid)
            {
                // Hatalı deneme sayacını artır; eşik aşılırsa Identity hesabı kilitler.
                await _userManager.AccessFailedAsync(user);
                var nowLocked = await _userManager.IsLockedOutAsync(user);
                await _audit.LogAsync(new ActivityLogEntry
                {
                    ActivityType = nowLocked ? "auth-login-lockout" : "auth-login-failed",
                    EntityType = "Auth",
                    Message = $"Failed login attempt for '{user.UserName}' (wrong password){(nowLocked ? " — account locked." : ".")}",
                    UserId = user.Id,
                    Username = user.UserName,
                    DepartmentId = user.DepartmentId,
                    Severity = "Warning",
                    IpAddress = ip,
                    Success = false,
                });
                return Unauthorized(new ApiErrorContract(nowLocked
                    ? "Hesap, çok sayıda hatalı denemeden dolayı geçici olarak kilitlendi. Lütfen birkaç dakika sonra tekrar deneyin."
                    : "Kullanıcı adı veya şifre hatalı."));
            }

            // Başarılı giriş: hatalı deneme sayacını sıfırla.
            await _userManager.ResetAccessFailedCountAsync(user);

            var roles = await GetNormalizedRolesAsync(user);
            var token = _tokenService.CreateToken(user, roles);

            await _audit.LogAsync(new ActivityLogEntry
            {
                ActivityType = "auth-login",
                EntityType = "Auth",
                Message = $"User '{user.UserName}' logged in.",
                UserId = user.Id,
                Username = user.UserName,
                DepartmentId = user.DepartmentId,
                Severity = "Info",
                IpAddress = ip,
                Success = true,
            });

            return Ok(new LoginResponseContract(token, _tokenService.GetExpirationUtc(), ToCurrentUser(user, roles)));
        }

        /// <summary>
        /// Sweep #12 — Login formu için bölüm listesi (login öncesi anonim erişim).
        /// Yalnızca Id, Code, Name döner — minimal public bilgi.
        /// </summary>
        [AllowAnonymous]
        [HttpGet("student-login/options")]
        public async Task<ActionResult> StudentLoginOptions()
        {
            var departments = await _dbContext.Departments
                .OrderBy(d => d.Code)
                .Select(d => new { id = d.Id, code = d.Code, name = d.Name })
                .ToListAsync();
            return Ok(new { departments });
        }

        /// <summary>
        /// Sweep #12 — Şifresiz öğrenci girişi.
        /// Kimlik StudentNumber + DepartmentId + Year üçlüsünün eşleşmesiyle doğrulanır.
        /// Başarılı eşleşme JWT döner (Student rolü). Eşleşme yoksa 401 generic hata.
        /// Aynı login endpoint'iyle aynı rate limiter (5/dk per-IP).
        /// </summary>
        [AllowAnonymous]
        [HttpPost("student-login")]
        [EnableRateLimiting("login")]
        public async Task<ActionResult<LoginResponseContract>> StudentLogin([FromBody] StudentLoginRequest request)
        {
            var ip = GetClientIp();
            var student = await _studentService.AuthenticateAsync(request.StudentNumber, request.DepartmentId, request.Year);

            if (student == null || student.StudentGroup == null)
            {
                await _audit.LogAsync(new ActivityLogEntry
                {
                    ActivityType = "auth-student-login-failed",
                    EntityType = "Auth",
                    Message = $"Failed student login for number '{request.StudentNumber}' (dept={request.DepartmentId}, year={request.Year}).",
                    Username = request.StudentNumber,
                    DepartmentId = request.DepartmentId,
                    Severity = "Warning",
                    IpAddress = ip,
                    Success = false,
                });
                // Generic hata — kullanıcı hangi alanın yanlış olduğunu bilmesin (enumeration koruması)
                return Unauthorized(new ApiErrorContract("Öğrenci numarası, bölüm veya sınıf bilgisi hatalı."));
            }

            var token = _tokenService.CreateStudentToken(student);

            await _audit.LogAsync(new ActivityLogEntry
            {
                ActivityType = "auth-student-login",
                EntityType = "Auth",
                Message = $"Student '{student.StudentNumber}' ({student.FullName}) logged in.",
                Username = student.StudentNumber,
                DepartmentId = student.StudentGroup.DepartmentId,
                Severity = "Info",
                IpAddress = ip,
                Success = true,
            });

            return Ok(new LoginResponseContract(
                token,
                _tokenService.GetExpirationUtc(),
                ToStudentCurrentUser(student)));
        }

        /// <summary>
        /// Sweep #17: ASP.NET Core Identity'nin İngilizce hata mesajlarını Türkçeye çevirir.
        /// Turkish IdentityErrorDescriber alternative — sadece change-password için kritik.
        /// </summary>
        private static string TranslateIdentityError(IdentityError? error)
        {
            if (error == null) return "Şifre değiştirilemedi.";
            return error.Code switch
            {
                "PasswordMismatch" => "Mevcut şifre yanlış.",
                "PasswordRequiresDigit" => "Yeni şifre en az 1 rakam içermelidir.",
                "PasswordRequiresLower" => "Yeni şifre en az 1 küçük harf içermelidir.",
                "PasswordRequiresUpper" => "Yeni şifre en az 1 büyük harf içermelidir.",
                "PasswordRequiresNonAlphanumeric" => "Yeni şifre en az 1 özel karakter içermelidir.",
                "PasswordRequiresUniqueChars" => "Yeni şifre yeterince benzersiz karakter içermiyor.",
                "PasswordTooShort" => "Yeni şifre en az 8 karakter olmalıdır.",
                "InvalidToken" => "Geçersiz veya süresi dolmuş bağlantı.",
                _ => error.Description ?? "Şifre değiştirilemedi.",
            };
        }

        private static CurrentUserContract ToStudentCurrentUser(Student student)
        {
            var displayName = string.IsNullOrWhiteSpace(student.FullName)
                ? student.StudentNumber
                : student.FullName;
            return new CurrentUserContract(
                Id: $"student-{student.Id}",
                Username: student.StudentNumber,
                DisplayName: displayName,
                Role: AppRoles.Student,
                Roles: new[] { AppRoles.Student },
                UniversityId: null,
                FacultyId: null,
                DepartmentId: student.StudentGroup?.DepartmentId,
                InstructorId: null,
                StudentId: student.Id,
                StudentGroupId: student.StudentGroupId,
                StudentNumber: student.StudentNumber);
        }

        [AllowAnonymous]
        [HttpPost("forgot-password")]
        // Rate limit: brute-force ile email enumeration ve spam'i engelle
        [EnableRateLimiting("login")]
        public async Task<ActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request)
        {
            // ÖNEMLI: User enumeration koruması — email var/yok fark etmeksizin AYNI mesaj döner.
            // Saldırgan "bu email kayıtlı mı?" diye keşfedemez.
            // GÜVENLİK: Sıfırlama token'ı KULLANILABİLİR bir sırdır ve log'a YAZILMAZ (log'a erişen
            // biri parola sıfırlayabilirdi). SMTP entegrasyonu henüz yok; demo/geliştirme kolaylığı için
            // sıfırlama bağlantısı YALNIZCA Development'ta yanıt gövdesinde döner. (Denetim: FORGOT-EMAIL/SEC-02)
            string? devResetUrl = null;
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user != null && user.IsActive)
            {
                var token = await _userManager.GeneratePasswordResetTokenAsync(user);

                _logger.LogInformation("Password reset requested for {Email} (token gizli).", request.Email);
                if (_env.IsDevelopment())
                {
                    devResetUrl = $"http://localhost:5173/reset-password?email={Uri.EscapeDataString(request.Email)}&token={Uri.EscapeDataString(token)}";
                }
                // TODO (production): await _emailService.SendPasswordResetAsync(user.Email, token);

                await _audit.LogAsync(new ActivityLogEntry
                {
                    ActivityType = "auth-forgot-password",
                    EntityType = "Auth",
                    Message = $"Password reset token issued for '{user.UserName}'.",
                    UserId = user.Id,
                    Username = user.UserName,
                    DepartmentId = user.DepartmentId,
                    Severity = "Warning",
                    IpAddress = GetClientIp(),
                });
            }
            else
            {
                // Bilinmeyen email — audit'e işle ki saldırgan denemesi izlenebilsin
                await _audit.LogAsync(new ActivityLogEntry
                {
                    ActivityType = "auth-forgot-password-unknown",
                    EntityType = "Auth",
                    Message = $"Forgot-password requested for unknown email '{request.Email}'.",
                    Username = request.Email,
                    Severity = "Warning",
                    IpAddress = GetClientIp(),
                    Success = false,
                });
            }

            // Her durumda generic success — saldırgan email enumeration yapamaz.
            // devResetUrl yalnızca Development'ta ve e-posta kayıtlıysa dolu; production'da daima null.
            return Ok(new
            {
                message = "Eğer bu email kayıtlıysa, şifre sıfırlama bağlantısı gönderildi.",
                devResetUrl
            });
        }

        [AllowAnonymous]
        [HttpPost("reset-password")]
        [EnableRateLimiting("login")]
        public async Task<ActionResult> ResetPassword([FromBody] ResetPasswordRequest request)
        {
            // Standart Identity reset flow — token doğrulanır, şifre validate edilir, hashlenir, yazılır.
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user == null || !user.IsActive)
            {
                // User enumeration koruması: token yanlış gibi davran (gerçekte user da yok)
                return BadRequest(new ApiErrorContract("Geçersiz veya süresi dolmuş sıfırlama bağlantısı."));
            }

            var result = await _userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
            if (!result.Succeeded)
            {
                // Identity hatası — token expired/wrong veya password policy ihlali
                var firstError = result.Errors.FirstOrDefault();
                // Sweep #17: Identity → Türkçe mapping (InvalidToken için özel cümle)
                var msg = firstError?.Code == "InvalidToken"
                    ? "Geçersiz veya süresi dolmuş sıfırlama bağlantısı."
                    : TranslateIdentityError(firstError);

                await _audit.LogAsync(new ActivityLogEntry
                {
                    ActivityType = "auth-reset-password-failed",
                    EntityType = "Auth",
                    Message = $"Failed password reset for '{user.UserName}': {firstError?.Code ?? "unknown"}.",
                    UserId = user.Id,
                    Username = user.UserName,
                    Severity = "Warning",
                    IpAddress = GetClientIp(),
                    Success = false,
                });
                return BadRequest(new ApiErrorContract(msg));
            }

            await _audit.LogAsync(new ActivityLogEntry
            {
                ActivityType = "auth-reset-password",
                EntityType = "Auth",
                Message = $"Password successfully reset for '{user.UserName}'.",
                UserId = user.Id,
                Username = user.UserName,
                DepartmentId = user.DepartmentId,
                Severity = "Warning",  // security-relevant
                IpAddress = GetClientIp(),
                Success = true,
            });
            return Ok(new { message = "Şifre başarıyla sıfırlandı. Şimdi giriş yapabilirsiniz." });
        }

        [Authorize]
        [HttpPost("change-password")]
        public async Task<ActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
        {
            // Login olmuş kullanıcı kendi şifresini değiştirir.
            // ASP.NET Core Identity ChangePasswordAsync mevcut şifreyi doğrular,
            // yeni şifreyi PasswordValidator (Program.cs IdentityOptions) üzerinden geçirir,
            // sonra hashleyip kaydeder. Plaintext yazılmaz.
            if (string.IsNullOrWhiteSpace(_currentUser.UserId))
            {
                return Unauthorized(new ApiErrorContract("Geçerli kullanıcı bilgisi alınamadı."));
            }

            var user = await _userManager.FindByIdAsync(_currentUser.UserId);
            if (user == null)
            {
                return Unauthorized(new ApiErrorContract("Geçerli kullanıcı bilgisi alınamadı."));
            }

            var result = await _userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
            if (!result.Succeeded)
            {
                // Sweep #17: Identity'nin İngilizce mesajlarını Türkçeleştir — UI tutarlılığı.
                var firstError = result.Errors.FirstOrDefault();
                var message = TranslateIdentityError(firstError);

                await _audit.LogAsync(new ActivityLogEntry
                {
                    ActivityType = "auth-change-password-failed",
                    EntityType = "Auth",
                    Message = $"Failed password change for '{user.UserName}': {firstError?.Code ?? "unknown"}.",
                    UserId = user.Id,
                    Username = user.UserName,
                    DepartmentId = user.DepartmentId,
                    Severity = "Warning",
                    IpAddress = GetClientIp(),
                    Success = false,
                });
                return BadRequest(new ApiErrorContract(message));
            }

            await _audit.LogAsync(new ActivityLogEntry
            {
                ActivityType = "auth-change-password",
                EntityType = "Auth",
                Message = $"User '{user.UserName}' changed password.",
                UserId = user.Id,
                Username = user.UserName,
                DepartmentId = user.DepartmentId,
                Severity = "Warning",  // security-relevant
                IpAddress = GetClientIp(),
                Success = true,
            });
            return Ok(new { message = "Şifre başarıyla değiştirildi." });
        }

        [Authorize]
        [HttpGet("me")]
        public async Task<ActionResult<CurrentUserContract>> Me()
        {
            if (string.IsNullOrWhiteSpace(_currentUser.UserId))
            {
                return Unauthorized(new ApiErrorContract("Geçerli kullanıcı bilgisi alınamadı."));
            }

            // Sweep #12 — Student rolü için ApplicationUser yok. StudentId claim'iyle ayrı yol.
            if (_currentUser.IsStudent() && _currentUser.StudentId.HasValue)
            {
                var student = await _studentService.GetByIdAsync(_currentUser.StudentId.Value);
                if (student == null)
                {
                    return Unauthorized(new ApiErrorContract("Geçerli kullanıcı bilgisi alınamadı."));
                }
                return Ok(ToStudentCurrentUser(student));
            }

            var user = await _userManager.FindByIdAsync(_currentUser.UserId);
            if (user == null)
            {
                return Unauthorized(new ApiErrorContract("Geçerli kullanıcı bilgisi alınamadı."));
            }

            var roles = await GetNormalizedRolesAsync(user);
            return Ok(ToCurrentUser(user, roles));
        }

        private async Task<IReadOnlyList<string>> GetNormalizedRolesAsync(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            return roles
                .Select(AppRoles.Normalize)
                .Where(role => !string.IsNullOrWhiteSpace(role))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }

        private static CurrentUserContract ToCurrentUser(ApplicationUser user, IReadOnlyCollection<string> roles)
        {
            var role = GetPrimaryRole(roles);
            return new CurrentUserContract(
                user.Id,
                user.UserName ?? string.Empty,
                user.DisplayName ?? user.UserName ?? string.Empty,
                role,
                roles.ToArray(),
                null,
                null,
                user.DepartmentId,
                user.InstructorId);
        }

        private static string GetPrimaryRole(IReadOnlyCollection<string> roles)
        {
            foreach (var preferredRole in AppRoles.Ordered)
            {
                if (roles.Any(role => string.Equals(role, preferredRole, StringComparison.OrdinalIgnoreCase)))
                {
                    return preferredRole;
                }
            }

            return roles.FirstOrDefault() ?? string.Empty;
        }
    }
}
