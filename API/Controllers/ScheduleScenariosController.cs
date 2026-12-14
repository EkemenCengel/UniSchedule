using API.DTOs;
using API.Security;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Repositories.Data;
using Services;

namespace API.Controllers
{
    [ApiController]
    [Route("api/schedule-scenarios")]
    [Route("api/[controller]")]
    [Authorize]
    public class ScheduleScenariosController : ControllerBase
    {
        private readonly IScheduleScenarioService _service;
        private readonly ICurrentUserContext _currentUser;
        private readonly AppDbContext _context;
        private readonly IActivityLogService _audit;

        public ScheduleScenariosController(
            IScheduleScenarioService service,
            ICurrentUserContext currentUser,
            AppDbContext context,
            IActivityLogService audit)
        {
            _service = service;
            _currentUser = currentUser;
            _context = context;
            _audit = audit;
        }

        // ─── Department-scope helpers (ExamsController deseni) ────────────────
        // ScheduleScenario'nun kendi DepartmentId'si yok; owner (CreatedByUserId)
        // -> Users.DepartmentId zinciriyle bölüm belirlenir. Root/SuperAdmin global.
        private bool ShouldScopeToDepartment() =>
            !_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue;

        private async Task<int?> GetScenarioOwnerDepartmentIdAsync(int scenarioId)
        {
            var creatorUserId = await _context.ScheduleScenarios
                .Where(s => s.Id == scenarioId)
                .Select(s => s.CreatedByUserId)
                .FirstOrDefaultAsync();
            if (string.IsNullOrEmpty(creatorUserId)) return null;
            return await _context.Users
                .Where(u => u.Id == creatorUserId)
                .Select(u => u.DepartmentId)
                .FirstOrDefaultAsync();
        }

        [HttpGet]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<ScheduleScenarioDto>>> GetAll([FromQuery] int? termId)
        {
            var items = termId.HasValue
                ? await _service.GetByTermAsync(termId.Value)
                : await _service.GetAllAsync();

            if (ShouldScopeToDepartment())
            {
                var deptId = _currentUser.DepartmentId!.Value;
                // Owner'ın bölümü != kendi bölümü olan senaryoları listeden çıkar.
                // Owner'ı bilinen (kendi bölümünden) kullanıcıların id'lerini topla.
                var ownDeptUserIds = await _context.Users
                    .Where(u => u.DepartmentId == deptId)
                    .Select(u => u.Id)
                    .ToListAsync();
                var ownSet = new HashSet<string>(ownDeptUserIds);
                items = items.Where(s => s.CreatedByUserId != null && ownSet.Contains(s.CreatedByUserId));
            }

            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ScheduleScenarioDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
                return NotFound(new { message = "Çizelge senaryosu bulunamadı." });

            if (ShouldScopeToDepartment())
            {
                var ownerDept = await GetScenarioOwnerDepartmentIdAsync(id);
                if (ownerDept != _currentUser.DepartmentId)
                {
                    // Bilgi sızıntısını önlemek için 404.
                    return NotFound(new { message = "Çizelge senaryosu bulunamadı." });
                }
            }
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ScheduleScenarioDto>> Create([FromBody] ScheduleScenarioCreateDto dto)
        {
            var entity = new ScheduleScenario();
            entity.UpdateFromDto(dto);
            // KRİTİK: owner-tabanlı scope'un çalışması için yaratıcı kaydedilir.
            entity.CreatedByUserId = _currentUser.UserId;
            var created = await _service.CreateAsync(entity);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ScheduleScenarioDto>> Update(int id, [FromBody] ScheduleScenarioCreateDto dto)
        {
            if (ShouldScopeToDepartment())
            {
                var ownerDept = await GetScenarioOwnerDepartmentIdAsync(id);
                if (ownerDept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "ScheduleScenario", "update", id, ownerDept);
                    return NotFound(new { message = "Çizelge senaryosu bulunamadı." });
                }
            }

            var entity = new ScheduleScenario();
            entity.UpdateFromDto(dto);
            var updated = await _service.UpdateAsync(id, entity);
            return Ok(updated.ToDto());
        }

        [HttpPost("{id:int}/approve")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<ScheduleScenarioDto>> Approve(int id)
        {
            var userId = _currentUser.UserId ?? string.Empty;
            var approved = await _service.ApproveAsync(id, userId);
            return Ok(approved.ToDto());
        }

        [HttpPost("{id:int}/reject")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult<ScheduleScenarioDto>> Reject(int id)
        {
            var userId = _currentUser.UserId ?? string.Empty;
            var rejected = await _service.RejectAsync(id, userId);
            return Ok(rejected.ToDto());
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "RequireAdmin")]
        public async Task<ActionResult> Delete(int id)
        {
            // RequireAdmin şu an yalnızca Root/SuperAdmin (her ikisi de cross-dept) içerir,
            // bu nedenle aşağıdaki scope guard şu an inert'tir; ileride policy DC'yi kapsarsa
            // koruma hazır olsun diye defense-in-depth olarak eklenmiştir.
            if (ShouldScopeToDepartment())
            {
                var ownerDept = await GetScenarioOwnerDepartmentIdAsync(id);
                if (ownerDept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "ScheduleScenario", "delete", id, ownerDept);
                    return NotFound(new { message = "Çizelge senaryosu bulunamadı." });
                }
            }

            await _service.DeleteAsync(id);
            return NoContent();
        }
    }
}
