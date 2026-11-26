-- ============================================================================
-- TRACKERKERJA MODERN (WORK TRACKER PRO)
-- DEFAULT DEMO SEED DATA
-- File: 03_demo_seed.sql
-- ============================================================================

-- 1. PERUSAHAAN DEMO (TENANT)
INSERT INTO companies (
    id, name, code, description, address, contact_email,
    enable_invoicing, enable_ticketing, enable_dms, created_at
) VALUES (
    1,
    'PT. Demo Aplikasi Sejahtera',
    'DEMOAPP',
    'Perusahaan Solusi Perangkat Lunak & Transformasi Digital Modern',
    'Jl. Jenderal Sudirman Kav. 52-53, SCBD, Jakarta Selatan',
    'kontak@demoaplikasisejahtera.co.id',
    true, true, true,
    CURRENT_TIMESTAMP - INTERVAL '30 days'
)
ON CONFLICT (id) DO UPDATE SET
    name = EXCLUDED.name,
    code = EXCLUDED.code,
    description = EXCLUDED.description,
    address = EXCLUDED.address,
    contact_email = EXCLUDED.contact_email,
    enable_invoicing = true,
    enable_ticketing = true,
    enable_dms = true;

-- 2. PENGGUNA DEMO (Frontend, Backend, Project Manager - Password: "Password123!")
-- Password Hash PBKDF2: qw2xPwG8h1xdet1VgvsuEA==:F0TntQXrz3Jcp65MQvMTpKUSd1/AsH+QT6AUB/Lsymc=
INSERT INTO asp_net_users (
    id, user_name, normalized_user_name, email, normalized_email, email_confirmed,
    password_hash, security_stamp, concurrency_stamp, phone_number,
    full_name, job_title, avatar_color, company_id, is_approved, approved_at, created_at
) VALUES 
(
    'usr-demo-ui',
    'user.ui@demo.com',
    'USER.UI@DEMO.COM',
    'user.ui@demo.com',
    'USER.UI@DEMO.COM',
    true,
    'qw2xPwG8h1xdet1VgvsuEA==:F0TntQXrz3Jcp65MQvMTpKUSd1/AsH+QT6AUB/Lsymc=',
    gen_random_uuid()::text,
    gen_random_uuid()::text,
    '081234567001',
    'Frontend UI Specialist',
    'Frontend Developer',
    '#3B82F6',
    1,
    true,
    CURRENT_TIMESTAMP - INTERVAL '30 days',
    CURRENT_TIMESTAMP - INTERVAL '30 days'
),
(
    'usr-demo-backend',
    'user.backend@demo.com',
    'USER.BACKEND@DEMO.COM',
    'user.backend@demo.com',
    'USER.BACKEND@DEMO.COM',
    true,
    'qw2xPwG8h1xdet1VgvsuEA==:F0TntQXrz3Jcp65MQvMTpKUSd1/AsH+QT6AUB/Lsymc=',
    gen_random_uuid()::text,
    gen_random_uuid()::text,
    '081234567002',
    'Backend API Engineer',
    'Backend Developer',
    '#10B981',
    1,
    true,
    CURRENT_TIMESTAMP - INTERVAL '30 days',
    CURRENT_TIMESTAMP - INTERVAL '30 days'
),
(
    'usr-demo-pm',
    'user.pm@demo.com',
    'USER.PM@DEMO.COM',
    'user.pm@demo.com',
    'USER.PM@DEMO.COM',
    true,
    'qw2xPwG8h1xdet1VgvsuEA==:F0TntQXrz3Jcp65MQvMTpKUSd1/AsH+QT6AUB/Lsymc=',
    gen_random_uuid()::text,
    gen_random_uuid()::text,
    '081234567003',
    'Project Manager Demo',
    'Project Manager',
    '#8B5CF6',
    1,
    true,
    CURRENT_TIMESTAMP - INTERVAL '30 days',
    CURRENT_TIMESTAMP - INTERVAL '30 days'
)
ON CONFLICT (id) DO UPDATE SET
    user_name = EXCLUDED.user_name,
    normalized_user_name = EXCLUDED.normalized_user_name,
    email = EXCLUDED.email,
    normalized_email = EXCLUDED.normalized_email,
    full_name = EXCLUDED.full_name,
    job_title = EXCLUDED.job_title,
    password_hash = EXCLUDED.password_hash,
    company_id = EXCLUDED.company_id,
    is_approved = EXCLUDED.is_approved;

-- Assign User Roles
INSERT INTO asp_net_user_roles (user_id, role_id) VALUES
('usr-demo-ui', 'r-member'),
('usr-demo-backend', 'r-member'),
('usr-demo-pm', 'r-pm'),
('usr-demo-pm', 'r-member')
ON CONFLICT (user_id, role_id) DO NOTHING;

