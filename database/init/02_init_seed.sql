-- ============================================================================
-- TRACKERKERJA MODERN (WORK TRACKER PRO)
-- INITIAL SEED DATA
-- File: 02_init_seed.sql
-- ============================================================================

-- 1. Peran Pengguna (Roles)
INSERT INTO asp_net_roles (id, name, normalized_name, concurrency_stamp) VALUES
('r-admin', 'Administrator', 'ADMINISTRATOR', gen_random_uuid()::text),
('r-pm', 'Project Manager', 'PROJECT MANAGER', gen_random_uuid()::text),
('r-analyst', 'System Analyst', 'SYSTEM ANALYST', gen_random_uuid()::text),
('r-writer', 'Technical Writer', 'TECHNICAL WRITER', gen_random_uuid()::text),
('r-member', 'Member', 'MEMBER', gen_random_uuid()::text)
ON CONFLICT (id) DO NOTHING;

-- 2. Perusahaan Default MaktabIT (HQ Tenant)
INSERT INTO companies (id, name, code, description, address, contact_email, enable_invoicing, enable_ticketing, enable_dms) VALUES
(4, 'MaktabIT Technology', 'MAKTABIT', 'Technology & IT Solutions Provider', 'Jl. Kampung Melayu Kecil II No. 2 Rt 01/10, Bukit Duri, Tebet', 'zhavick@gmail.com', true, true, true)
ON CONFLICT (id) DO UPDATE SET
    name = EXCLUDED.name,
    code = EXCLUDED.code,
    description = EXCLUDED.description,
    address = EXCLUDED.address,
    contact_email = EXCLUDED.contact_email;

-- 3. Akun Administrator Bawaan (Password: AdminSecurePassword2026!)
-- Hash PBKDF2 Identity kompatibel atau temporary seeder
INSERT INTO asp_net_users (
    id, user_name, normalized_user_name, email, normalized_email, email_confirmed,
    password_hash, security_stamp, concurrency_stamp, phone_number,
    full_name, job_title, avatar_color, company_id, is_approved, approved_at
) VALUES (
    'usr-superadmin',
    'admin@trackerkerja.local',
    'ADMIN@TRACKERKERJA.LOCAL',
    'admin@trackerkerja.local',
    'ADMIN@TRACKERKERJA.LOCAL',
    true,
    '4zi3OUgjotjAs2nzBYuI+Q==:nQMCnhgNIE49LiIXV5vY8fZotmG7z3Dh+OWJ06hiXwA=', -- Valid PBKDF2 hash: AdminSecurePassword2026!
    gen_random_uuid()::text,
    gen_random_uuid()::text,
    '081234567890',
    'Super Administrator',
    'Lead Systems Architect',
    '#6366F1',
    4,
    true,
    CURRENT_TIMESTAMP
) ON CONFLICT (id) DO UPDATE SET password_hash = EXCLUDED.password_hash, company_id = 4, is_approved = true;

-- 3b. Akun Administrator Tambahan (admin@trackerkerja.com, Password: AdminSecure@2026!!)
INSERT INTO asp_net_users (
    id, user_name, normalized_user_name, email, normalized_email, email_confirmed,
    password_hash, security_stamp, concurrency_stamp, phone_number,
    full_name, job_title, avatar_color, company_id, is_approved, approved_at
) VALUES (
    'usr-admin-trackerkerja',
    'admin@trackerkerja.com',
    'ADMIN@TRACKERKERJA.COM',
    'admin@trackerkerja.com',
    'ADMIN@TRACKERKERJA.COM',
    true,
    'd//93NNMboAzcCEZVjXD/w==:c71w7+5w/iFXvQWBrHer6mYgABHLXAikkKVSfT2H5ZE=', -- Valid PBKDF2 hash: AdminSecure@2026!!
    gen_random_uuid()::text,
    gen_random_uuid()::text,
    '081298765432',
    'Administrator TrackerKerja',
    'System Administrator',
    '#4F46E5',
    4,
    true,
    CURRENT_TIMESTAMP
) ON CONFLICT (id) DO UPDATE SET password_hash = EXCLUDED.password_hash, company_id = 4, is_approved = true;

-- Assign Admin Role
INSERT INTO asp_net_user_roles (user_id, role_id) VALUES
('usr-superadmin', 'r-admin'),
('usr-admin-trackerkerja', 'r-admin')
ON CONFLICT (user_id, role_id) DO NOTHING;

