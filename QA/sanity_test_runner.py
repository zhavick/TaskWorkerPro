#!/usr/bin/env python3
"""
Work Tracker Pro (TrackerKerja Modern) v4.8 - Automated SIT/UAT Sanity Test Runner
Checks core read-only & non-destructive endpoints across all 26 system modules.
Conforms to QA/README.md (v4.8 SIT & UAT Ready Edition).
"""
import argparse
import json
import sys
import urllib.error
import urllib.request

DEFAULT_BASE_URL = "http://localhost:5010"
DEFAULT_EMAIL = "admin@trackerkerja.local"
DEFAULT_PASSWORD = "AdminSecurePassword2026!"


def request(base_url, method, path, data=None, token=None, timeout=15):
    url = f"{base_url.rstrip('/')}{path}"
    headers = {
        "Content-Type": "application/json",
        "Accept": "application/json",
    }
    if token:
        headers["Authorization"] = f"Bearer {token}"

    body = json.dumps(data).encode("utf-8") if data is not None else None
    req = urllib.request.Request(url, data=body, headers=headers, method=method)

    try:
        with urllib.request.urlopen(req, timeout=timeout) as resp:
            content_type = resp.headers.get("Content-Type", "")
            raw = resp.read()
            if "application/json" in content_type:
                try:
                    resp_data = json.loads(raw.decode("utf-8"))
                except Exception:
                    resp_data = raw.decode("utf-8", errors="replace")
            else:
                resp_data = f"<binary/text: {len(raw)} bytes>"
            return resp.status, resp_data, None
    except urllib.error.HTTPError as e:
        raw = e.read()
        try:
            err_data = json.loads(raw.decode("utf-8"))
        except Exception:
            err_data = raw.decode("utf-8", errors="replace")
        return e.code, err_data, f"HTTPError {e.code}"
    except Exception as ex:
        return 0, None, str(ex)


def parse_args():
    parser = argparse.ArgumentParser(
        description="TrackerKerja Modern v4.8 - SIT/UAT Sanity Test Runner (26 Modules)"
    )
    parser.add_argument("--base-url", default=DEFAULT_BASE_URL, help="Target backend API base URL")
    parser.add_argument("--email", default=DEFAULT_EMAIL, help="Admin email for JWT login")
    parser.add_argument("--password", default=DEFAULT_PASSWORD, help="Admin password for JWT login")
    parser.add_argument("--timeout", type=int, default=15, help="Per-request timeout in seconds")
    return parser.parse_args()


