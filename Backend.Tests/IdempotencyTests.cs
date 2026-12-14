using Entities;
using Entities.Enums;
using Microsoft.EntityFrameworkCore;
using Services;
using Services.Models;

namespace Backend.Tests
{
    /// <summary>
    /// Idempotency regression — kullanıcı üst üste basarsa solver duplicate iş yapmamalı,
    /// son N saniye içinde aynı parametrelerle yaratılan sonuç döndürülmeli.
    /// </summary>
    public class IdempotencyTests
    {
        // ─── ScheduleService.SolveAsync ─────────────────────────────────────────

        [Fact]
        public async Task ScheduleSolve_RepeatedCallsWithinWindow_ReturnSameDraft()
        {
            await using var context = TestContextFactory.CreateContext(nameof(ScheduleSolve_RepeatedCallsWithinWindow_ReturnSameDraft));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            const string userId = "user-x";

            // Manuel olarak son 5sn'de yaratılmış bir draft ekle (solve'ı simüle etmeden)
            var existing = new Schedule
            {
                SemesterId = semesterId,
                Status = ScheduleStatus.Draft,
                IsFeasible = true,
                HardViolations = 0,
                SoftScore = 0,
                SolveDuration = 1.5,
                CreatedByUserId = userId,
            };
            context.Schedules.Add(existing);
            await context.SaveChangesAsync();
            // AppDbContext.SetTimestamps SaveChanges'ta CreatedAt'i override eder.
            // Test için 5sn öncesini simüle: SaveChanges SONRA manuel update (Modified state'de
            // CreatedAt değil sadece UpdatedAt set edilir, manuel CreatedAt korunur).
            existing.CreatedAt = DateTime.UtcNow.AddSeconds(-5);
            await context.SaveChangesAsync();

            var service = new ScheduleService(context, new ActivityLogService(context));

            // Şimdi solve çağrılıyor — idempotency tetiklenmeli, OR-Tools'a girmemeli
            var result = await service.SolveAsync(
                new ScheduleSolveRequestModel { SemesterId = semesterId, OverwriteExistingDraft = true },
                actorUserId: userId,
                actorDepartmentId: null);

            // Aynı schedule ID döndürülmüş olmalı (yeni yaratılmadı)
            Assert.Equal(existing.Id, result.ScheduleId);
            // DB'de tek bir schedule olmalı (yeni eklenmemiş)
            Assert.Equal(1, await context.Schedules.CountAsync());
        }

        [Fact]
        public async Task ScheduleSolve_StaleDraft_DoesNotReuse()
        {
            await using var context = TestContextFactory.CreateContext(nameof(ScheduleSolve_StaleDraft_DoesNotReuse));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            const string userId = "user-x";

            // 60 saniye öncesi — pencerenin dışında
            var stale = new Schedule
            {
                SemesterId = semesterId,
                Status = ScheduleStatus.Draft,
                IsFeasible = true,
                HardViolations = 0,
                SoftScore = 0,
                SolveDuration = 0,
                CreatedByUserId = userId,
            };
            context.Schedules.Add(stale);
            await context.SaveChangesAsync();
            stale.CreatedAt = DateTime.UtcNow.AddSeconds(-60);
            await context.SaveChangesAsync();

            var service = new ScheduleService(context, new ActivityLogService(context));

            // Solve çağrılıyor — preflight fail edecek (no offerings) ama idempotency tetiklenmemeli
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.SolveAsync(
                    new ScheduleSolveRequestModel { SemesterId = semesterId, OverwriteExistingDraft = false },
                    actorUserId: userId,
                    actorDepartmentId: null));

            // Mevcut draft hâlâ tek (yeni ekleme yok ama eski de döndürülmedi — preflight throw etti)
            Assert.Equal(1, await context.Schedules.CountAsync());
        }

        [Fact]
        public async Task ScheduleSolve_DifferentUser_DoesNotReuse()
        {
            await using var context = TestContextFactory.CreateContext(nameof(ScheduleSolve_DifferentUser_DoesNotReuse));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);

