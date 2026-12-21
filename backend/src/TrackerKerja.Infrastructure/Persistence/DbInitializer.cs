using Microsoft.EntityFrameworkCore;
using TrackerKerja.Application.Common.Interfaces;
using TrackerKerja.Application.DTOs;
using TrackerKerja.Domain.Entities;
using TrackerKerja.Domain.Enums;
using TrackerKerja.Infrastructure.Services;

namespace TrackerKerja.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task SeedAsync(AppDbContext context, ITaskExcelImportService? excelImportService = null)
    {
        // 0. Pastikan Skema Tabel Terpasang & Termigrasi (PostgreSQL)
        if (context.Database.IsRelational())
        {
            try
            {
                await context.Database.EnsureCreatedAsync();
            }
            catch
            {
                // Abaikan jika skema telah dikelola
            }

            try
            {
                await context.Database.ExecuteSqlRawAsync(@"
                    -- Auto-migrate columns & types for PostgreSQL
                    DO $$ 
                    BEGIN 
                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'asp_net_users') THEN 
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS is_active BOOLEAN NOT NULL DEFAULT TRUE;
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS resigned_at TIMESTAMPTZ;
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS resignation_reason VARCHAR(500);
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS gender VARCHAR(30);
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS religion VARCHAR(50);
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS hobby VARCHAR(500);
                            ALTER TABLE asp_net_users ADD COLUMN IF NOT EXISTS last_login_at TIMESTAMPTZ;
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'tasks') THEN 
                            ALTER TABLE tasks ALTER COLUMN title TYPE VARCHAR(500);
                            ALTER TABLE tasks ADD COLUMN IF NOT EXISTS tags VARCHAR(200);
                            ALTER TABLE tasks ADD COLUMN IF NOT EXISTS created_by_user_id VARCHAR(450);
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'projects') THEN 
                            ALTER TABLE projects ADD COLUMN IF NOT EXISTS use_budget BOOLEAN NOT NULL DEFAULT FALSE;
                            ALTER TABLE projects ADD COLUMN IF NOT EXISTS tags VARCHAR(200);
                            ALTER TABLE projects ADD COLUMN IF NOT EXISTS client_company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL;
                            ALTER TABLE projects ADD COLUMN IF NOT EXISTS is_shared_with_client BOOLEAN NOT NULL DEFAULT FALSE;
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'attendances') THEN 
                            ALTER TABLE attendances ADD COLUMN IF NOT EXISTS status INTEGER NOT NULL DEFAULT 1;
                            ALTER TABLE attendances ADD COLUMN IF NOT EXISTS approved_by_user_id VARCHAR(450);
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'email_templates') THEN 
                            ALTER TABLE email_templates ADD COLUMN IF NOT EXISTS updated_by_user_id VARCHAR(450);
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'reward_items') THEN 
                            ALTER TABLE reward_items ADD COLUMN IF NOT EXISTS image_url VARCHAR(300);
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'announcements') THEN 
                            ALTER TABLE announcements ADD COLUMN IF NOT EXISTS updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP;
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'companies') THEN 
                            ALTER TABLE companies ADD COLUMN IF NOT EXISTS enable_dms BOOLEAN NOT NULL DEFAULT TRUE;
                            ALTER TABLE companies ADD COLUMN IF NOT EXISTS enable_ticketing BOOLEAN NOT NULL DEFAULT TRUE;
                            ALTER TABLE companies ADD COLUMN IF NOT EXISTS enable_invoicing BOOLEAN NOT NULL DEFAULT TRUE;
                            ALTER TABLE companies ADD COLUMN IF NOT EXISTS enable_workload BOOLEAN NOT NULL DEFAULT TRUE;
                            ALTER TABLE companies ADD COLUMN IF NOT EXISTS enable_sign_off BOOLEAN NOT NULL DEFAULT TRUE;
                            ALTER TABLE companies ADD COLUMN IF NOT EXISTS max_storage_size_bytes BIGINT NOT NULL DEFAULT 1073741824;
                            ALTER TABLE companies ADD COLUMN IF NOT EXISTS max_upload_file_size_bytes BIGINT NOT NULL DEFAULT 52428800;
                            ALTER TABLE companies ADD COLUMN IF NOT EXISTS created_by_company_id INTEGER REFERENCES companies(id) ON DELETE SET NULL;
                            ALTER TABLE companies ADD COLUMN IF NOT EXISTS created_by_user_id VARCHAR(450);
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'json_histories') THEN 
                            ALTER TABLE json_histories ADD COLUMN IF NOT EXISTS user_id VARCHAR(450);
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'sql_histories') THEN 
                            ALTER TABLE sql_histories ADD COLUMN IF NOT EXISTS user_id VARCHAR(450);
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'invoices') THEN 
                            ALTER TABLE invoices ALTER COLUMN created_by_user_id DROP NOT NULL;
                            ALTER TABLE invoices ADD COLUMN IF NOT EXISTS client_id INTEGER REFERENCES clients(id) ON DELETE SET NULL;
                            ALTER TABLE invoices ADD COLUMN IF NOT EXISTS payment_method VARCHAR(50);
                            ALTER TABLE invoices ADD COLUMN IF NOT EXISTS payment_proof_url VARCHAR(500);
                            ALTER TABLE invoices ADD COLUMN IF NOT EXISTS payment_notes TEXT;
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'issue_tickets') THEN 
                            ALTER TABLE issue_tickets ALTER COLUMN reported_by_user_id DROP NOT NULL;
                        END IF;

                        IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_name = 'documents') THEN 
                            ALTER TABLE documents ALTER COLUMN uploaded_by_user_id DROP NOT NULL;
                        END IF;
                    END $$;

                    CREATE TABLE IF NOT EXISTS user_badge_snapshots (
                        id SERIAL PRIMARY KEY,
                        snapshot_batch_id VARCHAR(100) NOT NULL,
                        reset_mode VARCHAR(50) NOT NULL,
                        user_id VARCHAR(450) NOT NULL,
                        badge_id INTEGER NOT NULL,
                        original_unlocked_at TIMESTAMPTZ NOT NULL,
                        is_featured BOOLEAN NOT NULL DEFAULT FALSE,
                        awarded_by VARCHAR(450),
                        snapshot_created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        is_restored BOOLEAN NOT NULL DEFAULT FALSE,
                        restored_at TIMESTAMPTZ,
                        restored_by VARCHAR(450)
                    );
                    CREATE INDEX IF NOT EXISTS ix_user_badge_snapshots_batch_id ON user_badge_snapshots(snapshot_batch_id);
                    CREATE INDEX IF NOT EXISTS ix_user_badge_snapshots_user_id ON user_badge_snapshots(user_id);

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

                    CREATE TABLE IF NOT EXISTS import_logs (
                        id SERIAL PRIMARY KEY,
                        file_name VARCHAR(255) NOT NULL,
                        total_rows INTEGER NOT NULL,
                        success_rows INTEGER NOT NULL,
                        failed_rows INTEGER NOT NULL,
                        errors TEXT,
                        imported_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        imported_by VARCHAR(450)
                    );
                    CREATE INDEX IF NOT EXISTS ix_import_logs_imported_at ON import_logs(imported_at DESC);

                    CREATE TABLE IF NOT EXISTS audit_logs (
                        id BIGINT GENERATED BY DEFAULT AS IDENTITY PRIMARY KEY,
                        user_id TEXT,
                        user_email TEXT,
                        user_name TEXT,
                        controller_name TEXT,
                        action_name TEXT,
                        http_method TEXT,
                        path TEXT,
                        query_string TEXT,
                        ip_address TEXT,
                        status_code INTEGER NOT NULL,
                        duration_ms INTEGER NOT NULL,
                        timestamp TIMESTAMPTZ NOT NULL,
                        details TEXT
                    );
                    CREATE INDEX IF NOT EXISTS ix_audit_logs_timestamp ON audit_logs(timestamp DESC);
                    CREATE INDEX IF NOT EXISTS ix_audit_logs_user_id ON audit_logs(user_id);
                    CREATE INDEX IF NOT EXISTS ix_audit_logs_controller_name ON audit_logs(controller_name);

                    DROP INDEX IF EXISTS ix_audit_logs_details_gin;
                    DO $$ 
                    BEGIN 
                        IF EXISTS (
                            SELECT 1 FROM information_schema.columns 
                            WHERE table_name = 'audit_logs' AND column_name = 'details' AND data_type = 'jsonb'
                        ) THEN 
                            ALTER TABLE audit_logs ALTER COLUMN details TYPE text USING details::text;
                        END IF;
                    END $$;

                    CREATE TABLE IF NOT EXISTS sync_histories (
                        id SERIAL PRIMARY KEY,
                        direction INTEGER NOT NULL,
                        status INTEGER NOT NULL,
                        target_host TEXT NOT NULL,
                        total_records_synced INTEGER NOT NULL,
                        file_size_bytes BIGINT NOT NULL,
                        summary_json TEXT,
                        error_message TEXT,
                        created_at TIMESTAMPTZ NOT NULL,
                        triggered_by_user_id TEXT
                    );
                    CREATE INDEX IF NOT EXISTS ix_sync_histories_created_at ON sync_histories(created_at DESC);

                    CREATE TABLE IF NOT EXISTS user_notifications (
                        id SERIAL PRIMARY KEY,
                        user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
                        company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                        title VARCHAR(500) NOT NULL,
                        message TEXT NOT NULL,
                        category VARCHAR(50) NOT NULL DEFAULT 'Task',
                        action_url VARCHAR(500),
                        is_read BOOLEAN NOT NULL DEFAULT FALSE,
                        read_at TIMESTAMPTZ,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        created_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL
                    );
                    CREATE INDEX IF NOT EXISTS ix_user_notifications_user_id ON user_notifications(user_id);
                    CREATE INDEX IF NOT EXISTS ix_user_notifications_created_at ON user_notifications(created_at DESC);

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
                ");
            }
            catch
            {
                // Ignore DDL errors if unsupported or already managed
            }

            // Tabel notifikasi tidak ada di database/init, dibuat terpisah agar tidak ikut gagal bila DDL di atas error
            try
            {
                await context.Database.ExecuteSqlRawAsync(@"
                    CREATE TABLE IF NOT EXISTS user_notifications (
                        id SERIAL PRIMARY KEY,
                        user_id VARCHAR(450) NOT NULL REFERENCES asp_net_users(id) ON DELETE CASCADE,
                        company_id INTEGER NOT NULL REFERENCES companies(id) ON DELETE CASCADE,
                        title TEXT NOT NULL,
                        message TEXT NOT NULL,
                        category TEXT NOT NULL DEFAULT 'Task',
                        action_url TEXT,
                        is_read BOOLEAN NOT NULL DEFAULT FALSE,
                        read_at TIMESTAMPTZ,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        created_by_user_id VARCHAR(450) REFERENCES asp_net_users(id) ON DELETE SET NULL
                    );
                    CREATE INDEX IF NOT EXISTS ix_user_notifications_user_id ON user_notifications(user_id);
                    CREATE INDEX IF NOT EXISTS ix_user_notifications_company_id ON user_notifications(company_id);
                    CREATE INDEX IF NOT EXISTS ix_user_notifications_created_by_user_id ON user_notifications(created_by_user_id);
                ");
            }
            catch
            {
                // Ignore DDL errors if unsupported or already managed
            }

            // 1. Tabel Timesheet Periods & Company Timesheet Configs
            try
            {
                await context.Database.ExecuteSqlRawAsync(@"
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
                ");
            }
            catch { }

            // 2. Tabel Holidays
            try
            {
                await context.Database.ExecuteSqlRawAsync(@"
                    CREATE TABLE IF NOT EXISTS holidays (
                        id SERIAL PRIMARY KEY,
                        date DATE NOT NULL,
                        name VARCHAR(200) NOT NULL,
                        description VARCHAR(500),
                        is_national BOOLEAN NOT NULL DEFAULT TRUE,
                        company_id INTEGER REFERENCES companies(id) ON DELETE CASCADE,
                        created_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP,
                        updated_at TIMESTAMPTZ NOT NULL DEFAULT CURRENT_TIMESTAMP
                    );
                    CREATE INDEX IF NOT EXISTS ix_holidays_date ON holidays(date);
                    CREATE INDEX IF NOT EXISTS ix_holidays_company_id ON holidays(company_id);
                ");
            }
            catch { }

            // 2b. Tabel Master Clients
            try
            {
                await context.Database.ExecuteSqlRawAsync(@"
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
                ");
            }
            catch { }

            // 3. Tabel Invoices & Items (Enterprise Module)
            try
            {
                await context.Database.ExecuteSqlRawAsync(@"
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
                ");
            }
            catch { }

            // 4. Tabel Issues & Ticketing (Enterprise Module)
            try
            {
                await context.Database.ExecuteSqlRawAsync(@"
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
                ");
            }
            catch { }

            // 5. Tabel Documents / DMS (Enterprise Module)
            try
            {
                await context.Database.ExecuteSqlRawAsync(@"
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
                ");
            }
            catch { }

            // 6. Sinkronisasi Status Presensi Tugas Harian
            try
            {
                await context.Database.ExecuteSqlRawAsync(@"
                    UPDATE attendances 
                    SET total_hours = 8.0, status = 2, notes = 'Presensi sinkronisasi 8 jam tugas harian' 
                    WHERE (total_hours = 0 OR status = 1) AND type = 1;
                ");
            }
            catch { }

            // 7. Sinkronisasi Sequence SERIAL/IDENTITY PostgreSQL agar tidak terjadi duplicate key (23505)
            // akibat penyisipan ID eksplisit pada skrip SQL inisialisasi (02_init_seed.sql & 03_demo_seed.sql)
            try
            {
                await context.Database.ExecuteSqlRawAsync(@"
                    DO $$
                    DECLARE
                        r RECORD;
                        seq_name TEXT;
                        max_id BIGINT;
                    BEGIN
                        FOR r IN
                            SELECT table_name
                            FROM information_schema.columns
                            WHERE table_schema = 'public'
                              AND column_name = 'id'
                              AND data_type IN ('integer', 'bigint')
                        LOOP
                            seq_name := pg_get_serial_sequence('public.' || quote_ident(r.table_name), 'id');
                            IF seq_name IS NOT NULL THEN
                                EXECUTE format('SELECT COALESCE(MAX(id), 0) FROM public.%I', r.table_name) INTO max_id;
                                IF max_id > 0 THEN
                                    PERFORM setval(seq_name, max_id, true);
                                ELSE
                                    PERFORM setval(seq_name, 1, false);
                                END IF;
                            END IF;
                        END LOOP;
                    END $$;
                ");
            }
            catch { }
        }

        // 1. Pastikan Perusahaan Default MaktabIT (HQ Tenant)
        var company = await context.Companies.FirstOrDefaultAsync(c => c.Code == "MAKTABIT" || c.Name.Contains("MaktabIT"));
        if (company == null)
        {
            company = new Company
            {
                Id = 4,
                Name = "MaktabIT Technology",
                Code = "MAKTABIT",
                Description = "Technology & IT Solutions Provider",
                Address = "Jl. Kampung Melayu Kecil II No. 2 Rt 01/10, Bukit Duri, Tebet",
                ContactEmail = "zhavick@gmail.com",
                EnableInvoicing = true,
                EnableTicketing = true,
                EnableDms = true,
                CreatedAt = DateTimeOffset.UtcNow
            };
            context.Companies.Add(company);
            await context.SaveChangesAsync();
        }
        else
        {
            company.EnableInvoicing = true;
            company.EnableTicketing = true;
            company.EnableDms = true;
            await context.SaveChangesAsync();
        }

        // 1a. Pastikan Perusahaan Demo PT. Demo Aplikasi Sejahtera
        var demoCompany = await context.Companies.FirstOrDefaultAsync(c => c.Code == "DEMOAPP" || c.Name.Contains("Demo Aplikasi Sejahtera"));
        if (demoCompany == null)
        {
            demoCompany = new Company
            {
                Id = 1,
                Name = "PT. Demo Aplikasi Sejahtera",
                Code = "DEMOAPP",
                Description = "Perusahaan Solusi Perangkat Lunak & Transformasi Digital Modern",
                Address = "Jl. Jenderal Sudirman Kav. 52-53, SCBD, Jakarta Selatan",
                ContactEmail = "kontak@demoaplikasisejahtera.co.id",
                EnableInvoicing = true,
                EnableTicketing = true,
                EnableDms = true,
                CreatedAt = DateTimeOffset.UtcNow
            };
            context.Companies.Add(demoCompany);
            await context.SaveChangesAsync();
        }
        else
        {
            demoCompany.EnableInvoicing = true;
            demoCompany.EnableTicketing = true;
            demoCompany.EnableDms = true;
            await context.SaveChangesAsync();
        }

        // 1b. Bersihkan Perusahaan Wahana Central Holding & Hapus User Duplikat Mock
        try
        {
            var duplicateMockUserIds = new[]
            {
                "usr-syafix", "usr-haviz", "usr-danang", "usr-athallah",
                "usr-iqbal", "usr-glenn", "usr-heni", "usr-syifa", "usr-pending"
            };

            // Hapus referensi data relasional untuk mock duplicate users
            var mockUserRoles = await context.UserRoles.Where(ur => duplicateMockUserIds.Contains(ur.UserId)).ToListAsync();
            if (mockUserRoles.Count > 0) context.UserRoles.RemoveRange(mockUserRoles);

            var mockBadges = await context.UserBadges.Where(ub => duplicateMockUserIds.Contains(ub.UserId)).ToListAsync();
            if (mockBadges.Count > 0) context.UserBadges.RemoveRange(mockBadges);

            var mockCheckIns = await context.DailyCheckIns.Where(dc => duplicateMockUserIds.Contains(dc.UserId)).ToListAsync();
            if (mockCheckIns.Count > 0) context.DailyCheckIns.RemoveRange(mockCheckIns);

            var mockClaims = await context.RewardClaims.Where(rc => duplicateMockUserIds.Contains(rc.UserId)).ToListAsync();
            if (mockClaims.Count > 0) context.RewardClaims.RemoveRange(mockClaims);

            var mockSessions = await context.Sessions.Where(s => duplicateMockUserIds.Contains(s.UserId)).ToListAsync();
            if (mockSessions.Count > 0) context.Sessions.RemoveRange(mockSessions);

            var mockAttendances = await context.Attendances.Where(a => duplicateMockUserIds.Contains(a.UserId)).ToListAsync();
            if (mockAttendances.Count > 0) context.Attendances.RemoveRange(mockAttendances);

            var mockMessages = await context.Messages.Where(m => duplicateMockUserIds.Contains(m.SenderId) || duplicateMockUserIds.Contains(m.ReceiverId)).ToListAsync();
            if (mockMessages.Count > 0) context.Messages.RemoveRange(mockMessages);

            var mockTokens = await context.UserRefreshTokens.Where(rt => duplicateMockUserIds.Contains(rt.UserId)).ToListAsync();
            if (mockTokens.Count > 0) context.UserRefreshTokens.RemoveRange(mockTokens);

            var mockNotifs = await context.UserNotifications.Where(un => duplicateMockUserIds.Contains(un.UserId)).ToListAsync();
            if (mockNotifs.Count > 0) context.UserNotifications.RemoveRange(mockNotifs);

            // Reassign or clear tasks / projects assigned to mock users
            var realSyafix = await context.Users.FirstOrDefaultAsync(u => u.Email == "syafix.said@elistec.com" && !duplicateMockUserIds.Contains(u.Id));
            var fallbackAssigneeId = realSyafix?.Id ?? "usr-superadmin";

            var tasksToReassign = await context.Tasks.Where(t => t.AssignedToUserId != null && duplicateMockUserIds.Contains(t.AssignedToUserId)).ToListAsync();
            foreach (var t in tasksToReassign) t.AssignedToUserId = fallbackAssigneeId;

            var tasksCreatedBy = await context.Tasks.Where(t => t.CreatedByUserId != null && duplicateMockUserIds.Contains(t.CreatedByUserId)).ToListAsync();
            foreach (var t in tasksCreatedBy) t.CreatedByUserId = "usr-superadmin";

            var projectsPm = await context.Projects.Where(p => p.ProjectManagerId != null && duplicateMockUserIds.Contains(p.ProjectManagerId)).ToListAsync();
            foreach (var p in projectsPm) p.ProjectManagerId = "61a409f1-d790-465d-9b58-52d94c01e899"; // Zhavick

            var mockUsers = await context.Users.Where(u => duplicateMockUserIds.Contains(u.Id)).ToListAsync();
            if (mockUsers.Count > 0) context.Users.RemoveRange(mockUsers);

            await context.SaveChangesAsync();

            // Bersihkan Perusahaan Wahana Central Holding
            var wahanaCompany = await context.Companies.FirstOrDefaultAsync(c => c.Code == "WCH" || c.Name.Contains("Wahana Central Holding"));
            if (wahanaCompany != null)
            {
                var wahanaProjects = await context.Projects.Where(p => p.CompanyId == wahanaCompany.Id).ToListAsync();
                foreach (var p in wahanaProjects) p.CompanyId = company.Id;

                var wahanaTasks = await context.Tasks.Where(t => t.CompanyId == wahanaCompany.Id).ToListAsync();
                foreach (var t in wahanaTasks) t.CompanyId = company.Id;

                var wahanaInvoices = await context.Invoices.Where(i => i.CompanyId == wahanaCompany.Id).ToListAsync();
                foreach (var i in wahanaInvoices) i.CompanyId = company.Id;

                var wahanaDocuments = await context.Documents.Where(d => d.CompanyId == wahanaCompany.Id).ToListAsync();
                foreach (var d in wahanaDocuments) d.CompanyId = company.Id;

                var wahanaClients = await context.Clients.Where(cl => cl.CompanyId == wahanaCompany.Id || cl.SourceCompanyId == wahanaCompany.Id).ToListAsync();
                foreach (var cl in wahanaClients)
                {
                    if (cl.Name.Contains("Wahana Central Holding", StringComparison.OrdinalIgnoreCase))
                    {
                        context.Clients.Remove(cl);
                    }
                    else
                    {
                        if (cl.CompanyId == wahanaCompany.Id) cl.CompanyId = company.Id;
                        if (cl.SourceCompanyId == wahanaCompany.Id) cl.SourceCompanyId = company.Id;
                    }
                }

                var wahanaUsers = await context.Users.Where(u => u.CompanyId == wahanaCompany.Id).ToListAsync();
                foreach (var u in wahanaUsers) u.CompanyId = company.Id;

                context.Companies.Remove(wahanaCompany);
                await context.SaveChangesAsync();
            }
        }
        catch { }

        // 2b. Pastikan Akun Administrator Standar (admin@trackerkerja.com / AdminSecure@2026!!)
        var comAdminEmail = "admin@trackerkerja.com";
        var comAdminUser = await context.Users.FirstOrDefaultAsync(u => u.Email == comAdminEmail);
        if (comAdminUser == null)
        {
            comAdminUser = new AppUser
            {
                Id = "usr-admin-trackerkerja",
                UserName = comAdminEmail,
                NormalizedUserName = comAdminEmail.ToUpperInvariant(),
                Email = comAdminEmail,
                NormalizedEmail = comAdminEmail.ToUpperInvariant(),
                EmailConfirmed = true,
                FullName = "Administrator TrackerKerja",
                JobTitle = "System Administrator",
                AvatarColor = "#4F46E5",
                CompanyId = company.Id,
                IsApproved = true,
                ApprovedAt = DateTimeOffset.UtcNow,
                PasswordHash = PasswordHasher.HashPassword("AdminSecure@2026!!"),
                CreatedAt = DateTimeOffset.UtcNow
            };
            context.Users.Add(comAdminUser);
            await context.SaveChangesAsync();
        }
        else
        {
            comAdminUser.CompanyId = company.Id;
            if (string.IsNullOrEmpty(comAdminUser.PasswordHash) || !comAdminUser.PasswordHash.Contains(':') || !PasswordHasher.VerifyPassword("AdminSecure@2026!!", comAdminUser.PasswordHash))
            {
                comAdminUser.PasswordHash = PasswordHasher.HashPassword("AdminSecure@2026!!");
            }
            comAdminUser.IsApproved = true;
            await context.SaveChangesAsync();
        }

        // Pastikan Master Peran Sistem (Admin, Project Manager, Staff/Member, DataPurgeAdmin)
        var rolesToEnsure = new List<(string Id, string Name)>
        {
            ("r-admin", "Administrator"),
            ("r-pm", "Project Manager"),
            ("r-staff", "Staff"),
            ("r-member", "Member"),
            ("r-purge-admin", "DataPurgeAdmin")
        };
        foreach (var (rId, rName) in rolesToEnsure)
        {
            var roleExists = await context.Roles.FirstOrDefaultAsync(r => r.Id == rId || r.Name.ToLower() == rName.ToLower());
            if (roleExists == null)
            {
                context.Roles.Add(new AppRole
                {
                    Id = rId,
                    Name = rName,
                    NormalizedName = rName.ToUpperInvariant()
                });
            }
        }
        await context.SaveChangesAsync();

        var adminRoleEntity = await context.Roles.FirstOrDefaultAsync(r => r.Id == "r-admin" || r.Name == "Administrator");
        var adminRoleId = adminRoleEntity?.Id ?? "r-admin";

        // 2. Pastikan Akun Administrator Bawaan (admin@trackerkerja.local & admin@trackerkerja.com)
        var defaultAdmins = new List<(string Id, string Email, string Password, string FullName, string JobTitle, string AvatarColor)>
        {
            ("usr-superadmin", "admin@trackerkerja.local", "AdminSecurePassword2026!", "Super Administrator", "Lead Systems Architect & Administrator", "#6366F1"),
            ("usr-admin-trackerkerja", "admin@trackerkerja.com", "AdminSecure@2026!!", "Administrator TrackerKerja", "System Administrator", "#4F46E5")
        };

        foreach (var (admId, admEmail, admPass, admName, admJob, admColor) in defaultAdmins)
        {
            var adminUser = await context.Users.FirstOrDefaultAsync(u => u.Email == admEmail || u.Id == admId);
            if (adminUser == null)
            {
                adminUser = new AppUser
                {
                    Id = admId,
                    UserName = admEmail,
                    NormalizedUserName = admEmail.ToUpperInvariant(),
                    Email = admEmail,
                    NormalizedEmail = admEmail.ToUpperInvariant(),
                    EmailConfirmed = true,
                    FullName = admName,
                    JobTitle = admJob,
                    AvatarColor = admColor,
                    CompanyId = company.Id,
                    IsApproved = true,
                    ApprovedAt = DateTimeOffset.UtcNow,
                    PasswordHash = PasswordHasher.HashPassword(admPass),
                    CreatedAt = DateTimeOffset.UtcNow
                };
                context.Users.Add(adminUser);
                await context.SaveChangesAsync();
            }
            else
            {
                adminUser.CompanyId = company.Id;
                if (string.IsNullOrEmpty(adminUser.PasswordHash) || !adminUser.PasswordHash.Contains(':') || !adminUser.IsApproved)
                {
                    adminUser.PasswordHash = PasswordHasher.HashPassword(admPass);
                    adminUser.IsApproved = true;
                    adminUser.ApprovedAt ??= DateTimeOffset.UtcNow;
                }
                await context.SaveChangesAsync();
            }

            if (!await context.UserRoles.AnyAsync(ur => ur.UserId == adminUser.Id && ur.RoleId == adminRoleId))
            {
                context.UserRoles.Add(new AppUserRole
                {
                    UserId = adminUser.Id,
                    RoleId = adminRoleId
                });
                await context.SaveChangesAsync();
            }

        }

        // 2c. Pastikan Pengguna Demo (Frontend: user.ui@demo.com, Backend: user.backend@demo.com, PM: user.pm@demo.com - Password: "Password123!")
        var demoUsers = new List<(string Id, string Email, string FullName, string JobTitle, string AvatarColor, string PrimaryRole)>
        {
            ("usr-demo-ui", "user.ui@demo.com", "Frontend UI Specialist", "Frontend Developer", "#3B82F6", "r-member"),
            ("usr-demo-backend", "user.backend@demo.com", "Backend API Engineer", "Backend Developer", "#10B981", "r-member"),
            ("usr-demo-pm", "user.pm@demo.com", "Project Manager Demo", "Project Manager", "#8B5CF6", "r-pm")
        };

        const string demoPassHash = "qw2xPwG8h1xdet1VgvsuEA==:F0TntQXrz3Jcp65MQvMTpKUSd1/AsH+QT6AUB/Lsymc="; // Password123!

        foreach (var (uId, uEmail, uName, uJob, uColor, uRole) in demoUsers)
        {
            var demoUser = await context.Users.FirstOrDefaultAsync(u => u.Email == uEmail || u.Id == uId);
            if (demoUser == null)
            {
                demoUser = new AppUser
                {
                    Id = uId,
                    UserName = uEmail,
                    NormalizedUserName = uEmail.ToUpperInvariant(),
                    Email = uEmail,
                    NormalizedEmail = uEmail.ToUpperInvariant(),
                    EmailConfirmed = true,
                    FullName = uName,
                    JobTitle = uJob,
                    AvatarColor = uColor,
                    CompanyId = demoCompany.Id,
                    IsApproved = true,
                    ApprovedAt = DateTimeOffset.UtcNow,
                    PasswordHash = demoPassHash,
                    CreatedAt = DateTimeOffset.UtcNow
                };
                context.Users.Add(demoUser);
                await context.SaveChangesAsync();
            }
            else
            {
                demoUser.CompanyId = demoCompany.Id;
                demoUser.PasswordHash = demoPassHash;
                demoUser.IsApproved = true;
                demoUser.ApprovedAt ??= DateTimeOffset.UtcNow;
                await context.SaveChangesAsync();
            }

            if (!await context.UserRoles.AnyAsync(ur => ur.UserId == demoUser.Id && ur.RoleId == uRole))
            {
                context.UserRoles.Add(new AppUserRole { UserId = demoUser.Id, RoleId = uRole });
                await context.SaveChangesAsync();
            }
            if (uRole != "r-member" && !await context.UserRoles.AnyAsync(ur => ur.UserId == demoUser.Id && ur.RoleId == "r-member"))
            {
                context.UserRoles.Add(new AppUserRole { UserId = demoUser.Id, RoleId = "r-member" });
                await context.SaveChangesAsync();
            }
        }

        // Pastikan seluruh perusahaan default memiliki modul invoicing dan ticketing aktif
        try
        {
            if (context.Database.IsRelational())
            {
                await context.Database.ExecuteSqlRawAsync("UPDATE companies SET enable_invoicing = true, enable_ticketing = true, enable_dms = true WHERE enable_invoicing = false OR enable_ticketing = false OR enable_dms = false;");
            }
        }
        catch
        {
            // Abaikan jika database in-memory / tabel belum siap
        }

        // 3. Pastikan Koleksi 70+ Master Badge Gaul & Modern Anak Muda (FSD 5.20.4 + Ekstensi Gamifikasi Kreatif, Kisaran Poin 10 - 100)
        var badges = new List<MasterBadge>
        {
            // Kategori: Tugas & Eksekusi (1-6)
            new MasterBadge { Code = "FIRST_TASK", Name = "First Blood Eksekusi", Description = "Selesaikan tugas kerja pertama Anda dalam sistem.", Category = "Tugas", Icon = "check-circle", Color = "#10B981", Points = 15, Rarity = BadgeRarity.Common, OrderIndex = 1 },
            new MasterBadge { Code = "TASK_5", Name = "Sat Set Anti Wacana", Description = "Tuntaskan 5 tugas kerja tanpa menunda-nunda.", Category = "Tugas", Icon = "zap", Color = "#3B82F6", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 2 },
            new MasterBadge { Code = "TASK_10", Name = "Si Paling Eksekutor", Description = "Selesaikan 10 tugas kerja dengan hasil memuaskan.", Category = "Tugas", Icon = "check-square", Color = "#6366F1", Points = 45, Rarity = BadgeRarity.Rare, OrderIndex = 3 },
            new MasterBadge { Code = "TASK_25", Name = "Algojo Backlog", Description = "Babat habis 25 tugas kerja dari backlog sprint.", Category = "Tugas", Icon = "layers", Color = "#8B5CF6", Points = 60, Rarity = BadgeRarity.Rare, OrderIndex = 4 },
            new MasterBadge { Code = "TASK_50", Name = "Mesin Pencetak Done", Description = "Kumpulkan 50 tugas kerja berstatus Done.", Category = "Tugas", Icon = "check-check", Color = "#EC4899", Points = 80, Rarity = BadgeRarity.Epic, OrderIndex = 5 },
            new MasterBadge { Code = "TASK_100", Name = "Dewa Sprint", Description = "100 tugas tuntas! Anda adalah legenda hidup eksekusi kerja.", Category = "Tugas", Icon = "crown", Color = "#F59E0B", Points = 100, Rarity = BadgeRarity.Legendary, OrderIndex = 6 },

            // Kategori: Timesheet & Jam Kerja (7-12)
            new MasterBadge { Code = "HOURS_1", Name = "Langkah Perdana", Description = "Catat 1 jam kerja pertama di lembar timesheet.", Category = "Timesheet", Icon = "clock", Color = "#06B6D4", Points = 15, Rarity = BadgeRarity.Common, OrderIndex = 7 },
            new MasterBadge { Code = "HOURS_10", Name = "Kopi & Keringat", Description = "Akumulasi 10 jam fokus kerja produktif nyata.", Category = "Timesheet", Icon = "coffee", Color = "#10B981", Points = 30, Rarity = BadgeRarity.Common, OrderIndex = 8 },
            new MasterBadge { Code = "HOURS_40", Name = "Jawara Timesheet", Description = "Tembus 40 jam kerja setara 1 minggu penuh.", Category = "Timesheet", Icon = "timer", Color = "#3B82F6", Points = 50, Rarity = BadgeRarity.Rare, OrderIndex = 9 },
            new MasterBadge { Code = "HOURS_100", Name = "Detik Demi Detik", Description = "Akumulasi 100 jam kerja tercatat presisi di timesheet.", Category = "Timesheet", Icon = "hourglass", Color = "#6366F1", Points = 60, Rarity = BadgeRarity.Rare, OrderIndex = 10 },
            new MasterBadge { Code = "HOURS_200", Name = "Man-Days Glider", Description = "Raih 200 jam kerja setara 25 Man-Days efisiensi tinggi.", Category = "Timesheet", Icon = "activity", Color = "#8B5CF6", Points = 85, Rarity = BadgeRarity.Epic, OrderIndex = 11 },
            new MasterBadge { Code = "HOURS_500", Name = "Dedikasi Tanpa Batas", Description = "500 jam kerja penuh loyalitas dan dedikasi profesional.", Category = "Timesheet", Icon = "shield", Color = "#F59E0B", Points = 100, Rarity = BadgeRarity.Legendary, OrderIndex = 12 },

            // Kategori: Presensi & Kehadiran (13-17)
            new MasterBadge { Code = "ATTEND_1", Name = "Hadir Perdana", Description = "Lakukan presensi Clock-In pertama kali dalam sistem.", Category = "Presensi", Icon = "calendar-check", Color = "#10B981", Points = 15, Rarity = BadgeRarity.Common, OrderIndex = 13 },
            new MasterBadge { Code = "ATTEND_10", Name = "Presensi Rajin", Description = "10 hari presensi tepat waktu di jam operasional kantor.", Category = "Presensi", Icon = "calendar", Color = "#3B82F6", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 14 },
            new MasterBadge { Code = "ATTEND_25", Name = "Pejuang Absensi", Description = "25 hari hadir konsisten tanpa absen satu hari pun.", Category = "Presensi", Icon = "calendar-days", Color = "#6366F1", Points = 50, Rarity = BadgeRarity.Rare, OrderIndex = 15 },
            new MasterBadge { Code = "WFO_HERO", Name = "Pejuang Aspal WFO", Description = "5 kali presensi kerja langsung di kantor fisik (WFO).", Category = "Presensi", Icon = "building", Color = "#F59E0B", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 16 },
            new MasterBadge { Code = "WFH_HERO", Name = "WFH Tetap Gacor", Description = "5 kali presensi kerja remote (WFH) dengan produktivitas tinggi.", Category = "Presensi", Icon = "laptop", Color = "#06B6D4", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 17 },

            // Kategori: Daily Check-In & Streak (18-25)
            new MasterBadge { Code = "CHECKIN_1", Name = "Sapaan Perdana", Description = "Klaim poin Daily Check-In pertama Anda.", Category = "Streak", Icon = "sparkler", Color = "#F59E0B", Points = 10, Rarity = BadgeRarity.Common, OrderIndex = 18 },
            new MasterBadge { Code = "CHECKIN_7", Name = "Konsistensi Mingguan", Description = "7 hari aktif menjalankan check-in harian.", Category = "Streak", Icon = "flame", Color = "#F97316", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 19 },
            new MasterBadge { Code = "CHECKIN_15", Name = "Jawara 15 Hari", Description = "Capai target milestone 15 hari check-in bulanan (50% target).", Category = "Streak", Icon = "award", Color = "#EF4444", Points = 50, Rarity = BadgeRarity.Rare, OrderIndex = 20 },
            new MasterBadge { Code = "CHECKIN_30", Name = "Raja Sebulan Penuh", Description = "Tembus 30 hari check-in penuh (100% target saldo).", Category = "Streak", Icon = "crown", Color = "#8B5CF6", Points = 80, Rarity = BadgeRarity.Epic, OrderIndex = 21 },
            new MasterBadge { Code = "STREAK_3", Name = "Percikan Api", Description = "Pertahankan streak check-in berturut-turut selama 3 hari.", Category = "Streak", Icon = "flame", Color = "#F59E0B", Points = 20, Rarity = BadgeRarity.Common, OrderIndex = 22 },
            new MasterBadge { Code = "STREAK_7", Name = "Api Membara", Description = "Streak 7 hari berturut-turut tanpa pernah terputus.", Category = "Streak", Icon = "zap", Color = "#F97316", Points = 45, Rarity = BadgeRarity.Rare, OrderIndex = 23 },
            new MasterBadge { Code = "STREAK_14", Name = "Pantang Kendor", Description = "Streak 14 hari konsistensi baja tanpa kendur.", Category = "Streak", Icon = "flame", Color = "#EF4444", Points = 75, Rarity = BadgeRarity.Epic, OrderIndex = 24 },
            new MasterBadge { Code = "STREAK_30", Name = "Sultan Check-In 30 Hari", Description = "Raih streak 30 hari utuh! Membuka klaim reward bulanan eksklusif.", Category = "Streak", Icon = "crown", Color = "#F59E0B", Points = 100, Rarity = BadgeRarity.Legendary, OrderIndex = 25 },

            // Kategori: Utilitas Developer & Catatan (26-29)
            new MasterBadge { Code = "NOTE_1", Name = "Pencatat Ulung", Description = "Buat catatan kerja atau SOP pertama Anda.", Category = "Catatan", Icon = "book-open", Color = "#10B981", Points = 15, Rarity = BadgeRarity.Common, OrderIndex = 26 },
            new MasterBadge { Code = "NOTE_5", Name = "Ensiklopedia Proyek", Description = "Dokumentasikan 5 catatan teknis dan SOP tim.", Category = "Catatan", Icon = "library", Color = "#3B82F6", Points = 45, Rarity = BadgeRarity.Rare, OrderIndex = 27 },
            new MasterBadge { Code = "DEWA_SQL", Name = "Dewa SQL", Description = "Format dan rapikan kueri database menggunakan SQL Beautifier.", Category = "Developer", Icon = "database", Color = "#6366F1", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 28 },
            new MasterBadge { Code = "PAWANG_JSON", Name = "Pawang JSON", Description = "Validasi dan format payload JSON dengan JSON Tools.", Category = "Developer", Icon = "code", Color = "#8B5CF6", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 29 },

            // Kategori: Kolaborasi & Ekstra (30-42)
            new MasterBadge { Code = "SI_CURHAT", Name = "Jujur Pada Kendala", Description = "Dokumentasikan kendala kerja (Obstacle) untuk transparansi tim.", Category = "Tugas", Icon = "alert-circle", Color = "#F59E0B", Points = 20, Rarity = BadgeRarity.Common, OrderIndex = 30 },
            new MasterBadge { Code = "SI_SOLUTIF", Name = "Si Paling Solutif", Description = "Sertakan solusi teknis (Solution) cerdas untuk menyelesaikan tugas.", Category = "Tugas", Icon = "lightbulb", Color = "#10B981", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 31 },
            new MasterBadge { Code = "PEMBABAT_SUBTASK", Name = "Ahli Dekomposisi", Description = "Pecah tugas besar menjadi hierarki sub-tugas terstruktur.", Category = "Tugas", Icon = "list-tree", Color = "#06B6D4", Points = 20, Rarity = BadgeRarity.Common, OrderIndex = 32 },
            new MasterBadge { Code = "PEMBURU_REWARD", Name = "Pemberani Tukar Poin", Description = "Klaim reward nyata pertama Anda dari Reward Store.", Category = "Reward", Icon = "gift", Color = "#EC4899", Points = 30, Rarity = BadgeRarity.Common, OrderIndex = 33 },
            new MasterBadge { Code = "MVP_KANTOR", Name = "MVP Idola Kantor", Description = "Masuk 3 besar peringkat teratas leaderboard gamifikasi.", Category = "Prestasi", Icon = "star", Color = "#F59E0B", Points = 80, Rarity = BadgeRarity.Epic, OrderIndex = 34 },
            new MasterBadge { Code = "TIMER_MASTER", Name = "Penjinak Multi-Timer", Description = "Operasikan lebih dari 1 sesi timer secara bersamaan.", Category = "Timesheet", Icon = "timer", Color = "#6366F1", Points = 20, Rarity = BadgeRarity.Common, OrderIndex = 35 },
            new MasterBadge { Code = "KALENDER_PRO", Name = "Pengatur Jadwal Elit", Description = "Eksplorasi visualisasi tugas dalam kalender 4-mode.", Category = "Tugas", Icon = "calendar-days", Color = "#3B82F6", Points = 20, Rarity = BadgeRarity.Common, OrderIndex = 36 },
            new MasterBadge { Code = "TEMA_STILIS", Name = "Fashionista UI", Description = "Ganti tema visual workspace dari 40 tema eye-friendly.", Category = "Sistem", Icon = "palette", Color = "#8B5CF6", Points = 15, Rarity = BadgeRarity.Common, OrderIndex = 37 },
            new MasterBadge { Code = "IMPORT_WIZARD", Name = "Penyihir Spreadsheet", Description = "Impor data tugas tim dari berkas Excel multi-sheet.", Category = "Tugas", Icon = "file-spreadsheet", Color = "#10B981", Points = 45, Rarity = BadgeRarity.Rare, OrderIndex = 38 },
            new MasterBadge { Code = "EXPORT_NINJA", Name = "Ninja Laporan ARMS", Description = "Unduh laporan spreadsheet ClosedXML format ARMS 21-kolom.", Category = "Tugas", Icon = "download", Color = "#06B6D4", Points = 45, Rarity = BadgeRarity.Rare, OrderIndex = 39 },
            new MasterBadge { Code = "PEJUANG_LEMBUR", Name = "Lembur Bergengsi", Description = "Rekam sesi kerja produktif di atas pukul 18:00.", Category = "Timesheet", Icon = "moon", Color = "#F59E0B", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 40 },
            new MasterBadge { Code = "SQUAD_LEADER", Name = "Nahkoda Proyek", Description = "Selesaikan proyek tim hingga mencapai progress tuntas 100%.", Category = "Prestasi", Icon = "flag", Color = "#6366F1", Points = 85, Rarity = BadgeRarity.Epic, OrderIndex = 41 },
            new MasterBadge { Code = "ULTIMATE_LEGEND", Name = "Legenda Hidup TrackerKerja", Description = "Akumulasikan lebih dari 2000 total poin gamifikasi.", Category = "Prestasi", Icon = "sparkle", Color = "#F59E0B", Points = 100, Rarity = BadgeRarity.Legendary, OrderIndex = 42 },

            // Lencana Kreatif Ekstensi Upstream (43-55)
            new MasterBadge { Code = "TIME_LORD", Name = "Pengendali Waktu (Time Lord)", Description = "Catat minimal 15 sesi timesheet dengan durasi terencana tanpa jeda kosong.", Category = "Timesheet", Icon = "hourglass", Color = "#06B6D4", Points = 50, Rarity = BadgeRarity.Rare, OrderIndex = 43 },
            new MasterBadge { Code = "SPRINT_CHAMPION", Name = "Kampiun Sprint Cepat", Description = "Selesaikan minimal 3 tugas berstatus Done dalam kurun waktu 1 hari yang sama.", Category = "Tugas", Icon = "zap", Color = "#EC4899", Points = 75, Rarity = BadgeRarity.Epic, OrderIndex = 44 },
            new MasterBadge { Code = "BUG_HUNTER", Name = "Pemburu Kutu Kode (Bug Hunter)", Description = "Tuntaskan tugas yang memuat kendala bug, fix, atau penyelesaian isu teknis.", Category = "Tugas", Icon = "shield-alert", Color = "#EF4444", Points = 45, Rarity = BadgeRarity.Rare, OrderIndex = 45 },
            new MasterBadge { Code = "CLEAN_SWEEPER", Name = "Sapu Bersih Backlog", Description = "Tuntaskan semua sub-tugas yang terdaftar hingga mencapai 100% tuntas.", Category = "Tugas", Icon = "sparkles", Color = "#10B981", Points = 50, Rarity = BadgeRarity.Rare, OrderIndex = 46 },
            new MasterBadge { Code = "DOCUMENTATION_GURU", Name = "Kamus Berjalan (Doc Guru)", Description = "Buat catatan kerja (WorkNotes) yang dilengkapi lampiran berkas dokumen/gambar.", Category = "Catatan", Icon = "paperclip", Color = "#6366F1", Points = 50, Rarity = BadgeRarity.Rare, OrderIndex = 47 },
            new MasterBadge { Code = "MARATHONER", Name = "Pelari Maraton Fokus", Description = "Selesaikan sesi fokus kerja timesheet berdurasi minimal 3 jam berturut-turut tanpa jeda.", Category = "Timesheet", Icon = "flame", Color = "#F97316", Points = 75, Rarity = BadgeRarity.Epic, OrderIndex = 48 },
            new MasterBadge { Code = "PERFECT_ATTENDANCE", Name = "Presensi Tanpa Cela", Description = "Catat kehadiran kerja sebanyak 20 hari tanpa ada status terlambat atau alpa.", Category = "Presensi", Icon = "award", Color = "#10B981", Points = 85, Rarity = BadgeRarity.Epic, OrderIndex = 49 },
            new MasterBadge { Code = "TASK_CRUSHER", Name = "Penghancur Target Urgent", Description = "Selesaikan tugas berprioritas Urgent / High dengan sukses tepat waktu.", Category = "Tugas", Icon = "target", Color = "#DC2626", Points = 50, Rarity = BadgeRarity.Rare, OrderIndex = 50 },
            new MasterBadge { Code = "TEAM_CATALYST", Name = "Katalisator Tim", Description = "Berkontribusi aktif dan menyelesaikan tugas di minimal 2 proyek berbeda.", Category = "Prestasi", Icon = "users", Color = "#3B82F6", Points = 75, Rarity = BadgeRarity.Epic, OrderIndex = 51 },
            new MasterBadge { Code = "CONSISTENCY_KING", Name = "Raja Konsistensi 21 Hari", Description = "Pertahankan streak daily check-in selama 21 hari pembentukan kebiasaan emas.", Category = "Streak", Icon = "crown", Color = "#EAB308", Points = 95, Rarity = BadgeRarity.Legendary, OrderIndex = 52 },
            new MasterBadge { Code = "MILESTONE_MASTER", Name = "Penakluk Milestone", Description = "Selesaikan tugas yang terhubung langsung dengan target Milestone proyek.", Category = "Prestasi", Icon = "flag", Color = "#8B5CF6", Points = 50, Rarity = BadgeRarity.Rare, OrderIndex = 53 },
            new MasterBadge { Code = "ZEN_WORKER", Name = "Fokus Zen Bebas Hambatan", Description = "Selesaikan 10 tugas kerja dengan lancar tanpa hambatan.", Category = "Tugas", Icon = "smile", Color = "#06B6D4", Points = 50, Rarity = BadgeRarity.Rare, OrderIndex = 54 },
            new MasterBadge { Code = "LIFELONG_LEARNER", Name = "Pembelajar Sejati", Description = "Tulis catatan kerja bertema riset, SOP, panduan teknis, atau dokumentasi arsitektur.", Category = "Catatan", Icon = "book-marked", Color = "#14B8A6", Points = 45, Rarity = BadgeRarity.Rare, OrderIndex = 55 },

            // Kategori: Waktu Aplikasi & Ketekunan (Screen Time & Dedikasi) (56-60)
            new MasterBadge { Code = "APP_HOURS_5", Name = "Kenalan Sama Sistem", Description = "Gunakan aplikasi secara produktif selama total 5 jam.", Category = "Aplikasi", Icon = "monitor", Color = "#3B82F6", Points = 15, Rarity = BadgeRarity.Common, OrderIndex = 56 },
            new MasterBadge { Code = "APP_HOURS_25", Name = "Sahabat Workspace", Description = "Catat 25 jam waktu aktifitas di dalam aplikasi kerja.", Category = "Aplikasi", Icon = "layout", Color = "#10B981", Points = 30, Rarity = BadgeRarity.Common, OrderIndex = 57 },
            new MasterBadge { Code = "APP_HOURS_100", Name = "Penghuni Tetap Dashboard", Description = "Tembus akumulasi 100 jam pemakaian aplikasi.", Category = "Aplikasi", Icon = "zap", Color = "#6366F1", Points = 60, Rarity = BadgeRarity.Rare, OrderIndex = 58 },
            new MasterBadge { Code = "APP_HOURS_250", Name = "Ksatria Layar Kaca", Description = "Tembus 250 jam aktif! Anda adalah veteran pengguna TaskWorkerPro.", Category = "Aplikasi", Icon = "crown", Color = "#8B5CF6", Points = 85, Rarity = BadgeRarity.Epic, OrderIndex = 59 },
            new MasterBadge { Code = "MARATHON_FOKUS", Name = "Maraton Fokus Deep Work", Description = "Selesaikan sesi kerja fokus tanpa henti selama 3 jam (10.800 detik).", Category = "Timesheet", Icon = "flame", Color = "#EF4444", Points = 55, Rarity = BadgeRarity.Rare, OrderIndex = 60 },

            // Kategori: Pembuatan Tugas & Inisiatif (61-65)
            new MasterBadge { Code = "TASK_CREATE_1", Name = "Pencetus Inisiatif", Description = "Buat dan daftarkan tugas kerja pertama ke dalam sistem.", Category = "Inisiatif", Icon = "folder-plus", Color = "#10B981", Points = 15, Rarity = BadgeRarity.Common, OrderIndex = 61 },
            new MasterBadge { Code = "TASK_CREATE_10", Name = "Perancang Solusi", Description = "Inisiasi 10 tugas kerja untuk menggerakkan proyek tim.", Category = "Inisiatif", Icon = "clipboard-list", Color = "#06B6D4", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 62 },
            new MasterBadge { Code = "TASK_CREATE_25", Name = "Arsitek Pekerjaan", Description = "Buat 25 tugas kerja terstruktur untuk meningkatkan kapabilitas sprint.", Category = "Inisiatif", Icon = "layers", Color = "#3B82F6", Points = 50, Rarity = BadgeRarity.Rare, OrderIndex = 63 },
            new MasterBadge { Code = "TASK_CREATE_50", Name = "Inisiator Ulung", Description = "Rancang 50 tugas kerja dengan perencanaan matang dan terarah.", Category = "Inisiatif", Icon = "sparkles", Color = "#8B5CF6", Points = 80, Rarity = BadgeRarity.Epic, OrderIndex = 64 },
            new MasterBadge { Code = "TASK_CREATE_100", Name = "Master Konseptor", Description = "Inisiasi 100 tugas kerja! Anda adalah otak pergerakan ritme operasional tim.", Category = "Inisiatif", Icon = "crown", Color = "#F59E0B", Points = 100, Rarity = BadgeRarity.Legendary, OrderIndex = 65 },

            // Kategori: Frekuensi & Kedisiplinan Timesheet (66-70)
            new MasterBadge { Code = "TIMESHEET_LOG_3", Name = "Pencatat Konsisten", Description = "Simpan minimal 3 sesi lembar timesheet ke dalam sistem.", Category = "Timesheet", Icon = "clock", Color = "#10B981", Points = 15, Rarity = BadgeRarity.Common, OrderIndex = 66 },
            new MasterBadge { Code = "TIMESHEET_LOG_15", Name = "Disiplin Waktu", Description = "Lakukan 15 kali pencatatan sesi kerja di lembar timesheet.", Category = "Timesheet", Icon = "timer", Color = "#3B82F6", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 67 },
            new MasterBadge { Code = "TIMESHEET_LOG_50", Name = "Master Timesheet", Description = "Akumulasi 50 sesi timesheet tersimpan rapi dan akurat.", Category = "Timesheet", Icon = "hourglass", Color = "#6366F1", Points = 60, Rarity = BadgeRarity.Rare, OrderIndex = 68 },
            new MasterBadge { Code = "TIMESHEET_LOG_100", Name = "Centurion Presisi", Description = "Tembus 100 sesi timesheet! Komitmen akurasi waktu kerja kelas dunia.", Category = "Timesheet", Icon = "award", Color = "#8B5CF6", Points = 80, Rarity = BadgeRarity.Epic, OrderIndex = 69 },
            new MasterBadge { Code = "TIMESHEET_LOG_250", Name = "Legenda Akurasi", Description = "250 sesi timesheet tercatat sempurna. Standar keteladanan tertinggi.", Category = "Timesheet", Icon = "shield-check", Color = "#F59E0B", Points = 100, Rarity = BadgeRarity.Legendary, OrderIndex = 70 },

            // Kategori: Prestasi Kreatif & Gaya Kerja (71-76)
            new MasterBadge { Code = "EARLY_BIRD", Name = "Burung Pagi (Early Bird)", Description = "Mulai kerja atau lakukan Clock-In sebelum pukul 08:00 pagi.", Category = "Presensi", Icon = "sun", Color = "#F59E0B", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 71 },
            new MasterBadge { Code = "NIGHT_OWL", Name = "Burung Hantu (Night Owl)", Description = "Selesaikan tugas atau catat sesi produktif di atas pukul 21:00 malam.", Category = "Timesheet", Icon = "moon", Color = "#6366F1", Points = 25, Rarity = BadgeRarity.Common, OrderIndex = 72 },
            new MasterBadge { Code = "SAME_DAY_FINISHER", Name = "Kilat Satu Hari (Same-Day Finisher)", Description = "Buat dan selesaikan tugas hingga status Done pada hari yang sama.", Category = "Tugas", Icon = "zap", Color = "#10B981", Points = 45, Rarity = BadgeRarity.Rare, OrderIndex = 73 },
            new MasterBadge { Code = "BUG_EXTERMINATOR", Name = "Pembasmi Kutu (Bug Exterminator)", Description = "Selesaikan 5 tugas perbaikan bug atau troubleshooting sistem.", Category = "Developer", Icon = "shield-alert", Color = "#EF4444", Points = 55, Rarity = BadgeRarity.Rare, OrderIndex = 74 },
            new MasterBadge { Code = "MULTI_PROJECT", Name = "Penjelajah Proyek", Description = "Selesaikan tugas kerja di minimal 3 proyek yang berbeda.", Category = "Prestasi", Icon = "compass", Color = "#06B6D4", Points = 55, Rarity = BadgeRarity.Rare, OrderIndex = 75 },
            new MasterBadge { Code = "ZERO_OVERDUE", Name = "Pemberantas Tenggat (Zero Overdue)", Description = "Selesaikan minimal 20 tugas dengan nol tugas berstatus terlambat (overdue).", Category = "Prestasi", Icon = "check-check", Color = "#10B981", Points = 80, Rarity = BadgeRarity.Epic, OrderIndex = 76 }
        };

        var existingBadges = await context.MasterBadges.ToListAsync();
        var existingMap = existingBadges.ToDictionary(b => b.Code, StringComparer.OrdinalIgnoreCase);

        bool updatedAny = false;
        foreach (var b in badges)
        {
            var clampedPoints = Math.Clamp(b.Points, 10, 100);
            if (existingMap.TryGetValue(b.Code, out var existing))
            {
                if (existing.Points != clampedPoints || existing.Rarity != b.Rarity)
                {
                    existing.Points = clampedPoints;
                    existing.Rarity = b.Rarity;
                    existing.Name = b.Name;
                    existing.Description = b.Description;
                    existing.Category = b.Category;
                    existing.Icon = b.Icon;
                    existing.Color = b.Color;
                    existing.OrderIndex = b.OrderIndex;
                    updatedAny = true;
                }
            }
            else
            {
                b.Points = clampedPoints;
                context.MasterBadges.Add(b);
                updatedAny = true;
            }
        }

        // Pastikan seluruh lencana yang sudah ada di database memiliki nilai poin dalam kisaran 10 hingga 100
        foreach (var existing in existingBadges)
        {
            var clamped = Math.Clamp(existing.Points, 10, 100);
            if (existing.Points != clamped)
            {
                existing.Points = clamped;
                updatedAny = true;
            }
        }

        if (updatedAny)
        {
            await context.SaveChangesAsync();
        }

        // 4. Pastikan Katalog Hadiah Nyata (FSD 5.20.5 & 5.20.6)
        if (!await context.RewardItems.AnyAsync())
        {
            var rewards = new List<RewardItem>
            {
                new RewardItem { Name = "Voucher Kopi Kenangan / Janji Jiwa 50K", Description = "Voucher digital belanja kopi favorit senilai Rp 50.000.", PointCost = 500, Stock = 50, Category = "F&B", Icon = "coffee", Color = "#10B981", IsActive = true, IsMonthlyMilestoneReward = false, OrderIndex = 1 },
                new RewardItem { Name = "Saldo E-Wallet GoPay / OVO Rp 100.000", Description = "Transfer saldo dompet digital langsung ke nomor ponsel Anda.", PointCost = 1000, Stock = 30, Category = "E-Wallet", Icon = "wallet", Color = "#3B82F6", IsActive = true, IsMonthlyMilestoneReward = false, OrderIndex = 2 },
                new RewardItem { Name = "Tumbler Stainless Steel TrackerKerja Pro", Description = "Botol minum eksklusif insulasi suhu panas & dingin 500ml.", PointCost = 1500, Stock = 20, Category = "Merchandise", Icon = "glass-water", Color = "#6366F1", IsActive = true, IsMonthlyMilestoneReward = false, OrderIndex = 3 },
                new RewardItem { Name = "T-Shirt Developer 'Si Paling Done' Exclusive", Description = "Kaos katun combed 30s premium dengan sablon tipografi modern.", PointCost = 2000, Stock = 15, Category = "Merchandise", Icon = "shirt", Color = "#8B5CF6", IsActive = true, IsMonthlyMilestoneReward = false, OrderIndex = 4 },
                new RewardItem { Name = "Wireless Bluetooth ANC Earbuds", Description = "Headset nirkabel dengan fitur Active Noise Cancelling untuk fokus kerja.", PointCost = 3500, Stock = 10, Category = "Gadget", Icon = "headphones", Color = "#EC4899", IsActive = true, IsMonthlyMilestoneReward = false, OrderIndex = 5 },
                new RewardItem { Name = "Mechanical Keyboard RGB Hot-Swappable", Description = "Keyboard mekanik 75% khusus pencapai Monthly Streak 30 Hari.", PointCost = 5000, Stock = 5, Category = "Gadget", Icon = "keyboard", Color = "#F59E0B", IsActive = true, IsMonthlyMilestoneReward = true, OrderIndex = 6 }
            };

            context.RewardItems.AddRange(rewards);
            await context.SaveChangesAsync();
        }

        // 5. Pastikan Master Prioritas Default (FSD Master Data)
        if (!await context.MasterPriorities.AnyAsync())
        {
            var priorities = new List<MasterPriority>
            {
                new MasterPriority { Name = "Rendah", Color = "#10B981", Icon = "flag", OrderIndex = 1, Description = "Tugas dengan urgensi rendah dan waktu penyelesaian fleksibel.", IsDefault = false },
                new MasterPriority { Name = "Sedang", Color = "#3B82F6", Icon = "flag", OrderIndex = 2, Description = "Tugas standar operasional sehari-hari.", IsDefault = true },
                new MasterPriority { Name = "Tinggi", Color = "#F59E0B", Icon = "flag", OrderIndex = 3, Description = "Tugas dengan prioritas dan dampak penting bagi sistem.", IsDefault = false },
                new MasterPriority { Name = "Kritis", Color = "#EF4444", Icon = "alert-triangle", OrderIndex = 4, Description = "Tugas darurat/blocking yang membutuhkan penanganan segera.", IsDefault = false }
            };

            context.MasterPriorities.AddRange(priorities);
            await context.SaveChangesAsync();
        }

        // 6. Pastikan Master Status Default (FSD Master Data)
        if (!await context.MasterStatuses.AnyAsync())
        {
            var statuses = new List<MasterStatus>
            {
                new MasterStatus { Name = "To Do", Color = "#64748B", IsDoneState = false, OrderIndex = 1, Description = "Tugas baru siap dikerjakan.", IsDefault = true },
                new MasterStatus { Name = "In Progress", Color = "#6366F1", IsDoneState = false, OrderIndex = 2, Description = "Tugas sedang dalam pengerjaan aktif.", IsDefault = false },
                new MasterStatus { Name = "Done", Color = "#10B981", IsDoneState = true, OrderIndex = 3, Description = "Tugas telah selesai dikerjakan dan diverifikasi.", IsDefault = false },
                new MasterStatus { Name = "Overdue", Color = "#EF4444", IsDoneState = false, OrderIndex = 4, Description = "Tugas telah melampaui tenggat waktu.", IsDefault = false }
            };

            context.MasterStatuses.AddRange(statuses);
            await context.SaveChangesAsync();
        }

        // 7. Pastikan Master Milestone Default SDLC (FSD Master Data)
        if (!await context.MasterMilestones.AnyAsync())
        {
            var milestones = new List<MasterMilestone>
            {
                new MasterMilestone { Name = "Perencanaan", Phase = "Planning", Color = "#6366F1", Icon = "calendar", OrderIndex = 1, Description = "Tahap inisiasi, analisis kebutuhan dan spesifikasi.", IsDefault = false },
                new MasterMilestone { Name = "Analisis & Desain", Phase = "Design", Color = "#8B5CF6", Icon = "layout", OrderIndex = 2, Description = "Perancangan arsitektur, UI/UX, dan flow sistem.", IsDefault = false },
                new MasterMilestone { Name = "Pengembangan", Phase = "Implementation", Color = "#3B82F6", Icon = "code", OrderIndex = 3, Description = "Eksekusi penulisan kode program dan modul fitur.", IsDefault = true },
                new MasterMilestone { Name = "Pengujian QA", Phase = "Testing", Color = "#F59E0B", Icon = "check-circle", OrderIndex = 4, Description = "Uji coba fungsionalitas, bug fixing, dan verifikasi kualitas.", IsDefault = false },
                new MasterMilestone { Name = "Rilis Produksi", Phase = "Deployment", Color = "#10B981", Icon = "rocket", OrderIndex = 5, Description = "Deployment ke server staging/production dan serah terima.", IsDefault = false },
                new MasterMilestone { Name = "Pemeliharaan", Phase = "Maintenance", Color = "#06B6D4", Icon = "settings", OrderIndex = 6, Description = "Monitoring pasca-rilis, optimasi berkala, dan dukungan operasional.", IsDefault = false }
            };

            context.MasterMilestones.AddRange(milestones);
            await context.SaveChangesAsync();
        }

        // 8. Pastikan Kategori Tugas Standar (FSD Master Data)
        if (!await context.Categories.AnyAsync())
        {
            var defaultCategories = new List<Category>
            {
                new Category { Name = "Pengembangan Fitur", Color = "#3B82F6", Description = "Pembuatan atau penambahan fitur baru aplikasi.", CreatedAt = DateTimeOffset.UtcNow },
                new Category { Name = "Perbaikan Bug", Color = "#EF4444", Description = "Investigasi dan perbaikan kesalahan teknis atau bug.", CreatedAt = DateTimeOffset.UtcNow },
                new Category { Name = "Infrastruktur & DevOps", Color = "#8B5CF6", Description = "Pengaturan server, database, security, dan pipeline CI/CD.", CreatedAt = DateTimeOffset.UtcNow },
                new Category { Name = "Dokumentasi & Riset", Color = "#10B981", Description = "Penyusunan SOP, dokumen teknis, riset tools atau benchmarking.", CreatedAt = DateTimeOffset.UtcNow },
                new Category { Name = "Desain & UI/UX", Color = "#EC4899", Description = "Eksplorasi wireframe, prototipe, dan aset visual antarmuka.", CreatedAt = DateTimeOffset.UtcNow }
            };

            context.Categories.AddRange(defaultCategories);
            await context.SaveChangesAsync();
        }

        // 8b. Pastikan Master Data Client Bawaan (dan Sinkronisasi dari Tabel Companies)
        try
        {
            if (!await context.Clients.IgnoreQueryFilters().AnyAsync())
            {
                var defaultClients = new List<Client>
                {
                    new Client
                    {
                        Name = "PT Tugu Pratama Indonesia Tbk (Tugu Insurance)",
                        Code = "TUGU",
                        Email = "finance@tugu.com",
                        Phone = "021-52961777",
                        ContactPerson = "Divisi IT & Finance Settlement",
                        Address = "Wisma Tugu I, Jl. H.R. Rasuna Said Kav. C8-9, Kuningan, Jakarta Selatan",
                        TaxId = "01.308.524.6-093.000",
                        Notes = "Klien utama proyek TCES & TICS Settlement",
                        IsActive = true,
                        CompanyId = company.Id,
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow
                    },
                    new Client
                    {
                        Name = "PT Sinar Mandiri Korporindo",
                        Code = "SMK",
                        Email = "finance@sinarmandiri.co.id",
                        Phone = "021-29881100",
                        ContactPerson = "Budi Hartono (VP Finance)",
                        Address = "Menara Sudirman Lt. 18, Jl. Jend. Sudirman Kav. 60, Jakarta Selatan",
                        TaxId = "02.419.882.1-077.000",
                        Notes = "Klien korporat implementasi ERP & modul penagihan",
                        IsActive = true,
                        CompanyId = company.Id,
                        CreatedAt = DateTimeOffset.UtcNow,
                        UpdatedAt = DateTimeOffset.UtcNow
                    }
                };

                var existingCompanies = await context.Companies.AsNoTracking().ToListAsync();
                foreach (var comp in existingCompanies)
                {
                    if (!defaultClients.Any(c => c.Name.Equals(comp.Name, StringComparison.OrdinalIgnoreCase) || c.Code.Equals(comp.Code, StringComparison.OrdinalIgnoreCase)))
                    {
                        defaultClients.Add(new Client
                        {
                            Name = comp.Name,
                            Code = $"CL-{comp.Code}",
                            Email = comp.ContactEmail,
                            Address = comp.Address,
                            Notes = comp.Description ?? "Diambil dari Master Perusahaan",
                            IsActive = true,
                            CompanyId = comp.Id,
                            SourceCompanyId = comp.Id,
                            CreatedAt = DateTimeOffset.UtcNow,
                            UpdatedAt = DateTimeOffset.UtcNow
                        });
                    }
                }

                context.Clients.AddRange(defaultClients);
                await context.SaveChangesAsync();
            }
        }
        catch { }

        // 8c. Pastikan Master Kategori Item Jasa & Produk
        try
        {
            if (!await context.MasterItemCategories.IgnoreQueryFilters().AnyAsync())
            {
                var defaultItemCategories = new List<MasterItemCategory>
                {
                    new MasterItemCategory { Name = "Jasa Pengembangan", Code = "DEV", Color = "#3B82F6", Icon = "code", Description = "Pengembangan aplikasi, website, modul sistem, dan integrasi API.", OrderIndex = 1, IsActive = true, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow },
                    new MasterItemCategory { Name = "Desain & Kreatif", Code = "DESIGN", Color = "#EC4899", Icon = "palette", Description = "Desain UI/UX, prototipe figma, ilustrasi grafis, dan aset media visual.", OrderIndex = 2, IsActive = true, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow },
                    new MasterItemCategory { Name = "Quality Assurance", Code = "QA", Color = "#10B981", Icon = "check-circle", Description = "Pengujian fungsional, performa, otomatisasi QA, dan security audit.", OrderIndex = 3, IsActive = true, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow },
                    new MasterItemCategory { Name = "Pemeliharaan & SLA", Code = "MAINT", Color = "#F59E0B", Icon = "wrench", Description = "Dukungan operasional berkelanjutan, pemeliharaan bugfix, dan SLA server berkala.", OrderIndex = 4, IsActive = true, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow },
                    new MasterItemCategory { Name = "Produk & Lisensi", Code = "PROD", Color = "#8B5CF6", Icon = "box", Description = "Lisensi software, paket produk jadi, dan langganan sistem.", OrderIndex = 5, IsActive = true, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow },
                    new MasterItemCategory { Name = "Konsultasi IT", Code = "CONSULT", Color = "#06B6D4", Icon = "lightbulb", Description = "Konsultasi arsitektur sistem, audit teknologi, dan advis teknis.", OrderIndex = 6, IsActive = true, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow },
                    new MasterItemCategory { Name = "Cloud & Infrastruktur", Code = "CLOUD", Color = "#6366F1", Icon = "cloud", Description = "Penyewaan server hosting, cloud VPS, domain, dan infrastruktur devops.", OrderIndex = 7, IsActive = true, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow },
                    new MasterItemCategory { Name = "Lainnya", Code = "OTHER", Color = "#64748B", Icon = "tag", Description = "Kategori umum operasional atau jasa lain-lain.", OrderIndex = 8, IsActive = true, CreatedAt = DateTimeOffset.UtcNow, UpdatedAt = DateTimeOffset.UtcNow }
                };

                context.MasterItemCategories.AddRange(defaultItemCategories);
                await context.SaveChangesAsync();
            }
        }
        catch { }

        // 9. Inisialisasi Otomatis Data Proyek & 10 Tugas Demo PT. Demo Aplikasi Sejahtera Jika Kosong
        await AutoSeedDemoProjectsAndTasksAsync(context);

        // 10. Inisialisasi Otomatis Master Data Hari Libur Nasional 2026 Jika Kosong
        await AutoSeedHolidaysAsync(context);
    }

    private static async Task AutoSeedDemoProjectsAndTasksAsync(AppDbContext context)
    {
        var demoCompany = await context.Companies.FirstOrDefaultAsync(c => c.Code == "DEMOAPP" || c.Name.Contains("Demo Aplikasi Sejahtera"));
        var demoCompanyId = demoCompany?.Id ?? 1;

        if (!await context.Projects.AnyAsync(p => p.CompanyId == demoCompanyId))
        {
            var p1 = new Project
            {
                Id = 1,
                Name = "Sistem Portal Layanan Pelanggan & Dashboard Terpadu",
                Description = "Pengembangan portal interaktif pelanggan terintegrasi dengan backend API service dan modul analitik operasional.",
                Color = "#3B82F6",
                Status = ProjectStatus.Active,
                CompanyId = demoCompanyId,
                ClientName = "PT Nusantara Mega Sentosa",
                ProjectManagerId = "usr-demo-pm",
                Budget = 150000000.00m,
                ActualCost = 45000000.00m,
                Tags = "portal,frontend,dashboard,customer-service",
                UseBudget = true,
                Deadline = DateTimeOffset.UtcNow.AddDays(60),
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-15)
            };
            var p2 = new Project
            {
                Id = 2,
                Name = "Gateway Integrasi API Pembayaran & Transaksi Digital",
                Description = "Modernisasi middleware gateway pembayaran multi-channel, modul invoice otomatis, dan rekonsiliasi data transaksi.",
                Color = "#10B981",
                Status = ProjectStatus.Active,
                CompanyId = demoCompanyId,
                ClientName = "PT Mitra Finansial Utama",
                ProjectManagerId = "usr-demo-pm",
                Budget = 180000000.00m,
                ActualCost = 60000000.00m,
                Tags = "backend,api,payment,gateway,settlement",
                UseBudget = true,
                Deadline = DateTimeOffset.UtcNow.AddDays(90),
                CreatedAt = DateTimeOffset.UtcNow.AddDays(-20)
            };
            context.Projects.AddRange(p1, p2);
            await context.SaveChangesAsync();
        }

        if (!await context.Tasks.AnyAsync())
        {
            var demoTasks = new List<WorkTask>
            {
                new() {
                    Id = 1,
                    Title = "Perancangan Wireframe & Design System Komponen Dashboard",
                    Description = "Menyiapkan komponen UI modern, typography, color palette Tailwind, dan tata letak responsive dashboard.",
                    Priority = TaskPriority.Medium,
                    Status = Domain.Enums.TaskStatus.Done,
                    Progress = 100,
                    Milestone = "Design & Architecture",
                    Obstacle = "Penyesuaian konsistensi palette warna dark & light mode.",
                    Solution = "Menstandarkan variabel semantic color di CSS layout.",
                    Tags = "ui,figma,design-system",
                    ProjectId = 1,
                    CategoryId = 2,
                    AssignedToUserId = "usr-demo-ui",
                    CreatedByUserId = "usr-demo-pm",
                    CompanyId = demoCompanyId,
                    StartDate = DateTimeOffset.UtcNow.AddDays(-12),
                    DueDate = DateTimeOffset.UtcNow.AddDays(-8),
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-14),
                    UpdatedAt = DateTimeOffset.UtcNow.AddDays(-8)
                },
                new() {
                    Id = 2,
                    Title = "Implementasi Layout Utama & Navigasi Sidebar Responsif",
                    Description = "Membangun antarmuka layout utama dengan navigasi sidebar dinamis, collapsible menu, dan header profil pengguna.",
                    Priority = TaskPriority.Medium,
                    Status = Domain.Enums.TaskStatus.Done,
                    Progress = 100,
                    Milestone = "Implementation & Coding",
                    Solution = "Implementasi animasi sidebar dengan state persistence di local storage.",
                    Tags = "layout,sidebar,frontend",
                    ProjectId = 1,
                    CategoryId = 2,
                    AssignedToUserId = "usr-demo-ui",
                    CreatedByUserId = "usr-demo-pm",
                    CompanyId = demoCompanyId,
                    StartDate = DateTimeOffset.UtcNow.AddDays(-8),
                    DueDate = DateTimeOffset.UtcNow.AddDays(-4),
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-10),
                    UpdatedAt = DateTimeOffset.UtcNow.AddDays(-4)
                },
                new() {
                    Id = 3,
                    Title = "Integrasi Komponen Grafik Statistik & Widget KPI Pelanggan",
                    Description = "Menghubungkan chart visualisasi data pelanggan mingguan/bulanan dengan state management dan skeleton loading state.",
                    Priority = TaskPriority.High,
                    Status = Domain.Enums.TaskStatus.InProgress,
                    Progress = 65,
                    Milestone = "Implementation & Coding",
                    Obstacle = "Data series pada resolusi mobile perlu peringkasan sumbu X.",
                    Solution = "Mengaktifkan tooltips adaptif dan chart zooming pada layar kecil.",
                    Tags = "chart,analytics,kpi",
                    ProjectId = 1,
                    CategoryId = 2,
                    AssignedToUserId = "usr-demo-ui",
                    CreatedByUserId = "usr-demo-pm",
                    CompanyId = demoCompanyId,
                    StartDate = DateTimeOffset.UtcNow.AddDays(-3),
                    DueDate = DateTimeOffset.UtcNow.AddDays(3),
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-5),
                    UpdatedAt = DateTimeOffset.UtcNow
                },
                new() {
                    Id = 4,
                    Title = "Penyusunan REST API Endpoint Profil Pengguna & Preferensi Notifikasi",
                    Description = "Membuat endpoint CRUD profil, pengaturan notifikasi, dan upload avatar dengan validasi DTO ketat.",
                    Priority = TaskPriority.Medium,
                    Status = Domain.Enums.TaskStatus.Done,
                    Progress = 100,
                    Milestone = "Implementation & Coding",
                    Solution = "Penggunaan ASP.NET FluentValidation & pipeline filter terpadu.",
                    Tags = "api,profile,auth",
                    ProjectId = 1,
                    CategoryId = 1,
                    AssignedToUserId = "usr-demo-backend",
                    CreatedByUserId = "usr-demo-pm",
                    CompanyId = demoCompanyId,
                    StartDate = DateTimeOffset.UtcNow.AddDays(-10),
                    DueDate = DateTimeOffset.UtcNow.AddDays(-5),
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-12),
                    UpdatedAt = DateTimeOffset.UtcNow.AddDays(-5)
                },
                new() {
                    Id = 5,
                    Title = "Pengujian Unit & Integrasi Modul Autentikasi Pengguna",
                    Description = "Menyusun pengujian unit controller profil, refresh token flow, dan validasi sesi keamanan frontend.",
                    Priority = TaskPriority.Low,
                    Status = Domain.Enums.TaskStatus.Todo,
                    Progress = 0,
                    Milestone = "Testing & QA Matrix",
                    Solution = "Penyusunan test fixture xUnit dan WebApplicationFactory.",
                    Tags = "testing,unit-test,xunit",
                    ProjectId = 1,
                    CategoryId = 4,
                    AssignedToUserId = "usr-demo-backend",
                    CreatedByUserId = "usr-demo-pm",
                    CompanyId = demoCompanyId,
                    StartDate = DateTimeOffset.UtcNow.AddDays(1),
                    DueDate = DateTimeOffset.UtcNow.AddDays(7),
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-2),
                    UpdatedAt = DateTimeOffset.UtcNow
                },
                new() {
                    Id = 6,
                    Title = "Desain Arsitektur Database & Skema Tabel Transaksi Pembayaran",
                    Description = "Merancang skema relasional tabel payment, ledger settlement, constraint foreign key, dan indeks performa query.",
                    Priority = TaskPriority.High,
                    Status = Domain.Enums.TaskStatus.Done,
                    Progress = 100,
                    Milestone = "Design & Architecture",
                    Solution = "Normalisasi 3NF dan indeks komposit pada kolom tenant & tanggal transaksi.",
                    Tags = "database,postgresql,schema",
                    ProjectId = 2,
                    CategoryId = 1,
                    AssignedToUserId = "usr-demo-backend",
                    CreatedByUserId = "usr-demo-pm",
                    CompanyId = demoCompanyId,
                    StartDate = DateTimeOffset.UtcNow.AddDays(-18),
                    DueDate = DateTimeOffset.UtcNow.AddDays(-14),
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-20),
                    UpdatedAt = DateTimeOffset.UtcNow.AddDays(-14)
                },
                new() {
                    Id = 7,
                    Title = "Implementasi Webhook Handler Notifikasi Pembayaran Bank & E-Wallet",
                    Description = "Membangun listener webhook dengan verifikasi signature HMAC-SHA256, idempotency key, dan auto-retry mechanism.",
                    Priority = TaskPriority.Critical,
                    Status = Domain.Enums.TaskStatus.InProgress,
                    Progress = 70,
                    Milestone = "Implementation & Coding",
                    Obstacle = "Idempotency key duplicate requests dari network timeout gateway.",
                    Solution = "Redis/in-memory lock berdurasi 60 detik sebelum commit ledger.",
                    Tags = "webhook,payment,idempotency",
                    ProjectId = 2,
                    CategoryId = 1,
                    AssignedToUserId = "usr-demo-backend",
                    CreatedByUserId = "usr-demo-pm",
                    CompanyId = demoCompanyId,
                    StartDate = DateTimeOffset.UtcNow.AddDays(-5),
                    DueDate = DateTimeOffset.UtcNow.AddDays(2),
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-7),
                    UpdatedAt = DateTimeOffset.UtcNow
                },
                new() {
                    Id = 8,
                    Title = "Pembuatan Antarmuka Riwayat Transaksi & Filter Laporan Keuangan",
                    Description = "Membangun halaman data table riwayat transaksi dengan filter rentang tanggal, search keyword, dan pagination.",
                    Priority = TaskPriority.Medium,
                    Status = Domain.Enums.TaskStatus.InProgress,
                    Progress = 50,
                    Milestone = "Implementation & Coding",
                    Solution = "Implementasi debounced search dan URL query parameter synchronizer.",
                    Tags = "transactions,datatable,finance",
                    ProjectId = 2,
                    CategoryId = 2,
                    AssignedToUserId = "usr-demo-ui",
                    CreatedByUserId = "usr-demo-pm",
                    CompanyId = demoCompanyId,
                    StartDate = DateTimeOffset.UtcNow.AddDays(-4),
                    DueDate = DateTimeOffset.UtcNow.AddDays(4),
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-6),
                    UpdatedAt = DateTimeOffset.UtcNow
                },
                new() {
                    Id = 9,
                    Title = "Integrasi Dialog Konfirmasi Pembayaran & QR Code Dynamic Generator",
                    Description = "Menampilkan modal pembayaran dengan countdown timer expired, QRIS dynamic display, dan auto-checking polling status.",
                    Priority = TaskPriority.High,
                    Status = Domain.Enums.TaskStatus.Todo,
                    Progress = 0,
                    Milestone = "Implementation & Coding",
                    Solution = "Integrasi modul QR canvas dengan event callback onSuccess.",
                    Tags = "modal,qris,payment-dialog",
                    ProjectId = 2,
                    CategoryId = 2,
                    AssignedToUserId = "usr-demo-ui",
                    CreatedByUserId = "usr-demo-pm",
                    CompanyId = demoCompanyId,
                    StartDate = DateTimeOffset.UtcNow.AddDays(2),
                    DueDate = DateTimeOffset.UtcNow.AddDays(8),
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-3),
                    UpdatedAt = DateTimeOffset.UtcNow
                },
                new() {
                    Id = 10,
                    Title = "Benchmark Uji Beban & Penanganan Concurrency High-Traffic Settlement",
                    Description = "Melakukan load testing simulasi 500 RPS settlement transaksi, optimasi database pooling, dan rate limiting middleware.",
                    Priority = TaskPriority.High,
                    Status = Domain.Enums.TaskStatus.Todo,
                    Progress = 0,
                    Milestone = "Testing & QA Matrix",
                    Solution = "Konfigurasi pgBouncer dan ASP.NET Core ConcurrencyLimiter.",
                    Tags = "load-testing,performance,k6",
                    ProjectId = 2,
                    CategoryId = 1,
                    AssignedToUserId = "usr-demo-backend",
                    CreatedByUserId = "usr-demo-pm",
                    CompanyId = demoCompanyId,
                    StartDate = DateTimeOffset.UtcNow.AddDays(5),
                    DueDate = DateTimeOffset.UtcNow.AddDays(12),
                    CreatedAt = DateTimeOffset.UtcNow.AddDays(-1),
                    UpdatedAt = DateTimeOffset.UtcNow
                }
            };
            context.Tasks.AddRange(demoTasks);
            await context.SaveChangesAsync();
        }
    }

    public static async Task AutoSeedHolidaysAsync(AppDbContext context, int year = 2026)
    {
        if (await context.Holidays.IgnoreQueryFilters().AnyAsync(h => h.IsNational && h.Date.Year == year)) return;

        var nationalHolidays = GetDefaultNationalHolidays(year);
        if (nationalHolidays.Any())
        {
            context.Holidays.AddRange(nationalHolidays);
            await context.SaveChangesAsync();
        }
    }

    public static List<Holiday> GetDefaultNationalHolidays(int year = 2026)
    {
        if (year != 2026) return new List<Holiday>();

        return new List<Holiday>
        {
            new Holiday { Date = new DateOnly(2026, 1, 1), Name = "Tahun Baru 2026 Masehi", Description = "Tahun Baru Masehi", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 1, 16), Name = "Isra Mi'raj Nabi Muhammad SAW", Description = "Peringatan Isra Mi'raj", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 2, 17), Name = "Tahun Baru Imlek 2577 Kongzili", Description = "Tahun Baru Imlek", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 3, 20), Name = "Hari Suci Nyepi (Tahun Baru Saka 1948)", Description = "Hari Suci Nyepi", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 3, 21), Name = "Hari Raya Idul Fitri 1447 Hijriah (Hari 1)", Description = "Idul Fitri 1447 H", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 3, 22), Name = "Hari Raya Idul Fitri 1447 Hijriah (Hari 2)", Description = "Idul Fitri 1447 H", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 4, 3), Name = "Wafat Yesus Kristus (Jumat Agung)", Description = "Wafat Yesus Kristus", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 5, 1), Name = "Hari Buruh Internasional", Description = "May Day", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 5, 14), Name = "Kenaikan Yesus Kristus", Description = "Kenaikan Yesus Kristus", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 5, 27), Name = "Hari Raya Idul Adha 1447 Hijriah", Description = "Idul Adha 1447 H", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 5, 31), Name = "Hari Raya Waisak 2570 BE", Description = "Hari Raya Waisak", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 6, 1), Name = "Hari Lahir Pancasila", Description = "Hari Lahir Pancasila", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 6, 16), Name = "Tahun Baru Islam 1448 Hijriah", Description = "1 Muharram 1448 H", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 8, 17), Name = "Hari Proklamasi Kemerdekaan RI", Description = "HUT RI ke-81", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 8, 25), Name = "Maulid Nabi Muhammad SAW", Description = "Peringatan Maulid Nabi", IsNational = true },
            new Holiday { Date = new DateOnly(2026, 12, 25), Name = "Hari Raya Natal", Description = "Hari Raya Natal", IsNational = true }
        };
    }
}
