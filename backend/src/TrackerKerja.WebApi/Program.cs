using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Infrastructure.Hubs;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;
using TrackerKerja.WebApi.Middlewares;
using TrackerKerja.WebApi.Services;

var cliOptions = CliImportRunner.ParseArgs(args);
if (cliOptions.IsCliCommand && (cliOptions.ShowHelp || !string.IsNullOrWhiteSpace(cliOptions.ParseError)))
{
    var exitCode = await CliImportRunner.ExecuteAsync(cliOptions, null!);
    Environment.ExitCode = exitCode;
    return;
}

var builder = WebApplication.CreateBuilder(cliOptions.IsCliCommand ? Array.Empty<string>() : args);

// 1. Controller Services
builder.Services.AddControllers(options =>
{
    options.Filters.Add<TrackerKerja.Infrastructure.Filters.AuditLogActionFilter>();
})
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
    options.JsonSerializerOptions.Converters.Add(new TrackerKerja.Infrastructure.Converters.NullableDateTimeOffsetJsonConverter());
    options.JsonSerializerOptions.Converters.Add(new TrackerKerja.Infrastructure.Converters.DateTimeOffsetJsonConverter());
    options.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
});
builder.Services.AddScoped<TrackerKerja.Infrastructure.Filters.AuditLogActionFilter>();
builder.Services.AddHttpContextAccessor();

// Form & Request Size Limits (200MB for Sync Packages & Uploads)
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 209715200; // 200 MB
});
builder.WebHost.ConfigureKestrel(serverOptions =>
{
    serverOptions.Limits.MaxRequestBodySize = 209715200; // 200 MB
});

// 2. Database Context (PostgreSQL via Npgsql)
builder.Services.AddDbContext<AppDbContext>(options =>
{
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    options.UseNpgsql(connectionString, npgsqlOptions =>
    {
        npgsqlOptions.EnableRetryOnFailure(3);
    })
    .UseSnakeCaseNamingConvention();
});

// 3. Application & Infrastructure Services
builder.Services.AddScoped<ICurrentTenantService, CurrentTenantService>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();
builder.Services.AddScoped<IExcelExportService, ClosedXmlExportService>();
builder.Services.AddScoped<ICompanyTimesheetExportService, ClosedXmlCompanyTimesheetExportService>();
builder.Services.AddScoped<IAutomatedTimesheetGeneratorService, AutomatedTimesheetGeneratorService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<ITaskExcelImportService, TaskExcelImportService>();
builder.Services.AddSingleton<ISqlFormatterService, SqlFormatterService>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<ISyncService, SyncService>();
builder.Services.AddScoped<IBadgeEvaluationService, BadgeEvaluationService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddHostedService<TrackerKerja.WebApi.Services.DeadlineReminderService>();
builder.Services.AddSignalR();

// 4. JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings");
var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecretKey"] ?? "SUPER_SECRET_KEY_FOR_TRACKER_KERJA_2026_MINIMUM_32_BYTES_STRONG!");

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = false; // Dev environment
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(secretKey),
        ValidateIssuer = true,
        ValidIssuer = jwtSettings["Issuer"] ?? "https://api.trackerkerja.local",
        ValidateAudience = true,
        ValidAudience = jwtSettings["Audience"] ?? "https://app.trackerkerja.local",
        ValidateLifetime = true,
        ClockSkew = TimeSpan.FromMinutes(1)
    };
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;
            if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs"))
            {
                context.Token = accessToken;
            }
            return Task.CompletedTask;
        }
    };
});