-- 4. Master Prioritas
INSERT INTO master_priorities (id, name, color, icon, order_index, description, is_default) VALUES
(1, 'Low', '#10B981', 'arrow-down', 1, 'Prioritas rendah', false),
(2, 'Medium', '#F59E0B', 'minus', 2, 'Prioritas normal / sedang', true),
(3, 'High', '#EF4444', 'arrow-up', 3, 'Prioritas tinggi mendesak', false),
(4, 'Critical', '#881337', 'alert-circle', 4, 'Kendala kritis pemblokir operasional', false)
ON CONFLICT (id) DO NOTHING;

-- 5. Master Status Tugas
INSERT INTO master_statuses (id, name, color, is_done_state, order_index, description, is_default) VALUES
(1, 'Todo', '#6B7280', false, 1, 'Belum dikerjakan', true),
(2, 'InProgress', '#3B82F6', false, 2, 'Sedang dalam pengerjaan', false),
(3, 'Done', '#10B981', true, 3, 'Pekerjaan telah selesai', false),
(4, 'Overdue', '#EF4444', false, 4, 'Melewati batas waktu penyelesaian', false)
ON CONFLICT (id) DO NOTHING;

-- 6. Master Tonggak Pencapaian (SDLC Milestones)
INSERT INTO master_milestones (id, name, phase, color, icon, order_index, description, is_default) VALUES
(1, 'Requirement & Analysis', 'Planning', '#6366F1', 'file-text', 1, 'Fase analisis kebutuhan dan FSD', true),
(2, 'Design & Architecture', 'Design', '#8B5CF6', 'layout', 2, 'Fase perancangan UI/UX & arsitektur DB', false),
(3, 'Implementation & Coding', 'Development', '#3B82F6', 'code', 3, 'Fase implementasi kode software', false),
(4, 'Testing & QA Matrix', 'Testing', '#EC4899', 'check-square', 4, 'Fase pengujian mutu software E2E', false),
(5, 'Deployment & Go-Live', 'Release', '#10B981', 'rocket', 5, 'Fase rilis produksi dan delivery', false)
ON CONFLICT (id) DO NOTHING;

-- 7. Kategori Pekerjaan Awal
INSERT INTO categories (id, name, color, description) VALUES
(1, 'Backend & API', '#3B82F6', 'Pengembangan API, database, dan arsitektur server'),
(2, 'Frontend & UI', '#10B981', 'Pengembangan antarmuka Next.js dan Tailwind CSS'),
(3, 'DevOps & Cloud', '#F59E0B', 'Container Docker, CI/CD, dan infrastruktur server'),
(4, 'QA & Testing', '#EC4899', 'Pengujian mutu perangkat lunak dan E2E test cases'),
(5, 'Documentation', '#8B5CF6', 'Dokumentasi teknis, user manual, dan SOP')
ON CONFLICT (id) DO NOTHING;

-- 7b. Master Data Kategori Item Jasa & Produk
INSERT INTO master_item_categories (id, name, code, color, icon, order_index, description, is_active, company_id) VALUES
(1, 'Jasa Pengembangan', 'DEV', '#3B82F6', 'code', 1, 'Pengembangan aplikasi, website, modul sistem, dan integrasi API.', true, NULL),
(2, 'Desain & Kreatif', 'DESIGN', '#EC4899', 'palette', 2, 'Desain UI/UX, prototipe figma, ilustrasi grafis, dan aset media visual.', true, NULL),
(3, 'Quality Assurance', 'QA', '#10B981', 'check-circle', 3, 'Pengujian fungsional, performa, otomatisasi QA, dan security audit.', true, NULL),
(4, 'Pemeliharaan & SLA', 'MAINT', '#F59E0B', 'wrench', 4, 'Dukungan operasional berkelanjutan, pemeliharaan bugfix, dan SLA server berkala.', true, NULL),
(5, 'Produk & Lisensi', 'PROD', '#8B5CF6', 'box', 5, 'Lisensi software, paket produk jadi, dan langganan sistem.', true, NULL),
(6, 'Konsultasi IT', 'CONSULT', '#06B6D4', 'lightbulb', 6, 'Konsultasi arsitektur sistem, audit teknologi, dan advis teknis.', true, NULL),
(7, 'Cloud & Infrastruktur', 'CLOUD', '#6366F1', 'cloud', 7, 'Penyewaan server hosting, cloud VPS, domain, dan infrastruktur devops.', true, NULL),
(8, 'Lainnya', 'OTHER', '#64748B', 'tag', 8, 'Kategori umum operasional atau jasa lain-lain.', true, NULL)
ON CONFLICT (id) DO NOTHING;

