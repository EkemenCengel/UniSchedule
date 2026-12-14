using API.Security;
using Entities;
using Entities.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Repositories.Data;
using Repositories.Identity;

namespace API.Data
{
    public static class ApplicationSeeder
    {
        public static async Task SeedAsync(IServiceProvider services)
        {
            await using var scope = services.CreateAsyncScope();
            var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            foreach (var role in AppRoles.Ordered)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    await roleManager.CreateAsync(new IdentityRole(role));
                }
            }

            var university = await EnsureUniversityAsync(context);
            var faculty = await EnsureFacultyAsync(context, university.Id);
            var departments = await EnsureDepartmentsAsync(context, faculty.Id);
            var programs = await EnsureProgramsAsync(context, departments);
            var curriculums = await EnsureCurriculumsAsync(context, programs);
            var legacySemester = await EnsureLegacySemesterAsync(context, university.Id);
            var academicTerm = await EnsureAcademicTermAsync(context, university.Id);
            await EnsureTimeSlotsAsync(context, academicTerm.Id);
            await EnsureConstraintDefinitionsAsync(context);
            await EnsureLegacyConstraintsAsync(context);
            await EnsureConstraintSettingAsync(context, legacySemester.Id);
            await EnsureRoomsAsync(context, faculty.Id);
            await EnsureCoursesAsync(context, departments, curriculums);
            await EnsureStudentGroupsAsync(context, departments, curriculums);
            await EnsureStudentsAsync(context);
            await EnsureInstructorsAsync(context, departments);
            await EnsureOfferingsAsync(context, legacySemester.Id, academicTerm.Id);
            await EnsureInstructorPreferencesAsync(context, legacySemester.Id, academicTerm.Id);
            await EnsureDemoDataAsync(context, departments, curriculums, academicTerm.Id, faculty.Id);
            await EnsureUsersAsync(userManager, context, university.Id, faculty.Id, departments);
        }

        private static async Task<University> EnsureUniversityAsync(AppDbContext context)
        {
            var entity = await context.Universities.FirstOrDefaultAsync(x => x.Code == "BEU");
            if (entity == null)
            {
                entity = new University { Code = "BEU", Name = "Bitlis Eren University" };
                context.Universities.Add(entity);
                await context.SaveChangesAsync();
            }

            return entity;
        }

        private static async Task<Faculty> EnsureFacultyAsync(AppDbContext context, int universityId)
        {
            var entity = await context.Faculties.FirstOrDefaultAsync(x => x.UniversityId == universityId && x.Code == "MMF");
            if (entity == null)
            {
                entity = new Faculty { UniversityId = universityId, Code = "MMF", Name = "Engineering and Architecture Faculty" };
                context.Faculties.Add(entity);
                await context.SaveChangesAsync();
            }

            return entity;
        }

        private static async Task<Dictionary<string, Department>> EnsureDepartmentsAsync(AppDbContext context, int facultyId)
        {
            var seeds = new[]
            {
                new Department { Code = "CENG", Name = "Computer Engineering", FacultyId = facultyId },
                new Department { Code = "EE", Name = "Electrical Engineering", FacultyId = facultyId },
                new Department { Code = "INS", Name = "Civil Engineering", FacultyId = facultyId },
                new Department { Code = "ARCH", Name = "Architecture", FacultyId = facultyId }
            };

            foreach (var seed in seeds)
            {
                var existing = await context.Departments.FirstOrDefaultAsync(x => x.Code == seed.Code);
                if (existing == null)
                {
                    context.Departments.Add(seed);
                }
                else
                {
                    existing.Name = seed.Name;
                    existing.FacultyId = facultyId;
                }
            }

            await context.SaveChangesAsync();
            return await context.Departments.Where(x => seeds.Select(s => s.Code).Contains(x.Code)).ToDictionaryAsync(x => x.Code);
        }

        private static async Task<Dictionary<string, AcademicProgram>> EnsureProgramsAsync(AppDbContext context, Dictionary<string, Department> departments)
        {
            var result = new Dictionary<string, AcademicProgram>();
            foreach (var department in departments.Values)
            {
                var name = $"{department.Name} Undergraduate";
                var existing = await context.Programs.FirstOrDefaultAsync(x => x.DepartmentId == department.Id && x.Name == name);
                if (existing == null)
                {
                    existing = new AcademicProgram { DepartmentId = department.Id, Name = name, DegreeLevel = DegreeLevel.Lisans };
                    context.Programs.Add(existing);
                    await context.SaveChangesAsync();
                }

                result[department.Code] = existing;
            }

            return result;
        }

        private static async Task<Dictionary<string, Curriculum>> EnsureCurriculumsAsync(AppDbContext context, Dictionary<string, AcademicProgram> programs)
        {
            var result = new Dictionary<string, Curriculum>();
            foreach (var item in programs)
            {
                var existing = await context.Curricula.FirstOrDefaultAsync(x => x.ProgramId == item.Value.Id && x.Name == "2024 Curriculum");
                if (existing == null)
                {
                    existing = new Curriculum { ProgramId = item.Value.Id, Name = "2024 Curriculum", StartYear = 2024, IsActive = true };
                    context.Curricula.Add(existing);
                    await context.SaveChangesAsync();
                }

                result[item.Key] = existing;
            }

            return result;
        }

        private static async Task<Semester> EnsureLegacySemesterAsync(AppDbContext context, int universityId)
        {
            var year = DateTime.UtcNow.Year;
            var existing = await context.Semesters.FirstOrDefaultAsync(x => x.Year == year && x.Period == SemesterPeriod.Guz);
            if (existing == null)
            {
                existing = new Semester
                {
                    Year = year,
                    Period = SemesterPeriod.Guz,
                    Name = $"{year}-{year + 1} Guz",
                    IsActive = true,
                    StartDate = new DateTime(year, 9, 16),
                    EndDate = new DateTime(year, 12, 31),
                    UniversityId = universityId
                };
                context.Semesters.Add(existing);
                await context.SaveChangesAsync();
            }

            return existing;
        }

        private static async Task<AcademicTerm> EnsureAcademicTermAsync(AppDbContext context, int universityId)
        {
            var year = DateTime.UtcNow.Year;
            var existing = await context.AcademicTerms.FirstOrDefaultAsync(x => x.UniversityId == universityId && x.Name == $"{year}-{year + 1} Guz");
            if (existing == null)
            {
                existing = new AcademicTerm
                {
                    UniversityId = universityId,
                    Name = $"{year}-{year + 1} Guz",
                    SemesterType = SemesterPeriod.Guz,
                    StartDate = new DateOnly(year, 9, 16),
                    EndDate = new DateOnly(year, 12, 31),
                    IsActive = true
                };
                context.AcademicTerms.Add(existing);
                await context.SaveChangesAsync();
            }

            return existing;
        }

        private static async Task EnsureTimeSlotsAsync(AppDbContext context, int termId)
        {
            if (await context.TimeSlots.AnyAsync(x => x.TermId == termId))
            {
                return;
            }

            var slots = new List<TimeSlot>();
            foreach (var day in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                var startHour = 8;
                for (var order = 1; order <= 8; order++)
                {
                    slots.Add(new TimeSlot
                    {
                        TermId = termId,
                        DayOfWeek = day,
                        SlotOrder = order,
                        StartTime = new TimeSpan(startHour, 0, 0),
                        EndTime = new TimeSpan(startHour + 1, 0, 0),
                        IsLunch = order == 5
                    });
                    startHour++;
                }
            }

            context.TimeSlots.AddRange(slots);
            await context.SaveChangesAsync();
        }

        private static async Task EnsureConstraintDefinitionsAsync(AppDbContext context)
        {
            var definitions = new[]
            {
                // Hard - Schedule
                new ConstraintDefinition { Code = "INSTRUCTOR_CLASH", Name = "Öğretim Elemanı Çakışması", Scope = ConstraintScope.University, DefaultType = ConstraintType.Hard, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "ROOM_CLASH", Name = "Derslik Çakışması", Scope = ConstraintScope.Faculty, DefaultType = ConstraintType.Hard, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "GROUP_CLASH", Name = "Grup Çakışması", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Hard, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "ROOM_CAPACITY", Name = "Derslik Kapasitesi", Scope = ConstraintScope.Faculty, DefaultType = ConstraintType.Hard, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "ROOM_TYPE_MATCH", Name = "Derslik Türü Uyumu", Scope = ConstraintScope.Faculty, DefaultType = ConstraintType.Hard, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "SESSION_COMPLETE", Name = "Oturum Tamlığı", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Hard, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "FIXED_TIME", Name = "Sabit Zaman", Scope = ConstraintScope.University, DefaultType = ConstraintType.Hard, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "UNAVAILABILITY", Name = "Müsait Olmama", Scope = ConstraintScope.University, DefaultType = ConstraintType.Hard, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "MUTUAL_EXCLUSION", Name = "Karşılıklı Dışlama", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Hard, CanToggle = true, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "PRECEDENCE", Name = "Öncelik", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Hard, CanToggle = true, Category = ConstraintCategory.Schedule },
                // Cross-Year Clash artık SOFT: aynı yılın farklı şubeleri (CENG3A + CENG3B)
                // farklı öğrencilere sahip; aynı saatte farklı ders alabilirler. Sadece TERCIH
                // olarak farklı saatlere yayılması istenir. GROUP_CLASH (aynı student group iki derse)
                // zaten Hard olarak yakalanıyor.
                new ConstraintDefinition { Code = "CROSS_YEAR_CLASH", Name = "Sınıflar Arası Çakışma", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Soft, Category = ConstraintCategory.Schedule },
                // Hard - Exam
                new ConstraintDefinition { Code = "EXAM_PER_DAY", Name = "Günlük Sınav Sayısı", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Hard, CanToggle = true, Category = ConstraintCategory.Exam },
                // Hard - Proctor
                new ConstraintDefinition { Code = "PROCTOR_CLASH", Name = "Gözetmen Çakışması", Scope = ConstraintScope.University, DefaultType = ConstraintType.Hard, Category = ConstraintCategory.Proctor },
                // Soft - Schedule
                new ConstraintDefinition { Code = "INSTRUCTOR_PREF", Name = "Öğretim Elemanı Tercihi", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Soft, DefaultWeight = 60, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "EARLY_LATE_AVOID", Name = "Erken/Geç Saatten Kaçınma", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Soft, DefaultWeight = 30, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "SESSION_SPREAD", Name = "Oturum Dağılımı", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Soft, DefaultWeight = 45, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "MAX_CONSECUTIVE", Name = "En Fazla Ardışık Saat", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Soft, DefaultWeight = 35, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "BUILDING_CHANGE", Name = "Bina Değişimi", Scope = ConstraintScope.Faculty, DefaultType = ConstraintType.Soft, DefaultWeight = 20, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "ROOM_UTILIZATION", Name = "Derslik Kullanımı", Scope = ConstraintScope.Faculty, DefaultType = ConstraintType.Soft, DefaultWeight = 15, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "INSTRUCTOR_FAIR", Name = "Öğretim Elemanı Adaleti", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Soft, DefaultWeight = 25, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "GROUP_GAP", Name = "Grup Boşluğu", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Soft, DefaultWeight = 25, Category = ConstraintCategory.Schedule },
                new ConstraintDefinition { Code = "GROUP_DAY_SPREAD", Name = "Dersleri Günlere Yay", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Soft, DefaultWeight = 50, Category = ConstraintCategory.Schedule },
                // Soft - Exam
                new ConstraintDefinition { Code = "EXAM_MIN_GAP", Name = "Sınavlar Arası Minimum Boşluk", Scope = ConstraintScope.Department, DefaultType = ConstraintType.Soft, DefaultWeight = 40, Category = ConstraintCategory.Exam },
            };

            foreach (var definition in definitions)
            {
                var existing = await context.ConstraintDefinitions.FirstOrDefaultAsync(x => x.Code == definition.Code);
                if (existing == null)
                {
                    context.ConstraintDefinitions.Add(definition);
                }
                else
                {
                    // Idempotent drift duzeltme: built-in seed degerleri kaynak-of-truth.
                    existing.Name = definition.Name;
                    existing.Description = definition.Description;
                    existing.Scope = definition.Scope;
                    existing.DefaultType = definition.DefaultType;
                    existing.CanToggle = definition.CanToggle;
                    existing.DefaultWeight = definition.DefaultWeight;
                    existing.Category = definition.Category;
                }
            }

            await context.SaveChangesAsync();
        }

        private static async Task EnsureLegacyConstraintsAsync(AppDbContext context)
        {
            var seeds = new[]
            {
                // Hard - Schedule (11)
                new Constraint { Code = "INSTRUCTOR_CLASH", Name = "Öğretim Elemanı Çakışması", Description = "Bir öğretim elemanı aynı anda iki derse atanamaz.", Type = ConstraintType.Hard, Scope = ConstraintScope.University, Weight = 1000, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "ROOM_CLASH", Name = "Derslik Çakışması", Description = "Bir derslik aynı anda iki farklı derse ev sahipliği yapamaz.", Type = ConstraintType.Hard, Scope = ConstraintScope.Faculty, Weight = 1000, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "GROUP_CLASH", Name = "Grup Çakışması", Description = "Bir öğrenci grubu aynı anda iki derse giremez.", Type = ConstraintType.Hard, Scope = ConstraintScope.Department, Weight = 1000, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "ROOM_CAPACITY", Name = "Derslik Kapasitesi", Description = "Bir derslik, atanan öğrenci grubu için yeterli kapasiteye sahip olmalıdır.", Type = ConstraintType.Hard, Scope = ConstraintScope.Faculty, Weight = 800, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "ROOM_TYPE_MATCH", Name = "Derslik Türü Uyumu", Description = "Atanan derslik türü, dersin gerektirdiği derslik türüyle eşleşmelidir.", Type = ConstraintType.Hard, Scope = ConstraintScope.Faculty, Weight = 800, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "SESSION_COMPLETE", Name = "Oturum Tamlığı", Description = "Bir dersin gerekli tüm oturumları çizelgeye yerleştirilmelidir.", Type = ConstraintType.Hard, Scope = ConstraintScope.Department, Weight = 1000, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                // FIXED_TIME ve PRECEDENCE henüz çözücüye entegre edilmedi (raporun "Sınırlılıklar"ı).
                // "aktif ama etkisiz" yanılgısını önlemek için varsayılan PASİF seed'lenir. (Denetim: CON-02)
                new Constraint { Code = "FIXED_TIME", Name = "Sabit Zaman", Description = "Sabit zamanlı dersler belirlenen zaman dilimine yerleştirilmelidir.", Type = ConstraintType.Hard, Scope = ConstraintScope.University, Weight = 1000, Category = ConstraintCategory.Schedule, IsActive = false, IsBuiltIn = true },
                new Constraint { Code = "UNAVAILABILITY", Name = "Müsait Olmama", Description = "Bir öğretim elemanı, bildirdiği müsait olmadığı zaman dilimine atanamaz.", Type = ConstraintType.Hard, Scope = ConstraintScope.University, Weight = 1000, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "MUTUAL_EXCLUSION", Name = "Karşılıklı Dışlama", Description = "Karşılıklı dışlanan olarak işaretlenen dersler zamanda çakışmamalıdır.", Type = ConstraintType.Hard, Scope = ConstraintScope.Department, Weight = 900, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "PRECEDENCE", Name = "Öncelik", Description = "Bir ders, kendisine bağımlı derslerden önce çizelgelenmelidir.", Type = ConstraintType.Hard, Scope = ConstraintScope.Department, Weight = 700, Category = ConstraintCategory.Schedule, IsActive = false, IsBuiltIn = true },
                // SOFT: Aynı yılın farklı şubeleri farklı dersler alabilir; sadece tercih edilen yayılma.
                // GROUP_CLASH (Hard) gerçek student-group çakışmasını zaten engelliyor.
                new Constraint { Code = "CROSS_YEAR_CLASH", Name = "Sınıflar Arası Çakışma", Description = "Aynı bölüm/yıl içindeki dersleri farklı zaman dilimlerine yaymak tercih edilir.", Type = ConstraintType.Soft, Scope = ConstraintScope.Department, Weight = 40, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                // Hard - Exam (1)
                new Constraint { Code = "EXAM_PER_DAY", Name = "Günlük Sınav Sayısı", Description = "Bir öğrenci grubunun aynı günde birden fazla sınavı olmamalıdır.", Type = ConstraintType.Hard, Scope = ConstraintScope.Department, Weight = 800, Category = ConstraintCategory.Exam, IsActive = true, IsBuiltIn = true },
                // Hard - Proctor (1)
                new Constraint { Code = "PROCTOR_CLASH", Name = "Gözetmen Çakışması", Description = "Bir gözetmen aynı anda iki sınavı gözetleyemez.", Type = ConstraintType.Hard, Scope = ConstraintScope.University, Weight = 1000, Category = ConstraintCategory.Proctor, IsActive = true, IsBuiltIn = true },
                // Soft - Schedule (8)
                new Constraint { Code = "INSTRUCTOR_PREF", Name = "Öğretim Elemanı Tercihi", Description = "Öğretim elemanları mümkün olduğunca tercih ettikleri zaman dilimlerine atanmalıdır.", Type = ConstraintType.Soft, Scope = ConstraintScope.Department, Weight = 60, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "EARLY_LATE_AVOID", Name = "Erken/Geç Saatten Kaçınma", Description = "Çalışma gününün en başındaki veya en sonundaki oturumlar en aza indirilmelidir.", Type = ConstraintType.Soft, Scope = ConstraintScope.Department, Weight = 30, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "SESSION_SPREAD", Name = "Oturum Dağılımı", Description = "Aynı dersin oturumları farklı günlere dağıtılmalıdır.", Type = ConstraintType.Soft, Scope = ConstraintScope.Department, Weight = 45, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "MAX_CONSECUTIVE", Name = "En Fazla Ardışık Saat", Description = "Öğretim elemanlarının tek günde çok fazla ardışık ders saati olmamalıdır.", Type = ConstraintType.Soft, Scope = ConstraintScope.Department, Weight = 35, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "BUILDING_CHANGE", Name = "Bina Değişimi", Description = "Farklı binalardaki ardışık oturumlar en aza indirilmelidir.", Type = ConstraintType.Soft, Scope = ConstraintScope.Faculty, Weight = 20, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "ROOM_UTILIZATION", Name = "Derslik Kullanımı", Description = "Derslikler, atanan gruba göre aşırı büyük olmamalıdır.", Type = ConstraintType.Soft, Scope = ConstraintScope.Faculty, Weight = 15, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "INSTRUCTOR_FAIR", Name = "Öğretim Elemanı Adaleti", Description = "Ders yükü tüm öğretim elemanları arasında adil dağıtılmalıdır.", Type = ConstraintType.Soft, Scope = ConstraintScope.Department, Weight = 25, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "GROUP_GAP", Name = "Grup Boşluğu", Description = "Bir öğrenci grubunun günlük programındaki boş saatler en aza indirilmelidir.", Type = ConstraintType.Soft, Scope = ConstraintScope.Department, Weight = 25, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                new Constraint { Code = "GROUP_DAY_SPREAD", Name = "Dersleri Günlere Yay", Description = "Bir öğrenci grubunun dersleri birkaç güne yığılmak yerine haftaya dengeli yayılmalıdır.", Type = ConstraintType.Soft, Scope = ConstraintScope.Department, Weight = 50, Category = ConstraintCategory.Schedule, IsActive = true, IsBuiltIn = true },
                // Soft - Exam (1)
                new Constraint { Code = "EXAM_MIN_GAP", Name = "Sınavlar Arası Minimum Boşluk", Description = "Aynı öğrenci grubunun ardışık sınavları arasında minimum zaman boşluğu olmalıdır.", Type = ConstraintType.Soft, Scope = ConstraintScope.Department, Weight = 40, Category = ConstraintCategory.Exam, IsActive = true, IsBuiltIn = true },
            };

            foreach (var seed in seeds)
            {
                var existing = await context.Constraints.FirstOrDefaultAsync(x => x.Code == seed.Code);
                if (existing == null)
                {
                    context.Constraints.Add(seed);
                }
                else
                {
                    // Idempotent drift duzeltme: built-in seed degerleri kaynak-of-truth.
                    existing.Name = seed.Name;
                    existing.Description = seed.Description;
                    existing.Type = seed.Type;
                    existing.Scope = seed.Scope;
                    existing.CanToggle = seed.CanToggle;
                    existing.Weight = seed.Weight;
                    existing.Category = seed.Category;
                    existing.IsBuiltIn = true;
                    // NOT: IsActive kullanicinin toggle'ini bozmamak icin DOKUNULMAZ.
                }
            }

            await context.SaveChangesAsync();
        }

        private static async Task EnsureConstraintSettingAsync(AppDbContext context, int semesterId)
        {
            if (await context.ConstraintSettings.AnyAsync(x => x.SemesterId == semesterId))
            {
                return;
            }

            context.ConstraintSettings.Add(new ConstraintSetting
            {
                SemesterId = semesterId,
                MaxDailyHours = 8,
                LunchBreakStart = new TimeSpan(12, 0, 0),
                LunchBreakEnd = new TimeSpan(13, 0, 0),
                DefaultSolveTimeout = 30
            });

            await context.SaveChangesAsync();
        }

        private static async Task EnsureRoomsAsync(AppDbContext context, int facultyId)
        {
            if (await context.Rooms.AnyAsync())
            {
                return;
            }

            context.Rooms.AddRange(
                new Room { Code = "A101", Name = "Main Classroom", Building = "A", RoomNumber = "101", Capacity = 60, CapacityLecture = 60, CapacityExam = 30, RoomType = RoomType.Classroom, FacultyId = facultyId, IsActive = true },
                new Room { Code = "LAB1", Name = "Computer Lab", Building = "B", RoomNumber = "201", Capacity = 50, CapacityLecture = 50, CapacityExam = 25, RoomType = RoomType.Lab, FacultyId = facultyId, IsActive = true },
                new Room { Code = "A201", Name = "Large Classroom", Building = "A", RoomNumber = "201", Capacity = 80, CapacityLecture = 80, CapacityExam = 40, RoomType = RoomType.Classroom, FacultyId = facultyId, IsActive = true }
            );

            await context.SaveChangesAsync();
        }

        private static async Task EnsureCoursesAsync(AppDbContext context, Dictionary<string, Department> departments, Dictionary<string, Curriculum> curriculums)
        {
            if (await context.Courses.AnyAsync())
            {
                return;
            }

            context.Courses.AddRange(
                new Course { Code = "CENG301", Name = "Algorithms", DepartmentId = departments["CENG"].Id, CurriculumId = curriculums["CENG"].Id, YearLevel = 3, SemesterType = SemesterPeriod.Guz, TotalHours = 3, TheoryHours = 3, LabHours = 0, IsShared = false, IsElective = false },
                new Course { Code = "CENG303", Name = "Database Systems", DepartmentId = departments["CENG"].Id, CurriculumId = curriculums["CENG"].Id, YearLevel = 3, SemesterType = SemesterPeriod.Guz, TotalHours = 4, TheoryHours = 2, LabHours = 2, RequiredRoomType = RoomType.Lab, IsShared = false, IsElective = false },
                new Course { Code = "CENG305", Name = "Operating Systems", DepartmentId = departments["CENG"].Id, CurriculumId = curriculums["CENG"].Id, YearLevel = 3, SemesterType = SemesterPeriod.Guz, TotalHours = 3, TheoryHours = 3, LabHours = 0, IsShared = false, IsElective = false }
            );

            await context.SaveChangesAsync();
        }

        private static async Task EnsureStudentGroupsAsync(AppDbContext context, Dictionary<string, Department> departments, Dictionary<string, Curriculum> curriculums)
        {
            if (await context.StudentGroups.AnyAsync())
            {
                return;
            }

            context.StudentGroups.AddRange(
                new StudentGroup { Code = "CENG3A", Name = "Computer Engineering 3A", DepartmentId = departments["CENG"].Id, CurriculumId = curriculums["CENG"].Id, Year = 3, Section = "A", StudentCount = 48 },
                new StudentGroup { Code = "CENG3B", Name = "Computer Engineering 3B", DepartmentId = departments["CENG"].Id, CurriculumId = curriculums["CENG"].Id, Year = 3, Section = "B", StudentCount = 36 }
            );

            await context.SaveChangesAsync();
        }

        // Sweep #12 — Öğrenci girişi için minimal seed kayıtlar.
        // Numaralar: 20210001/2/3 (CENG3A), 20210010 (CENG3B). Bölüm CENG, Yıl 3.
        private static async Task EnsureStudentsAsync(AppDbContext context)
        {
            if (await context.Students.AnyAsync())
            {
                return;
            }

            var groupA = await context.StudentGroups.FirstAsync(x => x.Code == "CENG3A");
            var groupB = await context.StudentGroups.FirstAsync(x => x.Code == "CENG3B");

            context.Students.AddRange(
                new Student { StudentNumber = "20210001", FullName = "Ali Yıldız",      StudentGroupId = groupA.Id },
                new Student { StudentNumber = "20210002", FullName = "Zeynep Kaya",     StudentGroupId = groupA.Id },
                new Student { StudentNumber = "20210003", FullName = "Burak Şahin",     StudentGroupId = groupA.Id },
                new Student { StudentNumber = "20210010", FullName = "Elif Aydın",      StudentGroupId = groupB.Id }
            );

            await context.SaveChangesAsync();
        }

        private static async Task EnsureInstructorsAsync(AppDbContext context, Dictionary<string, Department> departments)
        {
            if (await context.Instructors.AnyAsync())
            {
                return;
            }

            context.Instructors.AddRange(
                new Instructor { Title = "Dr.", FirstName = "Ayse", LastName = "Yilmaz", Email = "ayse.yilmaz@unischedule.local", DepartmentId = departments["CENG"].Id, InstructorTitle = InstructorTitle.Dr, MaxWeeklyHours = 12, CanProctor = false, IsActive = true },
                new Instructor { Title = "Ars. Gor.", FirstName = "Mehmet", LastName = "Demir", Email = "mehmet.demir@unischedule.local", DepartmentId = departments["CENG"].Id, InstructorTitle = InstructorTitle.ArsGor, MaxWeeklyHours = 20, CanProctor = true, IsActive = true }
            );

            await context.SaveChangesAsync();
        }

        private static async Task EnsureOfferingsAsync(AppDbContext context, int legacySemesterId, int academicTermId)
        {
            if (await context.Offerings.AnyAsync(x => x.TermId == academicTermId))
            {
                return;
            }

            var algo = await context.Courses.FirstAsync(x => x.Code == "CENG301");
            var db = await context.Courses.FirstAsync(x => x.Code == "CENG303");
            var os = await context.Courses.FirstAsync(x => x.Code == "CENG305");
            var instructor1 = await context.Instructors.FirstAsync(x => x.Email == "ayse.yilmaz@unischedule.local");
            var instructor2 = await context.Instructors.FirstAsync(x => x.Email == "mehmet.demir@unischedule.local");
            var groupA = await context.StudentGroups.FirstAsync(x => x.Code == "CENG3A");
            var groupB = await context.StudentGroups.FirstAsync(x => x.Code == "CENG3B");

            var offerings = new[]
            {
                BuildOffering(algo, instructor1.Id, groupA.Id, academicTermId, RoomType.Classroom, 48, "3+0"),
                BuildOffering(db, instructor2.Id, groupA.Id, academicTermId, RoomType.Lab, 48, "2+2"),
                BuildOffering(os, instructor1.Id, groupB.Id, academicTermId, RoomType.Classroom, 36, "3+0")
            };

            context.Offerings.AddRange(offerings);
            await context.SaveChangesAsync();

            foreach (var offering in offerings)
            {
                context.OfferingInstructors.Add(new OfferingInstructor { OfferingId = offering.Id, InstructorId = offering.InstructorId, Role = OfferingInstructorRole.Primary });
                context.OfferingGroups.Add(new OfferingGroup { OfferingId = offering.Id, StudentGroupId = offering.StudentGroupId });

                var parts = offering.SessionPattern.Split('+', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                for (var i = 0; i < parts.Length; i++)
                {
                    var duration = int.Parse(parts[i]);
                    var sessionType = i == 0 ? SessionType.Theory : SessionType.Lab;
                    var requiredRoomType = sessionType == SessionType.Lab ? RoomType.Lab : RoomType.Classroom;
                    context.OfferingSessions.Add(new OfferingSession
                    {
                        OfferingId = offering.Id,
                        SessionIndex = (byte)(i + 1),
                        DurationHours = (byte)duration,
                        SessionType = sessionType,
                        RequiredRoomType = requiredRoomType,
                        SameDayRequired = false
                    });
                }
            }

            await context.SaveChangesAsync();
        }

        private static Offering BuildOffering(Course course, int instructorId, int studentGroupId, int termId, RoomType roomType, int enrollment, string pattern)
        {
            return new Offering
            {
                CourseId = course.Id,
                InstructorId = instructorId,
                StudentGroupId = studentGroupId,
                TermId = termId,
                WeeklySessionCount = pattern.Split('+', StringSplitOptions.RemoveEmptyEntries).Length,
                SessionDurationSlots = 1,
                RequiredRoomType = roomType,
                MustBeConsecutive = false,
                ExpectedEnrollment = enrollment,
                SessionPattern = pattern,
                SnapCourseCode = course.Code,
                SnapCourseName = course.Name,
                SnapTotalHours = course.TotalHours,
                SnapTheoryHours = course.TheoryHours,
                SnapLabHours = course.LabHours,
                IsFixedTime = false
            };
        }

        // Demo/test verisi: bölüm seçimini ve çizelge/sınav üretimini denemek için bölüm başına
        // birkaç ders + grup + eğitmen + aktif döneme offering, ayrıca ek derslikler (105, 208, ...).
        // Per-entity idempotent (koda/e-postaya göre): DB zaten seed'li olsa bile eksik kayıtlar eklenir,
        // mevcutlar çoğaltılmaz. Ortak dersler "İlişkili Dersler" sayfasından ayrıca ayarlanır.
        private static async Task EnsureDemoDataAsync(
            AppDbContext context,
            Dictionary<string, Department> departments,
            Dictionary<string, Curriculum> curriculums,
            int academicTermId,
            int facultyId)
        {
            // 1) Çok sayıda derslik (örn. 105, 208 ...) — sunumda çakışma/yetersiz oda olmasın diye
            //    bol kapasite. Koda göre idempotent: var olan derslik çoğaltılmaz.
            var demoRooms = new List<Room>();
            foreach (var (building, floor) in new[] { ("A", 1), ("B", 2), ("C", 3) })
            {
                for (var n = 1; n <= 8; n++)
                {
                    var code = (floor * 100 + n).ToString(); // 101..108, 201..208, 301..308
                    var examCap = 30 + (n % 4) * 10;          // 30/40/50/60 çeşitliliği
                    demoRooms.Add(new Room { Code = code, Name = $"Derslik {code}", Building = building, RoomNumber = code, Capacity = examCap + 20, CapacityLecture = examCap + 20, CapacityExam = examCap, RoomType = RoomType.Classroom, FacultyId = facultyId, IsActive = true });
                }
            }
            demoRooms.Add(new Room { Code = "AMFI1", Name = "Büyük Amfi 1", Building = "B", RoomNumber = "001", Capacity = 250, CapacityLecture = 250, CapacityExam = 150, RoomType = RoomType.Amphitheater, FacultyId = facultyId, IsActive = true });
            demoRooms.Add(new Room { Code = "AMFI2", Name = "Büyük Amfi 2", Building = "C", RoomNumber = "002", Capacity = 200, CapacityLecture = 200, CapacityExam = 120, RoomType = RoomType.Amphitheater, FacultyId = facultyId, IsActive = true });
            demoRooms.Add(new Room { Code = "LAB2", Name = "Bilgisayar Lab 2", Building = "B", RoomNumber = "210", Capacity = 60, CapacityLecture = 60, CapacityExam = 30, RoomType = RoomType.Lab, FacultyId = facultyId, IsActive = true });
            foreach (var room in demoRooms)
            {
                // Idempotent: hem Code'a hem de GERÇEK benzersiz indekse (FacultyId, Building, RoomNumber)
                // bak. Aksi halde mevcut "A101" (Fakülte 1, A, 101) gibi odalarla aynı bina+numara
                // üretince MySQL duplicate-key (IX_Rooms_FacultyId_Building_RoomNumber) hatası olur.
                var exists = await context.Rooms.AnyAsync(x =>
                    x.Code == room.Code ||
                    (x.FacultyId == room.FacultyId && x.Building == room.Building && x.RoomNumber == room.RoomNumber));
                if (!exists)
                {
                    context.Rooms.Add(room);
                }
            }
            await context.SaveChangesAsync();

            // 2) Bölüm başına örnek ders + grup + eğitmen + aktif döneme offering.
            var demoByDept = new Dictionary<string, (string Code, string Name, int Total, int Theory, int Lab, RoomType Room)[]>
            {
                ["CENG"] = new[]
                {
                    ("CENG307", "Yazılım Mühendisliği", 3, 3, 0, RoomType.Classroom),
                    ("CENG309", "Yapay Zekâya Giriş", 3, 3, 0, RoomType.Classroom)
                },
                ["EE"] = new[]
                {
                    ("EE201", "Devre Teorisi", 4, 3, 1, RoomType.Classroom),
                    ("EE203", "Elektronik I", 3, 3, 0, RoomType.Classroom),
                    ("EE205", "Sayısal Tasarım", 4, 2, 2, RoomType.Lab)
                },
                ["INS"] = new[]
                {
                    ("INS201", "Statik", 3, 3, 0, RoomType.Classroom),
                    ("INS203", "Mukavemet", 4, 3, 1, RoomType.Classroom),
                    ("INS205", "Yapı Malzemesi", 3, 2, 1, RoomType.Lab)
                },
                ["ARCH"] = new[]
                {
                    ("ARCH101", "Mimari Tasarım I", 4, 2, 2, RoomType.Classroom),
                    ("ARCH103", "Yapı Bilgisi", 3, 3, 0, RoomType.Classroom),
                    ("ARCH105", "Mimarlık Tarihi", 2, 2, 0, RoomType.Classroom)
                }
            };

            foreach (var (deptCode, courseDefs) in demoByDept)
            {
                if (!departments.TryGetValue(deptCode, out var dept))
                {
                    continue;
                }
                curriculums.TryGetValue(deptCode, out var curriculum);

                // Eğitmen (e-postaya göre idempotent) — gözetmenlik açık (sınav programı için).
                var instrEmail = $"{deptCode.ToLowerInvariant()}.demo@unischedule.local";
                var instructor = await context.Instructors.FirstOrDefaultAsync(x => x.Email == instrEmail);
                if (instructor == null)
                {
                    instructor = new Instructor
                    {
                        Title = "Dr.",
                        FirstName = deptCode,
                        LastName = "Öğretim",
                        Email = instrEmail,
                        DepartmentId = dept.Id,
                        InstructorTitle = InstructorTitle.Dr,
                        MaxWeeklyHours = 20,
                        CanProctor = true,
                        IsActive = true
                    };
                    context.Instructors.Add(instructor);
                    await context.SaveChangesAsync();
                }

                // Öğrenci grubu (koda göre idempotent).
                var groupCode = $"{deptCode}2A";
                var group = await context.StudentGroups.FirstOrDefaultAsync(x => x.Code == groupCode);
                if (group == null)
                {
                    group = new StudentGroup
                    {
                        Code = groupCode,
                        Name = $"{dept.Name} 2A",
                        DepartmentId = dept.Id,
                        CurriculumId = curriculum?.Id,
                        Year = 2,
                        Section = "A",
                        StudentCount = 40
                    };
                    context.StudentGroups.Add(group);
                    await context.SaveChangesAsync();
                }

                foreach (var def in courseDefs)
                {
                    var course = await context.Courses.FirstOrDefaultAsync(x => x.Code == def.Code);
                    if (course == null)
                    {
                        course = new Course
                        {
                            Code = def.Code,
                            Name = def.Name,
                            DepartmentId = dept.Id,
                            CurriculumId = curriculum?.Id,
                            YearLevel = 2,
                            SemesterType = SemesterPeriod.Guz,
                            TotalHours = def.Total,
                            TheoryHours = def.Theory,
                            LabHours = def.Lab,
                            RequiredRoomType = def.Room,
                            IsShared = false,
                            IsElective = false
                        };
                        context.Courses.Add(course);
                        await context.SaveChangesAsync();
                    }

                    // Aktif döneme offering (ders+grup+dönem'e göre idempotent).
                    var offeringExists = await context.Offerings.AnyAsync(o =>
                        o.CourseId == course.Id && o.StudentGroupId == group.Id && o.TermId == academicTermId);
                    if (!offeringExists)
                    {
                        var pattern = def.Lab > 0 ? $"{def.Theory}+{def.Lab}" : $"{def.Theory}";
                        var offering = BuildOffering(course, instructor.Id, group.Id, academicTermId, def.Room, group.StudentCount, pattern);
                        context.Offerings.Add(offering);
                        await context.SaveChangesAsync();
                        context.OfferingInstructors.Add(new OfferingInstructor { OfferingId = offering.Id, InstructorId = instructor.Id, Role = OfferingInstructorRole.Primary });
                        context.OfferingGroups.Add(new OfferingGroup { OfferingId = offering.Id, StudentGroupId = group.Id });
                        await context.SaveChangesAsync();
                    }
                }
            }
        }

        private static async Task EnsureInstructorPreferencesAsync(AppDbContext context, int legacySemesterId, int academicTermId)
        {
            if (await context.InstructorAvailabilities.AnyAsync() || await context.InstructorPreferences.AnyAsync() || await context.InstructorUnavailabilities.AnyAsync())
            {
                return;
            }

            var mondayFirst = await context.TimeSlots.FirstAsync(x => x.TermId == academicTermId && x.DayOfWeek == DayOfWeek.Monday && x.SlotOrder == 1);
            var fridayLast = await context.TimeSlots.FirstAsync(x => x.TermId == academicTermId && x.DayOfWeek == DayOfWeek.Friday && x.SlotOrder == 8);
            var instructor1 = await context.Instructors.FirstAsync(x => x.Email == "ayse.yilmaz@unischedule.local");
            var instructor2 = await context.Instructors.FirstAsync(x => x.Email == "mehmet.demir@unischedule.local");

            context.InstructorAvailabilities.AddRange(
                new InstructorAvailability { InstructorId = instructor1.Id, SemesterId = legacySemesterId, TimeSlotId = mondayFirst.Id, Status = AvailabilityStatus.Preferred },
                new InstructorAvailability { InstructorId = instructor2.Id, SemesterId = legacySemesterId, TimeSlotId = fridayLast.Id, Status = AvailabilityStatus.Unavailable });

            context.InstructorPreferences.Add(new InstructorPreference
            {
                InstructorId = instructor1.Id,
                TermId = academicTermId,
                DayOfWeekNumber = (byte)mondayFirst.DayOfWeek,
                TimeSlotId = mondayFirst.Id,
                PreferenceType = PreferenceType.Preferred,
                Weight = 80
            });

            context.InstructorUnavailabilities.Add(new InstructorUnavailability
            {
                InstructorId = instructor2.Id,
                TermId = academicTermId,
                DayOfWeekNumber = (byte)fridayLast.DayOfWeek,
                TimeSlotId = fridayLast.Id,
                Reason = "Department duty"
            });

            await context.SaveChangesAsync();
        }

        private static async Task EnsureUsersAsync(UserManager<ApplicationUser> userManager, AppDbContext context, int universityId, int facultyId, Dictionary<string, Department> departments)
        {
            var ceng = departments["CENG"];
            var ayse = await context.Instructors.FirstAsync(x => x.Email == "ayse.yilmaz@unischedule.local");
            var mehmet = await context.Instructors.FirstAsync(x => x.Email == "mehmet.demir@unischedule.local");

            await EnsureUserAsync(userManager, context, "root", "root@unischedule.local", "Platform Root", "P@ssw0rd!", AppRoles.Root, universityId, facultyId, null, null);
            await EnsureUserAsync(userManager, context, "admin", "admin@unischedule.local", "System Admin", "P@ssw0rd!", AppRoles.SuperAdmin, universityId, facultyId, null, null);
            await EnsureUserAsync(userManager, context, "ceng.coordinator", "coord.ceng@unischedule.local", "CENG Coordinator", "P@ssw0rd!", AppRoles.DepartmentCoordinator, universityId, facultyId, ceng.Id, null);
            await EnsureUserAsync(userManager, context, "ayse.yilmaz", "ayse.yilmaz@unischedule.local", "Ayse Yilmaz", "P@ssw0rd!", AppRoles.Instructor, universityId, facultyId, ceng.Id, ayse.Id);
            await EnsureUserAsync(userManager, context, "mehmet.demir", "mehmet.demir@unischedule.local", "Mehmet Demir", "P@ssw0rd!", AppRoles.Assistant, universityId, facultyId, ceng.Id, mehmet.Id);
        }

        private static async Task EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            AppDbContext context,
            string username,
            string email,
            string displayName,
            string password,
            string role,
            int? universityId,
            int? facultyId,
            int? departmentId,
            int? instructorId)
        {
            var user = await userManager.FindByNameAsync(username);
            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = username,
                    Email = email,
                    DisplayName = displayName,
                    UniversityId = universityId,
                    FacultyId = facultyId,
                    DepartmentId = departmentId,
                    InstructorId = instructorId,
                    IsActive = true,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync(user, password);
                if (!createResult.Succeeded)
                {
                    throw new InvalidOperationException(string.Join(" ", createResult.Errors.Select(x => x.Description)));
                }
            }
            else
            {
                user.Email = email;
                user.DisplayName = displayName;
                user.UniversityId = universityId;
                user.FacultyId = facultyId;
                user.DepartmentId = departmentId;
                user.InstructorId = instructorId;
                user.IsActive = true;
                await userManager.UpdateAsync(user);
            }

            if (!await userManager.IsInRoleAsync(user, role))
            {
                await userManager.AddToRoleAsync(user, role);
            }

            if (instructorId.HasValue)
            {
                var instructor = await context.Instructors.FirstAsync(x => x.Id == instructorId.Value);
                if (instructor.ApplicationUserId != user.Id)
                {
                    instructor.ApplicationUserId = user.Id;
                    await context.SaveChangesAsync();
                }
            }
        }
    }
}