// 5. CORS Policy for Next.js Client
builder.Services.AddCors(options =>
{
    options.AddPolicy("NextJsClientPolicy", policy =>
    {
        var origins = builder.Configuration.GetSection("CorsSettings:AllowedOrigins").Get<string[]>() 
            ?? new[] { "http://localhost:3000", "http://127.0.0.1:3000", "http://localhost:3005", "http://127.0.0.1:3005" };

                policy.SetIsOriginAllowed(origin =>
            {
                if (string.IsNullOrWhiteSpace(origin)) return false;
                if (origins.Contains(origin, StringComparer.OrdinalIgnoreCase)) return true;
                if (origins.Contains("*")) return true;
                if (origin.StartsWith("http://localhost:") || origin.StartsWith("https://localhost:") ||
                    origin.StartsWith("http://127.0.0.1:") || origin.StartsWith("https://127.0.0.1:")) return true;
                try
                {
                    var uri = new Uri(origin);
                    if (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) return true;
                }
                catch { }
                return false;
            })
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()
            .WithExposedHeaders("Content-Disposition", "X-Pagination");
    });
});

// 6. Swagger OpenAPI with JWT Bearer Definition
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TrackerKerja Modern RESTful Web API",
        Version = "v1",
        Description = "Enterprise Work Task Management, Multi-Timer Timesheet, Attendance & Team Analytics API.\n\n" +
                      "**Petunjuk Autentikasi Swagger:**\n" +
                      "1. Buka endpoint `POST /api/auth/login` di bawah ini.\n" +
                      "2. Masukkan kredensial akun Anda (contoh admin: `admin@trackerkerja.local` / `AdminSecurePassword2026!`).\n" +
                      "3. Jalankan dan salin nilai `token` dari respon JSON.\n" +
                      "4. Klik tombol hijau **Authorize** di pojok kanan atas, lalu tempelkan token.\n" +
                      "5. Klik **Authorize** dan seluruh endpoint API siap diakses secara resmi."
    });

    // Add HTTP Bearer JWT Security Scheme
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Masukkan JWT Access Token Anda di sini (cukup masukkan nilai token saja tanpa awalan 'Bearer ')."
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});

var app = builder.Build();

// Enable Forwarded Headers for reverse proxies, cloud ingress & client IP forwarding
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto
});

// 7. HTTP Pipeline
app.UseMiddleware<ExceptionHandlingMiddleware>();

// Pastikan direktori static files wwwroot dan uploads tersedia
var webRootPath = app.Environment.WebRootPath ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
if (!Directory.Exists(webRootPath))
{
    Directory.CreateDirectory(webRootPath);
}

app.UseStaticFiles();

var uploadsContentPath = Path.Combine(app.Environment.ContentRootPath, "uploads");
if (!Directory.Exists(uploadsContentPath))
{
    Directory.CreateDirectory(uploadsContentPath);
}

app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(uploadsContentPath),
    RequestPath = "/uploads"
});

// Always enable Swagger for testing/development and external API access
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "TrackerKerja API v1");
    c.RoutePrefix = "swagger";
    c.EnablePersistAuthorization();
    c.DisplayRequestDuration();
    c.DocExpansion(Swashbuckle.AspNetCore.SwaggerUI.DocExpansion.None);
});

app.UseCors("NextJsClientPolicy");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<NotificationHub>("/hubs/notifications");

// 8. Inisialisasi & Seeding Akun Bawaan (Admin & Default Tenant)
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var excelImportService = scope.ServiceProvider.GetService<ITaskExcelImportService>();
    try
    {
        await DbInitializer.SeedAsync(context, excelImportService);
    }
    catch (Exception ex)
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
        logger.LogWarning(ex, "DbInitializer gagal menjalankan seed pada startup.");
    }
}

// 9. Mode CLI Import (jalankan langsung di terminal tanpa menyalakan web server)
if (cliOptions.IsCliCommand)
{
    using var cliScope = app.Services.CreateScope();
    var syncService = cliScope.ServiceProvider.GetRequiredService<ISyncService>();
    var dbContext = cliScope.ServiceProvider.GetRequiredService<AppDbContext>();
    Environment.ExitCode = await CliImportRunner.ExecuteAsync(
        cliOptions,
        syncService,
        adminVerifier: (password, email) => CliImportRunner.VerifyAdminPasswordAsync(dbContext, password, email));
    return;
}

app.Run();