-- 8. Pengaturan Sistem Global 4-Tab (Default Settings)
INSERT INTO system_settings (key, value, description) VALUES
('App:PublicBaseUrl', 'http://localhost:3000', 'URL publik aplikasi frontend Next.js'),
('App:EnableSwaggerInProd', 'false', 'Izinkan akses OpenAPI Swagger di lingkungan production'),
('Security:SessionTimeoutMinutes', '60', 'Batas inaktivitas pengguna sebelum auto-logout (menit)'),
('Security:SessionWarningBeforeMinutes', '5', 'Waktu peringatan sebelum sesi kedaluwarsa (menit)'),
('Sync:MasterHostUrl', 'https://central.trackerkerja.local', 'Host server induk untuk sinkronisasi multi-instance'),
('Sync:AutoSyncIntervalMinutes', '60', 'Interval sinkronisasi data otomatis antar instance (menit)'),
('Sync_ApiKey', 'TRACKERKERJA-SYNC-APIKEY-PROD-2026-SECURE', 'Kunci Otorisasi REST API Sinkronisasi Multi-Instance'),
('Database:VacuumSchedule', 'Weekly', 'Jadwal otomatis pemeliharaan pembersihan database VACUUM'),
('Smtp:Host', 'smtp.gmail.com', 'Alamat host mail server SMTP'),
('Smtp:Port', '587', 'Port server SMTP'),
('Smtp:EnableSsl', 'true', 'Gunakan koneksi terenkripsi SSL/TLS'),
('Gamification:RequireMonthlyLoginForBadgeUnlock', 'true', 'Syarat login bulanan untuk membuka badge'),
('Gamification:MonthlyBadgeUnlockDaysThreshold', '22', 'Target hari login per bulan untuk unlock badge'),
('Gamification:BadgeDirectPointsEnabled', 'false', 'Apakah badge langsung menambahkan poin tanpa syarat login bulanan'),
('Gamification:DailyCheckInPoints', '10', 'Poin reward per daily check-in'),
('Gamification:MonthlyMilestonePoints', '500', 'Bonus poin streak 30 hari milestone'),
('Gamification:EnableRewardClaims', 'true', 'Status aktif/nonaktif modul klaim hadiah')
ON CONFLICT (key) DO NOTHING;

-- 9. Template Email Event Bawaan
INSERT INTO email_templates (id, event_code, event_name, category, subject, body_html, available_variables, is_active) VALUES
(1, 'ADMIN_NEW_USER_ALERT', 'Pemberitahuan Pendaftar Baru', 'Auth', 'Pendaftaran Baru Memerlukan Persetujuan - {UserFullName}', 
 '<h3>Pendaftaran Pengguna Baru</h3><p>Pengguna baru <strong>{UserFullName}</strong> ({UserEmail}) telah mendaftar dengan kode perusahaan <strong>{CompanyCode}</strong> dan menunggu persetujuan Anda.</p>',
 '{UserFullName},{UserEmail},{CompanyCode},{RegisterDate}', true),
(2, 'USER_APPROVED', 'Akun Disetujui', 'Auth', 'Selamat! Akun TrackerKerja Anda Telah Disetujui',
 '<h3>Akun Anda Aktif!</h3><p>Halo {UserFullName}, pendaftaran Anda di <strong>{CompanyName}</strong> telah disetujui. Anda dapat masuk ke aplikasi sekarang.</p>',
 '{UserFullName},{CompanyName},{LoginUrl}', true),
(3, 'PASSWORD_RESET', 'Permintaan Reset Kata Sandi', 'Security', 'Instruksi Pengaturan Ulang Kata Sandi TrackerKerja',
 '<h3>Reset Kata Sandi</h3><p>Klik tautan berikut untuk mereset kata sandi Anda: <a href="{ResetUrl}">Reset Password</a>. Tautan berlaku 15 menit.</p>',
 '{UserFullName},{ResetUrl},{TokenLifespan}', true)
ON CONFLICT (id) DO NOTHING;

