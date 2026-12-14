using API.Contracts;
using API.Security;
using Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Repositories.Data;
using Services;
using Services.Models;

namespace API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ScheduleController : ControllerBase
    {
        private readonly IScheduleService _scheduleService;
        private readonly ICurrentUserContext _currentUser;
        private readonly AppDbContext _context;
        private readonly IActivityLogService _audit;

        public ScheduleController(
            IScheduleService scheduleService,
            ICurrentUserContext currentUser,
            AppDbContext context,
            IActivityLogService audit)
        {
            _scheduleService = scheduleService;
            _currentUser = currentUser;
            _context = context;
            _audit = audit;
        }

        // Sweep #19: Solver kapsam helper'ı.
        // Root/SuperAdmin (cross-dept) için null → tüm üniversite çözülür.
        // DC/Asistan/Instructor için kendi DepartmentId'si → yalnızca o bölüm çözülür.
        private int? GetSolverScopeDeptId() =>
            _currentUser.IsCrossDepartmentScope() ? null : _currentUser.DepartmentId;

        // Cross-dept koruma: Root/SuperAdmin global (IsCrossDepartmentScope), diğerleri kendi bölümüne kısıtlı.
        // ExamsController by-* deseni ile birebir aynı.
        private bool ShouldScopeToDepartment() =>
            !_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue;

        private async Task<int?> GetStudentGroupDepartmentIdAsync(int groupId) =>
            await _context.StudentGroups
                .Where(g => g.Id == groupId)
                .Select(g => (int?)g.DepartmentId)
                .FirstOrDefaultAsync();

        private async Task<int?> GetInstructorDepartmentIdAsync(int instructorId) =>
            await _context.Instructors
                .Where(i => i.Id == instructorId)
                .Select(i => (int?)i.DepartmentId)
                .FirstOrDefaultAsync();

        // SCHED-MOVE-05: Entry → Offering → Course → DepartmentId zinciri.
        private async Task<int?> GetEntryDepartmentIdAsync(int entryId) =>
            await _context.ScheduleEntries
                .Where(e => e.Id == entryId)
                .Select(e => (int?)e.Offering.Course.DepartmentId)
                .FirstOrDefaultAsync();

        // Export uçları için kapsam/IDOR denetimi — by-group / by-instructor ile aynı kurallar.
        // Bir öğretim elemanı başka birinin programını, kapsamlı kullanıcı başka bölümünkini
        // export edemez. (Kalite denetimi: SEC-05)
        private async Task<bool> CanExportViewAsync(string viewType, int? filterId)
        {
            if (!filterId.HasValue) return true;
            if (string.Equals(viewType, "instructor", StringComparison.OrdinalIgnoreCase))
            {
                if (_currentUser.IsInstructor() && _currentUser.InstructorId != filterId.Value) return false;
                if (ShouldScopeToDepartment())
                    return (await GetInstructorDepartmentIdAsync(filterId.Value)) == _currentUser.DepartmentId;
            }
            else if (string.Equals(viewType, "group", StringComparison.OrdinalIgnoreCase))
            {
                if (ShouldScopeToDepartment())
                    return (await GetStudentGroupDepartmentIdAsync(filterId.Value)) == _currentUser.DepartmentId;
            }
            return true;
        }

        [HttpGet("preflight")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<PreflightItemContract>>> Preflight([FromQuery] int? semesterId, [FromQuery] List<int>? offeringIds = null)
        {
            var result = await _scheduleService.PreflightAsync(semesterId, GetSolverScopeDeptId(), offeringIds);
            return Ok(result.Issues.Select(x => new PreflightItemContract(x.Code, x.Code, false, x.Message)));
        }

        [HttpPost("solve")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ScheduleSummaryContract>> Solve([FromBody] ScheduleSolveRequest request)
        {
            var result = await _scheduleService.SolveAsync(
                new ScheduleSolveRequestModel
                {
                    SemesterId = request.SemesterId,
                    PublishAfterSolve = request.PublishAfterSolve,
                    OverwriteExistingDraft = request.OverwriteExistingDraft,
                    OfferingIds = request.OfferingIds,
                    Name = request.Name
                },
                _currentUser.UserId,
                GetSolverScopeDeptId());

            return Ok(ToSummaryContract(result));
        }

        [HttpGet("status")]
        public async Task<ActionResult<ScheduleSummaryContract>> GetStatus([FromQuery] int? semesterId)
        {
            var result = await _scheduleService.GetStatusAsync(semesterId);
            if (result == null)
            {
                return NotFound(new ApiErrorContract("Çizelge durumu bulunamadı."));
            }

            return Ok(ToSummaryContract(result));
        }

        [HttpPost("save-draft")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ScheduleSummaryContract>> SaveDraft([FromQuery] int? semesterId)
        {
            var result = await _scheduleService.SaveDraftAsync(semesterId, _currentUser.UserId, _currentUser.DepartmentId);
            return Ok(ToSummaryContract(result));
        }

        [HttpPost("publish")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ScheduleSummaryContract>> Publish([FromQuery] int? scheduleId, [FromQuery] int? semesterId)
        {
            var result = await _scheduleService.PublishAsync(scheduleId, semesterId, _currentUser.UserId, _currentUser.DepartmentId);
            return Ok(ToSummaryContract(result));
        }

        // Kayıtlı çizelgelerin listesi (isim+tarih+durum) — kullanıcı görüntüleme sayfasında isminden seçer.
        [HttpGet("list")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<IEnumerable<ScheduleListItemContract>>> GetList([FromQuery] int? semesterId)
        {
            var items = await _scheduleService.ListSchedulesAsync(semesterId);
            return Ok(items.Select(s => new ScheduleListItemContract(
                s.ScheduleId, s.Name, s.Status, s.CreatedAt, s.PublishedAt, s.EntryCount, s.IsFeasible, s.HardViolations)));
        }

        // Kayıtlı bir çizelgeyi sil (soft-delete → seçim listesinden kalkar).
        [HttpDelete("{scheduleId:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<IActionResult> Delete(int scheduleId)
        {
            await _scheduleService.DeleteScheduleAsync(scheduleId, _currentUser.UserId, _currentUser.DepartmentId);
            return NoContent();
        }

        [HttpGet("by-group/{groupId:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ScheduleViewContract>> GetByGroup(int groupId, [FromQuery] int? semesterId, [FromQuery] int? scheduleId = null)
        {
            // Cross-dept koruma: başka bölümün grup programını sızdırma. Bilgi sızıntısını
            // önlemek için 403 yerine 404 + audit (ExamsController by-group deseni).
            if (ShouldScopeToDepartment())
            {
                var dept = await GetStudentGroupDepartmentIdAsync(groupId);
                if (dept == null)
                    return NotFound(new ApiErrorContract("Öğrenci grubu bulunamadı."));
                if (dept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Schedule", "by-group", groupId, dept);
                    return NotFound(new ApiErrorContract("Öğrenci grubu bulunamadı."));
                }
            }

            var result = await _scheduleService.GetByGroupAsync(groupId, semesterId, scheduleId);
            return Ok(ToViewContract(result));
        }

        /// <summary>
        /// Sweep #12 — Öğrencinin kendi grup schedule'ını gösterir.
        /// Token'daki student_group_id claim'i kullanılır; başka grup ID'si dışarıdan kabul edilmez.
        /// </summary>
        [HttpGet("me")]
        [Authorize(Policy = "StudentPortal")]
        public async Task<ActionResult<ScheduleViewContract>> GetMySchedule([FromQuery] int? semesterId)
        {
            if (!_currentUser.StudentGroupId.HasValue)
            {
                return BadRequest(new ApiErrorContract("Geçerli kullanıcı bir öğrenci grubuna bağlı değil."));
            }

            var result = await _scheduleService.GetByGroupAsync(_currentUser.StudentGroupId.Value, semesterId);
            return Ok(ToViewContract(result));
        }

        [HttpGet("by-instructor/{instructorId:int}")]
        [Authorize(Policy = "InstructorPortal")]
        public async Task<ActionResult<ScheduleViewContract>> GetByInstructor(int instructorId, [FromQuery] int? semesterId, [FromQuery] int? scheduleId = null)
        {
            // Instructor sadece kendi programını görür.
            if (_currentUser.IsInstructor() && _currentUser.InstructorId != instructorId)
            {
                return Forbid();
            }
            // Cross-dept koruma: başka bölüm hocasının programını sızdırma (ExamsController by-instructor deseni).
            if (ShouldScopeToDepartment())
            {
                var dept = await GetInstructorDepartmentIdAsync(instructorId);
                if (dept == null)
                    return NotFound(new ApiErrorContract("Öğretim elemanı bulunamadı."));
                if (dept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Schedule", "by-instructor", instructorId, dept);
                    return NotFound(new ApiErrorContract("Öğretim elemanı bulunamadı."));
                }
            }

            var result = await _scheduleService.GetByInstructorAsync(instructorId, semesterId, scheduleId);
            return Ok(ToViewContract(result));
        }

        [HttpGet("by-room/{roomId:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ScheduleViewContract>> GetByRoom(int roomId, [FromQuery] int? semesterId, [FromQuery] int? scheduleId = null)
        {
            var result = await _scheduleService.GetByRoomAsync(roomId, semesterId, scheduleId);
            // Oda paylaşılan kaynak; roomId'ye scope yok ama response item'ları başka bölümün
            // dersini açığa çıkarmasın. Kendi bölümünün course code'larıyla filtrele (ExamsController by-room deseni).
            if (ShouldScopeToDepartment())
            {
                var deptId = _currentUser.DepartmentId!.Value;
                var ownDept = await _context.Courses
                    .Where(c => c.DepartmentId == deptId)
                    .Select(c => c.Code)
                    .ToListAsync();
                var ownDeptSet = new HashSet<string>(ownDept, StringComparer.OrdinalIgnoreCase);
                result.Items = result.Items
                    .Where(i => string.IsNullOrEmpty(i.CourseCode) || ownDeptSet.Contains(i.CourseCode))
                    .ToList();
            }
            return Ok(ToViewContract(result));
        }

        // Filtresiz genel görünüm — üretilen çizelgenin TAMAMINI döner. Çizelge Görüntüleme
        // sayfası açılışta bunu çağırır; kullanıcı grup/hoca/derslik seçmeden üretilen çizelgeyi görür.
        [HttpGet("full")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ScheduleViewContract>> GetFull([FromQuery] int? semesterId, [FromQuery] int? scheduleId = null)
        {
            var result = await _scheduleService.GetFullAsync(semesterId, scheduleId);
            // Bölüm-bazlı kullanıcı tüm üniversitenin çizelgesini görmesin: yalnızca kendi bölümünün
            // course code'larına ait kayıtları bırak (by-room handler ile birebir aynı desen).
            if (ShouldScopeToDepartment())
            {
                var deptId = _currentUser.DepartmentId!.Value;
                var ownDept = await _context.Courses
                    .Where(c => c.DepartmentId == deptId)
                    .Select(c => c.Code)
                    .ToListAsync();
                var ownDeptSet = new HashSet<string>(ownDept, StringComparer.OrdinalIgnoreCase);
                result.Items = result.Items
                    .Where(i => string.IsNullOrEmpty(i.CourseCode) || ownDeptSet.Contains(i.CourseCode))
                    .ToList();
            }
            return Ok(ToViewContract(result));
        }

        // Bölüm bazlı görünüm — seçilen bölümün TÜM çizelgesi (tüm grupları birlikte).
        [HttpGet("by-department/{departmentId:int}")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ScheduleViewContract>> GetByDepartment(int departmentId, [FromQuery] int? semesterId, [FromQuery] int? scheduleId = null)
        {
            // Bölüm-bazlı kullanıcı yalnızca kendi bölümünü görüntüleyebilir.
            if (ShouldScopeToDepartment() && departmentId != _currentUser.DepartmentId)
            {
                await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Schedule", "by-department", departmentId, departmentId);
                return NotFound(new ApiErrorContract("Bölüm bulunamadı."));
            }
            var result = await _scheduleService.GetByDepartmentAsync(departmentId, semesterId, scheduleId);
            return Ok(ToViewContract(result));
        }

        [HttpPost("validate-move")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ValidateMoveResponse>> ValidateMove([FromBody] ValidateMoveRequest request)
        {
            // Cross-dept koruma: başka bölümün çizelge kaydını doğrulamaya/taşımaya izin verme.
            if (ShouldScopeToDepartment())
            {
                var dept = await GetEntryDepartmentIdAsync(request.EntryId);
                if (dept == null)
                    return NotFound(new ApiErrorContract("Çizelge kaydı bulunamadı."));
                if (dept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Schedule", "validate-move", request.EntryId, dept);
                    return NotFound(new ApiErrorContract("Çizelge kaydı bulunamadı."));
                }
            }

            var result = await _scheduleService.ValidateMoveAsync(new ValidateMoveRequestModel
            {
                ScheduleId = request.ScheduleId,
                EntryId = request.EntryId,
                NewRoomId = request.NewRoomId,
                NewTimeSlotId = request.NewTimeSlotId
            });

            return Ok(new ValidateMoveResponse(result.IsValid, result.Violations, result.Warnings));
        }

        [HttpPut("move")]
        [Authorize(Policy = "ManageAcademicData")]
        public async Task<ActionResult<ScheduleSummaryContract>> Move([FromBody] ValidateMoveRequest request)
        {
            // Cross-dept koruma: başka bölümün çizelge kaydını taşımaya izin verme.
            if (ShouldScopeToDepartment())
            {
                var dept = await GetEntryDepartmentIdAsync(request.EntryId);
                if (dept == null)
                    return NotFound(new ApiErrorContract("Çizelge kaydı bulunamadı."));
                if (dept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Schedule", "move", request.EntryId, dept);
                    return NotFound(new ApiErrorContract("Çizelge kaydı bulunamadı."));
                }
            }

            var result = await _scheduleService.MoveAsync(new ValidateMoveRequestModel
            {
                ScheduleId = request.ScheduleId,
                EntryId = request.EntryId,
                NewRoomId = request.NewRoomId,
                NewTimeSlotId = request.NewTimeSlotId
            }, _currentUser.UserId, _currentUser.DepartmentId);

            return Ok(ToSummaryContract(result));
        }

        [HttpGet("export/pdf")]
        [Authorize(Policy = "InstructorPortal")]
        public async Task<IActionResult> ExportPdf([FromQuery] int? scheduleId, [FromQuery] int? semesterId, [FromQuery] string viewType = "group", [FromQuery] int? filterId = null)
        {
            if (!await CanExportViewAsync(viewType, filterId))
                return NotFound(new ApiErrorContract("Çizelge bulunamadı."));
            var content = await _scheduleService.ExportSchedulePdfAsync(scheduleId, semesterId, viewType, filterId);
            return File(content, "application/pdf", $"schedule-{viewType}.pdf");
        }

        [HttpGet("export/excel")]
        [Authorize(Policy = "InstructorPortal")]
        public async Task<IActionResult> ExportExcel([FromQuery] int? scheduleId, [FromQuery] int? semesterId, [FromQuery] string viewType = "group", [FromQuery] int? filterId = null)
        {
            if (!await CanExportViewAsync(viewType, filterId))
                return NotFound(new ApiErrorContract("Çizelge bulunamadı."));
            var content = await _scheduleService.ExportScheduleExcelAsync(scheduleId, semesterId, viewType, filterId);
            return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"schedule-{viewType}.xlsx");
        }

        private static ScheduleSummaryContract ToSummaryContract(ScheduleSummaryModel model)
        {
            return new ScheduleSummaryContract(
                model.ScheduleId,
                model.SemesterId,
                model.Status,
                model.HardViolations,
                model.SoftScore,
                model.SolveDuration,
                model.IsFeasible,
                model.EntryCount,
                model.CreatedAt,
                model.PublishedAt,
                model.Messages.Select((message, index) => new PreflightItemContract($"msg-{index}", "message", true, message)),
                model.Name);
        }

        private static ScheduleViewContract ToViewContract(ScheduleViewModel model)
        {
            return new ScheduleViewContract(
                model.ScheduleId,
                model.SemesterId,
                model.ViewType,
                model.FilterId,
                model.Status,
                model.IsFeasible,
                model.Items.Select(item => new ScheduleCellContract(
                    item.EntryId,
                    item.OfferingId,
                    item.SessionNumber,
                    item.CourseCode,
                    item.CourseName,
                    item.InstructorName,
                    item.StudentGroupCode,
                    item.RoomCode,
                    item.TimeSlotId,
                    item.DayOfWeek.ToString(),
                    $"{item.StartTime:hh\\:mm}-{item.EndTime:hh\\:mm}",
                    item.IsManualEdit,
                    item.RoomId)),
                model.Name);
        }
    }
}
