using Microsoft.EntityFrameworkCore;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.Infrastructure.Services;

public record CompanyRelationshipSummary(
    HashSet<int> ClientCompanyIds,
    HashSet<int> CreatorCompanyIds,
    HashSet<int> SharedProjectCompanyIds,
    HashSet<int> AllConnectedCompanyIds
);

public static class CompanyRelationshipHelper
{
    public static async Task<CompanyRelationshipSummary> GetRelatedCompaniesAsync(AppDbContext context, int? companyId)
    {
        var clientIds = new HashSet<int>();
        var creatorIds = new HashSet<int>();
        var sharedProjectIds = new HashSet<int>();
        var allIds = new HashSet<int>();

        if (!companyId.HasValue || companyId.Value <= 0)
        {
            return new CompanyRelationshipSummary(clientIds, creatorIds, sharedProjectIds, allIds);
        }

        var myCompId = companyId.Value;

        // 1. Companies created by myCompany (myCompany = creator, child = client company)
        var createdClientCompanyIds = await context.Companies
            .AsNoTracking()
            .Where(c => c.CreatedByCompanyId == myCompId && c.Id != myCompId)
            .Select(c => c.Id)
            .ToListAsync();

        foreach (var id in createdClientCompanyIds)
        {
            clientIds.Add(id);
            allIds.Add(id);
        }

        // 2. Creator company of myCompany (myCompany = client company, creator = CreatedByCompanyId)
        var myCreatorCompanyId = await context.Companies
            .AsNoTracking()
            .Where(c => c.Id == myCompId)
            .Select(c => c.CreatedByCompanyId)
            .FirstOrDefaultAsync();

        if (myCreatorCompanyId.HasValue && myCreatorCompanyId.Value != myCompId)
        {
            creatorIds.Add(myCreatorCompanyId.Value);
            allIds.Add(myCreatorCompanyId.Value);
        }

        // 3. Master Data Clients links (Clients table: CompanyId = creator/owner, SourceCompanyId = client company)
        try
        {
            var clientLinks = await context.Clients
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(c => c.IsActive && c.SourceCompanyId.HasValue && c.CompanyId.HasValue &&
                            (c.CompanyId.Value == myCompId || c.SourceCompanyId.Value == myCompId))
                .Select(c => new { OwnerId = c.CompanyId!.Value, ClientCompId = c.SourceCompanyId!.Value })
                .ToListAsync();

            foreach (var link in clientLinks)
            {
                if (link.OwnerId == myCompId && link.ClientCompId != myCompId)
                {
                    clientIds.Add(link.ClientCompId);
                    allIds.Add(link.ClientCompId);
                }
                else if (link.ClientCompId == myCompId && link.OwnerId != myCompId)
                {
                    creatorIds.Add(link.OwnerId);
                    allIds.Add(link.OwnerId);
                }
            }
        }
        catch
        {
            // Ignore if clients table not yet created in partial environments
        }

        // 4. Shared Projects links (bidirectional between Project owner company and shared client companies)
        try
        {
            var relatedProjects = await context.Projects
                .IgnoreQueryFilters()
                .Include(p => p.SharedCompanies)
                .AsNoTracking()
                .Where(p => p.CompanyId == myCompId ||
                            (p.IsSharedWithClient && p.ClientCompanyId == myCompId) ||
                            p.SharedCompanies.Any(sc => sc.CompanyId == myCompId))
                .Select(p => new
                {
                    p.CompanyId,
                    p.ClientCompanyId,
                    p.IsSharedWithClient,
                    SharedIds = p.SharedCompanies.Select(sc => sc.CompanyId).ToList()
                })
                .ToListAsync();

            foreach (var p in relatedProjects)
            {
                if (p.CompanyId == myCompId)
                {
                    if (p.IsSharedWithClient && p.ClientCompanyId.HasValue && p.ClientCompanyId.Value != myCompId)
                    {
                        sharedProjectIds.Add(p.ClientCompanyId.Value);
                        clientIds.Add(p.ClientCompanyId.Value);
                        allIds.Add(p.ClientCompanyId.Value);
                    }
                    foreach (var sid in p.SharedIds)
                    {
                        if (sid != myCompId)
                        {
                            sharedProjectIds.Add(sid);
                            clientIds.Add(sid);
                            allIds.Add(sid);
                        }
                    }
                }
                else if (p.CompanyId.HasValue && p.CompanyId.Value != myCompId)
                {
                    sharedProjectIds.Add(p.CompanyId.Value);
                    creatorIds.Add(p.CompanyId.Value);
                    allIds.Add(p.CompanyId.Value);
                }
            }
        }
        catch
        {
            // Ignore if project_shared_companies table not yet created in partial environments
        }

        allIds.Remove(myCompId);
        clientIds.Remove(myCompId);
        creatorIds.Remove(myCompId);
        sharedProjectIds.Remove(myCompId);

        // If a company explicitly created myCompany, it is always my Creator, never my Client
        if (myCreatorCompanyId.HasValue && myCreatorCompanyId.Value != myCompId)
        {
            clientIds.Remove(myCreatorCompanyId.Value);
        }

        return new CompanyRelationshipSummary(clientIds, creatorIds, sharedProjectIds, allIds);
    }

    public static async Task<bool> AreCompaniesConnectedAsync(AppDbContext context, int? companyAId, int? companyBId)
    {
        if (!companyAId.HasValue || !companyBId.HasValue) return false;
        if (companyAId.Value == companyBId.Value) return true;

        var rel = await GetRelatedCompaniesAsync(context, companyAId);
        return rel.AllConnectedCompanyIds.Contains(companyBId.Value);
    }

    public static bool IsProjectSharedWithCompany(Project project, int companyId)
    {
        if (project.CompanyId == companyId) return true;
        if (project.IsSharedWithClient && project.ClientCompanyId == companyId) return true;
        if (project.SharedCompanies != null && project.SharedCompanies.Any(sc => sc.CompanyId == companyId)) return true;
        return false;
    }

    public static string GetRelationshipLabel(int? viewerCompanyId, int? targetCompanyId, CompanyRelationshipSummary? summary)
    {
        if (!viewerCompanyId.HasValue || !targetCompanyId.HasValue) return "Lintas Perusahaan";
        if (viewerCompanyId.Value == targetCompanyId.Value) return "Internal";
        if (summary != null)
        {
            if (summary.ClientCompanyIds.Contains(targetCompanyId.Value)) return "Perusahaan Client";
            if (summary.CreatorCompanyIds.Contains(targetCompanyId.Value)) return "Perusahaan Pembuat";
            if (summary.SharedProjectCompanyIds.Contains(targetCompanyId.Value)) return "Mitra Proyek Bersama";
        }
        return "Lintas Perusahaan";
    }
}