-- 10. Master Badges Awal & 15 Lencana Baru Super Kreatif (Kisaran Nilai Poin: 10 - 100)
INSERT INTO master_badges (id, code, name, description, category, icon, color, points, rarity, trigger_type, trigger_threshold) VALUES
(1, 'BADGE_FIRST_TASK', 'First Step Master', 'Menyelesaikan tugas pertama Anda', 'Productivity', 'award', '#10B981', 15, 1, 1, 1),
(2, 'BADGE_STREAK_7', 'Consistency Flame', 'Check-in 7 hari berturut-turut tanpa putus', 'Attendance', 'flame', '#F59E0B', 30, 1, 2, 7),
(3, 'BADGE_STREAK_30', 'Monthly Champion', 'Check-in 30 hari penuh dalam satu bulan kalender', 'Attendance', 'crown', '#EC4899', 80, 3, 2, 30),
(4, 'BADGE_TIME_100H', 'Century Logger', 'Mencatat lebih dari 100 jam kerja di timesheet', 'Timesheet', 'clock', '#8B5CF6', 60, 2, 3, 360000),
(43, 'NIGHT_OWL', 'Burung Hantu Malam', 'Selesaikan tugas berkualitas tinggi pada jam malam atau sesi lembur di atas pukul 21:00.', 'Timesheet', 'moon', '#8B5CF6', 25, 1, 1, 1),
(44, 'EARLY_BIRD', 'Rajin Subuh (Early Bird)', 'Lakukan presensi kerja Clock-In sebelum pukul 07:30 pagi.', 'Presensi', 'sun', '#F59E0B', 25, 1, 1, 1),
(45, 'TIME_LORD', 'Pengendali Waktu (Time Lord)', 'Catat minimal 15 sesi timesheet dengan durasi terencana tanpa jeda kosong.', 'Timesheet', 'hourglass', '#06B6D4', 50, 2, 1, 15),
(46, 'SPRINT_CHAMPION', 'Kampiun Sprint Cepat', 'Selesaikan minimal 3 tugas berstatus Done dalam kurun waktu 1 hari yang sama.', 'Tugas', 'zap', '#EC4899', 75, 3, 1, 3),
(47, 'BUG_HUNTER', 'Pemburu Kutu Kode (Bug Hunter)', 'Tuntaskan tugas yang memuat kendala bug, fix, atau penyelesaian isu teknis.', 'Tugas', 'shield-alert', '#EF4444', 45, 2, 1, 1),
(48, 'CLEAN_SWEEPER', 'Sapu Bersih Backlog', 'Tuntaskan semua sub-tugas yang terdaftar hingga mencapai 100% tuntas.', 'Tugas', 'sparkles', '#10B981', 50, 2, 1, 1),
(49, 'DOCUMENTATION_GURU', 'Kamus Berjalan (Doc Guru)', 'Buat catatan kerja (WorkNotes) yang dilengkapi lampiran berkas dokumen/gambar.', 'Catatan', 'paperclip', '#6366F1', 50, 2, 1, 1),
(50, 'MARATHONER', 'Pelari Maraton Fokus', 'Selesaikan sesi fokus kerja timesheet berdurasi minimal 3 jam berturut-turut tanpa jeda.', 'Timesheet', 'flame', '#F97316', 75, 3, 1, 1),
(51, 'PERFECT_ATTENDANCE', 'Presensi Tanpa Cela', 'Catat kehadiran kerja sebanyak 20 hari tanpa ada status terlambat atau alpa.', 'Presensi', 'award', '#10B981', 85, 3, 1, 20),
(52, 'TASK_CRUSHER', 'Penghancur Target Urgent', 'Selesaikan tugas berprioritas Urgent / High dengan sukses tepat waktu.', 'Tugas', 'target', '#DC2626', 50, 2, 1, 1),
(53, 'TEAM_CATALYST', 'Katalisator Tim', 'Berkontribusi aktif dan menyelesaikan tugas di minimal 2 proyek berbeda.', 'Prestasi', 'users', '#3B82F6', 75, 3, 1, 2),
(54, 'CONSISTENCY_KING', 'Raja Konsistensi 21 Hari', 'Pertahankan streak daily check-in selama 21 hari pembentukan kebiasaan emas.', 'Streak', 'crown', '#EAB308', 95, 4, 1, 21),
(55, 'MILESTONE_MASTER', 'Penakluk Milestone', 'Selesaikan tugas yang terhubung langsung dengan target Milestone proyek.', 'Prestasi', 'flag', '#8B5CF6', 50, 2, 1, 1),
(56, 'ZEN_WORKER', 'Fokus Zen Bebas Hambatan', 'Selesaikan 10 tugas kerja dengan lancar tanpa hambatan.', 'Tugas', 'smile', '#06B6D4', 50, 2, 1, 10),
(57, 'LIFELONG_LEARNER', 'Pembelajar Sejati', 'Tulis catatan kerja bertema riset, SOP, panduan teknis, atau dokumentasi arsitektur.', 'Catatan', 'book-marked', '#14B8A6', 45, 2, 1, 1)
ON CONFLICT (id) DO NOTHING;

