using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
using TrackerKerja.Infrastructure.Services;

namespace TrackerKerja.Tests;

public class GenerateDockerSeedScriptTests
{
    private readonly ITestOutputHelper _output;

    public GenerateDockerSeedScriptTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void VerifyDemoSeedSqlStructureAndCredentials()
    {
        var candidatePaths = new[]
        {
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../../database/init/03_demo_seed.sql")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../database/init/03_demo_seed.sql")),
            @"c:\TEMP\VSCODE\TrackerKerjaModern\database\init\03_demo_seed.sql",
            Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(), "database/init/03_demo_seed.sql"))
        };

        var sqlPath = candidatePaths.FirstOrDefault(File.Exists);
        Assert.True(sqlPath != null && File.Exists(sqlPath), "03_demo_seed.sql not found!");

        var sql = File.ReadAllText(sqlPath);

        // 1. Verify Company PT. Demo Aplikasi Sejahtera
        Assert.Contains("PT. Demo Aplikasi Sejahtera", sql);
        Assert.Contains("DEMOAPP", sql);

        // 2. Verify 3 Demo Users
        Assert.Contains("user.ui@demo.com", sql);
        Assert.Contains("user.backend@demo.com", sql);
        Assert.Contains("user.pm@demo.com", sql);

        // 3. Verify Password Hash PBKDF2 matches "Password123!"
        const string expectedHash = "qw2xPwG8h1xdet1VgvsuEA==:F0TntQXrz3Jcp65MQvMTpKUSd1/AsH+QT6AUB/Lsymc=";
        Assert.Contains(expectedHash, sql);
        Assert.True(PasswordHasher.VerifyPassword("Password123!", expectedHash));

        // 4. Verify 2 Projects
        Assert.Contains("Sistem Portal Layanan Pelanggan & Dashboard Terpadu", sql);
        Assert.Contains("Gateway Integrasi API Pembayaran & Transaksi Digital", sql);

        // 5. Verify 10 Tasks
        Assert.Contains("Perancangan Wireframe & Design System Komponen Dashboard", sql);
        Assert.Contains("Implementasi Layout Utama & Navigasi Sidebar Responsif", sql);
        Assert.Contains("Integrasi Komponen Grafik Statistik & Widget KPI Pelanggan", sql);
        Assert.Contains("Penyusunan REST API Endpoint Profil Pengguna & Preferensi Notifikasi", sql);
        Assert.Contains("Pengujian Unit & Integrasi Modul Autentikasi Pengguna", sql);
        Assert.Contains("Desain Arsitektur Database & Skema Tabel Transaksi Pembayaran", sql);
        Assert.Contains("Implementasi Webhook Handler Notifikasi Pembayaran Bank & E-Wallet", sql);
        Assert.Contains("Pembuatan Antarmuka Riwayat Transaksi & Filter Laporan Keuangan", sql);
        Assert.Contains("Integrasi Dialog Konfirmasi Pembayaran & QR Code Dynamic Generator", sql);
        Assert.Contains("Benchmark Uji Beban & Penanganan Concurrency High-Traffic Settlement", sql);

        // 6. Verify Old Elistec Users and Attendances are NOT in demo seed
        Assert.DoesNotContain("usr-syafix", sql);
        Assert.DoesNotContain("syafix.said@elistec.com", sql);
        Assert.DoesNotContain("INSERT INTO attendances", sql);
        Assert.DoesNotContain("INSERT INTO invoices", sql);

        _output.WriteLine($"03_demo_seed.sql verified successfully at: {sqlPath}");
    }
}