-- 3. KLIEN DEMO UNTUK PROYEK
INSERT INTO clients (id, name, code, email, phone, contact_person, address, notes, is_active, company_id) VALUES
(10, 'PT Nusantara Mega Sentosa', 'NMS', 'procurement@megasentosa.co.id', '021-50821000', 'Bambang Sudiro', 'Menara Mega Sentosa Lt. 12, Jakarta Selatan', 'Klien korporat sistem portal layanan pelanggan', true, 1),
(11, 'PT Mitra Finansial Utama', 'MFU', 'billing@mitrafinansial.id', '021-39502200', 'Kartika Dewi', 'Gedung Bursa Efek Indonesia Tower 2, SCBD, Jakarta Selatan', 'Klien implementasi gateway integrasi pembayaran digital', true, 1)
ON CONFLICT (id) DO UPDATE SET
    name = EXCLUDED.name,
    code = EXCLUDED.code,
    company_id = EXCLUDED.company_id;

-- 4. PROYEK DEMO (2 PROYEK UNTUK PT. DEMO APLIKASI SEJAHTERA)
INSERT INTO projects (
    id, name, description, color, status, company_id,
    client_name, project_manager_id, budget, actual_cost, tags, use_budget, deadline, created_at
) VALUES
(
    1,
    'Sistem Portal Layanan Pelanggan & Dashboard Terpadu',
    'Pengembangan portal interaktif pelanggan terintegrasi dengan backend API service dan modul analitik operasional.',
    '#3B82F6',
    0,
    1,
    'PT Nusantara Mega Sentosa',
    'usr-demo-pm',
    150000000.00,
    45000000.00,
    'portal,frontend,dashboard,customer-service',
    true,
    CURRENT_TIMESTAMP + INTERVAL '60 days',
    CURRENT_TIMESTAMP - INTERVAL '15 days'
),
(
    2,
    'Gateway Integrasi API Pembayaran & Transaksi Digital',
    'Modernisasi middleware gateway pembayaran multi-channel, modul invoice otomatis, dan rekonsiliasi data transaksi.',
    '#10B981',
    0,
    1,
    'PT Mitra Finansial Utama',
    'usr-demo-pm',
    180000000.00,
    60000000.00,
    'backend,api,payment,gateway,settlement',
    true,
    CURRENT_TIMESTAMP + INTERVAL '90 days',
    CURRENT_TIMESTAMP - INTERVAL '20 days'
)
ON CONFLICT (id) DO UPDATE SET
    name = EXCLUDED.name,
    description = EXCLUDED.description,
    color = EXCLUDED.color,
    client_name = EXCLUDED.client_name,
    project_manager_id = EXCLUDED.project_manager_id,
    budget = EXCLUDED.budget,
    actual_cost = EXCLUDED.actual_cost,
    company_id = EXCLUDED.company_id;