def main():
    args = parse_args()
    base_url = args.base_url.rstrip("/")

    print("=" * 92)
    print("  WORK TRACKER PRO (TrackerKerja Modern) v4.8 - SIT/UAT SANITY TEST RUNNER (26 MODULES)")
    print(f"  Target URL : {base_url}")
    print("=" * 92)

    results = []

    # 1. API & Swagger Spec (Public)
    status, _, err = request(base_url, "GET", "/swagger/v1/swagger.json", timeout=args.timeout)
    results.append(("API", "Swagger OpenAPI v3 Spec", "/swagger/v1/swagger.json", status, err))

    # 2. Auth Login (Acquires JWT for authenticated module checks)
    login_payload = {"email": args.email, "password": args.password}
    status, login_res, err = request(base_url, "POST", "/api/auth/login", data=login_payload, timeout=args.timeout)
    token = None
    if status == 200 and isinstance(login_res, dict):
        token = login_res.get("accessToken") or (login_res.get("data") or {}).get("accessToken")
    results.append(("AUTH", "Admin Login & JWT Issuance", "/api/auth/login", status, err))

    if not token:
        print("\nFATAL: Failed to acquire JWT Token. Aborting authenticated checks.")
        print(f"Login Response ({status}): {login_res}\n")
        return 1

    # 3. Non-destructive / Read-Only Authenticated Module Checks (26 Modules)
    endpoints = [
        # Core Auth, Profile & Multi-Tenant
        ("AUTH", "Profile Context Verification", "GET", "/api/profile", None),
        ("NOTIF", "User Notification Preferences", "GET", "/api/profile/notification-preferences", None),
        ("TENANT", "Companies Directory", "GET", "/api/companies", None),
        ("TENANT", "Company Module Matrix", "GET", "/api/companies/module-matrix", None),
        ("TENANT", "Company Storage Quota", "GET", "/api/companies/storage-quota", None),
        # Projects & Client Sharing
        ("PROJ", "List Projects", "GET", "/api/projects", None),
        ("PROJ", "Project Share Targets (Clients)", "GET", "/api/projects/share-targets", None),
        # Tasks, Kanban, Duplicates & Duration
        ("TASK", "List Tasks (WBS & Progress)", "GET", "/api/tasks", None),
        ("TASK", "Duplicate Tasks Detection", "GET", "/api/tasks/duplicates", None),
        ("TASK", "Duration Preview (Work Schedule)", "GET", "/api/tasks/duration-preview?durationMinutes=60", None),
        ("KANBAN", "Kanban Board Payload", "GET", "/api/tasks/kanban", None),
        # Timesheets & Attendance
        ("TIME", "Active Stopwatch & Timers", "GET", "/api/timesheets/active-timers", None),
        ("TIME", "Timesheet Work Sessions", "GET", "/api/timesheets", None),
        ("ATTEND", "Today Attendance Status", "GET", "/api/attendances/today", None),
        ("ATTEND", "Attendance Work Schedule", "GET", "/api/attendances/work-schedule", None),
        ("ATTEND", "Monthly Attendance Summary", "GET", "/api/attendances/summary", None),
        # Notes & Excel Interoperability
        ("NOTE", "Work Notes & Attachments", "GET", "/api/notes", None),
        ("EXCEL", "Standard Task Tracker v2 Template", "GET", "/api/tasks/export/template", None),
        ("EXCEL", "ARMS Format Excel Template", "GET", "/api/tasks/export/arms-template", None),
        # Team & Calendar
        ("TEAM", "Team Directory & Members", "GET", "/api/members", None),
        ("CAL", "Calendar Scheduled Events", "GET", "/api/calendar/events", None),
        # Developer Tools (Format only, non-destructive)
        ("DEV", "SQL Formatter Dialects", "GET", "/api/sqltools/dialects", None),
        ("DEV", "JSON Format & Validate", "POST", "/api/devtools/json/format", {"jsonString": "{\"status\":\"ok\"}"}),
        # Audit, Master Data & Theme/Settings
        ("AUDIT", "Audit Trail Summary Analytics", "GET", "/api/audit-logs/summary", None),
        ("MASTER", "Master Priorities", "GET", "/api/master-data/priorities", None),
        ("MASTER", "Master Holidays", "GET", "/api/master-data/holidays", None),
        ("MASTER", "Master Clients", "GET", "/api/master-data/clients", None),
        ("THEME", "System Settings & Themes", "GET", "/api/settings", None),
        # Gamification & Notifications
        ("GAME", "Gamification Status", "GET", "/api/gamification/status", None),
        ("GAME", "Gamification Badges Catalog", "GET", "/api/gamification/badges", None),
        ("GAME", "Admin Rewards Catalog", "GET", "/api/gamification/admin/rewards", None),
        ("NOTIF", "Notifications List", "GET", "/api/notifications", None),
        ("NOTIF", "Notifications Unread Count", "GET", "/api/notifications/unread-count", None),
        ("NOTIF", "Official Announcements", "GET", "/api/announcements", None),
        ("NOTIF", "SMTP Email Config", "GET", "/api/email-config", None),
        # Enterprise Modules: Invoice, Payments, DMS, Ticketing, Messages
        ("INV", "Invoices List", "GET", "/api/invoices", None),
        ("INV", "Invoices Summary KPI", "GET", "/api/invoices/summary", None),
        ("INV", "Master Invoice Items", "GET", "/api/invoices/items", None),
        ("PAY", "Invoice Payments Ledger", "GET", "/api/invoices/payments", None),
        ("DMS", "Documents Repository (DMS)", "GET", "/api/documents", None),
        ("TICKET", "Issue Tickets List", "GET", "/api/issues", None),
        ("MSG", "Messages Contacts", "GET", "/api/messages/contacts", None),
        ("MSG", "Messages Upload Limit", "GET", "/api/messages/upload-limit", None),
        ("MSG", "Messages Unread Count", "GET", "/api/messages/unread-count", None),
        # Sync & Data Maintenance (Purge Stats)
        ("SYNC", "Host Sync Ping", "GET", "/api/sync/ping", None),
        ("SYNC", "Sync Summary / History", "GET", "/api/sync/summary", None),
        ("SYNC", "Background Import Status", "GET", "/api/sync/import-status", None),
        ("PURGE", "Maintenance & Companies-With-Tasks", "GET", "/api/settings/maintenance/stats", None),
    ]

    for mod, desc, meth, path, payload in endpoints:
        s, data, error = request(base_url, meth, path, data=payload, token=token, timeout=args.timeout)
        results.append((mod, desc, path, s, error))

    # Print Report
    print(f"\n{'No':<3} | {'Modul':<7} | {'Deskripsi Uji':<38} | {'Status':<6} | {'HTTP':<5} | {'Detail':<18}")
    print("-" * 92)

    all_passed = True
    for i, (mod, desc, path, st, err) in enumerate(results, 1):
        passed = st == 200
        status_text = "PASS" if passed else "FAIL"
        if not passed:
            all_passed = False
        detail_text = "OK" if passed else (err or "Unknown error")
        print(f"{i:<3} | {mod:<7} | {desc:<38} | {status_text:<6} | {st:<5} | {detail_text[:18]}")

    print("=" * 92)
    total = len(results)
    passed_count = sum(1 for r in results if r[3] == 200)
    failed_count = total - passed_count
    print(f"TOTAL: {total} | PASSED: {passed_count} | FAILED: {failed_count} | SUCCESS RATE: {(passed_count/total)*100:.1f}%\n")

    return 0 if all_passed else 1


if __name__ == "__main__":
    sys.exit(main())
