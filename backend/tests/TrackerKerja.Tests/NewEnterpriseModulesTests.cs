using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using System.Text;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Infrastructure.Persistence;
using TrackerKerja.WebApi.Controllers;
using Xunit;

namespace TrackerKerja.Tests;

public class NewEnterpriseModulesTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly FakeTenantService _adminTenantService;
    private readonly FakeTenantService _pmTenantService;
    private readonly FakeTenantService _staffTenantService;
    private readonly FakeWebHostEnvironment _env;
    private readonly string _testTempDir;

    public NewEnterpriseModulesTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _adminTenantService = new FakeTenantService(1, "WCH", "usr-admin", true, false);
        _pmTenantService = new FakeTenantService(1, "WCH", "usr-pm", false, true);
        _staffTenantService = new FakeTenantService(1, "WCH", "usr-staff", false, false);

        _context = new AppDbContext(options, _adminTenantService);

        _testTempDir = Path.Combine(Path.GetTempPath(), "TrackerKerjaTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_testTempDir);
        _env = new FakeWebHostEnvironment { ContentRootPath = _testTempDir };

        // Seed Company
        var company = new Company { Id = 1, Name = "Wahana Central Holding", Code = "WCH" };
        var otherCompany = new Company { Id = 2, Name = "Other Corp", Code = "OTH" };
        _context.Companies.AddRange(company, otherCompany);

        // Seed Users
        var adminUser = new AppUser { Id = "usr-admin", FullName = "System Admin", Email = "admin@trackerkerja.local", CompanyId = 1, IsApproved = true };
        var pmUser = new AppUser { Id = "usr-pm", FullName = "Project Manager 1", Email = "pm@trackerkerja.local", CompanyId = 1, IsApproved = true };
        var staffUser = new AppUser { Id = "usr-staff", FullName = "Staff User 1", Email = "staff@trackerkerja.local", CompanyId = 1, IsApproved = true };
        _context.Users.AddRange(adminUser, pmUser, staffUser);

        // Seed Project
        var project = new Project
        {
            Id = 101,
            Name = "Core Banking Revamp",
            CompanyId = 1,
            ProjectManagerId = "usr-pm",
            Budget = 100000000,
            ActualCost = 25000000
        };
        _context.Projects.Add(project);

        _context.SaveChanges();
    }

    public void Dispose()
    {
        _context.Dispose();
        if (Directory.Exists(_testTempDir))
        {
            try { Directory.Delete(_testTempDir, true); } catch { }
        }
    }

    // ==========================================
    // 1. ISSUES TICKETING SYSTEM TESTS
    // ==========================================

    [Fact]
    public async Task CreateIssue_WithValidData_ShouldCreateTicketAndReturnCode()
    {
        var controller = new IssuesController(_context, _staffTenantService);

        var request = new CreateIssueTicketRequest(
            "Database Connection Timeout",
            "Koneksi ke db timeout saat traffic tinggi",
            IssuePriority.High,
            "Incident",
            1,
            101,
            "usr-pm"
        );

        var result = await controller.CreateIssue(request) as OkObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var issue = await _context.IssueTickets.FirstOrDefaultAsync(i => i.Title == "Database Connection Timeout");
        issue.Should().NotBeNull();
        issue!.TicketCode.Should().StartWith("TCK-");
        issue.Status.Should().Be(IssueStatus.Open);
        issue.Priority.Should().Be(IssuePriority.High);
        issue.ReportedByUserId.Should().Be("usr-staff");
        issue.AssignedToUserId.Should().Be("usr-pm");
    }

    [Fact]
    public async Task GetIssues_FilteredByCompanyAndStatus_ShouldReturnMatchingTickets()
    {
        _context.IssueTickets.AddRange(
            new IssueTicket { TicketCode = "TCK-2026-0001", Title = "Bug A", CompanyId = 1, Status = IssueStatus.Open, Priority = IssuePriority.Low, ReportedByUserId = "usr-staff" },
            new IssueTicket { TicketCode = "TCK-2026-0002", Title = "Bug B", CompanyId = 1, Status = IssueStatus.Resolved, Priority = IssuePriority.High, ReportedByUserId = "usr-staff" },
            new IssueTicket { TicketCode = "TCK-2026-0003", Title = "Bug C", CompanyId = 2, Status = IssueStatus.Open, Priority = IssuePriority.Medium, ReportedByUserId = "usr-staff" }
        );
        await _context.SaveChangesAsync();

        var controller = new IssuesController(_context, _staffTenantService);

        var result = await controller.GetIssues(status: IssueStatus.Open) as OkObjectResult;
        result.Should().NotBeNull();

        var data = result!.Value?.GetType().GetProperty("data")?.GetValue(result.Value) as List<IssueTicketDto>;
        data.Should().NotBeNull();
        data!.Should().HaveCount(1);
        data[0].Title.Should().Be("Bug A");
    }

    [Fact]
    public async Task UpdateIssue_StatusResolved_ShouldSetResolvedAt()
    {
        var ticket = new IssueTicket
        {
            TicketCode = "TCK-2026-0010",
            Title = "UI Button Misaligned",
            CompanyId = 1,
            Status = IssueStatus.Open,
            Priority = IssuePriority.Low,
            ReportedByUserId = "usr-staff"
        };
        _context.IssueTickets.Add(ticket);
        await _context.SaveChangesAsync();

        var controller = new IssuesController(_context, _pmTenantService);

        var updateReq = new UpdateIssueTicketRequest(
            "UI Button Misaligned",
            "Fixed in PR #42",
            IssueStatus.Resolved,
            IssuePriority.Low,
            "Bug",
            null,
            "usr-pm"
        );

        var result = await controller.UpdateIssue(ticket.Id, updateReq) as OkObjectResult;
        result.Should().NotBeNull();

        var updated = await _context.IssueTickets.FindAsync(ticket.Id);
        updated!.Status.Should().Be(IssueStatus.Resolved);
        updated.ResolvedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task AddComment_ToIssue_ShouldAddCommentAndReturnDto()
    {
        var ticket = new IssueTicket
        {
            TicketCode = "TCK-2026-0020",
            Title = "Memory Leak in Worker",
            CompanyId = 1,
            Status = IssueStatus.Open,
            ReportedByUserId = "usr-staff"
        };
        _context.IssueTickets.Add(ticket);
        await _context.SaveChangesAsync();

        var controller = new IssuesController(_context, _pmTenantService);

        var commentResult = await controller.AddComment(ticket.Id, new CreateIssueCommentRequest("Sedang diinvestigasi di log worker.")) as OkObjectResult;
        commentResult.Should().NotBeNull();

        var comments = await _context.IssueTicketComments.Where(c => c.TicketId == ticket.Id).ToListAsync();
        comments.Should().HaveCount(1);
        comments[0].Message.Should().Be("Sedang diinvestigasi di log worker.");
        comments[0].UserId.Should().Be("usr-pm");
    }

    [Fact]
    public async Task DeleteIssue_ByReporter_ShouldSucceed()
    {
        var ticket = new IssueTicket
        {
            TicketCode = "TCK-2026-0030",
            Title = "Duplicate Ticket",
            CompanyId = 1,
            Status = IssueStatus.Open,
            ReportedByUserId = "usr-staff"
        };
        _context.IssueTickets.Add(ticket);
        await _context.SaveChangesAsync();

        var controller = new IssuesController(_context, _staffTenantService);

        var delResult = await controller.DeleteIssue(ticket.Id) as OkObjectResult;
        delResult.Should().NotBeNull();

        var exists = await _context.IssueTickets.AnyAsync(i => i.Id == ticket.Id);
        exists.Should().BeFalse();
    }

    // ==========================================
    // 2. INVOICE MANAGEMENT TESTS
    // ==========================================

    [Fact]
    public async Task CreateInvoice_WithLineItems_ShouldCalculateSubtotalTaxAndTotal()
    {
        var controller = new InvoicesController(_context, _pmTenantService);

        var request = new CreateInvoiceRequest(
            null, // auto generate
            1,
            101,
            "PT Bank Sentosa",
            "finance@sentosa.co.id",
            "Jl. Sudirman Kav 20, Jakarta",
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddDays(30),
            11.0m, // PPN 11%
            1000000m, // Diskon Rp 1.000.000
            "Transfer ke rekening BCA",
            new List<CreateInvoiceItemRequest>
            {
                new CreateInvoiceItemRequest("Modul Otentikasi & SSO", 1, 20000000m),
                new CreateInvoiceItemRequest("Setup Server Deployment", 2, 5000000m) // 10 jt
            }
        );

        var result = await controller.CreateInvoice(request) as OkObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var inv = await _context.Invoices.Include(i => i.Items).FirstOrDefaultAsync(i => i.ClientName == "PT Bank Sentosa");
        inv.Should().NotBeNull();
        inv!.InvoiceNumber.Should().StartWith("INV-");
        inv.SubTotal.Should().Be(30000000m); // 20m + 10m
        inv.TaxAmount.Should().Be(3300000m); // 11% of 30m
        inv.DiscountAmount.Should().Be(1000000m);
        inv.TotalAmount.Should().Be(32300000m); // 30m + 3.3m - 1m
        inv.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetInvoices_AndSummary_ShouldReturnCorrectMetrics()
    {
        _context.Invoices.AddRange(
            new Invoice { InvoiceNumber = "INV-001", CompanyId = 1, ClientName = "Client A", SubTotal = 10000000, TotalAmount = 11100000, Status = InvoiceStatus.Paid, CreatedByUserId = "usr-pm" },
            new Invoice { InvoiceNumber = "INV-002", CompanyId = 1, ClientName = "Client B", SubTotal = 5000000, TotalAmount = 5550000, Status = InvoiceStatus.Sent, CreatedByUserId = "usr-pm" },
            new Invoice { InvoiceNumber = "INV-003", CompanyId = 1, ClientName = "Client C", SubTotal = 4000000, TotalAmount = 4440000, Status = InvoiceStatus.Overdue, CreatedByUserId = "usr-pm" }
        );
        await _context.SaveChangesAsync();

        var controller = new InvoicesController(_context, _pmTenantService);

        var summaryRes = await controller.GetSummary() as OkObjectResult;
        summaryRes.Should().NotBeNull();

        var data = summaryRes!.Value;
        var totalAmount = (decimal)data!.GetType().GetProperty("data")!.GetValue(data)!.GetType().GetProperty("totalAmount")!.GetValue(data.GetType().GetProperty("data")!.GetValue(data))!;
        var paidAmount = (decimal)data.GetType().GetProperty("data")!.GetValue(data)!.GetType().GetProperty("paidAmount")!.GetValue(data.GetType().GetProperty("data")!.GetValue(data))!;

        totalAmount.Should().Be(21090000m);
        paidAmount.Should().Be(11100000m);
    }

    [Fact]
    public async Task UpdateInvoiceStatus_ToPaid_ShouldSetPaidAt()
    {
        var inv = new Invoice
        {
            InvoiceNumber = "INV-005",
            CompanyId = 1,
            ClientName = "Client Pay",
            SubTotal = 10000000,
            TotalAmount = 11000000,
            Status = InvoiceStatus.Sent,
            CreatedByUserId = "usr-pm"
        };
        _context.Invoices.Add(inv);
        await _context.SaveChangesAsync();

        var controller = new InvoicesController(_context, _pmTenantService);

        var updateRes = await controller.UpdateInvoiceStatus(inv.Id, new UpdateInvoiceStatusRequest(InvoiceStatus.Paid)) as OkObjectResult;
        updateRes.Should().NotBeNull();

        var updated = await _context.Invoices.FindAsync(inv.Id);
        updated!.Status.Should().Be(InvoiceStatus.Paid);
        updated.PaidAt.Should().NotBeNull();
    }

    [Fact]
    public async Task RecordPayment_WithDetailsAndProof_ShouldSetStatusPaidAndPaymentDetails()
    {
        var inv = new Invoice
        {
            InvoiceNumber = "INV-PAY-001",
            CompanyId = 1,
            ClientName = "PT Klien Sejahtera",
            SubTotal = 5000000,
            TotalAmount = 5550000,
            Status = InvoiceStatus.Sent,
            CreatedByUserId = "usr-pm"
        };
        _context.Invoices.Add(inv);
        await _context.SaveChangesAsync();

        var controller = new InvoicesController(_context, _pmTenantService, _env);

        var fileContent = "Bukti transfer dummy PNG";
        var fileBytes = Encoding.UTF8.GetBytes(fileContent);
        var stream = new MemoryStream(fileBytes);
        var formFile = new FormFile(stream, 0, fileBytes.Length, "paymentProof", "bukti_transfer.png")
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/png"
        };

        var payDate = DateTimeOffset.UtcNow.AddHours(-1);
        var req = new RecordInvoicePaymentRequest
        {
            PaymentDate = payDate,
            PaymentMethod = "BANK TRANSFER",
            PaymentNotes = "Transfer via Mandiri Rek 12345 a.n PT Klien Sejahtera"
        };

        var result = await controller.RecordPayment(inv.Id, req, formFile) as OkObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var updated = await _context.Invoices.FindAsync(inv.Id);
        updated.Should().NotBeNull();
        updated!.Status.Should().Be(InvoiceStatus.Paid);
        updated.PaidAt.Should().Be(payDate);
        updated.PaymentMethod.Should().Be("BANK TRANSFER");
        updated.PaymentNotes.Should().Be("Transfer via Mandiri Rek 12345 a.n PT Klien Sejahtera");
        updated.PaymentProofUrl.Should().NotBeNullOrEmpty();
        updated.PaymentProofUrl.Should().StartWith("/uploads/invoices/payments/");
    }

    [Fact]
    public async Task CreatePayment_WithModuleForm_ShouldRecordPaymentAndMarkInvoicePaid()
    {
        var inv = new Invoice
        {
            InvoiceNumber = "INV-MOD-001",
            CompanyId = 1,
            ClientName = "PT Pelanggan Maju",
            SubTotal = 15000000,
            TotalAmount = 16650000,
            Status = InvoiceStatus.Sent,
            CreatedByUserId = "usr-pm"
        };
        _context.Invoices.Add(inv);
        await _context.SaveChangesAsync();

        var controller = new InvoicesController(_context, _pmTenantService, _env);

        var payDate = DateTimeOffset.UtcNow;
        var req = new CreateInvoicePaymentRecordRequest
        {
            PaymentDate = payDate,
            ClientName = "PT Pelanggan Maju",
            InvoiceId = inv.Id,
            PaymentMethod = "BANK TRANSFER",
            Amount = 16650000m,
            Notes = "Pembayaran lunas via Mandiri Corporate",
            CompanyId = 1
        };

        var result = await controller.CreatePayment(req) as OkObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        // Check payment record in DB
        var payment = await _context.InvoicePayments.FirstOrDefaultAsync(p => p.InvoiceId == inv.Id);
        payment.Should().NotBeNull();
        payment!.Amount.Should().Be(16650000m);
        payment.PaymentMethod.Should().Be("BANK TRANSFER");
        payment.ClientName.Should().Be("PT Pelanggan Maju");
        payment.Notes.Should().Be("Pembayaran lunas via Mandiri Corporate");

        // Check invoice marked as Paid
        var updatedInv = await _context.Invoices.FindAsync(inv.Id);
        updatedInv.Should().NotBeNull();
        updatedInv!.Status.Should().Be(InvoiceStatus.Paid);
        updatedInv.PaidAt.Should().NotBeNull();
    }

    [Fact]
    public async Task GetPayments_ShouldReturnPaymentRecordsAndSummary()
    {
        _context.InvoicePayments.AddRange(
            new InvoicePayment { ClientName = "Client Alpha", CompanyId = 1, PaymentMethod = "CASH", Amount = 1000000, PaymentDate = DateTimeOffset.UtcNow },
            new InvoicePayment { ClientName = "Client Beta", CompanyId = 1, PaymentMethod = "BANK TRANSFER", Amount = 5000000, PaymentDate = DateTimeOffset.UtcNow },
            new InvoicePayment { ClientName = "Client Gamma", CompanyId = 1, PaymentMethod = "CREDIT", Amount = 2000000, PaymentDate = DateTimeOffset.UtcNow },
            new InvoicePayment { ClientName = "Client Delta", CompanyId = 1, PaymentMethod = "OTHERS", Amount = 500000, PaymentDate = DateTimeOffset.UtcNow }
        );
        await _context.SaveChangesAsync();

        var controller = new InvoicesController(_context, _pmTenantService, _env);
        var result = await controller.GetPayments() as OkObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var dataProp = result.Value!.GetType().GetProperty("data")!.GetValue(result.Value) as System.Collections.IEnumerable;
        dataProp.Should().NotBeNull();

        var summaryProp = result.Value!.GetType().GetProperty("summary")!.GetValue(result.Value) as PaymentSummaryDto;
        summaryProp.Should().NotBeNull();
        summaryProp!.TotalAmount.Should().Be(8500000m);
        summaryProp.TotalTransactions.Should().Be(4);
        summaryProp.TotalCash.Should().Be(1000000m);
        summaryProp.TotalBankTransfer.Should().Be(5000000m);
        summaryProp.TotalCredit.Should().Be(2000000m);
        summaryProp.TotalOthers.Should().Be(500000m);
    }

    [Fact]
    public async Task DeletePayment_ShouldRemovePaymentAndRevertInvoiceStatus()
    {
        var inv = new Invoice
        {
            InvoiceNumber = "INV-REV-001",
            CompanyId = 1,
            ClientName = "PT Revert Testing",
            SubTotal = 3000000,
            TotalAmount = 3330000,
            Status = InvoiceStatus.Paid,
            CreatedByUserId = "usr-pm"
        };
        _context.Invoices.Add(inv);
        await _context.SaveChangesAsync();

        var payment = new InvoicePayment
        {
            InvoiceId = inv.Id,
            ClientName = "PT Revert Testing",
            CompanyId = 1,
            PaymentMethod = "CASH",
            Amount = 3330000,
            PaymentDate = DateTimeOffset.UtcNow
        };
        _context.InvoicePayments.Add(payment);
        await _context.SaveChangesAsync();

        var controller = new InvoicesController(_context, _pmTenantService, _env);
        var delResult = await controller.DeletePayment(payment.Id) as OkObjectResult;
        delResult.Should().NotBeNull();

        var inDb = await _context.InvoicePayments.FindAsync(payment.Id);
        inDb.Should().BeNull();

        var revertedInv = await _context.Invoices.FindAsync(inv.Id);
        revertedInv.Should().NotBeNull();
        revertedInv!.Status.Should().Be(InvoiceStatus.Sent);
    }

    [Fact]
    public async Task CreateCompany_WithNewProjectAndMember_ShouldCreateProjectAndAssignCrossCompanyTasks()
    {
        var controller = new CompaniesController(_context, _pmTenantService);

        var req = new CreateCompanyRequest(
            Name: "PT Sinar Mahakarya Sejahtera",
            Code: "SMS",
            Description: "Vendor Konstruksi",
            Address: "Jakarta Selatan",
            ContactEmail: "finance@sinarmahakarya.co.id",
            InitialMemberFullName: "Budi Setiawan",
            InitialMemberEmail: "budi.setiawan@sinarmahakarya.co.id",
            InitialMemberJobTitle: "Finance Manager",
            NewProjectName: "Proyek Implementasi ERP SMI",
            NewProjectDescription: "Ruang lingkup kolaborasi dan penagihan",
            NewProjectBudget: 75000000m,
            NewProjectDeadline: DateTimeOffset.UtcNow.AddMonths(2)
        );

        var result = await controller.CreateCompany(req) as CreatedAtActionResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(201);

        var company = await _context.Companies.FirstOrDefaultAsync(c => c.Name == "PT Sinar Mahakarya Sejahtera");
        company.Should().NotBeNull();

        var initialUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == "budi.setiawan@sinarmahakarya.co.id");
        initialUser.Should().NotBeNull();
        initialUser!.CompanyId.Should().Be(company!.Id);

        var project = await _context.Projects.FirstOrDefaultAsync(p => p.Name == "Proyek Implementasi ERP SMI");
        project.Should().NotBeNull();
        project!.ClientName.Should().Be("PT Sinar Mahakarya Sejahtera");
        project.ProjectManagerId.Should().Be("usr-pm");

        // Verifikasi bahwa user pembuat (Perusahaan 1) dan user penerima (Perusahaan Baru) berada dalam 1 proyek
        var projectTasks = await _context.Tasks.Where(t => t.ProjectId == project.Id).ToListAsync();
        projectTasks.Should().HaveCount(2);

        var creatorTask = projectTasks.FirstOrDefault(t => t.AssignedToUserId == "usr-pm");
        creatorTask.Should().NotBeNull();

        var recipientTask = projectTasks.FirstOrDefault(t => t.AssignedToUserId == initialUser.Id);
        recipientTask.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateInvoice_ShouldInsertInvoiceTaskIntoCalendarForCreator_AndSyncOnPaid()
    {
        var invController = new InvoicesController(_context, _pmTenantService, _env);
        var calController = new CalendarController(_context, _pmTenantService);

        var issueDate = DateTimeOffset.UtcNow.Date;
        var dueDate = DateTimeOffset.UtcNow.Date.AddDays(14);

        var req = new CreateInvoiceRequest(
            InvoiceNumber: "INV-CAL-001",
            CompanyId: 1,
            ProjectId: 101,
            ClientName: "PT Klien Mitra Mandiri",
            ClientEmail: "billing@klienmitra.co.id",
            ClientAddress: "Jl. Sudirman Kav 10",
            IssueDate: issueDate,
            DueDate: dueDate,
            TaxRatePercent: 11,
            DiscountAmount: 0,
            Notes: "Jatuh tempo 14 hari",
            Items: new List<CreateInvoiceItemRequest>
            {
                new("Layanan Integrasi Billing", 1, 20000000m)
            }
        );

        var createRes = await invController.CreateInvoice(req) as OkObjectResult;
        createRes.Should().NotBeNull();

        var invoice = await _context.Invoices.FirstOrDefaultAsync(i => i.InvoiceNumber == "INV-CAL-001");
        invoice.Should().NotBeNull();

        // Verifikasi bahwa task jadwal invoice otomatis terbuat untuk user pembuat invoice
        var calTask = await _context.Tasks.FirstOrDefaultAsync(t => t.Tags != null && t.Tags.Contains($"INV_ID_{invoice!.Id}"));
        calTask.Should().NotBeNull();
        calTask!.AssignedToUserId.Should().Be("usr-pm");
        calTask.StartDate.Should().Be(issueDate);
        calTask.DueDate.Should().Be(dueDate);
        calTask.Status.Should().Be(TrackerKerja.Domain.Enums.TaskStatus.Todo);

        // Verifikasi bahwa event muncul di CalendarController untuk user pembuat invoice
        var calResult = await calController.GetEvents(
            start: issueDate.AddDays(-1),
            end: dueDate.AddDays(1),
            filter: "mine"
        ) as OkObjectResult;

        calResult.Should().NotBeNull();
        var calData = calResult!.Value;
        var eventsList = calData!.GetType().GetProperty("data")!.GetValue(calData) as List<CalendarEventDto>;
        eventsList.Should().NotBeNull();
        eventsList!.Any(e => e.Title.Contains("INV-CAL-001")).Should().BeTrue();

        // Verifikasi ketika invoice dibayar (Lunas), status task otomatis berubah menjadi Done (100%)
        var payReq = new RecordInvoicePaymentRequest
        {
            PaymentDate = DateTimeOffset.UtcNow,
            PaymentMethod = "BANK TRANSFER",
            PaymentNotes = "Lunas via Mandiri"
        };

        await invController.RecordPayment(invoice!.Id, payReq, null);

        var updatedCalTask = await _context.Tasks.FindAsync(calTask.Id);
        updatedCalTask!.Status.Should().Be(TrackerKerja.Domain.Enums.TaskStatus.Done);
        updatedCalTask.Progress.Should().Be(100);
    }

    // ==========================================
    // 3. DOCUMENT MANAGEMENT SYSTEM (DMS) TESTS
    // ==========================================

    [Fact]
    public async Task UploadDocument_ValidFile_ShouldSaveFileAndRecord()
    {
        var controller = new DocumentsController(_context, _pmTenantService, _env);

        var fileContent = "Ini adalah konten dokumen SOP Standar Operasional Prosedur 2026";
        var fileBytes = Encoding.UTF8.GetBytes(fileContent);
        var stream = new MemoryStream(fileBytes);
        var formFile = new FormFile(stream, 0, fileBytes.Length, "file", "sop_keamanan_2026.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var result = await controller.UploadDocument(
            formFile,
            "SOP Keamanan Sistem",
            "Standar keamanan akses server",
            "SOP",
            1,
            101
        ) as OkObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var doc = await _context.Documents.FirstOrDefaultAsync(d => d.Title == "SOP Keamanan Sistem");
        doc.Should().NotBeNull();
        doc!.Category.Should().Be("SOP");
        doc.FileSize.Should().Be(fileBytes.Length);
        doc.ContentType.Should().Be("application/pdf");
        doc.CompanyId.Should().Be(1);
        doc.ProjectId.Should().Be(101);
        File.Exists(doc.FileStoragePath).Should().BeTrue();
    }

    [Fact]
    public async Task GetDocuments_FilteredByCategory_ShouldReturnMatching()
    {
        _context.Documents.AddRange(
            new CompanyDocument { Title = "Doc 1", FileName = "sop.pdf", FileStoragePath = "/tmp/1", Category = "SOP", CompanyId = 1, UploadedByUserId = "usr-pm" },
            new CompanyDocument { Title = "Doc 2", FileName = "kontrak.pdf", FileStoragePath = "/tmp/2", Category = "Kontrak", CompanyId = 1, UploadedByUserId = "usr-pm" }
        );
        await _context.SaveChangesAsync();

        var controller = new DocumentsController(_context, _pmTenantService, _env);

        var result = await controller.GetDocuments(category: "SOP") as OkObjectResult;
        result.Should().NotBeNull();

        var data = result!.Value?.GetType().GetProperty("data")?.GetValue(result.Value) as List<CompanyDocumentDto>;
        data.Should().NotBeNull();
        data!.Should().HaveCount(1);
        data[0].Title.Should().Be("Doc 1");
    }

    [Fact]
    public async Task DownloadDocument_ExistingFile_ShouldReturnFileResult()
    {
        var dummyPath = Path.Combine(_testTempDir, "test_download.pdf");
        await File.WriteAllTextAsync(dummyPath, "PDF dummy content");

        var doc = new CompanyDocument
        {
            Title = "Download Test Doc",
            FileName = "test_download.pdf",
            FileStoragePath = dummyPath,
            ContentType = "application/pdf",
            Category = "Laporan",
            CompanyId = 1,
            UploadedByUserId = "usr-pm"
        };
        _context.Documents.Add(doc);
        await _context.SaveChangesAsync();

        var controller = new DocumentsController(_context, _pmTenantService, _env);

        var fileResult = await controller.DownloadDocument(doc.Id) as FileContentResult;
        fileResult.Should().NotBeNull();
        fileResult!.ContentType.Should().Be("application/pdf");
        fileResult.FileDownloadName.Should().Be("test_download.pdf");
        Encoding.UTF8.GetString(fileResult.FileContents).Should().Be("PDF dummy content");
    }

    [Fact]
    public async Task PreviewDocument_ExistingFile_ShouldReturnInlineFileResult()
    {
        var dummyPath = Path.Combine(_testTempDir, "test_preview.png");
        await File.WriteAllBytesAsync(dummyPath, new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });

        var doc = new CompanyDocument
        {
            Title = "Preview Test Image",
            FileName = "test_preview.png",
            FileStoragePath = dummyPath,
            ContentType = "image/png",
            Category = "Desain",
            CompanyId = 1,
            UploadedByUserId = "usr-pm"
        };
        _context.Documents.Add(doc);
        await _context.SaveChangesAsync();

        var controller = new DocumentsController(_context, _pmTenantService, _env);

        var fileResult = await controller.PreviewDocument(doc.Id) as FileContentResult;
        fileResult.Should().NotBeNull();
        fileResult!.ContentType.Should().Be("image/png");
        fileResult.FileDownloadName.Should().BeNullOrEmpty();
        fileResult.FileContents.Length.Should().Be(8);
    }

    [Fact]
    public async Task DeleteDocument_ShouldRemovePhysicalFileAndRecord()
    {
        var dummyPath = Path.Combine(_testTempDir, "to_delete.txt");
        await File.WriteAllTextAsync(dummyPath, "akan dihapus");

        var doc = new CompanyDocument
        {
            Title = "Hapus Berkas",
            FileName = "to_delete.txt",
            FileStoragePath = dummyPath,
            ContentType = "text/plain",
            Category = "Umum",
            CompanyId = 1,
            UploadedByUserId = "usr-pm"
        };
        _context.Documents.Add(doc);
        await _context.SaveChangesAsync();

        var controller = new DocumentsController(_context, _pmTenantService, _env);

        var delResult = await controller.DeleteDocument(doc.Id) as OkObjectResult;
        delResult.Should().NotBeNull();

        var exists = await _context.Documents.AnyAsync(d => d.Id == doc.Id);
        exists.Should().BeFalse();
        File.Exists(dummyPath).Should().BeFalse();
    }

    [Fact]
    public async Task GetModuleMatrix_And_UpdateCompanyModules_WorksCorrectly()
    {
        var controller = new CompaniesController(_context, _adminTenantService);

        // Get initial matrix
        var matrixResult = await controller.GetModuleMatrix() as OkObjectResult;
        matrixResult.Should().NotBeNull();
        var items = matrixResult!.Value?.GetType().GetProperty("data")?.GetValue(matrixResult.Value) as List<CompanyModuleMatrixDto>;
        items.Should().NotBeNull();
        items!.Should().HaveCount(2);

        // Update company 1 modules (disable ticketing and invoicing)
        var updateRequest = new UpdateCompanyModulesRequest(
            EnableDms: true,
            EnableTicketing: false,
            EnableInvoicing: false
        );

        var updateResult = await controller.UpdateCompanyModules(1, updateRequest) as OkObjectResult;
        updateResult.Should().NotBeNull();

        var updatedCompany = await _context.Companies.FindAsync(1);
        updatedCompany.Should().NotBeNull();
        updatedCompany!.EnableDms.Should().BeTrue();
        updatedCompany.EnableTicketing.Should().BeFalse();
        updatedCompany.EnableInvoicing.Should().BeFalse();
    }

    [Fact]
    public async Task CreateIssue_WhenTicketingDisabled_Returns403Forbidden()
    {
        var company = await _context.Companies.FindAsync(1);
        company!.EnableTicketing = false;
        await _context.SaveChangesAsync();

        var controller = new IssuesController(_context, _pmTenantService);
        var request = new CreateIssueTicketRequest(
            "Bug Ticket Saat Modul Disabled",
            "Deskripsi",
            IssuePriority.High,
            "Bug",
            1,
            101,
            "usr-pm"
        );

        var result = await controller.CreateIssue(request) as ObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(StatusCodes.Status403Forbidden);

        // Restore
        company.EnableTicketing = true;
        await _context.SaveChangesAsync();
    }

    [Fact]
    public async Task CreateInvoice_WhenInvoicingDisabled_Returns403Forbidden()
    {
        var company = await _context.Companies.FindAsync(1);
        company!.EnableInvoicing = false;
        await _context.SaveChangesAsync();

        var controller = new InvoicesController(_context, _pmTenantService);
        var request = new CreateInvoiceRequest(
            null,
            1,
            101,
            "PT Klien",
            "client@test.com",
            "Jakarta",
            DateTimeOffset.UtcNow,
            DateTimeOffset.UtcNow.AddDays(14),
            11.0m,
            0m,
            "Catatan",
            new List<CreateInvoiceItemRequest> { new CreateInvoiceItemRequest("Item 1", 1, 5000000m) }
        );

        var result = await controller.CreateInvoice(request) as ObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(StatusCodes.Status403Forbidden);

        // Restore
        company.EnableInvoicing = true;
        await _context.SaveChangesAsync();
    }

    [Fact]
    public async Task UploadDocument_WhenDmsDisabled_Returns403Forbidden()
    {
        var company = await _context.Companies.FindAsync(1);
        company!.EnableDms = false;
        await _context.SaveChangesAsync();

        var controller = new DocumentsController(_context, _pmTenantService, _env);
        var bytes = Encoding.UTF8.GetBytes("Konten tes");
        using var stream = new MemoryStream(bytes);
        var mockFormFile = new FormFile(stream, 0, bytes.Length, "file", "test_disabled.pdf")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/pdf"
        };

        var result = await controller.UploadDocument(
            mockFormFile,
            "Dokumen Saat Disabled",
            "Deskripsi",
            "Kontrak",
            1,
            101
        ) as ObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(StatusCodes.Status403Forbidden);

        // Restore
        company.EnableDms = true;
        await _context.SaveChangesAsync();
    }

    [Fact]
    public async Task CreateMember_AsAdmin_ShouldCreateActiveUserWithAssignments()
    {
        var task = new WorkTask
        {
            Title = "Task For New Member",
            Description = "Desc",
            Status = Domain.Enums.TaskStatus.Todo,
            Priority = Domain.Enums.TaskPriority.Medium,
            CompanyId = 1
        };
        _context.Tasks.Add(task);
        await _context.SaveChangesAsync();

        var controller = new MembersController(_context, _adminTenantService);
        var request = new CreateMemberRequest(
            FullName: "Budi Santoso",
            Email: "budi.santoso@wahanainsurance.com",
            Password: "Password123!",
            JobTitle: "Lead DevOps Engineer",
            CompanyId: 1,
            PhoneNumber: "08123456789",
            Role: "Staff",
            AssignedTaskIds: new List<int> { task.Id }
        );

        var result = await controller.CreateMember(request) as OkObjectResult;
        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var createdUser = await _context.Users.FirstOrDefaultAsync(u => u.Email == "budi.santoso@wahanainsurance.com");
        createdUser.Should().NotBeNull();
        createdUser!.FullName.Should().Be("Budi Santoso");
        createdUser.IsApproved.Should().BeTrue();
        createdUser.IsActive.Should().BeTrue();
        createdUser.JobTitle.Should().Be("Lead DevOps Engineer");

        var updatedTask = await _context.Tasks.FirstOrDefaultAsync(t => t.Id == task.Id);
        updatedTask.Should().NotBeNull();
        updatedTask!.AssignedToUserId.Should().Be(createdUser.Id);
    }

    [Fact]
    public async Task DeactivateMember_AsProjectManager_ShouldSetIsActiveFalseAndResignedAt()
    {
        var targetUser = new AppUser
        {
            Id = "usr-resign-test",
            FullName = "Andi Resign",
            Email = "andi.resign@wahanainsurance.com",
            JobTitle = "Staff",
            CompanyId = 1,
            IsApproved = true,
            IsActive = true
        };
        _context.Users.Add(targetUser);
        await _context.SaveChangesAsync();

        var controller = new MembersController(_context, _pmTenantService);
        var result = await controller.DeactivateMember(targetUser.Id, new DeactivateMemberRequest("Karyawan resign sukarela")) as OkObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var updatedUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == targetUser.Id);
        updatedUser.Should().NotBeNull();
        updatedUser!.IsActive.Should().BeFalse();
        updatedUser.ResignedAt.Should().NotBeNull();
        updatedUser.ResignationReason.Should().Be("Karyawan resign sukarela");
    }

    [Fact]
    public async Task ActivateMember_AsProjectManager_ShouldReactivateUser()
    {
        var targetUser = new AppUser
        {
            Id = "usr-reactivate-test",
            FullName = "Siti Kembali",
            Email = "siti.kembali@wahanainsurance.com",
            JobTitle = "Staff",
            CompanyId = 1,
            IsApproved = true,
            IsActive = false,
            ResignedAt = DateTimeOffset.UtcNow,
            ResignationReason = "Resign"
        };
        _context.Users.Add(targetUser);
        await _context.SaveChangesAsync();

        var controller = new MembersController(_context, _pmTenantService);
        var result = await controller.ActivateMember(targetUser.Id) as OkObjectResult;

        result.Should().NotBeNull();
        result!.StatusCode.Should().Be(200);

        var updatedUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == targetUser.Id);
        updatedUser.Should().NotBeNull();
        updatedUser!.IsActive.Should().BeTrue();
        updatedUser.ResignedAt.Should().BeNull();
        updatedUser.ResignationReason.Should().BeNull();
    }

    [Fact]
    public async Task InvoicesItemsAndPayments_NonPmOrNonAdminRole_ShouldReturn403Forbidden_WhilePmAndAdminSucceed()
    {
        var staffUser = new AppUser
        {
            Id = "usr-staff-inv-test",
            FullName = "Staff Biasa",
            Email = "staff.inv@wahanainsurance.com",
            JobTitle = "Staff Operasional",
            CompanyId = 1,
            IsApproved = true,
            IsActive = true
        };
        _context.Users.Add(staffUser);
        await _context.SaveChangesAsync();

        var staffTenant = new FakeTenantService(1, "WCH", staffUser.Id, isAdmin: false, isProjectManager: false);
        var staffController = new InvoicesController(_context, staffTenant, _env);

        (await staffController.GetInvoices() as ObjectResult)!.StatusCode.Should().Be(403);
        (await staffController.GetSummary() as ObjectResult)!.StatusCode.Should().Be(403);
        (await staffController.GetClientOptions() as ObjectResult)!.StatusCode.Should().Be(403);
        (await staffController.GetInvoiceById(1) as ObjectResult)!.StatusCode.Should().Be(403);
        (await staffController.GetInvoiceItems() as ObjectResult)!.StatusCode.Should().Be(403);
        (await staffController.GetItemOptions() as ObjectResult)!.StatusCode.Should().Be(403);
        (await staffController.GetInvoiceItemById(1) as ObjectResult)!.StatusCode.Should().Be(403);
        (await staffController.GetPayments() as ObjectResult)!.StatusCode.Should().Be(403);

        var pmController = new InvoicesController(_context, _pmTenantService, _env);
        (await pmController.GetInvoices() as OkObjectResult)!.StatusCode.Should().Be(200);
        (await pmController.GetInvoiceItems() as OkObjectResult)!.StatusCode.Should().Be(200);
        (await pmController.GetPayments() as OkObjectResult)!.StatusCode.Should().Be(200);

        var adminController = new InvoicesController(_context, _adminTenantService, _env);
        (await adminController.GetInvoices() as OkObjectResult)!.StatusCode.Should().Be(200);
        (await adminController.GetInvoiceItems() as OkObjectResult)!.StatusCode.Should().Be(200);
        (await adminController.GetPayments() as OkObjectResult)!.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task PartialPayment_WhenAmountLessThanTotal_ShouldSucceedAndRecordShortfallInSummary()
    {
        var inv = new Invoice
        {
            InvoiceNumber = "INV-SHORT-001",
            CompanyId = 1,
            ClientName = "PT Cicil Amanah",
            SubTotal = 10000000m,
            TotalAmount = 10000000m,
            Status = InvoiceStatus.Sent,
            CreatedByUserId = "usr-pm"
        };
        _context.Invoices.Add(inv);
        await _context.SaveChangesAsync();

        var controller = new InvoicesController(_context, _pmTenantService, _env);

        // 1. Pembayaran pertama kurang dari total tagihan (6 jt dari 10 jt) via RecordPayment
        var req1 = new RecordInvoicePaymentRequest
        {
            PaymentDate = DateTimeOffset.UtcNow,
            PaymentMethod = "BANK TRANSFER",
            PaymentNotes = "Termin 1",
            Amount = 6000000m
        };
        var res1 = await controller.RecordPayment(inv.Id, req1) as OkObjectResult;
        res1.Should().NotBeNull();
        res1!.StatusCode.Should().Be(200);

        var afterFirst = await _context.Invoices.FindAsync(inv.Id);
        afterFirst.Should().NotBeNull();
        afterFirst!.PaidAmount.Should().Be(6000000m);
        afterFirst.ShortfallAmount.Should().Be(4000000m);
        afterFirst.Status.Should().Be(InvoiceStatus.Sent);

        // Pastikan summary mencatat paidAmount = 6 jt dan shortfallAmount = 4 jt
        var sumRes1 = await controller.GetSummary() as OkObjectResult;
        var sumJson1 = System.Text.Json.JsonSerializer.Serialize(sumRes1!.Value);
        sumJson1.Should().Contain("\"paidAmount\":6000000");
        sumJson1.Should().Contain("\"shortfallAmount\":4000000");
        sumJson1.Should().Contain("\"shortfallCount\":1");

        // 2. Pelunasan sisa 4 jt via CreatePayment
        var req2 = new CreateInvoicePaymentRecordRequest
        {
            PaymentDate = DateTimeOffset.UtcNow,
            ClientName = "PT Cicil Amanah",
            InvoiceId = inv.Id,
            PaymentMethod = "CASH",
            Amount = 4000000m,
            Notes = "Pelunasan sisa selisih",
            CompanyId = 1
        };
        var res2 = await controller.CreatePayment(req2) as OkObjectResult;
        res2.Should().NotBeNull();
        res2!.StatusCode.Should().Be(200);

        var afterSecond = await _context.Invoices.FindAsync(inv.Id);
        afterSecond!.PaidAmount.Should().Be(10000000m);
        afterSecond.ShortfallAmount.Should().Be(0m);
        afterSecond.Status.Should().Be(InvoiceStatus.Paid);

        var sumRes2 = await controller.GetSummary() as OkObjectResult;
        var sumJson2 = System.Text.Json.JsonSerializer.Serialize(sumRes2!.Value);
        sumJson2.Should().Contain("\"paidAmount\":10000000");
        sumJson2.Should().Contain("\"shortfallAmount\":0");
        sumJson2.Should().Contain("\"shortfallCount\":0");
    }

    [Fact]
    public async Task Documents_ZipUpload_SizeLimit_And_EditDeletePermissions_ShouldFollowRules()
    {
        // Configure max upload file size = 1024 bytes on company 1
        var comp1 = await _context.Companies.FindAsync(1);
        comp1!.MaxUploadFileSizeBytes = 1024;
        await _context.SaveChangesAsync();

        var staffController = new DocumentsController(_context, _staffTenantService, _env);

        // 1a. ZIP larger than 1024 bytes -> BadRequest
        var largeZipBytes = new byte[2048];
        using var largeStream = new MemoryStream(largeZipBytes);
        var largeZipFile = new FormFile(largeStream, 0, largeZipBytes.Length, "file", "bundle_besar.zip")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/zip"
        };
        var oversizedRes = await staffController.UploadDocument(largeZipFile, "Arsip Besar", "Desc", "Umum", 1, null) as BadRequestObjectResult;
        oversizedRes.Should().NotBeNull();
        oversizedRes!.StatusCode.Should().Be(400);

        // 1b. ZIP within 1024 bytes uploaded by Staff -> 200 OK
        var smallZipBytes = new byte[512];
        using var smallStream = new MemoryStream(smallZipBytes);
        var smallZipFile = new FormFile(smallStream, 0, smallZipBytes.Length, "file", "arsip_ok.zip")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/zip"
        };
        var okZipRes = await staffController.UploadDocument(smallZipFile, "Arsip Valid ZIP", "Awal", "Umum", 1, null) as OkObjectResult;
        okZipRes.Should().NotBeNull();
        okZipRes!.StatusCode.Should().Be(200);

        var uploadedDoc = await _context.Documents.FirstOrDefaultAsync(d => d.Title == "Arsip Valid ZIP");
        uploadedDoc.Should().NotBeNull();
        uploadedDoc!.ContentType.Should().Be("application/zip");
        uploadedDoc.UploadedByUserId.Should().Be("usr-staff");

        // 2a. Uploader (Staff) CAN edit their own uploaded document
        var editByUploaderRes = await staffController.UpdateDocumentWithFile(
            uploadedDoc.Id, null, "Arsip ZIP Diedit Uploader", "Revisi 1", "SOP", null) as OkObjectResult;
        editByUploaderRes.Should().NotBeNull();
        editByUploaderRes!.StatusCode.Should().Be(200);

        // 2b. Another Staff (NOT uploader, NOT PM/Admin) CANNOT edit or delete
        var otherStaffTenant = new FakeTenantService(1, "WCH", "usr-other-staff", false, false);
        var otherStaffController = new DocumentsController(_context, otherStaffTenant, _env);
        var editByOtherStaff = await otherStaffController.UpdateDocument(
            uploadedDoc.Id, new UpdateDocumentRequest("Hack Title", null, "Umum", null)) as ObjectResult;
        editByOtherStaff!.StatusCode.Should().Be(403);
        var deleteByOtherStaff = await otherStaffController.DeleteDocument(uploadedDoc.Id) as ObjectResult;
        deleteByOtherStaff!.StatusCode.Should().Be(403);

        // 2c. Original Staff uploader CANNOT delete (only PM through Admin can delete)
        var deleteByUploaderStaff = await staffController.DeleteDocument(uploadedDoc.Id) as ObjectResult;
        deleteByUploaderStaff!.StatusCode.Should().Be(403);

        // 2d. Project Manager CAN edit AND delete
        var pmController = new DocumentsController(_context, _pmTenantService, _env);
        var editByPm = await pmController.UpdateDocument(
            uploadedDoc.Id, new UpdateDocumentRequest("Arsip ZIP Diedit PM", "Final", "Laporan", null)) as OkObjectResult;
        editByPm.Should().NotBeNull();
        editByPm!.StatusCode.Should().Be(200);

        var deleteByPm = await pmController.DeleteDocument(uploadedDoc.Id) as OkObjectResult;
        deleteByPm.Should().NotBeNull();
        deleteByPm!.StatusCode.Should().Be(200);

        // Restore default limit
        comp1.MaxUploadFileSizeBytes = 50 * 1024 * 1024;
        await _context.SaveChangesAsync();
    }

    // Helper fake classes
    private class FakeTenantService : ICurrentTenantService
    {
        public FakeTenantService(int? companyId, string? companyCode, string? userId, bool isAdmin, bool isProjectManager)
        {
            CompanyId = companyId;
            CompanyCode = companyCode;
            UserId = userId;
            IsAdmin = isAdmin;
            IsProjectManager = isProjectManager;
        }

        public int? CompanyId { get; }
        public string? CompanyCode { get; }
        public string? UserId { get; }
        public bool IsAdmin { get; }
        public bool IsProjectManager { get; }
        public bool IsPurgeAdmin => IsAdmin;
    }

    private class FakeWebHostEnvironment : IWebHostEnvironment
    {
        public string WebRootPath { get; set; } = Directory.GetCurrentDirectory();
        public IFileProvider WebRootFileProvider { get; set; } = null!;
        public string ApplicationName { get; set; } = "TrackerKerja.Tests";
        public IFileProvider ContentRootFileProvider { get; set; } = null!;
        public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();
        public string EnvironmentName { get; set; } = "Development";
    }
}