-- 5. TUGAS DEMO REALISTIS (10 TUGAS: 5 TUGAS PROYEK 1, 5 TUGAS PROYEK 2)
INSERT INTO tasks (
    id, title, description, priority, status, progress, milestone, obstacle, solution, tags,
    project_id, category_id, assigned_to_user_id, created_by_user_id, parent_task_id, company_id,
    start_date, due_date, created_at, updated_at
) VALUES
-- Proyek 1: Tugas 1 s/d 5
(
    1,
    'Perancangan Wireframe & Design System Komponen Dashboard',
    'Menyiapkan komponen UI modern, typography, color palette Tailwind, dan tata letak responsive dashboard.',
    1, 2, 100,
    'Design & Architecture',
    'Penyesuaian konsistensi palette warna dark & light mode.',
    'Menstandarkan variabel semantic color di CSS layout.',
    'ui,figma,design-system',
    1, 2, 'usr-demo-ui', 'usr-demo-pm', NULL, 1,
    CURRENT_TIMESTAMP - INTERVAL '12 days',
    CURRENT_TIMESTAMP - INTERVAL '8 days',
    CURRENT_TIMESTAMP - INTERVAL '14 days',
    CURRENT_TIMESTAMP - INTERVAL '8 days'
),
(
    2,
    'Implementasi Layout Utama & Navigasi Sidebar Responsif',
    'Membangun antarmuka layout utama dengan navigasi sidebar dinamis, collapsible menu, dan header profil pengguna.',
    1, 2, 100,
    'Implementation & Coding',
    NULL,
    'Implementasi animasi sidebar dengan state persistence di local storage.',
    'layout,sidebar,frontend',
    1, 2, 'usr-demo-ui', 'usr-demo-pm', NULL, 1,
    CURRENT_TIMESTAMP - INTERVAL '8 days',
    CURRENT_TIMESTAMP - INTERVAL '4 days',
    CURRENT_TIMESTAMP - INTERVAL '10 days',
    CURRENT_TIMESTAMP - INTERVAL '4 days'
),
(
    3,
    'Integrasi Komponen Grafik Statistik & Widget KPI Pelanggan',
    'Menghubungkan chart visualisasi data pelanggan mingguan/bulanan dengan state management dan skeleton loading state.',
    2, 1, 65,
    'Implementation & Coding',
    'Data series pada resolusi mobile perlu peringkasan sumbu X.',
    'Mengaktifkan tooltips adaptif dan chart zooming pada layar kecil.',
    'chart,analytics,kpi',
    1, 2, 'usr-demo-ui', 'usr-demo-pm', NULL, 1,
    CURRENT_TIMESTAMP - INTERVAL '3 days',
    CURRENT_TIMESTAMP + INTERVAL '3 days',
    CURRENT_TIMESTAMP - INTERVAL '5 days',
    CURRENT_TIMESTAMP
),
(
    4,
    'Penyusunan REST API Endpoint Profil Pengguna & Preferensi Notifikasi',
    'Membuat endpoint CRUD profil, pengaturan notifikasi, dan upload avatar dengan validasi DTO ketat.',
    1, 2, 100,
    'Implementation & Coding',
    NULL,
    'Penggunaan ASP.NET FluentValidation & pipeline filter terpadu.',
    'api,profile,auth',
    1, 1, 'usr-demo-backend', 'usr-demo-pm', NULL, 1,
    CURRENT_TIMESTAMP - INTERVAL '10 days',
    CURRENT_TIMESTAMP - INTERVAL '5 days',
    CURRENT_TIMESTAMP - INTERVAL '12 days',
    CURRENT_TIMESTAMP - INTERVAL '5 days'
),
(
    5,
    'Pengujian Unit & Integrasi Modul Autentikasi Pengguna',
    'Menyusun pengujian unit controller profil, refresh token flow, dan validasi sesi keamanan frontend.',
    0, 0, 0,
    'Testing & QA Matrix',
    NULL,
    'Penyusunan test fixture xUnit dan WebApplicationFactory.',
    'testing,unit-test,xunit',
    1, 4, 'usr-demo-backend', 'usr-demo-pm', NULL, 1,
    CURRENT_TIMESTAMP + INTERVAL '1 days',
    CURRENT_TIMESTAMP + INTERVAL '7 days',
    CURRENT_TIMESTAMP - INTERVAL '2 days',
    CURRENT_TIMESTAMP
),
-- Proyek 2: Tugas 6 s/d 10
(
    6,
    'Desain Arsitektur Database & Skema Tabel Transaksi Pembayaran',
    'Merancang skema relasional tabel payment, ledger settlement, constraint foreign key, dan indeks performa query.',
    2, 2, 100,
    'Design & Architecture',
    NULL,
    'Normalisasi 3NF dan indeks komposit pada kolom tenant & tanggal transaksi.',
    'database,postgresql,schema',
    2, 1, 'usr-demo-backend', 'usr-demo-pm', NULL, 1,
    CURRENT_TIMESTAMP - INTERVAL '18 days',
    CURRENT_TIMESTAMP - INTERVAL '14 days',
    CURRENT_TIMESTAMP - INTERVAL '20 days',
    CURRENT_TIMESTAMP - INTERVAL '14 days'
),
(
    7,
    'Implementasi Webhook Handler Notifikasi Pembayaran Bank & E-Wallet',
    'Membangun listener webhook dengan verifikasi signature HMAC-SHA256, idempotency key, dan auto-retry mechanism.',
    3, 1, 70,
    'Implementation & Coding',
    'Idempotency key duplicate requests dari network timeout gateway.',
    'Redis/in-memory lock berdurasi 60 detik sebelum commit ledger.',
    'webhook,payment,idempotency',
    2, 1, 'usr-demo-backend', 'usr-demo-pm', NULL, 1,
    CURRENT_TIMESTAMP - INTERVAL '5 days',
    CURRENT_TIMESTAMP + INTERVAL '2 days',
    CURRENT_TIMESTAMP - INTERVAL '7 days',
    CURRENT_TIMESTAMP
),
(
    8,
    'Pembuatan Antarmuka Riwayat Transaksi & Filter Laporan Keuangan',
    'Membangun halaman data table riwayat transaksi dengan filter rentang tanggal, search keyword, dan pagination.',
    1, 1, 50,
    'Implementation & Coding',
    NULL,
    'Implementasi debounced search dan URL query parameter synchronizer.',
    'transactions,datatable,finance',
    2, 2, 'usr-demo-ui', 'usr-demo-pm', NULL, 1,
    CURRENT_TIMESTAMP - INTERVAL '4 days',
    CURRENT_TIMESTAMP + INTERVAL '4 days',
    CURRENT_TIMESTAMP - INTERVAL '6 days',
    CURRENT_TIMESTAMP
),
(
    9,
    'Integrasi Dialog Konfirmasi Pembayaran & QR Code Dynamic Generator',
    'Menampilkan modal pembayaran dengan countdown timer expired, QRIS dynamic display, dan auto-checking polling status.',
    2, 0, 0,
    'Implementation & Coding',
    NULL,
    'Integrasi modul QR canvas dengan event callback onSuccess.',
    'modal,qris,payment-dialog',
    2, 2, 'usr-demo-ui', 'usr-demo-pm', NULL, 1,
    CURRENT_TIMESTAMP + INTERVAL '2 days',
    CURRENT_TIMESTAMP + INTERVAL '8 days',
    CURRENT_TIMESTAMP - INTERVAL '3 days',
    CURRENT_TIMESTAMP
),
(
    10,
    'Benchmark Uji Beban & Penanganan Concurrency High-Traffic Settlement',
    'Melakukan load testing simulasi 500 RPS settlement transaksi, optimasi database pooling, dan rate limiting middleware.',
    2, 0, 0,
    'Testing & QA Matrix',
    NULL,
    'Konfigurasi pgBouncer dan ASP.NET Core ConcurrencyLimiter.',
    'load-testing,performance,k6',
    2, 1, 'usr-demo-backend', 'usr-demo-pm', NULL, 1,
    CURRENT_TIMESTAMP + INTERVAL '5 days',
    CURRENT_TIMESTAMP + INTERVAL '12 days',
    CURRENT_TIMESTAMP - INTERVAL '1 days',
    CURRENT_TIMESTAMP
)
ON CONFLICT (id) DO UPDATE SET
    title = EXCLUDED.title,
    description = EXCLUDED.description,
    priority = EXCLUDED.priority,
    status = EXCLUDED.status,
    progress = EXCLUDED.progress,
    milestone = EXCLUDED.milestone,
    obstacle = EXCLUDED.obstacle,
    solution = EXCLUDED.solution,
    tags = EXCLUDED.tags,
    project_id = EXCLUDED.project_id,
    category_id = EXCLUDED.category_id,
    assigned_to_user_id = EXCLUDED.assigned_to_user_id,
    created_by_user_id = EXCLUDED.created_by_user_id,
    company_id = EXCLUDED.company_id,
    start_date = EXCLUDED.start_date,
    due_date = EXCLUDED.due_date,
    updated_at = CURRENT_TIMESTAMP;

