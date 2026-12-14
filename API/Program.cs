using System.Text;
using System.Threading.RateLimiting;
using API.Data;
using API.Middleware;
using API.Options;
using API.Security;
using API.Services;
using API.Validators;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using QuestPDF.Infrastructure;
using Repositories;
using Repositories.Data;
using Repositories.Identity;
using Services;

var builder = WebApplication.CreateBuilder(args);

QuestPDF.Settings.License = LicenseType.Community;

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("DefaultConnection is missing.");

// Production safety guards — Maddeler #15 ve #16:
// Geliştirme ortamında appsettings.json'daki placeholder değerler kullanılabilir;
// production'da (env != Development) zayıf/placeholder key veya hardcoded MySQL şifresi
// görürsek başlangıçta fail-fast yapıp deploy hatasını net şekilde sinyalle.
// Override mekanizması: env var Jwt__Key veya ConnectionStrings__DefaultConnection.
if (!builder.Environment.IsDevelopment())
{
    var jwtKey = builder.Configuration["Jwt:Key"] ?? string.Empty;
    if (jwtKey.Length < 32 || jwtKey.StartsWith("CHANGE_THIS", StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "Jwt:Key is missing, too short (<32 chars), or still set to the development placeholder. " +
            "In production, override via the 'Jwt__Key' environment variable with a strong secret.");
    }
    if (connectionString.Contains("Password=mysql", StringComparison.OrdinalIgnoreCase)
        || connectionString.Contains("Password=root", StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "ConnectionStrings:DefaultConnection still uses the development MySQL password. " +
            "In production, override via the 'ConnectionStrings__DefaultConnection' environment variable.");
    }
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseMySql(connectionString, new MySqlServerVersion(new Version(8, 0, 36)), mysql =>
        mysql.MigrationsAssembly("API")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = true;
        // Hesap kilitleme (brute-force savunması, per-IP rate limit'e ek): 5 hatalı denemede
        // hesap 5 dakika kilitlenir. (Kalite denetimi: SEC-04)
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins("http://localhost:5173", "http://localhost:5174")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("fixed", configure =>
    {
        configure.PermitLimit = 100;
        configure.Window = TimeSpan.FromMinutes(1);
        configure.QueueLimit = 10;
        configure.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
    });

    // Önceki #7 (rate limiter wired ama hiçbir endpoint kullanmıyordu) — login için
    // brute-force'a karşı per-IP partitioned limit. Dakikada 5 deneme; aşıldıkça 429.
    // Login'de [EnableRateLimiting("login")] ile bağlanıyor.
    options.AddPolicy("login", httpContext =>
    {
        var partitionKey = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        return System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
            partitionKey,
            _ => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                AutoReplenishment = true
            });
    });
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();

builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IDepartmentRepository, DepartmentRepository>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<IInstructorRepository, InstructorRepository>();
builder.Services.AddScoped<IRoomRepository, RoomRepository>();
builder.Services.AddScoped<IStudentGroupRepository, StudentGroupRepository>();
builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<ITimeSlotRepository, TimeSlotRepository>();
builder.Services.AddScoped<IOfferingRepository, OfferingRepository>();
builder.Services.AddScoped<IConstraintRepository, ConstraintRepository>();
builder.Services.AddScoped<IConstraintSettingRepository, ConstraintSettingRepository>();
builder.Services.AddScoped<ISemesterRepository, SemesterRepository>();

builder.Services.AddScoped<IDepartmentService, DepartmentService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IInstructorService, InstructorService>();
builder.Services.AddScoped<IRoomService, RoomService>();
builder.Services.AddScoped<IStudentGroupService, StudentGroupService>();
builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<ITimeSlotService, TimeSlotService>();
builder.Services.AddScoped<IOfferingService, OfferingService>();
builder.Services.AddScoped<IConstraintService, ConstraintService>();
builder.Services.AddScoped<IConstraintSettingService, ConstraintSettingService>();
builder.Services.AddScoped<ISemesterService, SemesterService>();
builder.Services.AddScoped<IActivityLogService, ActivityLogService>();
builder.Services.AddScoped<IScheduleService, ScheduleService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IImportExportService, ImportExportService>();
builder.Services.AddScoped<ITokenService, TokenService>();

