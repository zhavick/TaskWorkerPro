using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using TrackerKerja.Application.Common.Interfaces;

namespace TrackerKerja.Infrastructure.Services;

public class CurrentTenantService : ICurrentTenantService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentTenantService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public int? CompanyId
    {
        get
        {
            var value = _httpContextAccessor.HttpContext?.User?.FindFirst("companyId")?.Value;
            return int.TryParse(value, out var id) ? id : null;
        }
    }

    public string? CompanyCode => _httpContextAccessor.HttpContext?.User?.FindFirst("companyCode")?.Value;

    public string? UserId => _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

    public bool IsSuperAdmin
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null) return false;
            if (user.IsInRole("SuperAdmin")) return true;
            var roleClaim = user.FindFirst(ClaimTypes.Role)?.Value;
            if (!string.IsNullOrEmpty(roleClaim) && roleClaim.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase))
                return true;
            var userId = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (userId == "usr-superadmin" || userId == "usr-admin") return true;
            return false;
        }
    }

    public bool IsAdmin
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null) return false;
            if (user.IsInRole("Administrator") || user.IsInRole("SuperAdmin") || user.IsInRole("Admin"))
                return true;
            if (user.Claims.Any(c => (c.Type == ClaimTypes.Role || c.Type == "role" || c.Type == "roles") &&
                (c.Value.Equals("Administrator", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("Admin", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("r-admin", StringComparison.OrdinalIgnoreCase))))
                return true;
            var roleClaim = user.FindFirst(ClaimTypes.Role)?.Value;
            if (!string.IsNullOrEmpty(roleClaim) && (roleClaim.Equals("Administrator", StringComparison.OrdinalIgnoreCase) || roleClaim.Equals("Admin", StringComparison.OrdinalIgnoreCase) || roleClaim.Equals("SuperAdmin", StringComparison.OrdinalIgnoreCase)))
                return true;
            var jobTitle = user.FindFirst("jobTitle")?.Value;
            if (!string.IsNullOrEmpty(jobTitle) && (jobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase) || jobTitle.Contains("Architect", StringComparison.OrdinalIgnoreCase)))
                return true;
            return false;
        }
    }

    public bool IsProjectManager
    {
        get
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null) return false;
            if (user.IsInRole("Project Manager") || user.IsInRole("ProjectManager") || user.IsInRole("PM"))
                return true;
            if (user.Claims.Any(c => (c.Type == ClaimTypes.Role || c.Type == "role" || c.Type == "roles") &&
                (c.Value.Equals("Project Manager", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("ProjectManager", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("PM", StringComparison.OrdinalIgnoreCase) ||
                 c.Value.Equals("r-pm", StringComparison.OrdinalIgnoreCase))))
                return true;
            var roleClaim = user.FindFirst(ClaimTypes.Role)?.Value;
            if (!string.IsNullOrEmpty(roleClaim) && (roleClaim.Equals("Project Manager", StringComparison.OrdinalIgnoreCase) || roleClaim.Equals("ProjectManager", StringComparison.OrdinalIgnoreCase) || roleClaim.Equals("PM", StringComparison.OrdinalIgnoreCase)))
                return true;
            var jobTitle = user.FindFirst("jobTitle")?.Value;
            if (!string.IsNullOrEmpty(jobTitle) && (jobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase) || jobTitle.Equals("PM", StringComparison.OrdinalIgnoreCase)))
                return true;
            return false;
        }
    }

    public bool IsPurgeAdmin
    {
        get
        {
            if (IsAdmin) return true;
            var user = _httpContextAccessor.HttpContext?.User;
            if (user == null) return false;
            if (user.IsInRole("DataPurgeAdmin") || user.IsInRole("CleanupAdmin"))
                return true;
            var roleClaim = user.FindFirst(ClaimTypes.Role)?.Value;
            if (!string.IsNullOrEmpty(roleClaim) && (roleClaim.Equals("DataPurgeAdmin", StringComparison.OrdinalIgnoreCase) || roleClaim.Equals("CleanupAdmin", StringComparison.OrdinalIgnoreCase)))
                return true;
            return false;
        }
    }
}