-- 6. PENGUMUMAN SELAMAT DATANG (WELCOME ANNOUNCEMENT)
INSERT INTO announcements (
    id, title, content, category, start_date, end_date,
    is_active, company_id, created_by_user_id, created_at
) VALUES (
    1,
    'Selamat Datang di TrackerKerja Modern (Demo Environment)',
    'Selamat datang di portal demo aplikasi TrackerKerja Modern. Anda dapat menjelajahi manajemen proyek, penugasan task SDLC, dan kolaborasi tim profesional dengan akun demo: Frontend (user.ui@demo.com), Backend (user.backend@demo.com), dan Project Manager (user.pm@demo.com) dengan kata sandi "Password123!".',
    'Pengumuman Umum',
    CURRENT_TIMESTAMP - INTERVAL '5 days',
    CURRENT_TIMESTAMP + INTERVAL '30 days',
    true,
    1,
    'usr-demo-pm',
    CURRENT_TIMESTAMP - INTERVAL '5 days'
)
ON CONFLICT (id) DO UPDATE SET
    title = EXCLUDED.title,
    content = EXCLUDED.content,
    is_active = EXCLUDED.is_active;

-- 7. SINKRONISASI SEQUENCE SERIAL POSTGRESQL SETELAH PENYISIPAN DATA EKSPLISIT
SELECT setval('companies_id_seq', (SELECT COALESCE(MAX(id), 1) FROM companies));
SELECT setval('clients_id_seq', (SELECT COALESCE(MAX(id), 1) FROM clients));
SELECT setval('projects_id_seq', (SELECT COALESCE(MAX(id), 1) FROM projects));
SELECT setval('tasks_id_seq', (SELECT COALESCE(MAX(id), 1) FROM tasks));
SELECT setval('announcements_id_seq', (SELECT COALESCE(MAX(id), 1) FROM announcements));

-- ============================================================================
-- DEFAULT SEEDING PT. DEMO APLIKASI SEJAHTERA SELESAI
-- ============================================================================
