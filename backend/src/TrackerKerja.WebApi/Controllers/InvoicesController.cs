using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Persistence;

namespace TrackerKerja.WebApi.Controllers;

[ApiController]
[Route("api/invoices")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IWebHostEnvironment? _environment;
    private readonly INotificationService? _notificationService;

    private static bool _tablesChecked = false;
    private static readonly SemaphoreSlim _tableLock = new(1, 1);

    public InvoicesController(
        AppDbContext context,
        ICurrentTenantService tenantService,
        IWebHostEnvironment? environment = null,
        INotificationService? notificationService = null)
    {
        _context = context;
        _tenantService = tenantService;
        _environment = environment;
        _notificationService = notificationService;
    }

    private async Task EnsureInvoiceTablesAsync()
    {
        if (_tablesChecked) return;
        await _tableLock.WaitAsync();
        try
        {
            if (_tablesChecked) return;
            if (_context.Database.IsRelational())
            {
                await _context.Database.ExecuteSqlRawAsync(@"
                    CREATE TABLE IF NOT EXISTS clients (
                        id SERIAL PRIMARY KEY,
                        name VARCHAR(255) NOT NULL,
                        code VARCHAR(50) NOT NULL DEFAULT '',
                        email VARCHAR(255),
                        phone VARCHAR(100),
                        contact_person VARCHAR(150),
                        address TEXT,
                        tax_id VARCHAR(100),
                        notes TEXT,
                        is_active BOOLEAN NOT NULL DEFAULT TRUE,
                        company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
                        source_company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS ix_clients_company_id ON clients(company_id);
                    CREATE INDEX IF NOT EXISTS ix_clients_name ON clients(name);

                    CREATE TABLE IF NOT EXISTS invoices (
                        id SERIAL PRIMARY KEY,
                        invoice_number VARCHAR(50) NOT NULL,
                        company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                        project_id INTEGER REFERENCES projects(id) ON DELETE SET NULL,
                        client_id INTEGER REFERENCES clients(id) ON DELETE SET NULL,
                        client_name VARCHAR(255) NOT NULL,
                        client_email VARCHAR(255),
                        client_address TEXT,
                        issue_date TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        due_date TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        status INTEGER NOT NULL DEFAULT 0,
                        tax_rate_percent NUMERIC(5,2) NOT NULL DEFAULT 11.00,
                        discount_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
                        sub_total NUMERIC(18,2) NOT NULL DEFAULT 0.00,
                        tax_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
                        total_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
                        paid_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
                        shortfall_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
                        notes TEXT,
                        created_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
                        paid_at TIMESTAMPTZ,
                        payment_method VARCHAR(50),
                        payment_proof_url VARCHAR(500),
                        payment_notes TEXT,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    ALTER TABLE invoices ADD COLUMN IF NOT EXISTS client_id INTEGER REFERENCES clients(id) ON DELETE SET NULL;
                    ALTER TABLE invoices ADD COLUMN IF NOT EXISTS payment_method VARCHAR(50);
                    ALTER TABLE invoices ADD COLUMN IF NOT EXISTS payment_proof_url VARCHAR(500);
                    ALTER TABLE invoices ADD COLUMN IF NOT EXISTS payment_notes TEXT;
                    ALTER TABLE invoices ADD COLUMN IF NOT EXISTS paid_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00;
                    ALTER TABLE invoices ADD COLUMN IF NOT EXISTS shortfall_amount NUMERIC(18,2) NOT NULL DEFAULT 0.00;
                    CREATE INDEX IF NOT EXISTS ix_invoices_company_id ON invoices(company_id);
                    CREATE INDEX IF NOT EXISTS ix_invoices_status ON invoices(status);

                    CREATE TABLE IF NOT EXISTS invoice_items (
                        id SERIAL PRIMARY KEY,
                        invoice_id INTEGER NOT NULL REFERENCES invoices(id) ON DELETE CASCADE,
                        description VARCHAR(500) NOT NULL,
                        quantity NUMERIC(18,2) NOT NULL DEFAULT 1.00,
                        unit_price NUMERIC(18,2) NOT NULL DEFAULT 0.00,
                        amount NUMERIC(18,2) NOT NULL DEFAULT 0.00
                    );
                    CREATE INDEX IF NOT EXISTS ix_invoice_items_invoice_id ON invoice_items(invoice_id);

                    CREATE TABLE IF NOT EXISTS master_invoice_items (
                        id SERIAL PRIMARY KEY,
                        company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                        code VARCHAR(50) NOT NULL,
                        name VARCHAR(255) NOT NULL,
                        description TEXT,
                        category VARCHAR(100) NOT NULL DEFAULT 'Jasa',
                        unit VARCHAR(50) NOT NULL DEFAULT 'Jam',
                        unit_price NUMERIC(18,2) NOT NULL DEFAULT 0.00,
                        is_active BOOLEAN NOT NULL DEFAULT TRUE,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS ix_master_invoice_items_company_id ON master_invoice_items(company_id);
                    CREATE INDEX IF NOT EXISTS ix_master_invoice_items_code ON master_invoice_items(code);

                    CREATE TABLE IF NOT EXISTS master_item_categories (
                        id SERIAL PRIMARY KEY,
                        name VARCHAR(150) NOT NULL,
                        code VARCHAR(50) NOT NULL DEFAULT '',
                        description TEXT,
                        color VARCHAR(50) NOT NULL DEFAULT '#6366F1',
                        icon VARCHAR(50) NOT NULL DEFAULT 'tag',
                        order_index INTEGER NOT NULL DEFAULT 0,
                        is_active BOOLEAN NOT NULL DEFAULT TRUE,
                        company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS ix_master_item_categories_company_id ON master_item_categories(company_id);
                    CREATE INDEX IF NOT EXISTS ix_master_item_categories_name ON master_item_categories(name);

                    CREATE TABLE IF NOT EXISTS invoice_payments (
                        id SERIAL PRIMARY KEY,
                        invoice_id INTEGER REFERENCES invoices(id) ON DELETE SET NULL,
                        client_id INTEGER REFERENCES clients(id) ON DELETE SET NULL,
                        client_name VARCHAR(255) NOT NULL,
                        company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                        payment_date TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        payment_method VARCHAR(50) NOT NULL,
                        amount NUMERIC(18,2) NOT NULL DEFAULT 0.00,
                        notes VARCHAR(1500),
                        payment_proof_url VARCHAR(500),
                        created_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS ix_invoice_payments_company_id ON invoice_payments(company_id);
                    CREATE INDEX IF NOT EXISTS ix_invoice_payments_invoice_id ON invoice_payments(invoice_id);
                    CREATE INDEX IF NOT EXISTS ix_invoice_payments_client_id ON invoice_payments(client_id);
                ");
            }
            _tablesChecked = true;
        }
        catch
        {
            // Ignore if already created or using in-memory provider
        }
        finally
        {
            _tableLock.Release();
        }
    }

    private async Task<int?> GetUserCompanyIdAsync()
    {
        if (_tenantService.CompanyId.HasValue) return _tenantService.CompanyId.Value;
        if (!string.IsNullOrEmpty(_tenantService.UserId))
        {
            var user = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == _tenantService.UserId);
            return user?.CompanyId;
        }
        return null;
    }

    private async Task<bool> IsUserProjectManagerOrAboveAsync()
    {
        if (_tenantService.IsSuperAdmin || _tenantService.IsAdmin || _tenantService.IsProjectManager)
        {
            return true;
        }

        var userId = _tenantService.UserId;
        if (string.IsNullOrEmpty(userId))
        {
            return false;
        }

        var hasRole = await _context.UserRoles
            .AsNoTracking()
            .AnyAsync(ur => ur.UserId == userId && (
                ur.RoleId == "r-admin" ||
                ur.RoleId == "r-superadmin" ||
                ur.RoleId == "r-pm" ||
                ur.RoleId == "r-project-manager" ||
                _context.Roles.Any(r => r.Id == ur.RoleId && (
                    r.Name == "Administrator" ||
                    r.Name == "Admin" ||
                    r.Name == "SuperAdmin" ||
                    r.Name == "Project Manager" ||
                    r.Name == "ProjectManager" ||
                    r.Name == "PM"))));

        if (hasRole) return true;

        var dbUser = await _context.Users.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
        if (dbUser == null) return false;

        return dbUser.Id == "usr-superadmin" ||
               (dbUser.Email != null && (
                   dbUser.Email.Equals("admin@trackerkerja.local", StringComparison.OrdinalIgnoreCase) ||
                   dbUser.Email.Equals("admin@trackerkerja.com", StringComparison.OrdinalIgnoreCase))) ||
               dbUser.JobTitle.Contains("Admin", StringComparison.OrdinalIgnoreCase) ||
               dbUser.JobTitle.Contains("Project Manager", StringComparison.OrdinalIgnoreCase) ||
               dbUser.JobTitle.Equals("PM", StringComparison.OrdinalIgnoreCase);
    }

    private static InvoiceDto MapToInvoiceDto(
        Invoice inv,
        bool isReceivedFromOtherCompany = false,
        int? recipientCompanyId = null) => new InvoiceDto(
        inv.Id,
        inv.InvoiceNumber,
        inv.CompanyId,
        inv.Company?.Name,
        inv.ProjectId,
        inv.Project?.Name,
        inv.ClientName,
        inv.ClientEmail,
        inv.ClientAddress,
        inv.IssueDate,
        inv.DueDate,
        inv.Status,
        inv.TaxRatePercent,
        inv.DiscountAmount,
        inv.SubTotal,
        inv.TaxAmount,
        inv.TotalAmount,
        inv.Notes,
        inv.CreatedByUserId,
        inv.CreatedByUser?.FullName,
        inv.PaidAt,
        inv.CreatedAt,
        inv.Items.Select(item => new InvoiceItemDto(
            item.Id,
            item.Description,
            item.Quantity,
            item.UnitPrice,
            item.Amount
        )).ToList(),
        inv.ClientId,
        inv.PaymentMethod,
        inv.PaymentProofUrl,
        inv.PaymentNotes,
        inv.PaidAmount,
        inv.ShortfallAmount,
        isReceivedFromOtherCompany,
        recipientCompanyId
    );

    private async Task<int?> ResolveClientCompanyIdAsync(Invoice invoice)
    {
        if (invoice.ClientId.HasValue)
        {
            var client = await _context.Clients.IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Id == invoice.ClientId.Value);
            if (client?.SourceCompanyId.HasValue == true && client.SourceCompanyId.Value != invoice.CompanyId)
            {
                return client.SourceCompanyId.Value;
            }
        }

        var clientEmail = invoice.ClientEmail?.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(clientEmail))
        {
            var compByEmail = await _context.Companies.IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.Id != invoice.CompanyId &&
                    c.ContactEmail != null &&
                    c.ContactEmail.ToLower() == clientEmail);
            if (compByEmail != null) return compByEmail.Id;
        }

        var clientName = invoice.ClientName?.Trim().ToLowerInvariant();
        if (!string.IsNullOrWhiteSpace(clientName))
        {
            var compByName = await _context.Companies.IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(c =>
                    c.Id != invoice.CompanyId &&
                    c.Name.ToLower() == clientName);
            if (compByName != null) return compByName.Id;
        }

        return null;
    }

    private async Task<(HashSet<int> ClientIds, string? CompanyNameLower, string? CompanyEmailLower)> GetCompanyClientMatchContextAsync(int userCompanyId)
    {
        var comp = await _context.Companies.IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == userCompanyId);
        var clientIds = (await _context.Clients.IgnoreQueryFilters()
            .AsNoTracking()
            .Where(c => c.SourceCompanyId == userCompanyId)
            .Select(c => c.Id)
            .ToListAsync())
            .ToHashSet();

        return (
            clientIds,
            comp?.Name?.Trim().ToLowerInvariant(),
            comp?.ContactEmail?.Trim().ToLowerInvariant()
        );
    }

    private static bool IsInvoiceDirectedToCompany(
        Invoice inv,
        int userCompanyId,
        HashSet<int> clientIds,
        string? companyNameLower,
        string? companyEmailLower)
    {
        if (inv.CompanyId == userCompanyId) return false;
        if (inv.Status == InvoiceStatus.Draft || inv.Status == InvoiceStatus.Cancelled) return false;

        if (inv.ClientId.HasValue && clientIds.Contains(inv.ClientId.Value))
        {
            return true;
        }
        if (!string.IsNullOrWhiteSpace(companyEmailLower) &&
            !string.IsNullOrWhiteSpace(inv.ClientEmail) &&
            string.Equals(inv.ClientEmail.Trim(), companyEmailLower, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }
        if (!string.IsNullOrWhiteSpace(companyNameLower) &&
            !string.IsNullOrWhiteSpace(inv.ClientName) &&
            string.Equals(inv.ClientName.Trim(), companyNameLower, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return false;
    }

    private async Task<int> NotifyClientCompanyInvoiceSentAsync(Invoice invoice)
    {
        var recipientCompanyId = await ResolveClientCompanyIdAsync(invoice);
        if (!recipientCompanyId.HasValue || recipientCompanyId.Value == invoice.CompanyId)
        {
            return 0;
        }

        var senderCompany = await _context.Companies.IgnoreQueryFilters()
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == invoice.CompanyId);
        var senderName = senderCompany?.Name ?? "Perusahaan Pengirim";

        var recipientUsers = await _context.Users.IgnoreQueryFilters()
            .AsNoTracking()
            .Where(u => u.CompanyId == recipientCompanyId.Value && u.IsActive && u.IsApproved)
            .Select(u => u.Id)
            .ToListAsync();

        if (recipientUsers.Count == 0)
        {
            return 0;
        }

        var title = $"Invoice Baru dari {senderName}";
        var message = $"Anda menerima invoice {invoice.InvoiceNumber} dari {senderName} senilai Rp {invoice.TotalAmount:N0}. Jatuh tempo: {invoice.DueDate:dd MMM yyyy}.";
        var actionUrl = $"/invoices?viewInvoiceId={invoice.Id}";

        int notifiedCount = 0;
        foreach (var targetUserId in recipientUsers)
        {
            try
            {
                if (_notificationService != null)
                {
                    await _notificationService.SendNotificationAsync(
                        targetUserId,
                        recipientCompanyId.Value,
                        title,
                        message,
                        "Invoice",
                        actionUrl,
                        _tenantService.UserId);
                    notifiedCount++;
                }
                else
                {
                    _context.UserNotifications.Add(new UserNotification
                    {
                        UserId = targetUserId,
                        CompanyId = recipientCompanyId.Value,
                        Title = title,
                        Message = message,
                        Category = "Invoice",
                        ActionUrl = actionUrl,
                        IsRead = false,
                        CreatedAt = DateTimeOffset.UtcNow,
                        CreatedByUserId = _tenantService.UserId
                    });
                    notifiedCount++;
                }
            }
            catch
            {
                // Jangan gagalkan perubahan status invoice bila satu notifikasi gagal
            }
        }

        if (_notificationService == null && notifiedCount > 0)
        {
            await _context.SaveChangesAsync();
        }

        return notifiedCount;
    }

    private async Task RecalculateInvoicePaymentsAsync(Invoice invoice, decimal addedAmount = 0m, int? excludePaymentId = null)
    {
        var existingSum = await _context.InvoicePayments
            .AsNoTracking()
            .Where(p => p.InvoiceId == invoice.Id && (!excludePaymentId.HasValue || p.Id != excludePaymentId.Value))
            .SumAsync(p => p.Amount);

        var totalPaid = existingSum + addedAmount;
        invoice.PaidAmount = totalPaid;

        if (totalPaid <= 0m)
        {
            invoice.ShortfallAmount = 0m;
            if (invoice.Status == InvoiceStatus.Paid)
            {
                invoice.Status = InvoiceStatus.Sent;
                invoice.PaidAt = null;
            }
        }
        else if (totalPaid < invoice.TotalAmount)
        {
            invoice.ShortfallAmount = invoice.TotalAmount - totalPaid;
            if (invoice.Status == InvoiceStatus.Paid)
            {
                invoice.Status = InvoiceStatus.Sent;
            }
        }
        else
        {
            invoice.ShortfallAmount = 0m;
            invoice.Status = InvoiceStatus.Paid;
        }

        invoice.UpdatedAt = DateTimeOffset.UtcNow;
    }

    private ObjectResult AccessDeniedResult() =>
        StatusCode(403, new
        {
            success = false,
            message = "Akses ditolak. Halaman Invoice, Items, dan Payment hanya dapat diakses oleh role Project Manager ke atas."
        });

    [HttpGet]
    public async Task<IActionResult> GetInvoices(
        [FromQuery] int? companyId = null,
        [FromQuery] int? projectId = null,
        [FromQuery] InvoiceStatus? status = null,
        [FromQuery] string? search = null)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();
        var userCompanyId = await GetUserCompanyIdAsync();
        var query = _context.Invoices
            .IgnoreQueryFilters()
            .Include(inv => inv.Company)
            .Include(inv => inv.Project)
            .Include(inv => inv.CreatedByUser)
            .Include(inv => inv.Items)
            .AsNoTracking()
            .AsQueryable();

        if (projectId.HasValue)
        {
            query = query.Where(inv => inv.ProjectId == projectId.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(inv => inv.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(inv => inv.InvoiceNumber.ToLower().Contains(s) ||
                                       inv.ClientName.ToLower().Contains(s) ||
                                       (inv.ClientEmail != null && inv.ClientEmail.ToLower().Contains(s)));
        }

        var allMatching = await query
            .OrderByDescending(inv => inv.CreatedAt)
            .ToListAsync();

        List<InvoiceDto> dtos;
        if (_tenantService.IsSuperAdmin)
        {
            var filtered = companyId.HasValue
                ? allMatching.Where(inv => inv.CompanyId == companyId.Value).ToList()
                : allMatching;
            dtos = filtered.Select(inv => MapToInvoiceDto(inv, false, null)).ToList();
        }
        else if (userCompanyId.HasValue)
        {
            var (clientIds, compNameLower, compEmailLower) = await GetCompanyClientMatchContextAsync(userCompanyId.Value);
            dtos = allMatching
                .Where(inv => inv.CompanyId == userCompanyId.Value ||
                              IsInvoiceDirectedToCompany(inv, userCompanyId.Value, clientIds, compNameLower, compEmailLower))
                .Select(inv =>
                {
                    var isReceived = inv.CompanyId != userCompanyId.Value;
                    return MapToInvoiceDto(inv, isReceived, isReceived ? userCompanyId.Value : null);
                })
                .ToList();
        }
        else
        {
            dtos = allMatching.Select(inv => MapToInvoiceDto(inv, false, null)).ToList();
        }

        return Ok(new { success = true, data = dtos });
    }

    [HttpGet("client-options")]
    public async Task<IActionResult> GetClientOptions([FromQuery] int? companyId = null)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();

        var userCompanyId = await GetUserCompanyIdAsync();
        var isGlobalAdmin = _tenantService.IsSuperAdmin || _tenantService.IsAdmin;
        var effectiveCompanyId = isGlobalAdmin ? companyId : userCompanyId;

        var clientQuery = _context.Clients
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Include(c => c.Company)
            .Where(c => c.IsActive);

        if (effectiveCompanyId.HasValue)
        {
            clientQuery = clientQuery.Where(c => c.CompanyId == null || c.CompanyId == effectiveCompanyId.Value);
        }

        var masterClients = await clientQuery.OrderBy(c => c.Name).ToListAsync();
        var companies = await _context.Companies.AsNoTracking().OrderBy(c => c.Name).ToListAsync();

        var options = new List<InvoiceClientOptionDto>();

        foreach (var c in masterClients)
        {
            options.Add(new InvoiceClientOptionDto(
                Key: $"client:{c.Id}",
                Source: "client",
                ClientId: c.Id,
                SourceCompanyId: c.SourceCompanyId,
                Name: c.Name,
                Code: c.Code,
                Email: c.Email,
                Phone: c.Phone,
                ContactPerson: c.ContactPerson,
                Address: c.Address,
                TaxId: c.TaxId,
                OwnerCompanyId: c.CompanyId,
                OwnerCompanyName: c.Company?.Name
            ));
        }

        foreach (var comp in companies)
        {
            options.Add(new InvoiceClientOptionDto(
                Key: $"company:{comp.Id}",
                Source: "company",
                ClientId: null,
                SourceCompanyId: comp.Id,
                Name: comp.Name,
                Code: comp.Code,
                Email: comp.ContactEmail,
                Phone: null,
                ContactPerson: null,
                Address: comp.Address,
                TaxId: null,
                OwnerCompanyId: comp.Id,
                OwnerCompanyName: comp.Name
            ));
        }

        return Ok(new { success = true, data = options });
    }

    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary([FromQuery] int? companyId = null)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        var userCompanyId = await GetUserCompanyIdAsync();
        var query = _context.Invoices.AsNoTracking().AsQueryable();

        if (!_tenantService.IsSuperAdmin)
        {
            if (userCompanyId.HasValue)
            {
                query = query.Where(inv => inv.CompanyId == userCompanyId.Value);
            }
        }
        else if (companyId.HasValue)
        {
            query = query.Where(inv => inv.CompanyId == companyId.Value);
        }

        var invoices = await query.ToListAsync();
        var totalCount = invoices.Count;
        var totalAmount = invoices.Sum(i => i.TotalAmount);
        var paidAmount = invoices.Sum(i =>
            i.PaidAmount > 0m
                ? i.PaidAmount
                : (i.Status == InvoiceStatus.Paid ? i.TotalAmount : 0m));
        var shortfallAmount = invoices
            .Where(i => i.Status != InvoiceStatus.Cancelled && i.ShortfallAmount > 0m)
            .Sum(i => i.ShortfallAmount);
        var shortfallCount = invoices
            .Count(i => i.Status != InvoiceStatus.Cancelled && i.ShortfallAmount > 0m);
        var pendingAmount = invoices
            .Where(i => (i.Status == InvoiceStatus.Sent || i.Status == InvoiceStatus.Draft) && i.ShortfallAmount == 0m)
            .Sum(i => i.TotalAmount);
        var overdueAmount = invoices
            .Where(i => i.Status == InvoiceStatus.Overdue && i.ShortfallAmount == 0m)
            .Sum(i => i.TotalAmount);

        return Ok(new
        {
            success = true,
            data = new
            {
                totalCount,
                totalAmount,
                paidAmount,
                pendingAmount,
                shortfallAmount,
                shortfallCount,
                overdueAmount
            }
        });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetInvoiceById(int id)
    {
        var inv = await _context.Invoices
            .IgnoreQueryFilters()
            .Include(i => i.Company)
            .Include(i => i.Project)
            .Include(i => i.CreatedByUser)
            .Include(i => i.Items)
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == id);

        if (inv == null)
        {
            return NotFound(new { success = false, message = "Invoice tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        var isOwnerCompany = userCompanyId.HasValue && inv.CompanyId == userCompanyId.Value;
        var isReceivedByClientCompany = false;

        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && !isOwnerCompany)
        {
            var (clientIds, compNameLower, compEmailLower) = await GetCompanyClientMatchContextAsync(userCompanyId.Value);
            isReceivedByClientCompany = IsInvoiceDirectedToCompany(inv, userCompanyId.Value, clientIds, compNameLower, compEmailLower);
            if (!isReceivedByClientCompany)
            {
                return StatusCode(403, new { success = false, message = "Anda tidak berhak mengakses invoice ini." });
            }
        }
        else if (!_tenantService.IsSuperAdmin && isOwnerCompany && !await IsUserProjectManagerOrAboveAsync())
        {
            return AccessDeniedResult();
        }

        var dto = MapToInvoiceDto(
            inv,
            isReceivedFromOtherCompany: isReceivedByClientCompany,
            recipientCompanyId: isReceivedByClientCompany ? userCompanyId : null);

        return Ok(new { success = true, data = dto });
    }

    [HttpPost]
    public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceRequest request)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();

        var currentUserId = _tenantService.UserId;
        if (string.IsNullOrEmpty(currentUserId))
        {
            return Unauthorized(new { success = false, message = "Pengguna tidak terautentikasi." });
        }

        // Validasi keberadaan pengguna di database agar relasi FK aman
        string? validUserId = null;
        var userExists = await _context.Users.AnyAsync(u => u.Id == currentUserId);
        if (userExists)
        {
            validUserId = currentUserId;
        }
        else
        {
            var emailClaim = User?.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            if (!string.IsNullOrEmpty(emailClaim))
            {
                var userByEmail = await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == emailClaim);
                if (userByEmail != null)
                {
                    validUserId = userByEmail.Id;
                }
            }
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        int? targetCompanyId;
        if (!_tenantService.IsSuperAdmin)
        {
            if (!userCompanyId.HasValue)
            {
                return BadRequest(new { success = false, message = "Pengguna tidak terhubung dengan perusahaan manapun." });
            }
            if (request.CompanyId.HasValue && request.CompanyId.Value != userCompanyId.Value)
            {
                return StatusCode(403, new { success = false, message = "Anda tidak diizinkan membuat invoice untuk perusahaan lain." });
            }
            targetCompanyId = userCompanyId.Value;
        }
        else
        {
            targetCompanyId = request.CompanyId ?? userCompanyId;
        }

        if (!targetCompanyId.HasValue)
        {
            return BadRequest(new { success = false, message = "Perusahaan wajib ditentukan untuk membuat invoice." });
        }

        var company = await _context.Companies.FirstOrDefaultAsync(c => c.Id == targetCompanyId.Value);
        if (company == null)
        {
            return BadRequest(new { success = false, message = "Perusahaan tidak valid." });
        }
        if (!company.EnableInvoicing)
        {
            return StatusCode(403, new { success = false, message = "Modul Invoice Management dinonaktifkan untuk perusahaan ini. Hubungi Administrator untuk mengaktifkan modul." });
        }

        if (request.ProjectId.HasValue)
        {
            var project = await _context.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.ProjectId.Value);
            if (project == null || (project.CompanyId.HasValue && project.CompanyId.Value != targetCompanyId.Value))
            {
                return BadRequest(new { success = false, message = "Proyek tidak sesuai dengan perusahaan invoice." });
            }
        }

        // Generate Invoice Number if not provided
        var invoiceNumber = request.InvoiceNumber?.Trim();
        if (string.IsNullOrEmpty(invoiceNumber))
        {
            var count = await _context.Invoices.CountAsync(i => i.CompanyId == targetCompanyId.Value) + 1;
            invoiceNumber = $"INV-{DateTime.UtcNow.Year}-{count:D4}";
            while (await _context.Invoices.AnyAsync(i => i.CompanyId == targetCompanyId.Value && i.InvoiceNumber == invoiceNumber))
            {
                count++;
                invoiceNumber = $"INV-{DateTime.UtcNow.Year}-{count:D4}";
            }
        }

        // Calculate Items & Totals
        decimal subTotal = 0.00m;
        var invoiceItems = new List<InvoiceItem>();

        if (request.Items != null && request.Items.Count > 0)
        {
            foreach (var itemReq in request.Items)
            {
                var lineAmount = itemReq.Quantity * itemReq.UnitPrice;
                subTotal += lineAmount;
                invoiceItems.Add(new InvoiceItem
                {
                    Description = itemReq.Description.Trim(),
                    Quantity = itemReq.Quantity,
                    UnitPrice = itemReq.UnitPrice,
                    Amount = lineAmount
                });
            }
        }

        var taxRate = request.TaxRatePercent >= 0 ? request.TaxRatePercent : 11.00m;
        var taxAmount = Math.Round(subTotal * (taxRate / 100.00m), 2);
        var discount = request.DiscountAmount >= 0 ? request.DiscountAmount : 0.00m;
        var totalAmount = Math.Max(0, subTotal + taxAmount - discount);

        int? resolvedClientId = request.ClientId;
        var resolvedClientName = request.ClientName?.Trim() ?? string.Empty;
        var resolvedClientEmail = request.ClientEmail?.Trim();
        var resolvedClientAddress = request.ClientAddress?.Trim();

        if (request.ClientId.HasValue)
        {
            var clientEntity = await _context.Clients.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.ClientId.Value);
            if (clientEntity != null)
            {
                if (string.IsNullOrWhiteSpace(resolvedClientName)) resolvedClientName = clientEntity.Name;
                if (string.IsNullOrWhiteSpace(resolvedClientEmail)) resolvedClientEmail = clientEntity.Email;
                if (string.IsNullOrWhiteSpace(resolvedClientAddress)) resolvedClientAddress = clientEntity.Address;
            }
            else
            {
                resolvedClientId = null;
            }
        }
        else if (request.SourceCompanyClientId.HasValue)
        {
            var sourceComp = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.SourceCompanyClientId.Value);
            if (sourceComp != null)
            {
                if (string.IsNullOrWhiteSpace(resolvedClientName)) resolvedClientName = sourceComp.Name;
                if (string.IsNullOrWhiteSpace(resolvedClientEmail)) resolvedClientEmail = sourceComp.ContactEmail;
                if (string.IsNullOrWhiteSpace(resolvedClientAddress)) resolvedClientAddress = sourceComp.Address;

                var linkedClient = await _context.Clients.IgnoreQueryFilters().AsNoTracking()
                    .FirstOrDefaultAsync(c => c.SourceCompanyId == sourceComp.Id || c.Name.ToLower() == sourceComp.Name.ToLower());
                if (linkedClient != null)
                {
                    resolvedClientId = linkedClient.Id;
                }
            }
        }

        if (string.IsNullOrWhiteSpace(resolvedClientName))
        {
            return BadRequest(new { success = false, message = "Nama klien wajib diisi atau dipilih dari daftar klien/perusahaan." });
        }

        var invoice = new Invoice
        {
            InvoiceNumber = invoiceNumber,
            CompanyId = targetCompanyId.Value,
            ProjectId = request.ProjectId,
            ClientId = resolvedClientId,
            ClientName = resolvedClientName,
            ClientEmail = resolvedClientEmail,
            ClientAddress = resolvedClientAddress,
            IssueDate = request.IssueDate.ToUniversalTime(),
            DueDate = request.DueDate.ToUniversalTime(),
            Status = InvoiceStatus.Draft,
            TaxRatePercent = taxRate,
            DiscountAmount = discount,
            SubTotal = subTotal,
            TaxAmount = taxAmount,
            TotalAmount = totalAmount,
            Notes = request.Notes?.Trim(),
            CreatedByUserId = validUserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow,
            Items = invoiceItems
        };

        try
        {
            _context.Invoices.Add(invoice);
            await _context.SaveChangesAsync();

            // 1. Masukkan jadwal tanggal invoice secara langsung ke Event / Calendar untuk User Pembuat Invoice
            if (!string.IsNullOrEmpty(validUserId))
            {
                var creatorCalendarTask = new WorkTask
                {
                    Title = $"[Penagihan Invoice] {invoice.InvoiceNumber} - {invoice.ClientName}",
                    Description = $"Jadwal penagihan resmi invoice {invoice.InvoiceNumber} kepada {invoice.ClientName}. Total Tagihan: Rp {invoice.TotalAmount:N0}." +
                                  (string.IsNullOrWhiteSpace(invoice.Notes) ? "" : $" Catatan: {invoice.Notes}"),
                    Priority = TaskPriority.High,
                    Status = invoice.Status == InvoiceStatus.Paid ? Domain.Enums.TaskStatus.Done : Domain.Enums.TaskStatus.Todo,
                    Progress = invoice.Status == InvoiceStatus.Paid ? 100 : 0,
                    Milestone = "INVOICE",
                    Tags = $"INVOICE,INV_ID_{invoice.Id}",
                    ProjectId = invoice.ProjectId,
                    CompanyId = invoice.CompanyId,
                    CreatedByUserId = validUserId,
                    AssignedToUserId = validUserId,
                    StartDate = invoice.IssueDate,
                    DueDate = invoice.DueDate,
                    CreatedAt = invoice.CreatedAt,
                    UpdatedAt = DateTimeOffset.UtcNow
                };
                _context.Tasks.Add(creatorCalendarTask);

                // 2. Jika invoice terkait proyek, masukkan juga user penerima invoice ke dalam 1 proyek namun berbeda perusahaan
                if (invoice.ProjectId.HasValue)
                {
                    AppUser? recipientUser = null;
                    if (request.SourceCompanyClientId.HasValue)
                    {
                        recipientUser = await _context.Users.FirstOrDefaultAsync(u => u.CompanyId == request.SourceCompanyClientId.Value && u.IsApproved);
                    }
                    if (recipientUser == null && !string.IsNullOrEmpty(invoice.ClientEmail))
                    {
                        var cEmail = invoice.ClientEmail.Trim().ToLowerInvariant();
                        recipientUser = await _context.Users.FirstOrDefaultAsync(u => u.Email != null && u.Email.ToLower() == cEmail);
                    }

                    if (recipientUser != null && recipientUser.Id != validUserId)
                    {
                        var recipientTask = new WorkTask
                        {
                            Title = $"[Verifikasi Tagihan] {invoice.InvoiceNumber} - {company.Name}",
                            Description = $"Verifikasi tagihan resmi nomor {invoice.InvoiceNumber} dari {company.Name} senilai Rp {invoice.TotalAmount:N0}. Jatuh tempo pada {invoice.DueDate:dd/MM/yyyy}.",
                            Priority = TaskPriority.High,
                            Status = invoice.Status == InvoiceStatus.Paid ? Domain.Enums.TaskStatus.Done : Domain.Enums.TaskStatus.Todo,
                            Progress = invoice.Status == InvoiceStatus.Paid ? 100 : 0,
                            Milestone = "INVOICE",
                            Tags = $"INVOICE_CLIENT,INV_ID_{invoice.Id}",
                            ProjectId = invoice.ProjectId,
                            CompanyId = invoice.CompanyId,
                            CreatedByUserId = validUserId,
                            AssignedToUserId = recipientUser.Id,
                            StartDate = invoice.IssueDate,
                            DueDate = invoice.DueDate,
                            CreatedAt = invoice.CreatedAt,
                            UpdatedAt = DateTimeOffset.UtcNow
                        };
                        _context.Tasks.Add(recipientTask);
                    }
                }

                await _context.SaveChangesAsync();
            }

            var project = request.ProjectId.HasValue
                ? await _context.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.ProjectId.Value)
                : null;

            var dto = new InvoiceDto(
                invoice.Id,
                invoice.InvoiceNumber,
                invoice.CompanyId,
                company.Name,
                invoice.ProjectId,
                project?.Name,
                invoice.ClientName,
                invoice.ClientEmail,
                invoice.ClientAddress,
                invoice.IssueDate,
                invoice.DueDate,
                invoice.Status,
                invoice.TaxRatePercent,
                invoice.DiscountAmount,
                invoice.SubTotal,
                invoice.TaxAmount,
                invoice.TotalAmount,
                invoice.Notes,
                invoice.CreatedByUserId,
                null,
                invoice.PaidAt,
                invoice.CreatedAt,
                invoice.Items.Select(it => new InvoiceItemDto(it.Id, it.Description, it.Quantity, it.UnitPrice, it.Amount)).ToList(),
                invoice.ClientId,
                invoice.PaymentMethod,
                invoice.PaymentProofUrl,
                invoice.PaymentNotes
            );

            return Ok(new { success = true, message = "Invoice berhasil dibuat.", data = dto });
        }
        catch (Exception ex)
        {
            var innerMsg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new
            {
                success = false,
                message = $"Gagal menyimpan invoice ke basis data: {innerMsg}",
                detail = ex.ToString()
            });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> UpdateInvoice(int id, [FromBody] UpdateInvoiceRequest request)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        var invoice = await _context.Invoices.Include(i => i.Items).FirstOrDefaultAsync(i => i.Id == id);
        if (invoice == null)
        {
            return NotFound(new { success = false, message = "Invoice tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && invoice.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengubah invoice ini." });
        }

        if (!string.IsNullOrWhiteSpace(request.InvoiceNumber))
        {
            invoice.InvoiceNumber = request.InvoiceNumber.Trim();
        }

        var updatedClientName = request.ClientName?.Trim() ?? string.Empty;
        var updatedClientEmail = request.ClientEmail?.Trim();
        var updatedClientAddress = request.ClientAddress?.Trim();
        int? updatedClientId = request.ClientId ?? invoice.ClientId;

        if (request.ClientId.HasValue)
        {
            var clientEntity = await _context.Clients.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.ClientId.Value);
            if (clientEntity != null)
            {
                if (string.IsNullOrWhiteSpace(updatedClientName)) updatedClientName = clientEntity.Name;
                if (string.IsNullOrWhiteSpace(updatedClientEmail)) updatedClientEmail = clientEntity.Email;
                if (string.IsNullOrWhiteSpace(updatedClientAddress)) updatedClientAddress = clientEntity.Address;
                updatedClientId = clientEntity.Id;
            }
        }
        else if (request.SourceCompanyClientId.HasValue)
        {
            var sourceComp = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == request.SourceCompanyClientId.Value);
            if (sourceComp != null)
            {
                if (string.IsNullOrWhiteSpace(updatedClientName)) updatedClientName = sourceComp.Name;
                if (string.IsNullOrWhiteSpace(updatedClientEmail)) updatedClientEmail = sourceComp.ContactEmail;
                if (string.IsNullOrWhiteSpace(updatedClientAddress)) updatedClientAddress = sourceComp.Address;
            }
        }

        var previousStatus = invoice.Status;
        invoice.ProjectId = request.ProjectId;
        invoice.ClientId = updatedClientId;
        invoice.ClientName = !string.IsNullOrWhiteSpace(updatedClientName) ? updatedClientName : invoice.ClientName;
        invoice.ClientEmail = updatedClientEmail;
        invoice.ClientAddress = updatedClientAddress;
        invoice.IssueDate = request.IssueDate.ToUniversalTime();
        invoice.DueDate = request.DueDate.ToUniversalTime();
        invoice.Status = request.Status;
        invoice.Notes = request.Notes?.Trim();

        if (request.Status == InvoiceStatus.Paid && invoice.PaidAt == null)
        {
            invoice.PaidAt = DateTimeOffset.UtcNow;
        }

        // Replace Items
        _context.InvoiceItems.RemoveRange(invoice.Items);

        decimal subTotal = 0.00m;
        var newItems = new List<InvoiceItem>();
        if (request.Items != null && request.Items.Count > 0)
        {
            foreach (var itemReq in request.Items)
            {
                var lineAmount = itemReq.Quantity * itemReq.UnitPrice;
                subTotal += lineAmount;
                newItems.Add(new InvoiceItem
                {
                    InvoiceId = invoice.Id,
                    Description = itemReq.Description.Trim(),
                    Quantity = itemReq.Quantity,
                    UnitPrice = itemReq.UnitPrice,
                    Amount = lineAmount
                });
            }
        }

        invoice.Items = newItems;
        invoice.SubTotal = subTotal;
        invoice.TaxRatePercent = request.TaxRatePercent >= 0 ? request.TaxRatePercent : 11.00m;
        invoice.TaxAmount = Math.Round(subTotal * (invoice.TaxRatePercent / 100.00m), 2);
        invoice.DiscountAmount = request.DiscountAmount >= 0 ? request.DiscountAmount : 0.00m;
        invoice.TotalAmount = Math.Max(0, subTotal + invoice.TaxAmount - invoice.DiscountAmount);
        invoice.UpdatedAt = DateTimeOffset.UtcNow;

        var relatedTasks = await _context.Tasks.Where(t => t.Tags != null && t.Tags.Contains($"INV_ID_{invoice.Id}")).ToListAsync();
        foreach (var t in relatedTasks)
        {
            t.StartDate = invoice.IssueDate;
            t.DueDate = invoice.DueDate;
            t.ProjectId = invoice.ProjectId;
            t.UpdatedAt = DateTimeOffset.UtcNow;
        }

        try
        {
            await _context.SaveChangesAsync();

            int clientNotifiedCount = 0;
            if (previousStatus != InvoiceStatus.Sent && request.Status == InvoiceStatus.Sent)
            {
                clientNotifiedCount = await NotifyClientCompanyInvoiceSentAsync(invoice);
            }

            var comp = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == invoice.CompanyId);
            var proj = invoice.ProjectId.HasValue
                ? await _context.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == invoice.ProjectId.Value)
                : null;

            var dto = new InvoiceDto(
                invoice.Id,
                invoice.InvoiceNumber,
                invoice.CompanyId,
                comp?.Name,
                invoice.ProjectId,
                proj?.Name,
                invoice.ClientName,
                invoice.ClientEmail,
                invoice.ClientAddress,
                invoice.IssueDate,
                invoice.DueDate,
                invoice.Status,
                invoice.TaxRatePercent,
                invoice.DiscountAmount,
                invoice.SubTotal,
                invoice.TaxAmount,
                invoice.TotalAmount,
                invoice.Notes,
                invoice.CreatedByUserId,
                null,
                invoice.PaidAt,
                invoice.CreatedAt,
                invoice.Items.Select(it => new InvoiceItemDto(it.Id, it.Description, it.Quantity, it.UnitPrice, it.Amount)).ToList(),
                invoice.ClientId,
                invoice.PaymentMethod,
                invoice.PaymentProofUrl,
                invoice.PaymentNotes
            );

            return Ok(new { success = true, message = "Invoice berhasil diperbarui.", data = dto });
        }
        catch (Exception ex)
        {
            var innerMsg = ex.InnerException?.Message ?? ex.Message;
            return StatusCode(500, new
            {
                success = false,
                message = $"Gagal memperbarui invoice: {innerMsg}",
                detail = ex.ToString()
            });
        }
    }

    [HttpPatch("{id:int}/status")]
    public async Task<IActionResult> UpdateInvoiceStatus(int id, [FromBody] UpdateInvoiceStatusRequest request)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.Id == id);
        if (invoice == null)
        {
            return NotFound(new { success = false, message = "Invoice tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && invoice.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengubah status invoice ini." });
        }

        var previousStatus = invoice.Status;
        invoice.Status = request.Status;
        if (request.Status == InvoiceStatus.Paid)
        {
            invoice.PaidAt = DateTimeOffset.UtcNow;
        }
        else if (request.Status != InvoiceStatus.Paid)
        {
            invoice.PaidAt = null;
        }

        invoice.UpdatedAt = DateTimeOffset.UtcNow;

        var relatedTasks = await _context.Tasks.Where(t => t.Tags != null && t.Tags.Contains($"INV_ID_{invoice.Id}")).ToListAsync();
        foreach (var t in relatedTasks)
        {
            if (request.Status == InvoiceStatus.Paid)
            {
                t.Status = Domain.Enums.TaskStatus.Done;
                t.Progress = 100;
            }
            else if (request.Status == InvoiceStatus.Cancelled)
            {
                t.Status = Domain.Enums.TaskStatus.Overdue;
            }
            else
            {
                t.Status = Domain.Enums.TaskStatus.Todo;
                if (t.Progress == 100) t.Progress = 0;
            }
            t.UpdatedAt = DateTimeOffset.UtcNow;
        }

        await _context.SaveChangesAsync();

        int clientNotifiedCount = 0;
        if (previousStatus != InvoiceStatus.Sent && request.Status == InvoiceStatus.Sent)
        {
            clientNotifiedCount = await NotifyClientCompanyInvoiceSentAsync(invoice);
        }

        var statusMsg = clientNotifiedCount > 0
            ? $"Status invoice berhasil diperbarui ke Terkirim. Notifikasi telah dikirim ke {clientNotifiedCount} pengguna perusahaan client."
            : "Status invoice berhasil diperbarui.";

        return Ok(new { success = true, message = statusMsg, notifiedUsersCount = clientNotifiedCount, data = invoice });
    }

    [HttpPost("{id:int}/payment")]
    public async Task<IActionResult> RecordPayment(
        int id,
        [FromForm] RecordInvoicePaymentRequest request,
        IFormFile? paymentProof = null)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();

        var invoice = await _context.Invoices
            .Include(i => i.Company)
            .Include(i => i.Project)
            .Include(i => i.CreatedByUser)
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice == null)
        {
            return NotFound(new { success = false, message = "Invoice tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && invoice.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mencatat pembayaran untuk invoice ini." });
        }

        // Handle file upload for payment proof if provided
        if (paymentProof != null && paymentProof.Length > 0)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".pdf" };
            var ext = Path.GetExtension(paymentProof.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
            {
                return BadRequest(new { success = false, message = "Format berkas bukti pembayaran tidak didukung. Harap unggah berkas gambar (JPG, PNG, WEBP) atau PDF." });
            }

            // Max 10MB
            if (paymentProof.Length > 10 * 1024 * 1024)
            {
                return BadRequest(new { success = false, message = "Ukuran berkas bukti pembayaran melebihi batas maksimal 10 MB." });
            }

            var contentRoot = _environment?.ContentRootPath ?? Directory.GetCurrentDirectory();
            var uploadDir = Path.Combine(contentRoot, "uploads", "invoices", "payments");
            if (!Directory.Exists(uploadDir))
            {
                Directory.CreateDirectory(uploadDir);
            }

            var uniqueFileName = $"pay_{invoice.Id}_{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}{ext}";
            var physicalPath = Path.Combine(uploadDir, uniqueFileName);

            using (var stream = new FileStream(physicalPath, FileMode.Create))
            {
                await paymentProof.CopyToAsync(stream);
            }

            invoice.PaymentProofUrl = $"/uploads/invoices/payments/{uniqueFileName}";
        }

        // Validate payment amount (allow partial payment / shortfall)
        decimal paymentAmount;
        if (request.Amount.HasValue)
        {
            if (request.Amount.Value <= 0m)
            {
                return BadRequest(new { success = false, message = "Nominal pembayaran harus lebih besar dari 0." });
            }
            paymentAmount = request.Amount.Value;
        }
        else
        {
            var remaining = invoice.TotalAmount - invoice.PaidAmount;
            paymentAmount = remaining > 0m ? remaining : invoice.TotalAmount;
        }

        // Set payment details
        var paymentDate = request.PaymentDate ?? DateTimeOffset.UtcNow;
        invoice.PaidAt = paymentDate;

        var method = (request.PaymentMethod ?? "CASH").Trim().ToUpperInvariant();
        if (method != "CASH" && method != "BANK TRANSFER" && method != "CREDIT" && method != "OTHERS")
        {
            method = "CASH";
        }
        invoice.PaymentMethod = method;

        if (!string.IsNullOrWhiteSpace(request.PaymentNotes))
        {
            invoice.PaymentNotes = request.PaymentNotes.Trim();
        }

        await RecalculateInvoicePaymentsAsync(invoice, addedAmount: paymentAmount);

        if (invoice.ShortfallAmount == 0m)
        {
            var relatedPaymentTasks = await _context.Tasks.Where(t => t.Tags != null && t.Tags.Contains($"INV_ID_{invoice.Id}")).ToListAsync();
            foreach (var t in relatedPaymentTasks)
            {
                t.Status = Domain.Enums.TaskStatus.Done;
                t.Progress = 100;
                t.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }

        var paymentRecord = new InvoicePayment
        {
            InvoiceId = invoice.Id,
            ClientId = invoice.ClientId,
            ClientName = invoice.ClientName,
            CompanyId = invoice.CompanyId,
            PaymentDate = paymentDate,
            PaymentMethod = method,
            Amount = paymentAmount,
            Notes = invoice.PaymentNotes,
            PaymentProofUrl = invoice.PaymentProofUrl,
            CreatedByUserId = _tenantService.UserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        _context.InvoicePayments.Add(paymentRecord);

        await _context.SaveChangesAsync();

        var dto = MapToInvoiceDto(invoice);

        string message = invoice.ShortfallAmount > 0m
            ? $"Pembayaran sebesar Rp {paymentAmount:N0} untuk invoice {invoice.InvoiceNumber} berhasil dicatat dengan selisih kurang bayar Rp {invoice.ShortfallAmount:N0}."
            : $"Pembayaran invoice {invoice.InvoiceNumber} berhasil dicatat dan status telah diperbarui menjadi Lunas.";

        return Ok(new
        {
            success = true,
            message,
            data = dto
        });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> DeleteInvoice(int id)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        var invoice = await _context.Invoices.Include(i => i.Items).FirstOrDefaultAsync(i => i.Id == id);
        if (invoice == null)
        {
            return NotFound(new { success = false, message = "Invoice tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && invoice.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak menghapus invoice ini." });
        }

        _context.Invoices.Remove(invoice);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Invoice berhasil dihapus." });
    }

    // ==========================================
    // MASTER INVOICE ITEMS & SERVICES CATALOG
    // ==========================================

    [HttpGet("items")]
    public async Task<IActionResult> GetInvoiceItems(
        [FromQuery] string? search = null,
        [FromQuery] string? category = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int? companyId = null)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();

        var userCompanyId = await GetUserCompanyIdAsync();
        var isGlobalAdmin = _tenantService.IsSuperAdmin || _tenantService.IsAdmin;
        var effectiveCompanyId = isGlobalAdmin ? companyId : userCompanyId;

        var query = _context.MasterInvoiceItems
            .IgnoreQueryFilters()
            .Include(i => i.Company)
            .AsNoTracking()
            .AsQueryable();

        if (effectiveCompanyId.HasValue)
        {
            query = query.Where(i => i.CompanyId == effectiveCompanyId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(i => i.Code.ToLower().Contains(s) || i.Name.ToLower().Contains(s) || (i.Description != null && i.Description.ToLower().Contains(s)));
        }

        if (!string.IsNullOrWhiteSpace(category) && category != "all")
        {
            query = query.Where(i => i.Category.ToLower() == category.Trim().ToLower());
        }

        if (isActive.HasValue)
        {
            query = query.Where(i => i.IsActive == isActive.Value);
        }

        var items = await query
            .OrderBy(i => i.Category)
            .ThenBy(i => i.Name)
            .Select(i => new MasterInvoiceItemDto(
                i.Id,
                i.CompanyId,
                i.Company != null ? i.Company.Name : null,
                i.Code,
                i.Name,
                i.Description,
                i.Category,
                i.Unit,
                i.UnitPrice,
                i.IsActive,
                i.CreatedAt,
                i.UpdatedAt
            ))
            .ToListAsync();

        return Ok(new { success = true, data = items });
    }

    [HttpGet("items/{id:int}")]
    public async Task<IActionResult> GetInvoiceItemById(int id)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();

        var item = await _context.MasterInvoiceItems
            .IgnoreQueryFilters()
            .Include(i => i.Company)
            .AsNoTracking()
            .FirstOrDefaultAsync(i => i.Id == id);

        if (item == null)
        {
            return NotFound(new { success = false, message = "Item jasa / produk tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        var isGlobalAdmin = _tenantService.IsSuperAdmin || _tenantService.IsAdmin;
        if (!isGlobalAdmin && userCompanyId.HasValue && item.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengakses item perusahaan lain." });
        }

        var dto = new MasterInvoiceItemDto(
            item.Id,
            item.CompanyId,
            item.Company?.Name,
            item.Code,
            item.Name,
            item.Description,
            item.Category,
            item.Unit,
            item.UnitPrice,
            item.IsActive,
            item.CreatedAt,
            item.UpdatedAt
        );

        return Ok(new { success = true, data = dto });
    }

    [HttpPost("items")]
    public async Task<IActionResult> CreateInvoiceItem([FromBody] CreateMasterInvoiceItemRequest request)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { success = false, message = "Nama item jasa / produk wajib diisi." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        var isGlobalAdmin = _tenantService.IsSuperAdmin || _tenantService.IsAdmin;
        var targetCompanyId = !isGlobalAdmin ? userCompanyId : (request.CompanyId ?? userCompanyId);

        if (!targetCompanyId.HasValue)
        {
            targetCompanyId = await _context.Companies.IgnoreQueryFilters().AsNoTracking()
                .OrderBy(c => c.Id)
                .Select(c => (int?)c.Id)
                .FirstOrDefaultAsync();
        }

        if (!targetCompanyId.HasValue)
        {
            return BadRequest(new { success = false, message = "Perusahaan pemilik item wajib ditentukan." });
        }

        var cleanCode = (request.Code ?? string.Empty).Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(cleanCode))
        {
            cleanCode = $"ITM-{DateTime.UtcNow:yyMMddHHmmss}";
        }

        var codeExists = await _context.MasterInvoiceItems
            .IgnoreQueryFilters()
            .AnyAsync(i => i.CompanyId == targetCompanyId.Value && i.Code == cleanCode);

        if (codeExists)
        {
            return BadRequest(new { success = false, message = $"Kode item '{cleanCode}' sudah digunakan di perusahaan ini." });
        }

        var item = new MasterInvoiceItem
        {
            CompanyId = targetCompanyId.Value,
            Code = cleanCode,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            Category = string.IsNullOrWhiteSpace(request.Category) ? "Jasa" : request.Category.Trim(),
            Unit = string.IsNullOrWhiteSpace(request.Unit) ? "Jam" : request.Unit.Trim(),
            UnitPrice = request.UnitPrice >= 0 ? request.UnitPrice : 0,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _context.MasterInvoiceItems.Add(item);
        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            if (_context.Database.IsRelational() &&
                (_context.Database.ProviderName ?? string.Empty).Contains("Npgsql", StringComparison.OrdinalIgnoreCase))
            {
                await _context.Database.ExecuteSqlRawAsync(
                    "SELECT setval(pg_get_serial_sequence('master_invoice_items', 'id'), COALESCE((SELECT MAX(id) FROM master_invoice_items), 1), (SELECT COUNT(*) > 0 FROM master_invoice_items));");
                await _context.SaveChangesAsync();
            }
            else
            {
                throw;
            }
        }

        var company = await _context.Companies.IgnoreQueryFilters().AsNoTracking().FirstOrDefaultAsync(c => c.Id == item.CompanyId);

        var dto = new MasterInvoiceItemDto(
            item.Id,
            item.CompanyId,
            company?.Name,
            item.Code,
            item.Name,
            item.Description,
            item.Category,
            item.Unit,
            item.UnitPrice,
            item.IsActive,
            item.CreatedAt,
            item.UpdatedAt
        );

        return CreatedAtAction(nameof(GetInvoiceItemById), new { id = item.Id }, new { success = true, data = dto, message = "Item jasa / produk berhasil ditambahkan." });
    }

    [HttpPut("items/{id:int}")]
    public async Task<IActionResult> UpdateInvoiceItem(int id, [FromBody] UpdateMasterInvoiceItemRequest request)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();

        var item = await _context.MasterInvoiceItems.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.Id == id);
        if (item == null)
        {
            return NotFound(new { success = false, message = "Item jasa / produk tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        var isGlobalAdmin = _tenantService.IsSuperAdmin || _tenantService.IsAdmin;
        if (!isGlobalAdmin && userCompanyId.HasValue && item.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mengubah item perusahaan lain." });
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { success = false, message = "Nama item jasa / produk wajib diisi." });
        }

        var cleanCode = (request.Code ?? item.Code).Trim().ToUpperInvariant();
        var codeExists = await _context.MasterInvoiceItems
            .IgnoreQueryFilters()
            .AnyAsync(i => i.Id != id && i.CompanyId == item.CompanyId && i.Code == cleanCode);

        if (codeExists)
        {
            return BadRequest(new { success = false, message = $"Kode item '{cleanCode}' sudah digunakan oleh item lain." });
        }

        item.Code = cleanCode;
        item.Name = request.Name.Trim();
        item.Description = request.Description?.Trim();
        item.Category = string.IsNullOrWhiteSpace(request.Category) ? item.Category : request.Category.Trim();
        item.Unit = string.IsNullOrWhiteSpace(request.Unit) ? item.Unit : request.Unit.Trim();
        item.UnitPrice = request.UnitPrice >= 0 ? request.UnitPrice : item.UnitPrice;
        item.IsActive = request.IsActive;
        item.UpdatedAt = DateTimeOffset.UtcNow;

        await _context.SaveChangesAsync();

        var company = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == item.CompanyId);

        var dto = new MasterInvoiceItemDto(
            item.Id,
            item.CompanyId,
            company?.Name,
            item.Code,
            item.Name,
            item.Description,
            item.Category,
            item.Unit,
            item.UnitPrice,
            item.IsActive,
            item.CreatedAt,
            item.UpdatedAt
        );

        return Ok(new { success = true, data = dto, message = "Item jasa / produk berhasil diperbarui." });
    }

    [HttpDelete("items/{id:int}")]
    public async Task<IActionResult> DeleteInvoiceItem(int id)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();

        var item = await _context.MasterInvoiceItems.IgnoreQueryFilters().FirstOrDefaultAsync(i => i.Id == id);
        if (item == null)
        {
            return NotFound(new { success = false, message = "Item jasa / produk tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        var isGlobalAdmin = _tenantService.IsSuperAdmin || _tenantService.IsAdmin;
        if (!isGlobalAdmin && userCompanyId.HasValue && item.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak menghapus item perusahaan lain." });
        }

        _context.MasterInvoiceItems.Remove(item);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Item jasa / produk berhasil dihapus." });
    }

    [HttpGet("item-options")]
    public async Task<IActionResult> GetItemOptions([FromQuery] int? companyId = null)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();

        var userCompanyId = await GetUserCompanyIdAsync();
        var isGlobalAdmin = _tenantService.IsSuperAdmin || _tenantService.IsAdmin;
        var effectiveCompanyId = isGlobalAdmin ? companyId : userCompanyId;

        var query = _context.MasterInvoiceItems
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(i => i.IsActive);

        if (effectiveCompanyId.HasValue)
        {
            query = query.Where(i => i.CompanyId == effectiveCompanyId.Value);
        }

        var items = await query
            .OrderBy(i => i.Category)
            .ThenBy(i => i.Name)
            .Select(i => new
            {
                i.Id,
                i.Code,
                i.Name,
                i.Description,
                i.Category,
                i.Unit,
                i.UnitPrice
            })
            .ToListAsync();

        return Ok(new { success = true, data = items });
    }

    [HttpGet("payments")]
    public async Task<IActionResult> GetPayments(
        [FromQuery] int? companyId = null,
        [FromQuery] int? clientId = null,
        [FromQuery] int? invoiceId = null,
        [FromQuery] string? paymentMethod = null,
        [FromQuery] string? search = null)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();
        var userCompanyId = await GetUserCompanyIdAsync();

        var query = _context.InvoicePayments
            .Include(p => p.Company)
            .Include(p => p.Invoice)
            .Include(p => p.Client)
            .Include(p => p.CreatedByUser)
            .AsNoTracking()
            .AsQueryable();

        if (!_tenantService.IsSuperAdmin)
        {
            if (userCompanyId.HasValue)
            {
                query = query.Where(p => p.CompanyId == userCompanyId.Value);
            }
        }
        else if (companyId.HasValue)
        {
            query = query.Where(p => p.CompanyId == companyId.Value);
        }

        if (clientId.HasValue)
        {
            query = query.Where(p => p.ClientId == clientId.Value);
        }

        if (invoiceId.HasValue)
        {
            query = query.Where(p => p.InvoiceId == invoiceId.Value);
        }

        if (!string.IsNullOrWhiteSpace(paymentMethod) && paymentMethod != "all")
        {
            var pm = paymentMethod.Trim().ToUpperInvariant();
            query = query.Where(p => p.PaymentMethod == pm);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim().ToLower();
            query = query.Where(p => p.ClientName.ToLower().Contains(s) ||
                                     (p.Invoice != null && p.Invoice.InvoiceNumber.ToLower().Contains(s)) ||
                                     (p.Notes != null && p.Notes.ToLower().Contains(s)));
        }

        var list = await query
            .OrderByDescending(p => p.PaymentDate)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();

        var dtos = list.Select(p => new PaymentRecordDto(
            p.Id,
            p.InvoiceId,
            p.Invoice?.InvoiceNumber,
            p.ClientId,
            p.ClientName,
            p.CompanyId,
            p.Company?.Name,
            p.PaymentDate,
            p.PaymentMethod,
            p.Amount,
            p.Notes,
            p.PaymentProofUrl,
            p.CreatedByUserId,
            p.CreatedByUser?.FullName,
            p.CreatedAt
        )).ToList();

        var summary = new PaymentSummaryDto(
            TotalAmount: dtos.Sum(x => x.Amount),
            TotalTransactions: dtos.Count,
            TotalCash: dtos.Where(x => x.PaymentMethod == "CASH").Sum(x => x.Amount),
            TotalBankTransfer: dtos.Where(x => x.PaymentMethod == "BANK TRANSFER").Sum(x => x.Amount),
            TotalCredit: dtos.Where(x => x.PaymentMethod == "CREDIT").Sum(x => x.Amount),
            TotalOthers: dtos.Where(x => x.PaymentMethod == "OTHERS").Sum(x => x.Amount)
        );

        return Ok(new
        {
            success = true,
            data = dtos,
            summary
        });
    }

    [HttpPost("payments")]
    public async Task<IActionResult> CreatePayment(
        [FromForm] CreateInvoicePaymentRecordRequest request,
        IFormFile? paymentProof = null)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();

        if (string.IsNullOrWhiteSpace(request.ClientName))
        {
            return BadRequest(new { success = false, message = "Nama Client wajib diisi." });
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { success = false, message = "Nominal pembayaran harus lebih besar dari 0." });
        }

        var method = (request.PaymentMethod ?? "CASH").Trim().ToUpperInvariant();
        if (method != "CASH" && method != "BANK TRANSFER" && method != "CREDIT" && method != "OTHERS")
        {
            method = "CASH";
        }

        // Validate notes max length 1500
        string? notes = request.Notes?.Trim();
        if (notes != null && notes.Length > 1500)
        {
            notes = notes.Substring(0, 1500);
        }

        var paymentDate = request.PaymentDate ?? DateTimeOffset.UtcNow;

        var userCompanyId = await GetUserCompanyIdAsync();
        int targetCompanyId = request.CompanyId ?? userCompanyId ?? 1;

        Invoice? invoice = null;
        if (request.InvoiceId.HasValue)
        {
            invoice = await _context.Invoices
                .Include(i => i.Company)
                .Include(i => i.Items)
                .FirstOrDefaultAsync(i => i.Id == request.InvoiceId.Value);

            if (invoice != null)
            {
                targetCompanyId = invoice.CompanyId;
                if (request.ClientId == null && invoice.ClientId.HasValue)
                {
                    request.ClientId = invoice.ClientId;
                }
            }
        }
        else if (request.ClientId.HasValue)
        {
            // Auto match open invoice for this client if exists
            invoice = await _context.Invoices
                .Include(i => i.Company)
                .Include(i => i.Items)
                .Where(i => i.ClientId == request.ClientId.Value && i.Status != InvoiceStatus.Paid && i.Status != InvoiceStatus.Cancelled)
                .OrderBy(i => i.IssueDate)
                .FirstOrDefaultAsync();

            if (invoice != null)
            {
                request.InvoiceId = invoice.Id;
                targetCompanyId = invoice.CompanyId;
            }
        }

        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && targetCompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak mencatat pembayaran untuk perusahaan ini." });
        }

        string? proofUrl = null;
        if (paymentProof != null && paymentProof.Length > 0)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp", ".gif", ".pdf" };
            var ext = Path.GetExtension(paymentProof.FileName).ToLowerInvariant();
            if (!allowedExtensions.Contains(ext))
            {
                return BadRequest(new { success = false, message = "Format berkas bukti pembayaran tidak didukung (gunakan JPG, PNG, WEBP, atau PDF)." });
            }

            if (paymentProof.Length > 10 * 1024 * 1024)
            {
                return BadRequest(new { success = false, message = "Ukuran berkas melebihi batas maksimal 10 MB." });
            }

            var contentRoot = _environment?.ContentRootPath ?? Directory.GetCurrentDirectory();
            var uploadDir = Path.Combine(contentRoot, "uploads", "invoices", "payments");
            if (!Directory.Exists(uploadDir)) Directory.CreateDirectory(uploadDir);

            var uniqueFileName = $"pay_{DateTime.UtcNow:yyyyMMddHHmmss}_{Guid.NewGuid():N}{ext}";
            var physicalPath = Path.Combine(uploadDir, uniqueFileName);

            using (var stream = new FileStream(physicalPath, FileMode.Create))
            {
                await paymentProof.CopyToAsync(stream);
            }

            proofUrl = $"/uploads/invoices/payments/{uniqueFileName}";
        }

        // If invoice is associated, update invoice payment totals & shortfall
        if (invoice != null)
        {
            invoice.PaidAt = paymentDate;
            invoice.PaymentMethod = method;
            if (!string.IsNullOrEmpty(notes))
            {
                invoice.PaymentNotes = notes;
            }
            if (!string.IsNullOrEmpty(proofUrl))
            {
                invoice.PaymentProofUrl = proofUrl;
            }

            await RecalculateInvoicePaymentsAsync(invoice, addedAmount: request.Amount);

            if (invoice.ShortfallAmount == 0m)
            {
                var relatedPaymentTasks = await _context.Tasks.Where(t => t.Tags != null && t.Tags.Contains($"INV_ID_{invoice.Id}")).ToListAsync();
                foreach (var t in relatedPaymentTasks)
                {
                    t.Status = Domain.Enums.TaskStatus.Done;
                    t.Progress = 100;
                    t.UpdatedAt = DateTimeOffset.UtcNow;
                }
            }
        }

        var payment = new InvoicePayment
        {
            InvoiceId = invoice?.Id ?? request.InvoiceId,
            ClientId = request.ClientId,
            ClientName = request.ClientName.Trim(),
            CompanyId = targetCompanyId,
            PaymentDate = paymentDate,
            PaymentMethod = method,
            Amount = request.Amount,
            Notes = notes,
            PaymentProofUrl = proofUrl,
            CreatedByUserId = _tenantService.UserId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        _context.InvoicePayments.Add(payment);
        await _context.SaveChangesAsync();

        var company = await _context.Companies.AsNoTracking().FirstOrDefaultAsync(c => c.Id == targetCompanyId);
        var user = !string.IsNullOrEmpty(_tenantService.UserId)
            ? await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == _tenantService.UserId)
            : null;

        var dto = new PaymentRecordDto(
            payment.Id,
            payment.InvoiceId,
            invoice?.InvoiceNumber,
            payment.ClientId,
            payment.ClientName,
            payment.CompanyId,
            company?.Name,
            payment.PaymentDate,
            payment.PaymentMethod,
            payment.Amount,
            payment.Notes,
            payment.PaymentProofUrl,
            payment.CreatedByUserId,
            user?.FullName,
            payment.CreatedAt
        );

        string msg = invoice != null
            ? (invoice.ShortfallAmount > 0m
                ? $"Pembayaran sebesar Rp {payment.Amount:N0} untuk {payment.ClientName} berhasil dicatat dengan selisih kurang bayar Rp {invoice.ShortfallAmount:N0} pada Invoice {invoice.InvoiceNumber}."
                : $"Pembayaran sebesar Rp {payment.Amount:N0} untuk {payment.ClientName} berhasil dicatat dan Invoice {invoice.InvoiceNumber} telah LUNAS.")
            : $"Pembayaran sebesar Rp {payment.Amount:N0} untuk {payment.ClientName} berhasil dicatat.";

        return Ok(new
        {
            success = true,
            message = msg,
            data = dto
        });
    }

    [HttpDelete("payments/{id:int}")]
    public async Task<IActionResult> DeletePayment(int id)
    {
        if (!await IsUserProjectManagerOrAboveAsync()) return AccessDeniedResult();
        await EnsureInvoiceTablesAsync();

        var payment = await _context.InvoicePayments
            .Include(p => p.Invoice)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (payment == null)
        {
            return NotFound(new { success = false, message = "Data pembayaran tidak ditemukan." });
        }

        var userCompanyId = await GetUserCompanyIdAsync();
        if (!_tenantService.IsSuperAdmin && userCompanyId.HasValue && payment.CompanyId != userCompanyId.Value)
        {
            return StatusCode(403, new { success = false, message = "Anda tidak berhak menghapus data pembayaran ini." });
        }

        // Recalculate invoice payment totals & shortfall after deleting payment
        if (payment.InvoiceId.HasValue && payment.Invoice != null)
        {
            await RecalculateInvoicePaymentsAsync(payment.Invoice, excludePaymentId: id);
            if (payment.Invoice.PaidAmount <= 0m)
            {
                payment.Invoice.Status = InvoiceStatus.Sent;
                payment.Invoice.PaidAt = null;
                payment.Invoice.PaymentMethod = null;
                payment.Invoice.PaymentNotes = null;
            }
        }

        _context.InvoicePayments.Remove(payment);
        await _context.SaveChangesAsync();

        return Ok(new { success = true, message = "Data pembayaran berhasil dihapus." });
    }
}