-- 11. Katalog Hadiah Awal (Reward Items)
INSERT INTO reward_items (id, name, description, point_cost, stock, category, icon, color) VALUES
(1, 'Voucher GoPay Rp 50.000', 'Saldo saldo e-wallet GoPay ditransfer ke nomor terdaftar', 500, 20, 'E-Wallet', 'wallet', '#10B981'),
(2, 'Voucher OVO Rp 50.000', 'Saldo saldo e-wallet OVO ditransfer ke nomor terdaftar', 500, 20, 'E-Wallet', 'wallet', '#8B5CF6'),
(3, 'Pulsa Seluler Rp 100.000', 'Pulsa all operator (Telkomsel, Indosat, XL)', 1000, 15, 'Pulsa', 'smartphone', '#3B82F6'),
(4, 'Tumbler Stainless Eksklusif', 'Tumbler termos kopi branding Work Tracker Pro', 1500, 10, 'Merchandise', 'coffee', '#F59E0B')
ON CONFLICT (id) DO NOTHING;

-- 11b. Master Data Clients Awal
INSERT INTO clients (id, name, code, email, phone, contact_person, address, tax_id, notes, is_active, company_id, source_company_id) VALUES
(1, 'PT Tugu Pratama Indonesia Tbk (Tugu Insurance)', 'TUGU', 'finance@tugu.com', '021-52961777', 'Divisi IT & Finance Settlement', 'Wisma Tugu I, Jl. H.R. Rasuna Said Kav. C8-9, Kuningan, Jakarta Selatan', '01.308.524.6-093.000', 'Klien utama proyek TCES & TICS Settlement', true, 4, NULL),
(2, 'PT Sinar Mandiri Korporindo', 'SMK', 'finance@sinarmandiri.co.id', '021-29881100', 'Budi Hartono (VP Finance)', 'Menara Sudirman Lt. 18, Jl. Jend. Sudirman Kav. 60, Jakarta Selatan', '02.419.882.1-077.000', 'Klien korporat implementasi ERP & modul penagihan', true, 4, NULL),
(3, 'MaktabIT Technology', 'CL-MAKTABIT', 'zhavick@gmail.com', '021-5550100', 'Corporate Secretariat', 'Jl. Kampung Melayu Kecil II No. 2 Rt 01/10, Bukit Duri, Tebet', NULL, 'Diambil dari Master Perusahaan', true, 4, 4)
ON CONFLICT (id) DO UPDATE SET name = EXCLUDED.name, code = EXCLUDED.code, company_id = EXCLUDED.company_id, source_company_id = EXCLUDED.source_company_id;

-- 12. Sinkronisasi Sequence SERIAL setelah insert ID eksplisit
SELECT setval('companies_id_seq', (SELECT COALESCE(MAX(id), 1) FROM companies));
SELECT setval('clients_id_seq', (SELECT COALESCE(MAX(id), 1) FROM clients));
SELECT setval('master_priorities_id_seq', (SELECT COALESCE(MAX(id), 1) FROM master_priorities));
SELECT setval('master_statuses_id_seq', (SELECT COALESCE(MAX(id), 1) FROM master_statuses));
SELECT setval('master_milestones_id_seq', (SELECT COALESCE(MAX(id), 1) FROM master_milestones));
SELECT setval('categories_id_seq', (SELECT COALESCE(MAX(id), 1) FROM categories));
SELECT setval('master_item_categories_id_seq', (SELECT COALESCE(MAX(id), 1) FROM master_item_categories));
SELECT setval('email_templates_id_seq', (SELECT COALESCE(MAX(id), 1) FROM email_templates));
SELECT setval('master_badges_id_seq', (SELECT COALESCE(MAX(id), 1) FROM master_badges));
SELECT setval('reward_items_id_seq', (SELECT COALESCE(MAX(id), 1) FROM reward_items));
