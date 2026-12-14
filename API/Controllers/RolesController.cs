using API.Contracts;
using API.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Policy = "RequireAdmin")]
    public class RolesController : ControllerBase
    {
        private readonly RoleManager<IdentityRole> _roleManager;

        public RolesController(RoleManager<IdentityRole> roleManager)
        {
            _roleManager = roleManager;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<RoleContract>>> GetAll()
        {
            var knownRoles = AppRoles.Ordered.ToHashSet(StringComparer.OrdinalIgnoreCase);
            var roleOrder = AppRoles.Ordered
                .Select((name, index) => new { Name = name, Index = index })
                .ToDictionary(x => x.Name, x => x.Index, StringComparer.OrdinalIgnoreCase);

            var roles = await _roleManager.Roles
                .Where(x => !string.IsNullOrWhiteSpace(x.Name) && knownRoles.Contains(x.Name))
                .Select(x => x.Name!)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToListAsync();

            var orderedRoles = roles
                .OrderBy(name => roleOrder.TryGetValue(name, out var index) ? index : int.MaxValue)
                .Select(name => new RoleContract(name))
                .ToList();

            return Ok(orderedRoles);
        }
    }
}