            // User A'nın 5sn önceki draft'ı
            var draftA = new Schedule
            {
                SemesterId = semesterId,
                Status = ScheduleStatus.Draft,
                IsFeasible = true,
                HardViolations = 0,
                SoftScore = 0,
                SolveDuration = 0,
                CreatedByUserId = "user-A",
            };
            context.Schedules.Add(draftA);
            await context.SaveChangesAsync();
            draftA.CreatedAt = DateTime.UtcNow.AddSeconds(-5);
            await context.SaveChangesAsync();

            var service = new ScheduleService(context, new ActivityLogService(context));

            // User B solve çağırıyor — A'nın draft'ı kullanılmamalı (per-user scope)
            // Preflight fail edecek (no offerings) — exception bekle
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                service.SolveAsync(
                    new ScheduleSolveRequestModel { SemesterId = semesterId, OverwriteExistingDraft = false },
                    actorUserId: "user-B",
                    actorDepartmentId: null));
        }

        // ─── ExamScheduleService.SolveAsync ─────────────────────────────────────

        [Fact]
        public async Task ExamSolve_RepeatedCallsWithinWindow_ReturnSameScenario()
        {
            await using var context = TestContextFactory.CreateContext(nameof(ExamSolve_RepeatedCallsWithinWindow_ReturnSameScenario));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            const string userId = "user-x";

            // Son 5sn'de scenario yaratılmış simülasyonu
            var existing = new ScheduleScenario
            {
                TermId = semesterId,
                Name = "preexisting",
                Status = ScheduleStatus.Draft,
                TotalPenalty = 0,
                HardViolations = 0,
                CreatedByUserId = userId,
            };
            context.ScheduleScenarios.Add(existing);
            await context.SaveChangesAsync();
            existing.CreatedAt = DateTime.UtcNow.AddSeconds(-5);
            await context.SaveChangesAsync();

            var service = new ExamScheduleService(context, new ActivityLogService(context));

            var result = await service.SolveAsync(
                new ExamSolveRequestModel { SemesterId = semesterId, StartDate = new DateOnly(2026, 6, 1), EndDate = new DateOnly(2026, 6, 15), MinGapDays = 1, SolveTimeoutSeconds = 30 },
                actorUserId: userId,
                actorDepartmentId: null);

            Assert.Equal(existing.Id, result.ScenarioId);
            Assert.Contains("Idempotent", string.Join(" ", result.Messages));
            // Yeni scenario eklenmemiş
            Assert.Equal(1, await context.ScheduleScenarios.CountAsync());
        }

        // ─── AutoAssignProctorsAsync ────────────────────────────────────────────

        [Fact]
        public async Task AutoAssignProctors_RepeatedWithinWindow_ReturnsCached()
        {
            await using var context = TestContextFactory.CreateContext(nameof(AutoAssignProctors_RepeatedWithinWindow_ReturnsCached));
            var semesterId = await TestContextFactory.SeedActiveSemesterAsync(context);
            const string userId = "user-x";

            var scenario = new ScheduleScenario
            {
                TermId = semesterId,
                Name = "test",
                Status = ScheduleStatus.Draft,
            };
            context.ScheduleScenarios.Add(scenario);
            await context.SaveChangesAsync();

            // Son auto-assign'ın izini ActivityLog'a koy
            var logEntry = new ActivityLog
            {
                ActivityType = "proctor-auto-assign",
                EntityType = "ExamProctor",
                Message = $"Auto-assigned 5 proctors for scenario #{scenario.Id}.",
                UserId = userId,
            };
            context.ActivityLogs.Add(logEntry);
            await context.SaveChangesAsync();
            logEntry.CreatedAt = DateTime.UtcNow.AddSeconds(-5);
            await context.SaveChangesAsync();

            var service = new ExamScheduleService(context, new ActivityLogService(context));
            var result = await service.AutoAssignProctorsAsync(scenario.Id, userId, null);

            Assert.Contains("yeniden kullanıldı", string.Join(" ", result.Warnings));
            Assert.Equal(scenario.Id, result.ScenarioId);
        }
    }
}
