using API.DTOs;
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
    public class ExamsController : ControllerBase
    {
        private readonly IExamService _service;
        private readonly IExamScheduleService _scheduleService;
        private readonly ICurrentUserContext _currentUser;
        private readonly AppDbContext _context;
        private readonly IActivityLogService _audit;

        public ExamsController(
            IExamService service,
            IExamScheduleService scheduleService,
            ICurrentUserContext currentUser,
            AppDbContext context,
            IActivityLogService audit)
        {
            _service = service;
            _scheduleService = scheduleService;
            _currentUser = currentUser;
            _context = context;
            _audit = audit;
        }

        // ─── Department-scope helpers ────────────────────────────────────────
        // BUG #3 (cross-department leakage): Asistan/Instructor/DepartmentCoordinator
        // sadece kendi bölümünün sınav datasını görebilmeli.
        // Sadece Root ve SuperAdmin global bakar (IsCrossDepartmentScope).
        private bool ShouldScopeToDepartment() =>
            !_currentUser.IsCrossDepartmentScope() && _currentUser.DepartmentId.HasValue;

        private async Task<int?> GetExamDepartmentIdAsync(int examId)
        {
            return await _context.Exams
                .Where(e => e.Id == examId)
                .Select(e => (int?)e.Offering.Course.DepartmentId)
                .FirstOrDefaultAsync();
        }

        private async Task<int?> GetSessionDepartmentIdAsync(int sessionId)
        {
            return await _context.ExamSessions
                .Where(s => s.Id == sessionId)
                .Select(s => (int?)s.Exam.Offering.Course.DepartmentId)
                .FirstOrDefaultAsync();
        }

        private async Task<int?> GetExamRoomDepartmentIdAsync(int examRoomId)
        {
            return await _context.ExamRooms
                .Where(r => r.Id == examRoomId)
                .Select(r => (int?)r.ExamSession.Exam.Offering.Course.DepartmentId)
                .FirstOrDefaultAsync();
        }

        private async Task<int?> GetProctorDepartmentIdAsync(int proctorId)
        {
            return await _context.ExamProctors
                .Where(p => p.Id == proctorId)
                .Select(p => (int?)p.ExamRoom.ExamSession.Exam.Offering.Course.DepartmentId)
                .FirstOrDefaultAsync();
        }

        private async Task<int?> GetOfferingDepartmentIdAsync(int offeringId)
        {
            return await _context.Offerings
                .Where(o => o.Id == offeringId)
                .Select(o => (int?)o.Course.DepartmentId)
                .FirstOrDefaultAsync();
        }

        // Sweep #13 (live audit): schedule/* by-* endpoint'lerinde önceden hiçbir scope filtresi
        // yoktu — başka bölümün asistanı groupId/instructorId tahmin ederek erişebiliyordu.
        // Aşağıdaki helper'lar ve `ScenarioBelongsToScope` aynı pattern ile koruma sağlar.
        private async Task<int?> GetStudentGroupDepartmentIdAsync(int groupId)
        {
            return await _context.StudentGroups
                .Where(g => g.Id == groupId)
                .Select(g => (int?)g.DepartmentId)
                .FirstOrDefaultAsync();
        }

        private async Task<int?> GetInstructorDepartmentIdAsync(int instructorId)
        {
            return await _context.Instructors
                .Where(i => i.Id == instructorId)
                .Select(i => (int?)i.DepartmentId)
                .FirstOrDefaultAsync();
        }

        // ScheduleScenario'nun ownership'ı yok — `CreatedByUserId` üzerinden creator'a ulaşıp
        // o kullanıcının DepartmentId'sine bakıyoruz. Cross-dept asistan kendi bölümünün
        // scenario'su değilse auto-proctor çalıştıramamalı.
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

        // ─── Exam CRUD ───────────────────────────────────────────────────────────

        [HttpGet]
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<IEnumerable<ExamDto>>> GetAll([FromQuery] int? offeringId)
        {
            var items = offeringId.HasValue
                ? await _service.GetByOfferingAsync(offeringId.Value)
                : await _service.GetAllAsync();

            if (ShouldScopeToDepartment())
            {
                var deptId = _currentUser.DepartmentId!.Value;
                items = items.Where(e => e.Offering?.Course?.DepartmentId == deptId);
            }

            return Ok(items.Select(x => x.ToDto()));
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<ExamDto>> GetById(int id)
        {
            var item = await _service.GetByIdAsync(id);
            if (item == null)
                return NotFound(new { message = "Sınav bulunamadı." });
            if (ShouldScopeToDepartment() && item.Offering?.Course?.DepartmentId != _currentUser.DepartmentId)
            {
                // Bilgi sızıntısını önlemek için 403 yerine 404 döndür — başka bölümün sınavı varlığını
                // dahi açığa çıkarmıyoruz.
                return NotFound(new { message = "Sınav bulunamadı." });
            }
            return Ok(item.ToDto());
        }

        [HttpPost]
        [Authorize(Policy = "ManageExamData")]
        [AuditLog("Exam", "create")]
        public async Task<ActionResult<ExamDto>> Create([FromBody] ExamCreateDto dto)
        {
            if (ShouldScopeToDepartment())
            {
                var offeringDept = await GetOfferingDepartmentIdAsync(dto.OfferingId);
                if (offeringDept == null)
                    return NotFound(new { message = "Açılan ders bulunamadı." });
                if (offeringDept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Exam", "create", dto.OfferingId, offeringDept);
                    return Forbid();
                }
            }

            var entity = new Exam();
            entity.UpdateFromDto(dto);
            var created = await _service.CreateAsync(entity);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created.ToDto());
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = "ManageExamData")]
        [AuditLog("Exam", "update")]
        public async Task<ActionResult<ExamDto>> Update(int id, [FromBody] ExamCreateDto dto)
        {
            if (ShouldScopeToDepartment())
            {
                var existingDept = await GetExamDepartmentIdAsync(id);
                if (existingDept == null)
                    return NotFound(new { message = "Sınav bulunamadı." });
                if (existingDept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Exam", "update", id, existingDept);
                    return NotFound(new { message = "Sınav bulunamadı." });
                }

                // Eğer offering değiştiriliyorsa hedef offering de aynı bölümde olmalı
                var newDept = await GetOfferingDepartmentIdAsync(dto.OfferingId);
                if (newDept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Exam", "update", id, newDept);
                    return Forbid();
                }
            }

            var entity = new Exam();
            entity.UpdateFromDto(dto);
            var updated = await _service.UpdateAsync(id, entity);
            return Ok(updated.ToDto());
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = "ManageExamData")]
        [AuditLog("Exam", "delete", "Warning")]
        public async Task<ActionResult> Delete(int id)
        {
            if (ShouldScopeToDepartment())
            {
                var dept = await GetExamDepartmentIdAsync(id);
                if (dept == null)
                    return NotFound(new { message = "Sınav bulunamadı." });
                if (dept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "Exam", "delete", id, dept);
                    return NotFound(new { message = "Sınav bulunamadı." });
                }
            }

            await _service.DeleteAsync(id);
            return NoContent();
        }

        // ─── ExamSession ─────────────────────────────────────────────────────────

        [HttpGet("sessions/{sessionId:int}")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<ExamSessionDto>> GetSession(int sessionId)
        {
            var item = await _service.GetSessionByIdAsync(sessionId);
            if (item == null)
                return NotFound(new { message = "Sınav oturumu bulunamadı." });
            if (ShouldScopeToDepartment())
            {
                var dept = await GetSessionDepartmentIdAsync(sessionId);
                if (dept != _currentUser.DepartmentId)
                    return NotFound(new { message = "Sınav oturumu bulunamadı." });
            }
            return Ok(item.ToDto());
        }

        [HttpPost("sessions")]
        [Authorize(Policy = "ManageExamData")]
        [AuditLog("ExamSession", "create")]
        public async Task<ActionResult<ExamSessionDto>> CreateSession([FromBody] ExamSessionCreateDto dto)
        {
            if (ShouldScopeToDepartment())
            {
                var dept = await GetExamDepartmentIdAsync(dto.ExamId);
                if (dept == null)
                    return NotFound(new { message = "Sınav bulunamadı." });
                if (dept != _currentUser.DepartmentId)
                    return Forbid();
            }

            var entity = new ExamSession
            {
                ExamId = dto.ExamId,
                ScenarioId = dto.ScenarioId,
                ExamDate = dto.ExamDate,
                TimeSlotId = dto.TimeSlotId
            };
            var created = await _service.CreateSessionAsync(entity);
            return CreatedAtAction(nameof(GetSession), new { sessionId = created.Id }, created.ToDto());
        }

        [HttpPut("sessions/{sessionId:int}")]
        [Authorize(Policy = "ManageExamData")]
        [AuditLog("ExamSession", "update")]
        public async Task<ActionResult<ExamSessionDto>> UpdateSession(int sessionId, [FromBody] ExamSessionCreateDto dto)
        {
            if (ShouldScopeToDepartment())
            {
                var dept = await GetSessionDepartmentIdAsync(sessionId);
                if (dept == null)
                    return NotFound(new { message = "Sınav oturumu bulunamadı." });
                if (dept != _currentUser.DepartmentId)
                    return NotFound(new { message = "Sınav oturumu bulunamadı." });
            }

            var entity = new ExamSession
            {
                ExamDate = dto.ExamDate,
                TimeSlotId = dto.TimeSlotId
            };
            var updated = await _service.UpdateSessionAsync(sessionId, entity);
            return Ok(updated.ToDto());
        }

        [HttpDelete("sessions/{sessionId:int}")]
        [Authorize(Policy = "ManageExamData")]
        [AuditLog("ExamSession", "delete", "Warning")]
        public async Task<ActionResult> DeleteSession(int sessionId)
        {
            if (ShouldScopeToDepartment())
            {
                var dept = await GetSessionDepartmentIdAsync(sessionId);
                if (dept == null)
                    return NotFound(new { message = "Sınav oturumu bulunamadı." });
                if (dept != _currentUser.DepartmentId)
                    return NotFound(new { message = "Sınav oturumu bulunamadı." });
            }

            await _service.DeleteSessionAsync(sessionId);
            return NoContent();
        }

        // ─── ExamRoom ─────────────────────────────────────────────────────────────

        [HttpPost("rooms")]
        [Authorize(Policy = "ManageExamData")]
        [AuditLog("ExamRoom", "create")]
        public async Task<ActionResult<ExamRoomDto>> AddRoom([FromBody] ExamRoomCreateDto dto)
        {
            if (ShouldScopeToDepartment())
            {
                var dept = await GetSessionDepartmentIdAsync(dto.ExamSessionId);
                if (dept == null)
                    return NotFound(new { message = "Sınav oturumu bulunamadı." });
                if (dept != _currentUser.DepartmentId)
                    return Forbid();
            }

            var entity = new ExamRoom
            {
                ExamSessionId = dto.ExamSessionId,
                RoomId = dto.RoomId,
                AllocatedStudents = dto.AllocatedStudents
            };
            var created = await _service.AddRoomAsync(entity);
            return Ok(created.ToDto());
        }

        [HttpDelete("rooms/{examRoomId:int}")]
        [Authorize(Policy = "ManageExamData")]
        [AuditLog("ExamRoom", "delete", "Warning")]
        public async Task<ActionResult> DeleteRoom(int examRoomId)
        {
            if (ShouldScopeToDepartment())
            {
                var dept = await GetExamRoomDepartmentIdAsync(examRoomId);
                if (dept == null)
                    return NotFound(new { message = "Sınav salonu bulunamadı." });
                if (dept != _currentUser.DepartmentId)
                    return NotFound(new { message = "Sınav salonu bulunamadı." });
            }

            await _service.DeleteRoomAsync(examRoomId);
            return NoContent();
        }

        // ─── ExamProctor ──────────────────────────────────────────────────────────

        [HttpPost("proctors")]
        [Authorize(Policy = "ManageExamData")]
        [AuditLog("ExamProctor", "create")]
        public async Task<ActionResult<ExamProctorDto>> AssignProctor([FromBody] ExamProctorCreateDto dto)
        {
            if (ShouldScopeToDepartment())
            {
                var dept = await GetExamRoomDepartmentIdAsync(dto.ExamRoomId);
                if (dept == null)
                    return NotFound(new { message = "Sınav salonu bulunamadı." });
                if (dept != _currentUser.DepartmentId)
                    return Forbid();
            }

            var entity = new ExamProctor
            {
                ExamRoomId = dto.ExamRoomId,
                InstructorId = dto.InstructorId,
                Role = dto.Role,
                IsAutoAssigned = dto.IsAutoAssigned
            };
            var created = await _service.AssignProctorAsync(entity);
            return Ok(created.ToDto());
        }

        [HttpDelete("proctors/{proctorId:int}")]
        [Authorize(Policy = "ManageExamData")]
        [AuditLog("ExamProctor", "delete", "Warning")]
        public async Task<ActionResult> RemoveProctor(int proctorId)
        {
            if (ShouldScopeToDepartment())
            {
                var dept = await GetProctorDepartmentIdAsync(proctorId);
                if (dept == null)
                    return NotFound(new { message = "Gözetmen ataması bulunamadı." });
                if (dept != _currentUser.DepartmentId)
                    return NotFound(new { message = "Gözetmen ataması bulunamadı." });
            }

            await _service.RemoveProctorAsync(proctorId);
            return NoContent();
        }

        // PORTAL-01: Giriş yapan öğretim elemanı/asistan kendi gözetmenlik görevlerini görür.
        // Otomatik atama canlıdır ama önceden hiçbir GET ucu bunları kullanıcıya döndürmüyordu;
        // Asistan portalındaki "Gözetmenlik" kartı bu yüzden hep boş görünüyordu. (Denetim: PORTAL-01)
        [HttpGet("proctors/me")]
        [Authorize(Policy = "InstructorPortal")]
        public async Task<ActionResult> GetMyProctorDuties(CancellationToken ct)
        {
            if (!_currentUser.InstructorId.HasValue)
                return Ok(Array.Empty<object>());

            var instructorId = _currentUser.InstructorId.Value;
            var duties = await _context.ExamProctors
                .Where(p => p.InstructorId == instructorId)
                .Include(p => p.ExamRoom).ThenInclude(r => r.Room)
                .Include(p => p.ExamRoom).ThenInclude(r => r.ExamSession).ThenInclude(s => s.Exam).ThenInclude(e => e.Offering).ThenInclude(o => o.Course)
                .Include(p => p.ExamRoom).ThenInclude(r => r.ExamSession).ThenInclude(s => s.TimeSlot)
                .OrderBy(p => p.ExamRoom.ExamSession.ExamDate)
                .ThenBy(p => p.ExamRoom.ExamSession.TimeSlot.StartTime)
                .Select(p => new
                {
                    id = p.Id,
                    courseCode = p.ExamRoom.ExamSession.Exam.Offering.Course.Code,
                    courseName = p.ExamRoom.ExamSession.Exam.Offering.Course.Name,
                    examDate = p.ExamRoom.ExamSession.ExamDate,
                    startTime = p.ExamRoom.ExamSession.TimeSlot.StartTime,
                    endTime = p.ExamRoom.ExamSession.TimeSlot.EndTime,
                    roomCode = p.ExamRoom.Room.Code,
                    role = p.Role.ToString()
                })
                .ToListAsync(ct);

            return Ok(duties);
        }

        // ─── Exam Schedule Solver ──────────────────────────────────────────────────

        // Sweep #19: Solver scope helper'ı. Root/SuperAdmin → null (tüm üniversite).
        // DC/Asistan/Instructor → kendi DepartmentId'si → yalnızca o bölümün sınavları çözülür.
        private int? GetSolverScopeDeptId() =>
            _currentUser.IsCrossDepartmentScope() ? null : _currentUser.DepartmentId;

        [HttpGet("schedule/preflight")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<ExamPreflightResultModel>> Preflight([FromQuery] int? semesterId, [FromQuery] List<int>? offeringIds, [FromQuery] string? examType, CancellationToken ct)
        {
            // offeringIds: opsiyonel offering-subset. null/boş → dönemin tüm sınavları (eski davranış),
            // dolu → yalnızca seçilen offering'ler. Subset yalnız daraltır; dept-scope korunur.
            // examType: opsiyonel sınav türü filtresi (Vize/Final/Butunleme) — boşsa tüm türler.
            var result = await _scheduleService.PreflightAsync(semesterId, GetSolverScopeDeptId(), offeringIds, examType, ct);
            return Ok(result);
        }

        [HttpPost("schedule/solve")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<ExamSolveSummaryModel>> Solve([FromBody] ExamSolveRequestModel request, CancellationToken ct)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            // Solver kapsam: cross-dept değilse Mehmet kendi bölümünün sınavlarını çözer.
            // Offering-subset request.OfferingIds üzerinden taşınır (null/boş → eski davranış);
            // SolveAsync bunu dept-scope ile birlikte uygular (subset yalnız daraltır).
            var result = await _scheduleService.SolveAsync(request, userId, GetSolverScopeDeptId(), ct);
            return Ok(result);
        }

        // Kayıtlı sınav senaryolarının listesi — kullanıcı isminden seçip görüntüler.
        [HttpGet("schedule/scenarios")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<IEnumerable<ExamScenarioListItemModel>>> GetScenarios([FromQuery] int? semesterId, CancellationToken ct)
        {
            var items = await _scheduleService.ListScenariosAsync(semesterId, ct);
            return Ok(items);
        }

        // Filtresiz genel görünüm — senaryonun TÜM sınavları (bölümün toplu sınav programı).
        // Görüntüleme açılışta bunu çağırır; kullanıcı grup/hoca/derslik seçmeden programı görür.
        [HttpGet("schedule/full")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<ExamScheduleViewModel>> GetFull([FromQuery] int scenarioId, CancellationToken ct)
        {
            var result = await _scheduleService.GetFullAsync(scenarioId, ct);
            // Bölüm-bazlı kullanıcı tüm bölümlerin sınavlarını görmesin: kendi bölümünün course code'larıyla filtrele (by-room deseni).
            if (ShouldScopeToDepartment())
            {
                var deptId = _currentUser.DepartmentId!.Value;
                var ownDept = await _context.Courses
                    .Where(c => c.DepartmentId == deptId)
                    .Select(c => c.Code)
                    .ToListAsync(ct);
                var ownDeptSet = new HashSet<string>(ownDept, StringComparer.OrdinalIgnoreCase);
                result.Items = result.Items
                    .Where(i => string.IsNullOrEmpty(i.CourseCode) || ownDeptSet.Contains(i.CourseCode))
                    .ToList();
            }
            return Ok(result);
        }

        // Sınav oturumunu taşı (manuel yer değiştirme) — yeni tarih + zaman dilimi.
        [HttpPut("schedule/move-session")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<IActionResult> MoveSession([FromBody] ExamMoveRequestModel request, CancellationToken ct)
        {
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            await _scheduleService.MoveSessionAsync(request, userId, GetSolverScopeDeptId(), ct);
            return NoContent();
        }

        // Sınav programını dışa aktar (PDF/Excel) — mevcut görünüme (viewType/filterId) göre.
        [HttpGet("schedule/export/pdf")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<IActionResult> ExportPdf([FromQuery] int scenarioId, [FromQuery] string? viewType = null, [FromQuery] int? filterId = null, CancellationToken ct = default)
        {
            var content = await _scheduleService.ExportPdfAsync(scenarioId, viewType, filterId, ct);
            return File(content, "application/pdf", $"sinav-programi-{scenarioId}.pdf");
        }

        [HttpGet("schedule/export/excel")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<IActionResult> ExportExcel([FromQuery] int scenarioId, [FromQuery] string? viewType = null, [FromQuery] int? filterId = null, CancellationToken ct = default)
        {
            var content = await _scheduleService.ExportExcelAsync(scenarioId, viewType, filterId, ct);
            return File(content, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"sinav-programi-{scenarioId}.xlsx");
        }

        // Bölüm bazlı görünüm — seçilen bölümün TÜM sınavları (tüm grupları birlikte).
        [HttpGet("schedule/by-department/{departmentId:int}")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<ExamScheduleViewModel>> GetByDepartment(int departmentId, [FromQuery] int scenarioId, CancellationToken ct)
        {
            // Bölüm-bazlı kullanıcı yalnızca kendi bölümünü görüntüleyebilir.
            if (ShouldScopeToDepartment() && departmentId != _currentUser.DepartmentId)
            {
                await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "ExamSchedule", "by-department", departmentId, departmentId);
                return NotFound(new { message = "Bölüm bulunamadı." });
            }
            var result = await _scheduleService.GetByDepartmentAsync(departmentId, scenarioId, ct);
            return Ok(result);
        }

        [HttpGet("schedule/by-group/{groupId:int}")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<ExamScheduleViewModel>> GetByGroup(int groupId, [FromQuery] int scenarioId, CancellationToken ct)
        {
            // Sweep #13: Cross-dept koruma. Önceden Mehmet (CENG asistan) → /by-group/3 (EE1A)
            // çağırıp EE schedule'ını görebiliyordu. Şimdi başka bölüm grubu → 404 + audit.
            if (ShouldScopeToDepartment())
            {
                var dept = await GetStudentGroupDepartmentIdAsync(groupId);
                if (dept == null)
                    return NotFound(new { message = "Öğrenci grubu bulunamadı." });
                if (dept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "ExamSchedule", "by-group", groupId, dept);
                    return NotFound(new { message = "Öğrenci grubu bulunamadı." });
                }
            }

            var result = await _scheduleService.GetByGroupAsync(groupId, scenarioId, ct);
            return Ok(result);
        }

        [HttpGet("schedule/by-instructor/{instructorId:int}")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<ExamScheduleViewModel>> GetByInstructor(int instructorId, [FromQuery] int scenarioId, CancellationToken ct)
        {
            // Sweep #13: Cross-dept koruma + Instructor self-only kontrolü.
            // Instructor rolündekiler sadece kendi profilinin sınav schedule'ını görebilir.
            if (_currentUser.IsInstructor() && _currentUser.InstructorId != instructorId)
            {
                return Forbid();
            }
            if (ShouldScopeToDepartment())
            {
                var dept = await GetInstructorDepartmentIdAsync(instructorId);
                if (dept == null)
                    return NotFound(new { message = "Öğretim elemanı bulunamadı." });
                if (dept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "ExamSchedule", "by-instructor", instructorId, dept);
                    return NotFound(new { message = "Öğretim elemanı bulunamadı." });
                }
            }

            var result = await _scheduleService.GetByInstructorAsync(instructorId, scenarioId, ct);
            return Ok(result);
        }

        [HttpGet("schedule/by-room/{roomId:int}")]
        [Authorize(Policy = "ManageExamData")]
        public async Task<ActionResult<ExamScheduleViewModel>> GetByRoom(int roomId, [FromQuery] int scenarioId, CancellationToken ct)
        {
            // Sweep #13: Odalar paylaşılan kaynak olduğu için scope yok, ama response'taki
            // items başka bölümün dersleri olabilir. Bilgi sızıntısını engellemek için
            // cross-dept asistan/coordinator response'u kendi bölümünün item'larıyla filtrele.
            var result = await _scheduleService.GetByRoomAsync(roomId, scenarioId, ct);
            if (ShouldScopeToDepartment())
            {
                var deptId = _currentUser.DepartmentId!.Value;
                // Filter items to current dept only — courseCode başka bölümü açığa çıkarabilir.
                var ownDept = await _context.Courses
                    .Where(c => c.DepartmentId == deptId)
                    .Select(c => c.Code)
                    .ToListAsync(ct);
                var ownDeptSet = new HashSet<string>(ownDept, StringComparer.OrdinalIgnoreCase);
                result.Items = result.Items
                    .Where(i => string.IsNullOrEmpty(i.CourseCode) || ownDeptSet.Contains(i.CourseCode))
                    .ToList();
            }
            return Ok(result);
        }

        [HttpPost("schedule/assign-proctors/{scenarioId:int}")]
        [Authorize(Policy = "ManageExamData")]
        [AuditLog("ExamSchedule", "auto-assign-proctors", "Warning")]
        public async Task<ActionResult<ProctorAssignmentResultModel>> AssignProctors(int scenarioId, CancellationToken ct)
        {
            // Sweep #13: Önceden hiçbir scope yoktu — Mehmet başka bölümün scenario'suna
            // proctor atayabiliyordu (kendi olmayan EE Hoca'ya bile başgözetmenlik).
            // Şimdi scenario creator'ının dept'i kontrol edilir.
            if (ShouldScopeToDepartment())
            {
                var ownerDept = await GetScenarioOwnerDepartmentIdAsync(scenarioId);
                // Owner'ın bölümü yoksa (Root/SuperAdmin global scenario yarattıysa), asistan dokunmamalı.
                if (ownerDept == null)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "ExamSchedule", "auto-assign-proctors", scenarioId, null);
                    return Forbid();
                }
                if (ownerDept != _currentUser.DepartmentId)
                {
                    await this.LogCrossDeptAttemptAsync(_audit, _currentUser, "ExamSchedule", "auto-assign-proctors", scenarioId, ownerDept);
                    return Forbid();
                }
            }
            var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var result = await _scheduleService.AutoAssignProctorsAsync(scenarioId, userId, _currentUser.DepartmentId, ct);
            return Ok(result);
        }
    }
}