// BEU Schema v4 services
builder.Services.AddScoped<IUniversityService, UniversityService>();
builder.Services.AddScoped<ICourseDepartmentService, CourseDepartmentService>();
builder.Services.AddScoped<ICourseEquivalenceService, CourseEquivalenceService>();
builder.Services.AddScoped<IFacultyService, FacultyService>();
builder.Services.AddScoped<IProgramService, ProgramService>();
builder.Services.AddScoped<ICurriculumService, CurriculumService>();
builder.Services.AddScoped<IAcademicTermService, AcademicTermService>();
builder.Services.AddScoped<IConstraintDefinitionService, ConstraintDefinitionService>();
builder.Services.AddScoped<IConstraintInstanceService, ConstraintInstanceService>();
builder.Services.AddScoped<IExamService, ExamService>();
builder.Services.AddScoped<IExamScheduleService, ExamScheduleService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IScheduleScenarioService, ScheduleScenarioService>();

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        // Enum'lar string olarak serialize/deserialize edilsin (AvailabilityStatus, ExamType, vs.)
        // Frontend her yerde string bekliyor; ayrıca numeric de geldiğinde fallback için
        // component seviyesinde normalizeStatus() var. Bu, ana bug'ı kökten çözüyor.
        options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        // Saat alanları: frontend "HH:mm" gönderir, varsayılan TimeSpan deserializer "HH:mm:ss" bekler.
        // Esnek dönüştürücü ile zaman dilimi/öğle arası gibi alanlar artık "16:00" biçiminde de eklenebilir.
        options.JsonSerializerOptions.Converters.Add(new API.Json.FlexibleTimeSpanConverter());
        options.JsonSerializerOptions.Converters.Add(new API.Json.FlexibleNullableTimeSpanConverter());
    });

builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<LoginRequestValidator>();

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value!.Errors.Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage).ToArray());

        return new BadRequestObjectResult(new API.Contracts.ApiErrorContract("Validation failed.", errors));
    };
});

builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
var keyBytes = Encoding.UTF8.GetBytes(jwtOptions.Key);

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
}).AddJwtBearer(options =>
{
    // Geliştirmede http kullanılıyor; production'da HTTPS metadata zorunlu. (Denetim: SEC-06)
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtOptions.Issuer,
        ValidAudience = jwtOptions.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(keyBytes),
        ClockSkew = TimeSpan.FromMinutes(1)
    };
});

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireRoot", policy => policy.RequireRole(AppRoles.Root));
    options.AddPolicy("RequireAdmin", policy => policy.RequireRole(AppRoles.Root, AppRoles.SuperAdmin));
    options.AddPolicy("ManageAcademicData", policy => policy.RequireRole(AppRoles.Root, AppRoles.SuperAdmin, AppRoles.DepartmentCoordinator));
    // Model B: Asistanlara tam sınav programı + gözetmen atama yetkisi.
    // ManageAcademicData'nın dışında ayrı bir politika kullanıyoruz; böylece asistan
    // sadece Exam & ExamSchedule kapsamında admin yetkisi alır, diğer akademik
    // verilerde (kurs, oda, öğretim üyesi CRUD) yetkisi olmaz.
    options.AddPolicy("ManageExamData", policy => policy.RequireRole(AppRoles.Root, AppRoles.SuperAdmin, AppRoles.DepartmentCoordinator, AppRoles.Assistant));
    options.AddPolicy("InstructorPortal", policy => policy.RequireRole(AppRoles.Root, AppRoles.SuperAdmin, AppRoles.DepartmentCoordinator, AppRoles.Instructor, AppRoles.Assistant));
    options.AddPolicy("AssistantPortal", policy => policy.RequireRole(AppRoles.Root, AppRoles.SuperAdmin, AppRoles.DepartmentCoordinator, AppRoles.Assistant));
    // Sweep #12 — Student rolü; sadece kendi grup schedule'ına okuma erişimi.
    options.AddPolicy("StudentPortal", policy => policy.RequireRole(AppRoles.Student));
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "UniSchedule API", Version = "v1" });
    var jwtSecurityScheme = new OpenApiSecurityScheme
    {
        Scheme = "bearer",
        BearerFormat = "JWT",
        Name = "Authorization",
        In = ParameterLocation.Header,
        Type = SecuritySchemeType.Http,
        Description = "JWT Authorization header using the Bearer scheme.",
        Reference = new OpenApiReference
        {
            Id = JwtBearerDefaults.AuthenticationScheme,
            Type = ReferenceType.SecurityScheme
        }
    };

    options.AddSecurityDefinition(jwtSecurityScheme.Reference.Id, jwtSecurityScheme);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        { jwtSecurityScheme, Array.Empty<string>() }
    });
});

var app = builder.Build();

app.UseMiddleware<ApiExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
    // HTTPS redirect sadece production'da. Dev'de https profili açılırsa
    // UseHttpsRedirection browser'ın CORS preflight (OPTIONS) request'ini
    // http://localhost:5024 → https://localhost:7226 olarak yönlendiriyor;
    // CORS spec preflight üzerinde redirect'e izin vermediği için login bile
    // ERR_FAILED ile düşüyor. Frontend zaten http://localhost:5024'e konuşuyor.
    app.UseHttpsRedirection();
}

app.UseCors("AllowFrontend");

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "no-referrer";
    context.Response.Headers["X-XSS-Protection"] = "1; mode=block";
    await next();
});

app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();

await using (var scope = app.Services.CreateAsyncScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();
}
await ApplicationSeeder.SeedAsync(app.Services);

app.Run();
