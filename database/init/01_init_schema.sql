-- ============================================================================
-- TRACKERKERJA MODERN (WORK TRACKER PRO)
-- POSTGRESQL 16+ DATABASE INITIALIZATION SCHEMA
-- File: 01_init_schema.sql
-- ============================================================================

CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- ============================================================================
-- 1. TABEL COMPANIES (TENANT ORGANISASI)
-- ============================================================================
CREATE TABLE IF NOT EXISTS companies (
    id SERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL,
    code VARCHAR(50) UNIQUE NOT NULL,
    description VARCHAR(500),
    address VARCHAR(300),
    contact_email VARCHAR(150),
    enable_dms BOOLEAN NOT NULL DEFAULT TRUE,
    enable_ticketing BOOLEAN NOT NULL DEFAULT TRUE,
    enable_invoicing BOOLEAN NOT NULL DEFAULT TRUE,
    enable_workload BOOLEAN NOT NULL DEFAULT TRUE,
    enable_sign_off BOOLEAN NOT NULL DEFAULT TRUE,
    created_by_company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
    created_by_user_id VARCHAR(450),
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================================
-- 2. TABEL ASP_NET_USERS (IDENTITY & PROFIL PENGGUNA)
-- ============================================================================
CREATE TABLE IF NOT EXISTS asp_net_users (
    id VARCHAR(450) PRIMARY KEY,
    user_name VARCHAR(256),
    normalized_user_name VARCHAR(256),
    email VARCHAR(256),
    normalized_email VARCHAR(256),
    email_confirmed BOOLEAN NOT NULL DEFAULT FALSE,
    password_hash TEXT,
    security_stamp TEXT,
    concurrency_stamp TEXT,
    phone_number VARCHAR(50),
    phone_number_confirmed BOOLEAN NOT NULL DEFAULT FALSE,
    two_factor_enabled BOOLEAN NOT NULL DEFAULT FALSE,
    lockout_end TIMESTAMPTZ,
    lockout_enabled BOOLEAN NOT NULL DEFAULT TRUE,
    access_failed_count INTEGER NOT NULL DEFAULT 0,
    -- Bidang Khusus TrackerKerja
    full_name VARCHAR(150) NOT NULL,
    job_title VARCHAR(100) NOT NULL DEFAULT 'Member',
    avatar_color VARCHAR(7) NOT NULL DEFAULT '#6366F1',
    profile_picture_url VARCHAR(300),
    cover_picture_url VARCHAR(300),
    gender VARCHAR(30),
    religion VARCHAR(50),
    hobby VARCHAR(500),
    company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
    is_approved BOOLEAN NOT NULL DEFAULT FALSE,
    approved_at TIMESTAMPTZ,
    approved_by_user_id VARCHAR(450),
    rejection_reason VARCHAR(500),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    resigned_at TIMESTAMPTZ,
    resignation_reason VARCHAR(500),
    last_login_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS user_careers (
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
);
CREATE INDEX IF NOT EXISTS ix_user_careers_user_id ON user_careers(user_id);

CREATE TABLE IF NOT EXISTS user_skills (
    id SERIAL PRIMARY KEY,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    name VARCHAR(120) NOT NULL,
    percentage INTEGER NOT NULL DEFAULT 0,
    order_index INTEGER NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_user_skills_user_id ON user_skills(user_id);

-- ============================================================================
-- 3. TABEL ASP_NET_ROLES, USER_ROLES & REFRESH TOKENS
-- ============================================================================
CREATE TABLE IF NOT EXISTS asp_net_roles (
    id VARCHAR(450) PRIMARY KEY,
    name VARCHAR(256),
    normalized_name VARCHAR(256),
    concurrency_stamp TEXT
);

CREATE TABLE IF NOT EXISTS asp_net_user_roles (
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    role_id VARCHAR(450) NOT NULL REFERENCES asp_net_roles(id) ON DELETE CASCADE,
    PRIMARY KEY (user_id, role_id)
);

CREATE TABLE IF NOT EXISTS asp_net_role_claims (
    id SERIAL PRIMARY KEY,
    role_id VARCHAR(450) NOT NULL REFERENCES asp_net_roles(id) ON DELETE CASCADE,
    claim_type TEXT,
    claim_value TEXT
);

CREATE TABLE IF NOT EXISTS asp_net_user_claims (
    id SERIAL PRIMARY KEY,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    claim_type TEXT,
    claim_value TEXT
);

CREATE TABLE IF NOT EXISTS asp_net_user_logins (
    login_provider VARCHAR(128) NOT NULL,
    provider_key VARCHAR(128) NOT NULL,
    provider_display_name TEXT,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    PRIMARY KEY (login_provider, provider_key)
);

CREATE TABLE IF NOT EXISTS asp_net_user_tokens (
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    login_provider VARCHAR(128) NOT NULL,
    name VARCHAR(128) NOT NULL,
    value TEXT,
    PRIMARY KEY (user_id, login_provider, name)
);

CREATE TABLE IF NOT EXISTS user_refresh_tokens (
    id SERIAL PRIMARY KEY,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    token VARCHAR(255) NOT NULL UNIQUE,
    jwt_id VARCHAR(255) NOT NULL,
    is_used BOOLEAN NOT NULL DEFAULT FALSE,
    is_revoked BOOLEAN NOT NULL DEFAULT FALSE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    expires_at TIMESTAMPTZ NOT NULL
);

-- ============================================================================
-- 4. TABEL MASTER DATA & REFERENSI
-- ============================================================================
CREATE TABLE IF NOT EXISTS master_priorities (
    id SERIAL PRIMARY KEY,
    name VARCHAR(50) NOT NULL,
    color VARCHAR(7) NOT NULL DEFAULT '#6366F1',
    icon VARCHAR(50) NOT NULL DEFAULT 'flag',
    order_index INTEGER NOT NULL DEFAULT 0,
    description VARCHAR(200),
    is_default BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS master_statuses (
    id SERIAL PRIMARY KEY,
    name VARCHAR(50) NOT NULL,
    color VARCHAR(7) NOT NULL DEFAULT '#6366F1',
    is_done_state BOOLEAN NOT NULL DEFAULT FALSE,
    order_index INTEGER NOT NULL DEFAULT 0,
    description VARCHAR(200),
    is_default BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS master_milestones (
    id SERIAL PRIMARY KEY,
    name VARCHAR(50) NOT NULL,
    phase VARCHAR(50) NOT NULL,
    color VARCHAR(7) NOT NULL DEFAULT '#6366F1',
    icon VARCHAR(50) NOT NULL DEFAULT 'milestone',
    order_index INTEGER NOT NULL DEFAULT 0,
    description VARCHAR(200),
    is_default BOOLEAN NOT NULL DEFAULT FALSE
);

CREATE TABLE IF NOT EXISTS categories (
    id SERIAL PRIMARY KEY,
    name VARCHAR(100) NOT NULL,
    color VARCHAR(7) NOT NULL DEFAULT '#6366F1',
    description VARCHAR(500),
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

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

CREATE TABLE IF NOT EXISTS system_settings (
    key VARCHAR(100) PRIMARY KEY,
    value TEXT NOT NULL,
    description VARCHAR(250),
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS email_templates (
    id SERIAL PRIMARY KEY,
    event_code VARCHAR(100) UNIQUE NOT NULL,
    event_name VARCHAR(200) NOT NULL,
    category VARCHAR(50),
    subject VARCHAR(300) NOT NULL,
    body_html TEXT NOT NULL,
    available_variables VARCHAR(1000),
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    updated_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================================
-- 5. TABEL PROJECTS (PROYEK & FINANSIAL)
-- ============================================================================
CREATE TABLE IF NOT EXISTS projects (
    id SERIAL PRIMARY KEY,
    name VARCHAR(200) NOT NULL,
    description TEXT,
    color VARCHAR(7) NOT NULL DEFAULT '#6366F1',
    status INTEGER NOT NULL DEFAULT 0, -- 0=Active, 1=Completed, 2=Archived
    company_id INTEGER REFERENCES companies(id) ON DELETE CASCADE,
    client_company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
    is_shared_with_client BOOLEAN NOT NULL DEFAULT FALSE,
    client_name VARCHAR(150),
    project_manager_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    budget NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    actual_cost NUMERIC(18,2) NOT NULL DEFAULT 0.00,
    tags VARCHAR(200),
    use_budget BOOLEAN NOT NULL DEFAULT FALSE,
    deadline TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS project_shared_companies (
    id SERIAL PRIMARY KEY,
    project_id INTEGER NOT NULL REFERENCES projects(id) ON DELETE CASCADE,
    company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
    shared_by_user_id VARCHAR(450),
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_project_shared_company UNIQUE (project_id, company_id)
);
CREATE INDEX IF NOT EXISTS ix_project_shared_companies_project_id ON project_shared_companies(project_id);
CREATE INDEX IF NOT EXISTS ix_project_shared_companies_company_id ON project_shared_companies(company_id);

-- ============================================================================
-- 6. TABEL TASKS (MANAJEMEN TUGAS & SUB-TUGAS)
-- ============================================================================
CREATE TABLE IF NOT EXISTS tasks (
    id SERIAL PRIMARY KEY,
    title VARCHAR(500) NOT NULL,
    description TEXT,
    priority INTEGER NOT NULL DEFAULT 1, -- 0=Low, 1=Medium, 2=High, 3=Critical
    status INTEGER NOT NULL DEFAULT 0,   -- 0=Todo, 1=InProgress, 2=Done, 3=Overdue
    progress INTEGER NOT NULL DEFAULT 0, -- 0 sampai 100
    milestone VARCHAR(100),
    obstacle TEXT,
    solution TEXT,
    tags VARCHAR(200),
    project_id INTEGER REFERENCES projects(id) ON DELETE SET NULL,
    category_id INTEGER REFERENCES categories(id) ON DELETE SET NULL,
    assigned_to_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    created_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    parent_task_id INTEGER REFERENCES tasks(id) ON DELETE CASCADE,
    company_id INTEGER REFERENCES companies(id) ON DELETE CASCADE,
    start_date TIMESTAMPTZ,
    due_date TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================================
-- 7. TABEL SESSIONS (TIMESHEET & MULTI-TIMER)
-- ============================================================================
CREATE TABLE IF NOT EXISTS sessions (
    id SERIAL PRIMARY KEY,
    task_id INTEGER NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    start_time TIMESTAMPTZ NOT NULL,
    end_time TIMESTAMPTZ, -- NULL = Live timer aktif berjalan
    duration BIGINT NOT NULL DEFAULT 0, -- Detik
    notes VARCHAR(1000),
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================================
-- 8. TABEL ATTENDANCES (PRESENSI KERJA)
-- ============================================================================
CREATE TABLE IF NOT EXISTS attendances (
    id SERIAL PRIMARY KEY,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    date DATE NOT NULL,
    type INTEGER NOT NULL DEFAULT 1, -- 1=Present, 2=Leave, 3=Sick, 4=Permission, 5=BusinessTrip, 6=Holiday
    work_location INTEGER NOT NULL DEFAULT 1, -- 1=WFO, 2=WFH, 3=Dinas, 4=Remote
    clock_in TIMESTAMPTZ,
    clock_out TIMESTAMPTZ,
    total_hours DOUBLE PRECISION NOT NULL DEFAULT 0.0,
    leave_reason VARCHAR(200),
    notes VARCHAR(500),
    status INTEGER NOT NULL DEFAULT 1,
    approved_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_attendance_user_date UNIQUE (user_id, date)
);

-- ============================================================================
-- 9. TABEL NOTES & NOTE_ATTACHMENTS
-- ============================================================================
CREATE TABLE IF NOT EXISTS notes (
    id SERIAL PRIMARY KEY,
    title VARCHAR(200) NOT NULL,
    content_html TEXT NOT NULL,
    category VARCHAR(50) NOT NULL DEFAULT 'General',
    color VARCHAR(7) NOT NULL DEFAULT '#6366F1',
    is_pinned BOOLEAN NOT NULL DEFAULT FALSE,
    author_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    task_id INTEGER REFERENCES tasks(id) ON DELETE SET NULL,
    company_id INTEGER REFERENCES companies(id) ON DELETE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS note_attachments (
    id SERIAL PRIMARY KEY,
    note_id INTEGER NOT NULL REFERENCES notes(id) ON DELETE CASCADE,
    file_name VARCHAR(255) NOT NULL,
    file_path VARCHAR(500) NOT NULL,
    file_size BIGINT NOT NULL,
    content_type VARCHAR(100),
    file_extension VARCHAR(20),
    uploaded_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    uploaded_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================================
-- 10. TABEL GAMIFIKASI, BADGES & REWARDS
-- ============================================================================
CREATE TABLE IF NOT EXISTS master_badges (
    id SERIAL PRIMARY KEY,
    code VARCHAR(50) UNIQUE NOT NULL,
    name VARCHAR(100) NOT NULL,
    description VARCHAR(255),
    category VARCHAR(50),
    icon VARCHAR(100) NOT NULL,
    color VARCHAR(50) NOT NULL,
    points INTEGER NOT NULL DEFAULT 0,
    rarity INTEGER NOT NULL DEFAULT 1, -- 1=Common, 2=Rare, 3=Epic, 4=Legendary
    trigger_type INTEGER NOT NULL DEFAULT 0,
    trigger_threshold INTEGER NOT NULL DEFAULT 1,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    order_index INTEGER NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS user_badges (
    id SERIAL PRIMARY KEY,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    badge_id INTEGER NOT NULL REFERENCES master_badges(id) ON DELETE CASCADE,
    unlocked_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    is_featured BOOLEAN NOT NULL DEFAULT FALSE,
    awarded_by VARCHAR(450),
    CONSTRAINT uq_user_badge UNIQUE (user_id, badge_id)
);

CREATE TABLE IF NOT EXISTS user_badge_snapshots (
    id SERIAL PRIMARY KEY,
    snapshot_batch_id VARCHAR(100) NOT NULL,
    reset_mode VARCHAR(50) NOT NULL DEFAULT 'transactional',
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    badge_id INTEGER NOT NULL REFERENCES master_badges(id) ON DELETE CASCADE,
    original_unlocked_at TIMESTAMPTZ NOT NULL,
    is_featured BOOLEAN NOT NULL DEFAULT FALSE,
    awarded_by VARCHAR(450),
    snapshot_created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    is_restored BOOLEAN NOT NULL DEFAULT FALSE,
    restored_at TIMESTAMPTZ,
    restored_by VARCHAR(450)
);

CREATE TABLE IF NOT EXISTS daily_check_ins (
    id SERIAL PRIMARY KEY,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    check_in_date DATE NOT NULL,
    check_in_time TIMESTAMPTZ NOT NULL,
    points_earned INTEGER NOT NULL DEFAULT 10,
    streak_day INTEGER NOT NULL DEFAULT 1,
    is_monthly_milestone BOOLEAN NOT NULL DEFAULT FALSE,
    notes VARCHAR(255),
    CONSTRAINT uq_daily_checkin UNIQUE (user_id, check_in_date)
);

CREATE TABLE IF NOT EXISTS reward_items (
    id SERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL,
    description VARCHAR(500),
    point_cost INTEGER NOT NULL,
    stock INTEGER NOT NULL DEFAULT 10,
    category VARCHAR(50) NOT NULL DEFAULT 'Voucher',
    image_url VARCHAR(300),
    icon VARCHAR(100) NOT NULL DEFAULT 'gift',
    color VARCHAR(50) NOT NULL DEFAULT 'indigo',
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    is_monthly_milestone_reward BOOLEAN NOT NULL DEFAULT FALSE,
    order_index INTEGER NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS reward_claims (
    id SERIAL PRIMARY KEY,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    reward_item_id INTEGER NOT NULL REFERENCES reward_items(id) ON DELETE CASCADE,
    points_spent INTEGER NOT NULL,
    point_value_snapshot NUMERIC(18,2) NOT NULL DEFAULT 100.00,
    rupiah_equivalent NUMERIC(18,2) NOT NULL,
    status INTEGER NOT NULL DEFAULT 0, -- 0=Pending, 1=Approved, 2=Rejected
    user_notes VARCHAR(500),
    admin_notes VARCHAR(500),
    claimed_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    processed_at TIMESTAMPTZ,
    processed_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL
);

-- ============================================================================
-- 11. TABEL PENGUMUMAN (ANNOUNCEMENTS)
-- ============================================================================
CREATE TABLE IF NOT EXISTS announcements (
    id SERIAL PRIMARY KEY,
    title VARCHAR(200) NOT NULL,
    content TEXT NOT NULL,
    type VARCHAR(50) NOT NULL DEFAULT 'Pengumuman Umum', -- 'Informasi Penting' / 'Pengumuman Umum'
    start_date TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    end_date TIMESTAMPTZ NOT NULL,
    announcement_date TIMESTAMPTZ,
    is_active BOOLEAN NOT NULL DEFAULT TRUE,
    company_id INTEGER REFERENCES companies(id) ON DELETE CASCADE, -- NULL = Global untuk semua
    created_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS user_announcement_reads (
    id SERIAL PRIMARY KEY,
    announcement_id INTEGER NOT NULL REFERENCES announcements(id) ON DELETE CASCADE,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    dont_show_again BOOLEAN NOT NULL DEFAULT FALSE,
    read_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_user_announcement_read UNIQUE (announcement_id, user_id)
);

-- ============================================================================
-- 12. TABEL LOGGING, AUDIT & TOOLS
-- ============================================================================
CREATE TABLE IF NOT EXISTS audit_logs (
    id BIGSERIAL PRIMARY KEY,
    user_id VARCHAR(450),
    user_email VARCHAR(256),
    user_name VARCHAR(150),
    controller_name VARCHAR(100),
    action_name VARCHAR(100),
    http_method VARCHAR(10),
    path VARCHAR(500),
    query_string VARCHAR(1000),
    ip_address VARCHAR(50),
    status_code INTEGER,
    duration_ms INTEGER,
    timestamp TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    details JSONB
);

CREATE TABLE IF NOT EXISTS json_histories (
    id SERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL,
    content JSONB NOT NULL,
    task_id INTEGER REFERENCES tasks(id) ON DELETE SET NULL,
    user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS sql_histories (
    id SERIAL PRIMARY KEY,
    name VARCHAR(150) NOT NULL,
    content TEXT NOT NULL,
    dialect VARCHAR(50) DEFAULT 'PostgreSQL',
    task_id INTEGER REFERENCES tasks(id) ON DELETE SET NULL,
    user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS import_logs (
    id SERIAL PRIMARY KEY,
    file_name VARCHAR(255) NOT NULL,
    total_rows INTEGER NOT NULL,
    success_rows INTEGER NOT NULL,
    failed_rows INTEGER NOT NULL,
    errors TEXT,
    imported_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    imported_by VARCHAR(150)
);

CREATE TABLE IF NOT EXISTS sync_histories (
    id SERIAL PRIMARY KEY,
    direction INTEGER NOT NULL,
    status INTEGER NOT NULL,
    target_host VARCHAR(255),
    total_records_synced INTEGER NOT NULL DEFAULT 0,
    file_size_bytes BIGINT NOT NULL DEFAULT 0,
    error_message TEXT,
    summary_json TEXT,
    triggered_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- ============================================================================
-- 13. INDEKS KOMPOSIT UNTUK PERFORMA
-- ============================================================================
CREATE INDEX IF NOT EXISTS ix_tasks_company_status ON tasks(company_id, status);
CREATE INDEX IF NOT EXISTS ix_tasks_assigned_due ON tasks(assigned_to_user_id, due_date);
CREATE INDEX IF NOT EXISTS ix_sessions_user_endtime ON sessions(user_id, end_time);
CREATE INDEX IF NOT EXISTS ix_sessions_task_id ON sessions(task_id);
CREATE INDEX IF NOT EXISTS ix_attendances_date_type ON attendances(date, type);
CREATE INDEX IF NOT EXISTS ix_audit_logs_timestamp ON audit_logs(timestamp DESC);
CREATE INDEX IF NOT EXISTS ix_audit_logs_details_gin ON audit_logs USING GIN(details);

-- ============================================================================
-- 14. TABEL KONFIGURASI TEMPLATE & PERIODE CUT-OFF TIMESHEET
-- ============================================================================
CREATE TABLE IF NOT EXISTS timesheet_periods (
    id SERIAL PRIMARY KEY,
    company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
    period_code VARCHAR(50) NOT NULL,
    name VARCHAR(200) NOT NULL,
    start_date DATE NOT NULL,
    end_date DATE NOT NULL,
    working_days_count INTEGER NOT NULL DEFAULT 21,
    is_closed BOOLEAN NOT NULL DEFAULT FALSE,
    notes TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_timesheet_periods_company_id ON timesheet_periods(company_id);
CREATE INDEX IF NOT EXISTS ix_timesheet_periods_start_date ON timesheet_periods(start_date DESC);

CREATE TABLE IF NOT EXISTS company_timesheet_configs (
    id SERIAL PRIMARY KEY,
    company_id INTEGER NOT NULL UNIQUE REFERENCES companies(id) ON DELETE CASCADE,
    template_file_path VARCHAR(500),
    header_title VARCHAR(200) NOT NULL DEFAULT 'ELISTEC - Timesheet',
    client_name VARCHAR(200) NOT NULL DEFAULT 'Tugu Insurance',
    sow_number VARCHAR(100),
    approver_title VARCHAR(100) NOT NULL DEFAULT 'Mengetahui,',
    approver_name VARCHAR(150) NOT NULL DEFAULT 'xxxx',
    resource_title VARCHAR(100) NOT NULL DEFAULT 'Resource,',
    include_weekends BOOLEAN NOT NULL DEFAULT TRUE,
    weekend_task_text_format VARCHAR(500) NOT NULL DEFAULT 'Hari Libur Akhir Pekan ({DayName}) - Tidak Ada Pengerjaan Task',
    header_row_index INTEGER NOT NULL DEFAULT 7,
    data_start_row_index INTEGER NOT NULL DEFAULT 8,
    columns_mapping_json TEXT NOT NULL DEFAULT '[]',
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_company_timesheet_configs_company_id ON company_timesheet_configs(company_id);

-- ============================================================================
-- 15. TABEL ENTERPRISE MODULES: CLIENTS, INVOICES, ISSUES, DOCUMENTS
-- ============================================================================

-- A0. Master Data Clients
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

-- A. Invoices & Items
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

-- B. Issues & Ticketing
CREATE TABLE IF NOT EXISTS issue_tickets (
    id SERIAL PRIMARY KEY,
    ticket_code VARCHAR(50) NOT NULL,
    title VARCHAR(255) NOT NULL,
    description TEXT,
    status INTEGER NOT NULL DEFAULT 0,
    priority INTEGER NOT NULL DEFAULT 1,
    category VARCHAR(100),
    company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
    project_id INTEGER REFERENCES projects(id) ON DELETE SET NULL,
    reported_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    assigned_to_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    resolved_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_issue_tickets_company_id ON issue_tickets(company_id);
CREATE INDEX IF NOT EXISTS ix_issue_tickets_project_id ON issue_tickets(project_id);
CREATE INDEX IF NOT EXISTS ix_issue_tickets_status ON issue_tickets(status);

CREATE TABLE IF NOT EXISTS issue_ticket_comments (
    id SERIAL PRIMARY KEY,
    ticket_id INTEGER NOT NULL REFERENCES issue_tickets(id) ON DELETE CASCADE,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    message TEXT NOT NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_issue_ticket_comments_ticket_id ON issue_ticket_comments(ticket_id);

-- C. Documents (DMS)
CREATE TABLE IF NOT EXISTS documents (
    id SERIAL PRIMARY KEY,
    title VARCHAR(255) NOT NULL,
    description TEXT,
    file_name VARCHAR(255) NOT NULL,
    file_storage_path VARCHAR(500) NOT NULL,
    file_size BIGINT NOT NULL DEFAULT 0,
    content_type VARCHAR(100) NOT NULL DEFAULT 'application/octet-stream',
    category VARCHAR(100) NOT NULL DEFAULT 'Umum',
    company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
    project_id INTEGER REFERENCES projects(id) ON DELETE SET NULL,
    uploaded_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_documents_company_id ON documents(company_id);
CREATE INDEX IF NOT EXISTS ix_documents_category ON documents(category);

-- D. User Direct Messages & Internal Communication
CREATE TABLE IF NOT EXISTS user_messages (
    id SERIAL PRIMARY KEY,
    sender_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    receiver_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    sender_company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
    receiver_company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
    subject VARCHAR(250) NOT NULL,
    content TEXT NOT NULL,
    attachment_url VARCHAR(500),
    attachment_file_name VARCHAR(250),
    attachment_file_size BIGINT,
    attachment_content_type VARCHAR(100),
    is_read BOOLEAN NOT NULL DEFAULT FALSE,
    read_at TIMESTAMPTZ,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_user_messages_sender_id ON user_messages(sender_id);
CREATE INDEX IF NOT EXISTS ix_user_messages_receiver_id ON user_messages(receiver_id);
CREATE INDEX IF NOT EXISTS ix_user_messages_created_at ON user_messages(created_at);


-- =============================================================================
-- E. Ekstensi Skema v4.6 (Storage Quota, Master Holidays, Master Invoice Items,
--    Profile Career/Skills & Notification Preferences)
-- =============================================================================
ALTER TABLE companies ADD COLUMN IF NOT EXISTS max_storage_size_bytes BIGINT NOT NULL DEFAULT 1073741824;
ALTER TABLE companies ADD COLUMN IF NOT EXISTS max_upload_file_size_bytes BIGINT NOT NULL DEFAULT 26214400;

ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS gender VARCHAR(30);
ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS religion VARCHAR(50);
ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS hobby VARCHAR(500);
ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS last_login_at TIMESTAMPTZ;

CREATE TABLE IF NOT EXISTS holidays (
    id SERIAL PRIMARY KEY,
    date DATE NOT NULL,
    name VARCHAR(255) NOT NULL,
    description TEXT,
    is_national BOOLEAN NOT NULL DEFAULT TRUE,
    company_id INTEGER REFERENCES companies(id) ON DELETE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_holidays_date ON holidays(date);
CREATE INDEX IF NOT EXISTS ix_holidays_company_id ON holidays(company_id);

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

CREATE TABLE IF NOT EXISTS user_careers (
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
);
CREATE INDEX IF NOT EXISTS ix_user_careers_user_id ON user_careers(user_id);

CREATE TABLE IF NOT EXISTS user_skills (
    id SERIAL PRIMARY KEY,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    name VARCHAR(120) NOT NULL,
    percentage INTEGER NOT NULL DEFAULT 0,
    order_index INTEGER NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_user_skills_user_id ON user_skills(user_id);

CREATE TABLE IF NOT EXISTS user_notification_preferences (
    id SERIAL PRIMARY KEY,
    user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
    key VARCHAR(100) NOT NULL,
    is_enabled BOOLEAN NOT NULL DEFAULT TRUE,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE UNIQUE INDEX IF NOT EXISTS ux_user_notification_preferences_user_key ON user_notification_preferences(user_id, key);

-- F. Gantt Task Dependencies & Client Acceptance (UAT & BAST Digital)
ALTER TABLE companies ADD COLUMN IF NOT EXISTS enable_workload BOOLEAN NOT NULL DEFAULT TRUE;
ALTER TABLE companies ADD COLUMN IF NOT EXISTS enable_sign_off BOOLEAN NOT NULL DEFAULT TRUE;

CREATE TABLE IF NOT EXISTS task_dependencies (
    id SERIAL PRIMARY KEY,
    company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
    project_id INTEGER REFERENCES projects(id) ON DELETE SET NULL,
    predecessor_task_id INTEGER NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    successor_task_id INTEGER NOT NULL REFERENCES tasks(id) ON DELETE CASCADE,
    dependency_type VARCHAR(40) NOT NULL DEFAULT 'FinishToStart',
    lag_days INTEGER NOT NULL DEFAULT 0,
    notes VARCHAR(500),
    created_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CONSTRAINT uq_task_dependency_pair UNIQUE (predecessor_task_id, successor_task_id)
);
CREATE INDEX IF NOT EXISTS ix_task_dependencies_company_id ON task_dependencies(company_id);
CREATE INDEX IF NOT EXISTS ix_task_dependencies_project_id ON task_dependencies(project_id);

CREATE TABLE IF NOT EXISTS deliverable_sign_offs (
    id SERIAL PRIMARY KEY,
    document_number VARCHAR(60) NOT NULL,
    title VARCHAR(255) NOT NULL,
    sign_off_type VARCHAR(50) NOT NULL DEFAULT 'UAT & BAST',
    milestone_name VARCHAR(150),
    description TEXT,
    deliverable_items_json TEXT,
    attachment_url VARCHAR(500),
    status INTEGER NOT NULL DEFAULT 0,
    company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
    project_id INTEGER REFERENCES projects(id) ON DELETE SET NULL,
    client_company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL,
    client_name VARCHAR(255) NOT NULL,
    client_representative_name VARCHAR(150),
    client_representative_title VARCHAR(150),
    submitted_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    submitted_at TIMESTAMPTZ,
    reviewed_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    reviewed_at TIMESTAMPTZ,
    decision_notes TEXT,
    digital_signature_hash VARCHAR(128),
    revision_count INTEGER NOT NULL DEFAULT 0,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
    updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_deliverable_sign_offs_company_id ON deliverable_sign_offs(company_id);
CREATE INDEX IF NOT EXISTS ix_deliverable_sign_offs_project_id ON deliverable_sign_offs(project_id);
CREATE INDEX IF NOT EXISTS ix_deliverable_sign_offs_client_company_id ON deliverable_sign_offs(client_company_id);

CREATE TABLE IF NOT EXISTS deliverable_sign_off_histories (
    id SERIAL PRIMARY KEY,
    sign_off_id INTEGER NOT NULL REFERENCES deliverable_sign_offs(id) ON DELETE CASCADE,
    actor_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL,
    actor_name VARCHAR(150) NOT NULL,
    action VARCHAR(50) NOT NULL DEFAULT 'Created',
    notes TEXT,
    created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
);
CREATE INDEX IF NOT EXISTS ix_deliverable_sign_off_histories_sign_off_id ON deliverable_sign_off_histories(sign_off_id);
