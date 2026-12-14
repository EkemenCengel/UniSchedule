using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using API.Options;
using API.Security;
using Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Repositories.Identity;

namespace API.Services
{
    public interface ITokenService
    {
        string CreateToken(ApplicationUser user, IEnumerable<string> roles);
        /// <summary>
        /// Sweep #12 — Student rolü için JWT üretir. ApplicationUser yok, kimlik doğrudan Student kaydı.
        /// student_id, student_group_id, student_number, department_id claim'leri gömülür.
        /// </summary>
        string CreateStudentToken(Student student);
        DateTime GetExpirationUtc();
    }

    public class TokenService : ITokenService
    {
        private readonly JwtOptions _options;
        private readonly byte[] _keyBytes;

        public TokenService(IOptions<JwtOptions> options)
        {
            _options = options.Value;
            _keyBytes = Encoding.UTF8.GetBytes(_options.Key);
        }

        public string CreateToken(ApplicationUser user, IEnumerable<string> roles)
        {
            var normalizedRoles = roles
                .Select(AppRoles.Normalize)
                .Where(role => !string.IsNullOrWhiteSpace(role))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var primaryRole = GetPrimaryRole(normalizedRoles);

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, user.Id),
                new(JwtRegisteredClaimNames.UniqueName, user.UserName ?? string.Empty),
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Name, user.UserName ?? string.Empty),
                new(ClaimTypes.Email, user.Email ?? string.Empty),
                new("display_name", user.DisplayName ?? string.Empty)
            };

            if (!string.IsNullOrWhiteSpace(primaryRole))
            {
                claims.Add(new Claim("scope_role", primaryRole));
                claims.Add(new Claim("role_primary", primaryRole));
            }

            if (user.DepartmentId.HasValue)
            {
                claims.Add(new Claim("department_id", user.DepartmentId.Value.ToString()));
                claims.Add(new Claim("scope_department_id", user.DepartmentId.Value.ToString()));
            }

            if (user.InstructorId.HasValue)
            {
                claims.Add(new Claim("instructor_id", user.InstructorId.Value.ToString()));
                claims.Add(new Claim("scope_instructor_id", user.InstructorId.Value.ToString()));
            }

            foreach (var role in normalizedRoles)
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }

            var creds = new SigningCredentials(new SymmetricSecurityKey(_keyBytes), SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(
                issuer: _options.Issuer,
                audience: _options.Audience,
                claims: claims,
                expires: GetExpirationUtc(),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public string CreateStudentToken(Student student)
        {
            // Student'ın "kimliği": StudentNumber. Identity user yok, GUID üretmiyoruz.
            // sub = student-{Id} (subject claim'i benzersiz olmalı, NameIdentifier ile aynı)
            var subject = $"student-{student.Id}";
            var displayName = string.IsNullOrWhiteSpace(student.FullName)
                ? student.StudentNumber
                : student.FullName;

            var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.Sub, subject),
                new(JwtRegisteredClaimNames.UniqueName, student.StudentNumber),
                new(ClaimTypes.NameIdentifier, subject),
                new(ClaimTypes.Name, student.StudentNumber),
                new("display_name", displayName),
                new("scope_role", AppRoles.Student),
                new("role_primary", AppRoles.Student),
                new(ClaimTypes.Role, AppRoles.Student),
                new("student_id", student.Id.ToString()),
                new("student_number", student.StudentNumber),
                new("student_group_id", student.StudentGroupId.ToString()),
            };

            // department_id zorunlu — cross-dept scope kontrolü için (StudentGroup.Department)
            if (student.StudentGroup != null)
            {
                claims.Add(new Claim("department_id", student.StudentGroup.DepartmentId.ToString()));
                claims.Add(new Claim("scope_department_id", student.StudentGroup.DepartmentId.ToString()));
            }

            var creds = new SigningCredentials(new SymmetricSecurityKey(_keyBytes), SecurityAlgorithms.HmacSha256);
            var token = new JwtSecurityToken(
                issuer: _options.Issuer,
                audience: _options.Audience,
                claims: claims,
                expires: GetExpirationUtc(),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public DateTime GetExpirationUtc() => DateTime.UtcNow.AddMinutes(_options.AccessTokenMinutes);

        private static string GetPrimaryRole(IEnumerable<string> roles)
        {
            var roleSet = roles
                .Select(AppRoles.Normalize)
                .Where(role => !string.IsNullOrWhiteSpace(role))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (var role in AppRoles.Ordered)
            {
                if (roleSet.Contains(role))
                {
                    return role;
                }
            }

            return roleSet.FirstOrDefault() ?? string.Empty;
        }
    }
}
