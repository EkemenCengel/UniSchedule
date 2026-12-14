using System.Linq.Expressions;
using Entities;
using Entities.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Repositories.Identity;

namespace Repositories.Data
{
    public class AppDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<University> Universities => Set<University>();
        public DbSet<Faculty> Faculties => Set<Faculty>();
        public DbSet<AcademicProgram> Programs => Set<AcademicProgram>();
        public DbSet<Curriculum> Curricula => Set<Curriculum>();
        public DbSet<Department> Departments => Set<Department>();
        public DbSet<Course> Courses => Set<Course>();
        public DbSet<CourseEquivalence> CourseEquivalences => Set<CourseEquivalence>();
        public DbSet<CourseDepartment> CourseDepartments => Set<CourseDepartment>();
        public DbSet<Instructor> Instructors => Set<Instructor>();
        public DbSet<InstructorAvailability> InstructorAvailabilities => Set<InstructorAvailability>();
        public DbSet<InstructorUnavailability> InstructorUnavailabilities => Set<InstructorUnavailability>();
        public DbSet<InstructorPreference> InstructorPreferences => Set<InstructorPreference>();
        public DbSet<Room> Rooms => Set<Room>();
        public DbSet<RoomFeature> RoomFeatures => Set<RoomFeature>();
        public DbSet<StudentGroup> StudentGroups => Set<StudentGroup>();
        public DbSet<Student> Students => Set<Student>();
        public DbSet<TimeSlot> TimeSlots => Set<TimeSlot>();
        public DbSet<Offering> Offerings => Set<Offering>();
        public DbSet<OfferingSession> OfferingSessions => Set<OfferingSession>();
        public DbSet<OfferingGroup> OfferingGroups => Set<OfferingGroup>();
        public DbSet<OfferingInstructor> OfferingInstructors => Set<OfferingInstructor>();
        public DbSet<Constraint> Constraints => Set<Constraint>();
        public DbSet<ConstraintDefinition> ConstraintDefinitions => Set<ConstraintDefinition>();
        public DbSet<ConstraintSetting> ConstraintSettings => Set<ConstraintSetting>();
        public DbSet<ConstraintInstance> ConstraintInstances => Set<ConstraintInstance>();
        public DbSet<ConstraintParam> ConstraintParams => Set<ConstraintParam>();
        public DbSet<Semester> Semesters => Set<Semester>();
        public DbSet<AcademicTerm> AcademicTerms => Set<AcademicTerm>();
        public DbSet<Schedule> Schedules => Set<Schedule>();
        public DbSet<ScheduleScenario> ScheduleScenarios => Set<ScheduleScenario>();
        public DbSet<ScheduleEntry> ScheduleEntries => Set<ScheduleEntry>();
        public DbSet<ScheduleAssignment> ScheduleAssignments => Set<ScheduleAssignment>();
        public DbSet<Violation> Violations => Set<Violation>();
        public DbSet<AssignmentViolation> AssignmentViolations => Set<AssignmentViolation>();
        public DbSet<Exam> Exams => Set<Exam>();
        public DbSet<ExamSession> ExamSessions => Set<ExamSession>();
        public DbSet<ExamRoom> ExamRooms => Set<ExamRoom>();
        public DbSet<ExamProctor> ExamProctors => Set<ExamProctor>();
        public DbSet<Notification> Notifications => Set<Notification>();
        public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();
        public DbSet<SpecialConflictRequest> SpecialConflictRequests => Set<SpecialConflictRequest>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            ConfigureIdentityTables(modelBuilder);
            ConfigureGlobalFilters(modelBuilder);
            ConfigureLegacyTableNames(modelBuilder);
            ConfigureRelationships(modelBuilder);
            ConfigureIndexes(modelBuilder);
            ConfigureEnumConversions(modelBuilder);
        }

        private static void ConfigureIdentityTables(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<ApplicationUser>().ToTable("user");
            modelBuilder.Entity<IdentityRole>().ToTable("role");
            modelBuilder.Entity<IdentityUserRole<string>>().ToTable("user_role");
            modelBuilder.Entity<IdentityUserClaim<string>>().ToTable("user_claim");
            modelBuilder.Entity<IdentityUserLogin<string>>().ToTable("user_login");
            modelBuilder.Entity<IdentityRoleClaim<string>>().ToTable("role_claim");
            modelBuilder.Entity<IdentityUserToken<string>>().ToTable("user_token");
        }

        private static void ConfigureGlobalFilters(ModelBuilder modelBuilder)
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                if (!typeof(BaseEntity).IsAssignableFrom(entityType.ClrType))
                {
                    continue;
                }

                var parameter = Expression.Parameter(entityType.ClrType, "e");
                var property = Expression.Property(parameter, nameof(BaseEntity.IsDeleted));
                var filter = Expression.Lambda(Expression.Equal(property, Expression.Constant(false)), parameter);
                modelBuilder.Entity(entityType.ClrType).HasQueryFilter(filter);
            }
        }

        private static void ConfigureLegacyTableNames(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Constraint>().ToTable("constraint_legacy");
            modelBuilder.Entity<ConstraintSetting>().ToTable("constraint_setting_legacy");
            modelBuilder.Entity<Semester>().ToTable("semester_legacy");
            modelBuilder.Entity<Schedule>().ToTable("schedule_legacy");
            modelBuilder.Entity<ScheduleEntry>().ToTable("schedule_entry_legacy");
            modelBuilder.Entity<Violation>().ToTable("violation_legacy");
            modelBuilder.Entity<InstructorAvailability>().ToTable("instructor_availability_legacy");
            modelBuilder.Entity<SpecialConflictRequest>().ToTable("special_conflict_request_legacy");
            modelBuilder.Entity<ActivityLog>().ToTable("activity_log");

            // Legacy entities keep their old tables; target-schema relations stay on the new entity set.
            modelBuilder.Entity<Constraint>().Ignore(x => x.Instances);
            modelBuilder.Entity<Semester>().Ignore(x => x.Offerings);
            modelBuilder.Entity<Semester>().Ignore(x => x.TimeSlots);
            modelBuilder.Entity<Semester>().Ignore(x => x.ConstraintInstances);
            modelBuilder.Entity<Semester>().Ignore(x => x.InstructorUnavailabilities);
            modelBuilder.Entity<Semester>().Ignore(x => x.InstructorPreferences);
        }

        private static void ConfigureRelationships(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Department>()
                .HasOne(d => d.FacultyEntity)
                .WithMany(f => f.Departments)
                .HasForeignKey(d => d.FacultyId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AcademicProgram>()
                .HasOne(p => p.Department)
                .WithMany(d => d.Programs)
                .HasForeignKey(p => p.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Curriculum>()
                .HasOne(c => c.Program)
                .WithMany(p => p.Curricula)
                .HasForeignKey(c => c.ProgramId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Course>()
                .HasOne(c => c.Curriculum)
                .WithMany(cu => cu.Courses)
                .HasForeignKey(c => c.CurriculumId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Course>()
                .HasOne(c => c.Department)
                .WithMany(d => d.Courses)
                .HasForeignKey(c => c.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<StudentGroup>()
                .HasOne(sg => sg.Curriculum)
                .WithMany(c => c.StudentGroups)
                .HasForeignKey(sg => sg.CurriculumId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<StudentGroup>()
                .HasOne(sg => sg.Department)
                .WithMany(d => d.StudentGroups)
                .HasForeignKey(sg => sg.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Room>()
                .HasOne(r => r.Faculty)
                .WithMany(f => f.Rooms)
                .HasForeignKey(r => r.FacultyId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AcademicTerm>()
                .HasOne(t => t.University)
                .WithMany(u => u.AcademicTerms)
                .HasForeignKey(t => t.UniversityId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AcademicTerm>()
                .HasOne(t => t.ClonedFromTerm)
                .WithMany(t => t.Clones)
                .HasForeignKey(t => t.ClonedFromTermId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TimeSlot>()
                .HasOne(ts => ts.Semester)
                .WithMany(t => t.TimeSlots)
                .HasForeignKey(ts => ts.TermId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Offering>()
                .HasOne(o => o.Semester)
                .WithMany(t => t.Offerings)
                .HasForeignKey(o => o.TermId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Offering>()
                .HasOne(o => o.Course)
                .WithMany(c => c.Offerings)
                .HasForeignKey(o => o.CourseId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Offering>()
                .HasOne(o => o.Instructor)
                .WithMany(i => i.Offerings)
                .HasForeignKey(o => o.InstructorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Offering>()
                .HasOne(o => o.StudentGroup)
                .WithMany(sg => sg.Offerings)
                .HasForeignKey(o => o.StudentGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CourseEquivalence>()
                .HasOne(ce => ce.Course1)
                .WithMany(c => c.PrimaryEquivalences)
                .HasForeignKey(ce => ce.CourseId1)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CourseEquivalence>()
                .HasOne(ce => ce.Course2)
                .WithMany(c => c.SecondaryEquivalences)
                .HasForeignKey(ce => ce.CourseId2)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<CourseDepartment>()
                .HasOne(cd => cd.Course)
                .WithMany(c => c.CourseDepartments)
                .HasForeignKey(cd => cd.CourseId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CourseDepartment>()
                .HasOne(cd => cd.Department)
                .WithMany(d => d.CourseDepartments)
                .HasForeignKey(cd => cd.DepartmentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OfferingSession>()
                .HasOne(os => os.Offering)
                .WithMany(o => o.Sessions)
                .HasForeignKey(os => os.OfferingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OfferingGroup>()
                .HasOne(og => og.Offering)
                .WithMany(o => o.Groups)
                .HasForeignKey(og => og.OfferingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OfferingGroup>()
                .HasOne(og => og.StudentGroup)
                .WithMany(sg => sg.OfferingGroups)
                .HasForeignKey(og => og.StudentGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OfferingInstructor>()
                .HasOne(oi => oi.Offering)
                .WithMany(o => o.Instructors)
                .HasForeignKey(oi => oi.OfferingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OfferingInstructor>()
                .HasOne(oi => oi.Instructor)
                .WithMany(i => i.OfferingInstructors)
                .HasForeignKey(oi => oi.InstructorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RoomFeature>()
                .HasOne(rf => rf.Room)
                .WithMany(r => r.Features)
                .HasForeignKey(rf => rf.RoomId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<InstructorUnavailability>()
                .HasOne(iu => iu.Instructor)
                .WithMany(i => i.Unavailabilities)
                .HasForeignKey(iu => iu.InstructorId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<InstructorUnavailability>()
                .HasOne(iu => iu.Term)
                .WithMany(t => t.InstructorUnavailabilities)
                .HasForeignKey(iu => iu.TermId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InstructorUnavailability>()
                .HasOne(iu => iu.TimeSlot)
                .WithMany(ts => ts.InstructorUnavailabilities)
                .HasForeignKey(iu => iu.TimeSlotId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<InstructorPreference>()
                .HasOne(ip => ip.Instructor)
                .WithMany(i => i.Preferences)
                .HasForeignKey(ip => ip.InstructorId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<InstructorPreference>()
                .HasOne(ip => ip.Term)
                .WithMany(t => t.InstructorPreferences)
                .HasForeignKey(ip => ip.TermId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<InstructorPreference>()
                .HasOne(ip => ip.TimeSlot)
                .WithMany(ts => ts.InstructorPreferences)
                .HasForeignKey(ip => ip.TimeSlotId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<ConstraintSetting>()
                .HasOne(cs => cs.Semester)
                .WithOne(s => s.ConstraintSetting)
                .HasForeignKey<ConstraintSetting>(cs => cs.SemesterId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ConstraintInstance>()
                .HasOne(ci => ci.Definition)
                .WithMany(cd => cd.Instances)
                .HasForeignKey(ci => ci.DefinitionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ConstraintInstance>()
                .HasOne(ci => ci.Term)
                .WithMany(t => t.ConstraintInstances)
                .HasForeignKey(ci => ci.TermId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ConstraintParam>()
                .HasOne(cp => cp.Instance)
                .WithMany(ci => ci.Parameters)
                .HasForeignKey(cp => cp.InstanceId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Schedule>()
                .HasOne(s => s.Semester)
                .WithMany(t => t.Schedules)
                .HasForeignKey(s => s.SemesterId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ScheduleEntry>()
                .HasOne(se => se.Schedule)
                .WithMany(s => s.Entries)
                .HasForeignKey(se => se.ScheduleId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ScheduleEntry>()
                .HasOne(se => se.Offering)
                .WithMany(o => o.ScheduleEntries)
                .HasForeignKey(se => se.OfferingId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ScheduleEntry>()
                .HasOne(se => se.Room)
                .WithMany(r => r.ScheduleEntries)
                .HasForeignKey(se => se.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ScheduleEntry>()
                .HasOne(se => se.TimeSlot)
                .WithMany(ts => ts.ScheduleEntries)
                .HasForeignKey(se => se.TimeSlotId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ScheduleScenario>()
                .HasOne(ss => ss.Term)
                .WithMany(t => t.ScheduleScenarios)
                .HasForeignKey(ss => ss.TermId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ScheduleAssignment>()
                .HasOne(sa => sa.Scenario)
                .WithMany(ss => ss.Assignments)
                .HasForeignKey(sa => sa.ScenarioId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ScheduleAssignment>()
                .HasOne(sa => sa.Offering)
                .WithMany()
                .HasForeignKey(sa => sa.OfferingId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ScheduleAssignment>()
                .HasOne(sa => sa.TimeSlot)
                .WithMany(ts => ts.ScenarioAssignments)
                .HasForeignKey(sa => sa.TimeSlotId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ScheduleAssignment>()
                .HasOne(sa => sa.Room)
                .WithMany(r => r.ScenarioAssignments)
                .HasForeignKey(sa => sa.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Violation>()
                .HasOne(v => v.Schedule)
                .WithMany(s => s.Violations)
                .HasForeignKey(v => v.ScheduleId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Violation>()
                .HasOne(v => v.Constraint)
                .WithMany(c => c.Violations)
                .HasForeignKey(v => v.ConstraintId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Violation>()
                .HasOne(v => v.Offering)
                .WithMany()
                .HasForeignKey(v => v.OfferingId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Violation>()
                .HasOne(v => v.Assignment)
                .WithMany()
                .HasForeignKey(v => v.AssignmentId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Violation>()
                .HasOne(v => v.ConstraintInstance)
                .WithMany()
                .HasForeignKey(v => v.ConstraintInstanceId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<AssignmentViolation>()
                .HasOne(av => av.Assignment)
                .WithMany(sa => sa.Violations)
                .HasForeignKey(av => av.AssignmentId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<AssignmentViolation>()
                .HasOne(av => av.Definition)
                .WithMany()
                .HasForeignKey(av => av.DefinitionId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<AssignmentViolation>()
                .HasOne(av => av.Instance)
                .WithMany(ci => ci.Violations)
                .HasForeignKey(av => av.InstanceId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Exam>()
                .HasOne(e => e.Offering)
                .WithMany(o => o.Exams)
                .HasForeignKey(e => e.OfferingId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ExamSession>()
                .HasOne(es => es.Exam)
                .WithMany(e => e.Sessions)
                .HasForeignKey(es => es.ExamId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ExamSession>()
                .HasOne(es => es.Scenario)
                .WithMany()
                .HasForeignKey(es => es.ScenarioId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ExamSession>()
                .HasOne(es => es.TimeSlot)
                .WithMany(ts => ts.ExamSessions)
                .HasForeignKey(es => es.TimeSlotId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ExamRoom>()
                .HasOne(er => er.ExamSession)
                .WithMany(es => es.Rooms)
                .HasForeignKey(er => er.ExamSessionId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ExamRoom>()
                .HasOne(er => er.Room)
                .WithMany(r => r.ExamRooms)
                .HasForeignKey(er => er.RoomId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ExamProctor>()
                .HasOne(ep => ep.ExamRoom)
                .WithMany(er => er.Proctors)
                .HasForeignKey(ep => ep.ExamRoomId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ExamProctor>()
                .HasOne(ep => ep.Instructor)
                .WithMany(i => i.ExamProctors)
                .HasForeignKey(ep => ep.InstructorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Notification>()
                .HasOne(n => n.RelatedScenario)
                .WithMany()
                .HasForeignKey(n => n.RelatedScenarioId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<SpecialConflictRequest>()
                .HasOne(scr => scr.SourceOffering)
                .WithMany()
                .HasForeignKey(scr => scr.SourceOfferingId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SpecialConflictRequest>()
                .HasOne(scr => scr.TargetOffering)
                .WithMany()
                .HasForeignKey(scr => scr.TargetOfferingId)
                .OnDelete(DeleteBehavior.Restrict);
        }

        private static void ConfigureIndexes(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<University>().HasIndex(u => u.Code).IsUnique();
            modelBuilder.Entity<Faculty>().HasIndex(f => new { f.UniversityId, f.Code }).IsUnique();
            modelBuilder.Entity<Department>().HasIndex(d => new { d.FacultyId, d.Code }).IsUnique();
            modelBuilder.Entity<AcademicProgram>().HasIndex(p => new { p.DepartmentId, p.Name, p.DegreeLevel }).IsUnique();
            modelBuilder.Entity<Curriculum>().HasIndex(c => new { c.ProgramId, c.Name }).IsUnique();
            modelBuilder.Entity<Instructor>().HasIndex(i => i.Email).IsUnique();
            modelBuilder.Entity<Instructor>().HasIndex(i => i.ApplicationUserId).IsUnique();
            modelBuilder.Entity<Room>().HasIndex(r => new { r.FacultyId, r.Building, r.RoomNumber }).IsUnique();
            modelBuilder.Entity<RoomFeature>().HasIndex(rf => new { rf.RoomId, rf.FeatureName }).IsUnique();
            modelBuilder.Entity<TimeSlot>().HasIndex(ts => new { ts.TermId, ts.DayOfWeek, ts.SlotOrder }).IsUnique();
            modelBuilder.Entity<StudentGroup>().HasIndex(sg => new { sg.CurriculumId, sg.Year, sg.Section }).IsUnique();
            modelBuilder.Entity<Student>().HasIndex(s => s.StudentNumber).IsUnique();
            modelBuilder.Entity<Student>().HasIndex(s => s.StudentGroupId);
            modelBuilder.Entity<Course>().HasIndex(c => new { c.CurriculumId, c.Code }).IsUnique();
            modelBuilder.Entity<CourseDepartment>().HasIndex(cd => new { cd.CourseId, cd.DepartmentId }).IsUnique();
            modelBuilder.Entity<CourseEquivalence>().HasIndex(ce => new { ce.CourseId1, ce.CourseId2, ce.EquivalenceType }).IsUnique();
            modelBuilder.Entity<OfferingSession>().HasIndex(os => new { os.OfferingId, os.SessionIndex }).IsUnique();
            modelBuilder.Entity<OfferingGroup>().HasIndex(og => new { og.OfferingId, og.StudentGroupId }).IsUnique();
            modelBuilder.Entity<OfferingInstructor>().HasIndex(oi => new { oi.OfferingId, oi.InstructorId, oi.Role }).IsUnique();
            modelBuilder.Entity<ConstraintDefinition>().HasIndex(c => c.Code).IsUnique();
            modelBuilder.Entity<ConstraintInstance>().HasIndex(ci => new { ci.DefinitionId, ci.TermId, ci.IsActive });
            modelBuilder.Entity<ConstraintParam>().HasIndex(cp => new { cp.InstanceId, cp.ParamKey }).IsUnique();
            modelBuilder.Entity<ScheduleAssignment>().HasIndex(sa => new { sa.ScenarioId, sa.TimeSlotId, sa.RoomId }).IsUnique();
            modelBuilder.Entity<ScheduleAssignment>().HasIndex(sa => new { sa.ScenarioId, sa.OfferingId, sa.SessionIndex }).IsUnique();
            modelBuilder.Entity<AssignmentViolation>().HasIndex(av => new { av.AssignmentId, av.DefinitionId, av.InstanceId });
            modelBuilder.Entity<ExamSession>().HasIndex(es => new { es.ScenarioId, es.ExamDate, es.TimeSlotId });
            modelBuilder.Entity<ExamRoom>().HasIndex(er => new { er.ExamSessionId, er.RoomId }).IsUnique();
            modelBuilder.Entity<Notification>().HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAt });
            modelBuilder.Entity<ConstraintSetting>().HasIndex(cs => cs.SemesterId).IsUnique();
            modelBuilder.Entity<InstructorAvailability>().HasIndex(ia => new { ia.InstructorId, ia.TimeSlotId, ia.SemesterId }).IsUnique();
            modelBuilder.Entity<SpecialConflictRequest>().HasIndex(scr => new { scr.SemesterId, scr.SourceOfferingId, scr.TargetOfferingId }).IsUnique();
            modelBuilder.Entity<ActivityLog>().HasIndex(a => a.CreatedAt);
        }

        private static void ConfigureEnumConversions(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AcademicProgram>().Property(p => p.DegreeLevel).HasConversion<string>();
            modelBuilder.Entity<Course>().Property(c => c.SemesterType).HasConversion<string>();
            modelBuilder.Entity<Course>().Property(c => c.RequiredRoomType).HasConversion<string>();
            modelBuilder.Entity<Constraint>().Property(c => c.Type).HasConversion<string>();
            modelBuilder.Entity<Constraint>().Property(c => c.Scope).HasConversion<string>();
            modelBuilder.Entity<Constraint>().Property(c => c.Category).HasConversion<string>();
            modelBuilder.Entity<ConstraintDefinition>().Property(c => c.Scope).HasConversion<string>();
            modelBuilder.Entity<ConstraintDefinition>().Property(c => c.DefaultType).HasConversion<string>();
            modelBuilder.Entity<ConstraintDefinition>().Property(c => c.Category).HasConversion<string>();
            modelBuilder.Entity<ConstraintInstance>().Property(c => c.OverrideType).HasConversion<string>();
            modelBuilder.Entity<CourseEquivalence>().Property(c => c.EquivalenceType).HasConversion<string>();
            modelBuilder.Entity<Exam>().Property(e => e.ExamType).HasConversion<string>();
            modelBuilder.Entity<ExamProctor>().Property(e => e.Role).HasConversion<string>();
            modelBuilder.Entity<Instructor>().Property(i => i.InstructorTitle).HasConversion<string>();
            modelBuilder.Entity<InstructorAvailability>().Property(i => i.Status).HasConversion<string>();
            modelBuilder.Entity<InstructorPreference>().Property(i => i.PreferenceType).HasConversion<string>();
            modelBuilder.Entity<Notification>().Property(n => n.Type).HasConversion<string>();
            modelBuilder.Entity<Offering>().Property(o => o.RequiredRoomType).HasConversion<string>();
            modelBuilder.Entity<OfferingSession>().Property(o => o.SessionType).HasConversion<string>();
            modelBuilder.Entity<OfferingSession>().Property(o => o.RequiredRoomType).HasConversion<string>();
            modelBuilder.Entity<OfferingInstructor>().Property(o => o.Role).HasConversion<string>();
            modelBuilder.Entity<Room>().Property(r => r.RoomType).HasConversion<string>();
            modelBuilder.Entity<Schedule>().Property(s => s.Status).HasConversion<string>();
            modelBuilder.Entity<ScheduleScenario>().Property(s => s.Status).HasConversion<string>();
            modelBuilder.Entity<Semester>().Property(s => s.Period).HasConversion<string>();
            modelBuilder.Entity<AcademicTerm>().Property(s => s.SemesterType).HasConversion<string>();
            modelBuilder.Entity<Violation>().Property(v => v.Type).HasConversion<string>();
            modelBuilder.Entity<AssignmentViolation>().Property(v => v.ViolationType).HasConversion<string>();
        }

        public override int SaveChanges()
        {
            SetTimestamps();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SetTimestamps();
            return base.SaveChangesAsync(cancellationToken);
        }

        private void SetTimestamps()
        {
            foreach (var entry in ChangeTracker.Entries<BaseEntity>())
            {
                if (entry.State == EntityState.Added)
                {
                    entry.Entity.CreatedAt = DateTime.UtcNow;
                }
                else if (entry.State == EntityState.Modified)
                {
                    entry.Entity.UpdatedAt = DateTime.UtcNow;
                }
            }
        }
    }
}
