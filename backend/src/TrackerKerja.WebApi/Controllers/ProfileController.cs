using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.Infrastructure.Services;

namespace TrackerKerja.WebApi.Controllers;

[ApiController]
[Route("api/profile")]
[Route("api/api/profile")]
[Authorize]
public class ProfileController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IWebHostEnvironment? _environment;
    private static bool _schemaChecked = false;
    private static readonly SemaphoreSlim _schemaLock = new(1, 1);

    public ProfileController(AppDbContext context, ICurrentTenantService tenantService, IWebHostEnvironment? environment = null)
    {
        _context = context;
        _tenantService = tenantService;
        _environment = environment;
    }

    private async Task EnsureProfileSchemaAsync()
    {
        if (_schemaChecked) return;
        await _schemaLock.WaitAsync();
        try
        {
            if (_schemaChecked) return;
            if (_context.Database.IsRelational())
            {
                var providerName = _context.Database.ProviderName ?? string.Empty;
                var isPostgres = providerName.Contains("Npgsql", StringComparison.OrdinalIgnoreCase);

                if (isPostgres)
                {
                    var ddlStatements = new[]
                    {
                        @"DO $$ BEGIN
                            IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'asp_net_users') THEN
                                ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS gender VARCHAR(30);
                                ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS religion VARCHAR(50);
                                ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS hobby VARCHAR(500);
                                ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS last_login_at TIMESTAMPTZ;
                            END IF;
                        END $$;",
                        @"CREATE TABLE IF NOT EXISTS user_careers (
                            id SERIAL PRIMARY KEY,
                            user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
                            company_name VARCHAR(200) NOT NULL,
                            start_year INTEGER NOT NULL,
                            start_month INTEGER NOT NULL,
                            end_year INTEGER,
                            end_month INTEGER,
                            is_current BOOLEAN NOT NULL DEFAULT FALSE,
                            job_title VARCHAR(150) NOT NULL,
                            position VARCHAR(150) NOT NULL DEFAULT '',
                            description TEXT,
                            order_index INTEGER NOT NULL DEFAULT 0,
                            created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                        );",
                        @"ALTER TABLE user_careers ADD COLUMN IF NOT EXISTS position VARCHAR(150) NOT NULL DEFAULT '';
                          ALTER TABLE user_careers ADD COLUMN IF NOT EXISTS description TEXT;
                          ALTER TABLE user_careers ADD COLUMN IF NOT EXISTS order_index INTEGER NOT NULL DEFAULT 0;
                          ALTER TABLE user_careers ADD COLUMN IF NOT EXISTS created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP;",
                        @"CREATE INDEX IF NOT EXISTS ix_user_careers_user_id ON user_careers(user_id);",
                        @"CREATE TABLE IF NOT EXISTS user_skills (
                            id SERIAL PRIMARY KEY,
                            user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
                            name VARCHAR(120) NOT NULL,
                            percentage INTEGER NOT NULL DEFAULT 0,
                            order_index INTEGER NOT NULL DEFAULT 0,
                            created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                        );",
                        @"ALTER TABLE user_skills ADD COLUMN IF NOT EXISTS order_index INTEGER NOT NULL DEFAULT 0;
                          ALTER TABLE user_skills ADD COLUMN IF NOT EXISTS created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP;",
                        @"CREATE INDEX IF NOT EXISTS ix_user_skills_user_id ON user_skills(user_id);",
                        @"SELECT setval(pg_get_serial_sequence('user_careers', 'id'), COALESCE((SELECT MAX(id) FROM user_careers), 1), (SELECT COUNT(*) > 0 FROM user_careers));",
                        @"SELECT setval(pg_get_serial_sequence('user_skills', 'id'), COALESCE((SELECT MAX(id) FROM user_skills), 1), (SELECT COUNT(*) > 0 FROM user_skills));"
                    };

                    foreach (var sql in ddlStatements)
                    {
                        try
                        {
                            await _context.Database.ExecuteSqlRawAsync(sql);
                        }
                        catch
                        {
                            // Continue ensuring remaining tables/columns independently
                        }
                    }
                }
                else
                {
                    var sqliteStatements = new[]
                    {
                        @"CREATE TABLE IF NOT EXISTS user_careers (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            user_id TEXT NOT NULL,
                            company_name TEXT NOT NULL,
                            start_year INTEGER NOT NULL,
                            start_month INTEGER NOT NULL,
                            end_year INTEGER,
                            end_month INTEGER,
                            is_current INTEGER NOT NULL DEFAULT 0,
                            job_title TEXT NOT NULL,
                            position TEXT NOT NULL DEFAULT '',
                            description TEXT,
                            order_index INTEGER NOT NULL DEFAULT 0,
                            created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
                        );",
                        @"CREATE TABLE IF NOT EXISTS user_skills (
                            id INTEGER PRIMARY KEY AUTOINCREMENT,
                            user_id TEXT NOT NULL,
                            name TEXT NOT NULL,
                            percentage INTEGER NOT NULL DEFAULT 0,
                            order_index INTEGER NOT NULL DEFAULT 0,
                            created_at TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
                        );"
                    };

                    foreach (var sql in sqliteStatements)
                    {
                        try
                        {
                            await _context.Database.ExecuteSqlRawAsync(sql);
                        }
                        catch { }
                    }
                }
            }
            _schemaChecked = true;
        }
        catch
        {
            // Ignore for non-relational providers
        }
        finally
        {
            _schemaLock.Release();
        }
    }

    internal static (bool isValid, string? normalized) NormalizeGender(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return (true, null);
        var trimmed = raw.Trim().ToLowerInvariant();
        return trimmed switch
        {
            "laki-laki" or "laki laki" or "pria" or "male" or "l" => (true, "Laki-laki"),
            "perempuan" or "wanita" or "female" or "p" => (true, "Perempuan"),
            _ => (false, null)
        };
    }

    [HttpGet("notification-preferences")]
    public async Task<IActionResult> GetNotificationPreferences()
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        var prefs = await NotificationPreferenceHelper.GetAllAsync(_context, userId);
        return Ok(new { success = true, data = prefs });
    }

    public record UpdateNotificationPreferencesRequest(Dictionary<string, bool>? Preferences);

    [HttpPut("notification-preferences")]
    public async Task<IActionResult> UpdateNotificationPreferences([FromBody] UpdateNotificationPreferencesRequest request)
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();
        if (request?.Preferences == null || request.Preferences.Count == 0)
            return BadRequest(new { success = false, message = "Tidak ada preferensi yang dikirim." });

        var invalid = request.Preferences.Keys.Where(k => !NotificationPreferenceHelper.AllKeys.Contains(k)).ToList();
        if (invalid.Count > 0)
            return BadRequest(new { success = false, message = $"Kunci preferensi tidak dikenal: {string.Join(", ", invalid)}" });

        await NotificationPreferenceHelper.EnsureSchemaAsync(_context);
        var existing = await _context.UserNotificationPreferences.Where(p => p.UserId == userId).ToListAsync();
        foreach (var (key, enabled) in request.Preferences)
        {
            var row = existing.FirstOrDefault(p => p.Key == key);
            if (row == null)
            {
                _context.UserNotificationPreferences.Add(new UserNotificationPreference
                {
                    UserId = userId, Key = key, IsEnabled = enabled, UpdatedAt = DateTimeOffset.UtcNow
                });
            }
            else
            {
                row.IsEnabled = enabled;
                row.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }
        await _context.SaveChangesAsync();
        var prefs = await NotificationPreferenceHelper.GetAllAsync(_context, userId);
        return Ok(new { success = true, message = "Preferensi notifikasi disimpan.", data = prefs });
    }
    [HttpGet]
    public async Task<IActionResult> GetProfile()
    {
        await EnsureProfileSchemaAsync();

        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var user = await _context.Users
            .Include(u => u.Company)
            .Include(u => u.Careers)
            .Include(u => u.Skills)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null) return NotFound(new { success = false, message = "Profil tidak ditemukan." });

        var isUserRoleAdmin = await _context.UserRoles.AnyAsync(ur => ur.UserId == user.Id && (ur.RoleId == "r-admin" || _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == "Administrator")));
        var isPurgeRole = await _context.UserRoles.AnyAsync(ur => ur.UserId == user.Id && (ur.RoleId == "r-purge-admin" || _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == "DataPurgeAdmin")));
        var isPmRole = await _context.UserRoles.AnyAsync(ur => ur.UserId == user.Id && (ur.RoleId == "r-pm" || _context.Roles.Any(r => r.Id == ur.RoleId && (r.Name == "Project Manager" || r.Name == "ProjectManager")))) || user.JobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase);
        var isAdmin = _tenantService.IsAdmin
            || user.Id == "usr-superadmin"
            || isUserRoleAdmin
            || user.Email?.Equals("admin@trackerkerja.local", StringComparison.OrdinalIgnoreCase) == true
            || (user.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase) && !isPmRole)
            || user.JobTitle.Contains("Architect", StringComparison.OrdinalIgnoreCase);

        var roles = new List<string>();
        if (isAdmin) roles.Add("Administrator");
        if (isPmRole && !isAdmin) roles.Add("Project Manager");
        if (isPurgeRole && !isAdmin && !isPmRole) roles.Add("DataPurgeAdmin");
        if (roles.Count == 0) {
            roles.Add("Staff");
            roles.Add("Member");
        }

        var (enableGamification, consecutiveTaskDays) = await GamificationController.EvaluateTaskGamificationEligibilityAsync(
            _context,
            user.Id,
            isAdmin || isPmRole || isPurgeRole);

        var careers = user.Careers
            .OrderByDescending(c => c.IsCurrent)
            .ThenByDescending(c => c.StartYear)
            .ThenByDescending(c => c.StartMonth)
            .ThenBy(c => c.OrderIndex)
            .Select(c => new UserCareerDto(
                c.Id,
                c.CompanyName,
                c.StartYear,
                c.StartMonth,
                c.EndYear,
                c.EndMonth,
                c.IsCurrent,
                c.JobTitle,
                c.Position,
                c.Description
            ))
            .ToList();

        var skills = user.Skills
            .OrderBy(s => s.OrderIndex)
            .ThenByDescending(s => s.Percentage)
            .ThenBy(s => s.Id)
            .Select(s => new UserSkillDto(
                s.Id,
                s.Name,
                s.Percentage
            ))
            .ToList();

        var profile = new UserProfileDto(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            user.JobTitle,
            user.AvatarColor,
            user.ProfilePictureUrl,
            user.CoverPictureUrl,
            user.CompanyId,
            user.Company?.Name,
            user.Company?.Code,
            user.IsApproved,
            roles,
            user.PhoneNumber,
            user.CreatedAt,
            user.Company?.EnableDms ?? true,
            user.Company?.EnableTicketing ?? true,
            user.Company?.EnableInvoicing ?? true,
            enableGamification,
            consecutiveTaskDays,
            user.Gender,
            user.Religion,
            user.Hobby,
            careers,
            skills,
            user.LastLoginAt,
            user.Company?.EnableWorkload ?? true,
            user.Company?.EnableSignOff ?? true
        );

        return Ok(new { success = true, data = profile });
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetPublicProfileById(string id)
    {
        await EnsureProfileSchemaAsync();
        return await MembersController.BuildPublicMemberProfileAsync(this, _context, _tenantService, id);
    }

    [HttpPut]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileRequest request)
    {
        await EnsureProfileSchemaAsync();

        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return NotFound();

        if (request.Gender != null)
        {
            var (isValidGender, normalizedGender) = NormalizeGender(request.Gender);
            if (!isValidGender)
            {
                return BadRequest(new { success = false, message = "Jenis kelamin harus dipilih antara Laki-laki atau Perempuan." });
            }
            user.Gender = normalizedGender;
        }

        if (request.Religion != null)
        {
            user.Religion = string.IsNullOrWhiteSpace(request.Religion) ? null : request.Religion.Trim();
        }

        if (request.Hobby != null)
        {
            user.Hobby = string.IsNullOrWhiteSpace(request.Hobby) ? null : request.Hobby.Trim();
        }

        user.FullName = request.FullName.Trim();
        user.JobTitle = request.JobTitle.Trim();
        if (!string.IsNullOrWhiteSpace(request.AvatarColor))
        {
            user.AvatarColor = request.AvatarColor;
        }
        user.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();

        // Update avatar if explicitly provided (allow explicit clearing with empty string)
        if (request.ProfilePictureUrl != null)
        {
            var trimmed = request.ProfilePictureUrl.Trim();
            if (trimmed.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
            {
                var safe = SanitizeUserNameForFolder(user.UserName ?? user.Email ?? user.Id);
                user.ProfilePictureUrl = await TrySaveBase64ImageAsync(trimmed, safe, "avatar", "avatar");
            }
            else
            {
                user.ProfilePictureUrl = string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
            }
        }

        // Update cover if explicitly provided (allow explicit clearing with empty string)
        if (request.CoverPictureUrl != null)
        {
            var trimmed = request.CoverPictureUrl.Trim();
            if (trimmed.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
            {
                var safe = SanitizeUserNameForFolder(user.UserName ?? user.Email ?? user.Id);
                user.CoverPictureUrl = await TrySaveBase64ImageAsync(trimmed, safe, "cover", "cover");
            }
            else
            {
                user.CoverPictureUrl = string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
            }
        }

        user.ConcurrencyStamp = Guid.NewGuid().ToString();

        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Profil berhasil diperbarui." });
    }

    [HttpPut("details")]
    public async Task<IActionResult> UpdateProfileDetails([FromBody] UpdateProfileDetailsRequest request)
    {
        await EnsureProfileSchemaAsync();

        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var userExists = await _context.Users.AnyAsync(u => u.Id == userId);
        if (!userExists) return NotFound(new { success = false, message = "Profil tidak ditemukan." });

        var requestedCareers = request.Careers ?? new List<UserCareerItemRequest>();
        var requestedSkills = request.Skills ?? new List<UserSkillItemRequest>();

        if (requestedSkills.Count > 10)
        {
            return BadRequest(new { success = false, message = "Maksimal 10 skill yang dapat dipilih." });
        }

        var normalizedSkillNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var cleanSkills = new List<UserSkill>();
        for (var i = 0; i < requestedSkills.Count; i++)
        {
            var s = requestedSkills[i];
            var skillName = s.Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(skillName))
            {
                return BadRequest(new { success = false, message = "Nama skill tidak boleh kosong." });
            }
            if (!normalizedSkillNames.Add(skillName))
            {
                return BadRequest(new { success = false, message = $"Skill '{skillName}' sudah ada dalam daftar." });
            }
            if (s.Percentage < 0 || s.Percentage > 100)
            {
                return BadRequest(new { success = false, message = $"Persentase skill '{skillName}' harus antara 0 hingga 100." });
            }

            cleanSkills.Add(new UserSkill
            {
                UserId = userId,
                Name = skillName,
                Percentage = s.Percentage,
                OrderIndex = i,
                CreatedAt = DateTimeOffset.UtcNow
            });
        }

        var cleanCareers = new List<UserCareer>();
        for (var i = 0; i < requestedCareers.Count; i++)
        {
            var c = requestedCareers[i];
            var companyName = c.CompanyName?.Trim() ?? string.Empty;
            var jobTitle = c.JobTitle?.Trim() ?? string.Empty;
            var position = c.Position?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(companyName))
            {
                return BadRequest(new { success = false, message = "Nama perusahaan pada karir pekerjaan wajib diisi." });
            }
            if (string.IsNullOrWhiteSpace(jobTitle))
            {
                return BadRequest(new { success = false, message = "Jabatan pada karir pekerjaan wajib diisi." });
            }
            if (c.StartYear < 1950 || c.StartYear > 2100 || c.StartMonth < 1 || c.StartMonth > 12)
            {
                return BadRequest(new { success = false, message = $"Tahun atau bulan bergabung untuk '{companyName}' tidak valid." });
            }

            int? endYear = c.IsCurrent ? null : c.EndYear;
            int? endMonth = c.IsCurrent ? null : c.EndMonth;

            if (!c.IsCurrent)
            {
                if (!endYear.HasValue || !endMonth.HasValue)
                {
                    return BadRequest(new { success = false, message = $"Tahun dan bulan keluar wajib diisi untuk '{companyName}' jika sudah tidak bekerja di sana." });
                }
                if (endYear.Value < 1950 || endYear.Value > 2100 || endMonth.Value < 1 || endMonth.Value > 12)
                {
                    return BadRequest(new { success = false, message = $"Tahun atau bulan keluar untuk '{companyName}' tidak valid." });
                }
                if ((endYear.Value * 12 + endMonth.Value) < (c.StartYear * 12 + c.StartMonth))
                {
                    return BadRequest(new { success = false, message = $"Tanggal keluar tidak boleh lebih awal dari tanggal bergabung pada '{companyName}'." });
                }
            }

            cleanCareers.Add(new UserCareer
            {
                UserId = userId,
                CompanyName = companyName,
                StartYear = c.StartYear,
                StartMonth = c.StartMonth,
                EndYear = endYear,
                EndMonth = endMonth,
                IsCurrent = c.IsCurrent,
                JobTitle = jobTitle,
                Position = position,
                Description = string.IsNullOrWhiteSpace(c.Description) ? null : c.Description.Trim(),
                OrderIndex = i,
                CreatedAt = DateTimeOffset.UtcNow
            });
        }

        var existingCareers = await _context.UserCareers.Where(c => c.UserId == userId).ToListAsync();
        var existingSkills = await _context.UserSkills.Where(s => s.UserId == userId).ToListAsync();

        try
        {
            if (request.Careers != null)
            {
                _context.UserCareers.RemoveRange(existingCareers);
                if (cleanCareers.Count > 0) await _context.UserCareers.AddRangeAsync(cleanCareers);
            }
            else
            {
                cleanCareers = existingCareers;
            }

            if (request.Skills != null)
            {
                _context.UserSkills.RemoveRange(existingSkills);
                if (cleanSkills.Count > 0) await _context.UserSkills.AddRangeAsync(cleanSkills);
            }
            else
            {
                cleanSkills = existingSkills;
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            // Jika terjadi sequence out-of-sync di PostgreSQL (misal setelah restore), sinkronkan ulang dan coba simpan sekali lagi
            var isPostgres = (_context.Database.ProviderName ?? string.Empty).Contains("Npgsql", StringComparison.OrdinalIgnoreCase);
            if (isPostgres)
            {
                try
                {
                    await _context.Database.ExecuteSqlRawAsync(@"
                        SELECT setval(pg_get_serial_sequence('user_careers', 'id'), COALESCE((SELECT MAX(id) FROM user_careers), 1), (SELECT COUNT(*) > 0 FROM user_careers));
                        SELECT setval(pg_get_serial_sequence('user_skills', 'id'), COALESCE((SELECT MAX(id) FROM user_skills), 1), (SELECT COUNT(*) > 0 FROM user_skills));
                    ");
                    await _context.SaveChangesAsync();
                }
                catch (Exception retryEx)
                {
                    var detail = retryEx.InnerException?.Message ?? retryEx.Message;
                    return StatusCode(500, new
                    {
                        success = false,
                        message = $"Gagal menyimpan riwayat karir dan skill: {detail}"
                    });
                }
            }
            else
            {
                var detail = ex.InnerException?.Message ?? ex.Message;
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Gagal menyimpan riwayat karir dan skill: {detail}"
                });
            }
        }

        var savedCareers = cleanCareers
            .OrderByDescending(c => c.IsCurrent)
            .ThenByDescending(c => c.StartYear)
            .ThenByDescending(c => c.StartMonth)
            .ThenBy(c => c.OrderIndex)
            .Select(c => new UserCareerDto(
                c.Id,
                c.CompanyName,
                c.StartYear,
                c.StartMonth,
                c.EndYear,
                c.EndMonth,
                c.IsCurrent,
                c.JobTitle,
                c.Position,
                c.Description
            ))
            .ToList();

        var savedSkills = cleanSkills
            .OrderBy(s => s.OrderIndex)
            .Select(s => new UserSkillDto(
                s.Id,
                s.Name,
                s.Percentage
            ))
            .ToList();

        return Ok(new
        {
            success = true,
            message = "Detail karir dan skill berhasil disimpan.",
            data = new { careers = savedCareers, skills = savedSkills }
        });
    }

    [HttpPut("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null || string.IsNullOrEmpty(user.PasswordHash)) return NotFound();

        if (!PasswordHasher.VerifyPassword(request.CurrentPassword, user.PasswordHash))
        {
            return BadRequest(new { success = false, message = "Kata sandi lama tidak cocok." });
        }

        user.PasswordHash = PasswordHasher.HashPassword(request.NewPassword);
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Kata sandi berhasil diubah." });
    }

    [HttpPost("avatar")]
    public async Task<IActionResult> UploadAvatar(IFormFile? file)
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        if (file == null || file.Length == 0)
        {
            if (Request.HasFormContentType && Request.Form.Files.Count > 0)
            {
                file = Request.Form.Files["file"] ?? Request.Form.Files["avatar"] ?? Request.Form.Files.FirstOrDefault();
            }
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest(new { success = false, message = "File gambar avatar tidak ditemukan." });
        }

        // Validasi ukuran max 5MB
        if (file.Length > 5 * 1024 * 1024)
        {
            return BadRequest(new { success = false, message = "Ukuran file avatar maksimal 5MB." });
        }

        // Validasi ekstensi
        var allowedExts = new[] { ".png", ".jpg", ".jpeg", ".webp", ".gif" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExts.Contains(ext))
        {
            return BadRequest(new { success = false, message = "Format file tidak didukung. Harap unggah PNG, JPG, atau WEBP." });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return NotFound();

        var safeUserName = SanitizeUserNameForFolder(user.UserName ?? user.Email ?? user.Id);
        var relativeUrl = await SaveUserMediaFileAsync(file, safeUserName, "avatar", "avatar");

        user.ProfilePictureUrl = relativeUrl;
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Foto profil berhasil diperbarui.",
            url = relativeUrl
        });
    }

    [HttpPost("cover")]
    public async Task<IActionResult> UploadCover(IFormFile? file)
    {
        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId)) return Unauthorized();

        if (file == null || file.Length == 0)
        {
            if (Request.HasFormContentType && Request.Form.Files.Count > 0)
            {
                file = Request.Form.Files["file"] ?? Request.Form.Files["cover"] ?? Request.Form.Files.FirstOrDefault();
            }
        }

        if (file == null || file.Length == 0)
        {
            return BadRequest(new { success = false, message = "File gambar cover tidak ditemukan." });
        }

        // Validasi ukuran max 10MB
        if (file.Length > 10 * 1024 * 1024)
        {
            return BadRequest(new { success = false, message = "Ukuran file banner cover maksimal 10MB." });
        }

        // Validasi ekstensi
        var allowedExts = new[] { ".png", ".jpg", ".jpeg", ".webp", ".gif" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExts.Contains(ext))
        {
            return BadRequest(new { success = false, message = "Format file tidak didukung. Harap unggah PNG, JPG, atau WEBP." });
        }

        var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null) return NotFound();

        var safeUserName = SanitizeUserNameForFolder(user.UserName ?? user.Email ?? user.Id);
        var relativeUrl = await SaveUserMediaFileAsync(file, safeUserName, "cover", "cover");

        user.CoverPictureUrl = relativeUrl;
        user.ConcurrencyStamp = Guid.NewGuid().ToString();
        await _context.SaveChangesAsync();

        return Ok(new
        {
            success = true,
            message = "Banner sampul profil berhasil diperbarui.",
            url = relativeUrl
        });
    }

    private async Task<string> SaveUserMediaFileAsync(IFormFile file, string safeUserName, string subFolder, string prefix)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (string.IsNullOrEmpty(ext)) ext = ".png";
        var fileName = $"{safeUserName}_{prefix}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}{ext}";

        var contentRoot = _environment?.ContentRootPath ?? Directory.GetCurrentDirectory();

        // 1. Backend ContentRootPath/uploads/... (served by StaticFiles in Program.cs)
        var primaryUploadDir = Path.Combine(contentRoot, "uploads", "users", safeUserName, subFolder);
        Directory.CreateDirectory(primaryUploadDir);
        var primaryFilePath = Path.Combine(primaryUploadDir, fileName);

        using (var stream = new FileStream(primaryFilePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        // 2. Backend wwwroot/uploads/...
        try
        {
            var wwwrootDir = Path.Combine(_environment?.WebRootPath ?? Path.Combine(contentRoot, "wwwroot"), "uploads", "users", safeUserName, subFolder);
            Directory.CreateDirectory(wwwrootDir);
            var wwwrootFile = Path.Combine(wwwrootDir, fileName);
            if (!System.IO.File.Exists(wwwrootFile))
            {
                System.IO.File.Copy(primaryFilePath, wwwrootFile, true);
            }
        }
        catch { /* ignore */ }

        // 3. Frontend public/uploads/...
        var candidateFrontendDirs = new[]
        {
            @"c:\TEMP\VSCODE\TrackerKerjaModern\frontend\public\uploads\users",
            Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "..", "frontend", "public", "uploads", "users")),
            Path.GetFullPath(Path.Combine(contentRoot, "..", "..", "frontend", "public", "uploads", "users")),
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "frontend", "public", "uploads", "users"))
        };

        foreach (var baseDir in candidateFrontendDirs)
        {
            try
            {
                if (Directory.Exists(baseDir) || Directory.Exists(Path.GetDirectoryName(baseDir) ?? ""))
                {
                    var targetDir = Path.Combine(baseDir, safeUserName, subFolder);
                    Directory.CreateDirectory(targetDir);
                    var targetFile = Path.Combine(targetDir, fileName);
                    System.IO.File.Copy(primaryFilePath, targetFile, true);
                    break;
                }
            }
            catch { /* ignore */ }
        }

        return $"/uploads/users/{safeUserName}/{subFolder}/{fileName}";
    }

    private async Task<string?> TrySaveBase64ImageAsync(string? dataUrl, string safeUserName, string subFolder, string prefix)
    {
        if (string.IsNullOrWhiteSpace(dataUrl) || !dataUrl.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase))
        {
            return dataUrl;
        }

        try
        {
            var parts = dataUrl.Split(',');
            if (parts.Length < 2) return dataUrl;

            var meta = parts[0];
            var ext = ".png";
            if (meta.Contains("jpeg") || meta.Contains("jpg")) ext = ".jpg";
            else if (meta.Contains("webp")) ext = ".webp";
            else if (meta.Contains("gif")) ext = ".gif";

            var bytes = Convert.FromBase64String(parts[1]);
            var fileName = $"{safeUserName}_{prefix}_{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}{ext}";

            var contentRoot = _environment?.ContentRootPath ?? Directory.GetCurrentDirectory();
            var primaryUploadDir = Path.Combine(contentRoot, "uploads", "users", safeUserName, subFolder);
            Directory.CreateDirectory(primaryUploadDir);
            var primaryFilePath = Path.Combine(primaryUploadDir, fileName);
            await System.IO.File.WriteAllBytesAsync(primaryFilePath, bytes);

            // Copy to wwwroot
            try
            {
                var wwwrootDir = Path.Combine(_environment?.WebRootPath ?? Path.Combine(contentRoot, "wwwroot"), "uploads", "users", safeUserName, subFolder);
                Directory.CreateDirectory(wwwrootDir);
                System.IO.File.Copy(primaryFilePath, Path.Combine(wwwrootDir, fileName), true);
            }
            catch { }

            // Copy to frontend/public
            try
            {
                var feDir = Path.Combine(@"c:\TEMP\VSCODE\TrackerKerjaModern\frontend\public\uploads\users", safeUserName, subFolder);
                Directory.CreateDirectory(feDir);
                System.IO.File.Copy(primaryFilePath, Path.Combine(feDir, fileName), true);
            }
            catch { }

            return $"/uploads/users/{safeUserName}/{subFolder}/{fileName}";
        }
        catch
        {
            return dataUrl;
        }
    }

    private static string SanitizeUserNameForFolder(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "user_default";
        var safe = raw.Trim().Replace("@", "_").Replace(".", "_");
        var invalids = Path.GetInvalidFileNameChars();
        foreach (var c in invalids)
        {
            safe = safe.Replace(c, '_');
        }
        return safe.ToLowerInvariant();
    }
}
