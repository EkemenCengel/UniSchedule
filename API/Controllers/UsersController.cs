using API.Contracts;
using API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Repositories.Data;
using Repositories.Identity;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "RequireAdmin")]
    public class UsersController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly AppDbContext _context;
        private readonly ICurrentUserContext _currentUser;

        public UsersController(UserManager<ApplicationUser> userManager, AppDbContext context, ICurrentUserContext currentUser)
        {
            _userManager = userManager;
            _context = context;
            _currentUser = currentUser;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserContract>>> GetAll()
        {
            var users = await _userManager.Users.OrderBy(x => x.UserName).ToListAsync();
            var result = new List<UserContract>();
            foreach (var user in users)
            {
                var roles = await GetNormalizedRolesAsync(user);
                result.Add(ToContract(user, roles));
            }

            return Ok(result);
        }

        [HttpPost]
        public async Task<ActionResult<UserContract>> Create([FromBody] CreateUserRequest request)
        {
            var role = AppRoles.Normalize(request.Role);
            if (!CanAssignRole(role))
            {
                return RoleForbidden();
            }
            if (RoleRank(role) > RoleRank(AppRoles.SuperAdmin) && !request.DepartmentId.HasValue)
            {
                return BadRequest(new ApiErrorContract("Bu rol için DepartmentId zorunludur."));
            }
            var user = new ApplicationUser
            {
                UserName = request.Username,
                Email = request.Email,
                DisplayName = request.DisplayName,
                DepartmentId = request.DepartmentId,
                InstructorId = request.InstructorId,
                IsActive = true,
                EmailConfirmed = true
            };

            var createResult = await _userManager.CreateAsync(user, request.Password);
            if (!createResult.Succeeded)
            {
                return BadRequest(new ApiErrorContract("Kullanıcı oluşturulamadı.", createResult.Errors.ToDictionary(x => x.Code, x => new[] { x.Description })));
            }

            await _userManager.AddToRoleAsync(user, role);
            await SyncInstructorAsync(user);
            return CreatedAtAction(nameof(GetAll), new { id = user.Id }, ToContract(user, await GetNormalizedRolesAsync(user)));
        }

        [HttpPut("{id}")]
        public async Task<ActionResult<UserContract>> Update(string id, [FromBody] UpdateUserRequest request)
        {
            var role = AppRoles.Normalize(request.Role);
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound(new ApiErrorContract("Kullanıcı bulunamadı."));
            }
            if (!await CanManageExistingUserAsync(user))   // (a)+(c)
            {
                return RoleForbidden();
            }
            if (!CanAssignRole(role))                      // (b) Root'a yükseltme engeli
            {
                return RoleForbidden();
            }
            if (string.Equals(user.Id, _currentUser.UserId, StringComparison.Ordinal) && RoleRank(role) < ActorRank()) // self-escalation
            {
                return RoleForbidden();
            }
            if (RoleRank(role) > RoleRank(AppRoles.SuperAdmin) && !request.DepartmentId.HasValue) // (d)
            {
                return BadRequest(new ApiErrorContract("Bu rol için DepartmentId zorunludur."));
            }

            var previousInstructorId = user.InstructorId;
            user.Email = request.Email;
            user.DisplayName = request.DisplayName;
            user.IsActive = request.IsActive;
            user.DepartmentId = request.DepartmentId;
            user.InstructorId = request.InstructorId;

            var updateResult = await _userManager.UpdateAsync(user);
            if (!updateResult.Succeeded)
            {
                return BadRequest(new ApiErrorContract("Kullanıcı güncellenemedi.", updateResult.Errors.ToDictionary(x => x.Code, x => new[] { x.Description })));
            }

            var currentRoles = await _userManager.GetRolesAsync(user);
            if (currentRoles.Count > 0)
            {
                await _userManager.RemoveFromRolesAsync(user, currentRoles);
            }
            await _userManager.AddToRoleAsync(user, role);
            await SyncInstructorAsync(user, previousInstructorId);

            return Ok(ToContract(user, await GetNormalizedRolesAsync(user)));
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> Delete(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound(new ApiErrorContract("Kullanıcı bulunamadı."));
            }

            // Yetki hiyerarşisi: bir admin yalnızca kendisinden daha zayıf yetkili
            // kullanıcıyı silebilir (SuperAdmin, Root'u veya başka SuperAdmin'i silemez).
            // Create/Update ile tutarlı (yalnızca Root tüm kullanıcıları silebilir).
            if (!await CanManageExistingUserAsync(user))
            {
                return RoleForbidden();
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                return BadRequest(new ApiErrorContract("Kullanıcı silinemedi.", result.Errors.ToDictionary(x => x.Code, x => new[] { x.Description })));
            }

            return NoContent();
        }

        private async Task SyncInstructorAsync(ApplicationUser user, int? previousInstructorId = null)
        {
            if (previousInstructorId.HasValue && previousInstructorId != user.InstructorId)
            {
                var oldInstructor = await _context.Instructors.FirstOrDefaultAsync(x => x.Id == previousInstructorId.Value);
                if (oldInstructor != null && oldInstructor.ApplicationUserId == user.Id)
                {
                    oldInstructor.ApplicationUserId = null;
                }
            }

            if (user.InstructorId.HasValue)
            {
                var instructor = await _context.Instructors.FirstOrDefaultAsync(x => x.Id == user.InstructorId.Value);
                if (instructor != null && instructor.ApplicationUserId != user.Id)
                {
                    instructor.ApplicationUserId = user.Id;
                }
            }

            await _context.SaveChangesAsync();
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

        private static int RoleRank(string? role)
        {
            var normalized = AppRoles.Normalize(role);
            var idx = Array.FindIndex(AppRoles.Ordered, r => string.Equals(r, normalized, StringComparison.OrdinalIgnoreCase));
            return idx < 0 ? int.MaxValue : idx;
        }

        private int ActorRank() => RoleRank(_currentUser.Role);

        // Admin yalnızca KENDİSİNDEN KESİN DAHA ZAYIF (rank'i büyük) rolü atayabilir.
        private bool CanAssignRole(string targetRole) => ActorRank() < RoleRank(targetRole);

        private async Task<bool> CanManageExistingUserAsync(ApplicationUser target)
        {
            var roles = await _userManager.GetRolesAsync(target);
            var highest = roles.Select(RoleRank).DefaultIfEmpty(int.MaxValue).Min();
            return ActorRank() < highest || ActorRank() == 0; // Root (0) herkesi yönetir
        }

        private ActionResult RoleForbidden() =>
            StatusCode(StatusCodes.Status403Forbidden, new ApiErrorContract("Bu rolü atama/düzenleme yetkiniz yok."));

        private static UserContract ToContract(ApplicationUser user, IReadOnlyCollection<string> roles)
        {
            return new UserContract(
                user.Id,
                user.UserName ?? string.Empty,
                user.Email ?? string.Empty,
                user.DisplayName ?? string.Empty,
                GetPrimaryRole(roles),
                roles.ToArray(),
                user.IsActive,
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
