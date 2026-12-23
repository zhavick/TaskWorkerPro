# Buku Panduan Pengguna (User Guide)
# Work Tracker Pro (TrackerKerja Modern)

> **Versi Aplikasi**: 4.10 (Sinkronisasi Resumable Checkpoint, Notifikasi Invoice `Sent` ke Perusahaan Client & Akses Lihat Read-Only, Gantt & Workload Planner, UAT & BAST Digital, Suite QA SIT/UAT)  
> **Target Pengguna**: Seluruh Karyawan, System Analyst, Developer, QA, Technical Writer, Project Lead, dan Administrator  
> **Terakhir Diperbarui**: 23 Desember 2026  

---

## Daftar Isi Panduan

1. [Pengenalan & Memulai Aplikasi](#1-pengenalan--memulai-aplikasi)
   - 1.1 [Halaman Masuk (Login Modern Lottie, Registrasi Kode Perusahaan & Admin Approval)](#11-halaman-masuk-login-modern-lottie-registrasi-kode-perusahaan--admin-approval)
   - 1.2 [Tata Letak Antarmuka, Topbar Minimalis, Tur Layar & Paginasi Grid AJAX](#12-tata-letak-antarmuka-topbar-minimalis-tur-layar--paginasi-grid-ajax)
   - 1.3 [Kustomisasi 40 Tema Tampilan & 5 Google Fonts Switcher](#13-kustomisasi-40-tema-tampilan--5-google-fonts-switcher)
   - 1.4 [Keamanan Sesi, Peringatan 5 Menit & Auto-Logout Inaktivitas 1 Jam](#14-keamanan-sesi-peringatan-5-menit--auto-logout-inaktivitas-1-jam)
   - 1.5 [Prosedur Pengaturan Ulang Kata Sandi (Reset Password & User Claim Link)](#15-prosedur-pengaturan-ulang-kata-sandi-reset-password--user-claim-link)
2. [Dashboard & Ringkasan Kinerja](#2-dashboard--ringkasan-kinerja)
   - 2.1 [Kartu Metrik & Statistik Pribadi](#21-kartu-metrik--statistik-pribadi)
   - 2.2 [Pemberitahuan & Notifikasi Lonceng](#22-pemberitahuan--notifikasi-lonceng)
   - 2.3 [Distribusi Tugas, Beban Kerja Proyek & Eksklusi Akun Administrator](#23-distribusi-tugas-beban-kerja-proyek--eksklusi-akun-administrator)
3. [Modul Task (Manajemen Tugas Kerja)](#3-modul-task-manajemen-tugas-kerja)
   - 3.1 [Membuat Tugas Baru](#31-membuat-tugas-baru)
   - 3.2 [Daftar Tugas, Visualisasi Distribusi Proyek, Pengurutan Hari Ini & Filter Tanggal Cepat](#32-daftar-tugas-visualisasi-distribusi-proyek-pengurutan-hari-ini--filter-tanggal-cepat)
   - 3.3 [Memperbarui Status & Slider Kemajuan (0–100%)](#33-memperbarui-status--slider-kemajuan-0100)
   - 3.4 [Sub-Task (Hierarki Tugas Induk & Anak)](#34-sub-task-hierarki-tugas-induk--anak)
   - 3.5 [Mencatat Kendala (Obstacle) & Solusi Teknis](#35-mencatat-kendala-obstacle--solusi-teknis)
   - 3.6 [Papan Kanban Interaktif (Geser & Letakkan)](#36-papan-kanban-interaktif-geser--letakkan)
   - 3.7 [Import Data Tugas dari Excel (Format Standar & Format ARMS)](#37-import-data-tugas-dari-excel-format-standar--format-arms)
   - 3.8 [Re-upload Data Tugas Excel dengan Diff Engine & In-Place Update (Anti-Duplikasi)](#38-re-upload-data-tugas-excel-dengan-diff-engine--in-place-update-anti-duplikasi)
   - 3.9 [Kartu Catatan & Dokumentasi Terkait pada Halaman Detail/Edit Tugas (/tasks/[id])](#39-kartu-catatan--dokumentasi-terkait-pada-halaman-detailedit-tugas-tasksid)
   - 3.10 [Penyatuan Formulir Edit Tugas & Pengisian Jam Kerja Manual (Satu Tombol Simpan)](#310-penyatuan-formulir-edit-tugas--pengisian-jam-kerja-manual-satu-tombol-simpan)
   - 3.11 [Hak Akses Edit Tugas untuk Project Manager (Sesama Perusahaan)](#311-hak-akses-edit-tugas-untuk-project-manager-sesama-perusahaan)
   - 3.12 [Export Data Tugas ke Excel & Format Impor Ulang (RBAC Multi-Tenant)](#312-export-data-tugas-ke-excel--format-impor-ulang-rbac-multi-tenant)
4. [Modul Project (Manajemen Proyek, Finansial & Alokasi Massal Tugas)](#4-modul-project-manajemen-proyek-finansial--alokasi-massal-tugas)
   - 4.1 [Membuat & Mengelola Proyek (Client, PM, Budget & Actual Cost)](#41-membuat--mengelola-proyek-client-pm-budget--actual-cost)
   - 4.2 [Analitik Finansial, Indikator Burn Rate & Linimasa Proyek](#42-analitik-finansial-indikator-burn-rate--linimasa-proyek)
   - 4.3 [Alokasi Massal Tugas ke Proyek (Bulk Task Assignment)](#43-alokasi-massal-tugas-ke-proyek-bulk-task-assignment)
5. [Modul Timesheet & Pelacakan Jam Kerja](#5-modul-timesheet--pelacakan-jam-kerja)
   - 5.1 [Pencatatan Jam Otomatis (Live Timer / Clock In & Clock Out)](#51-pencatatan-jam-otomatis-live-timer--clock-in--clock-out)
   - 5.2 [Penggunaan Multi-Timer Bersamaan](#52-penggunaan-multi-timer-bersamaan)
   - 5.3 [Pencatatan Jam Kerja Manual](#53-pencatatan-jam-kerja-manual)
   - 5.4 [Notifikasi Pengingat Pengisian Timesheet (Cut-Off Tanggal 25)](#54-notifikasi-pengingat-pengisian-timesheet-cut-off-tanggal-25)
   - 5.5 [Export Laporan Excel Timesheet Resmi (Format Standar Elistec)](#55-export-laporan-excel-timesheet-resmi-format-standar-elistec)
   - 5.6 [Grafik Batang Beban Kerja Anggota Tim pada Halaman Laporan (/reports)](#56-grafik-batang-beban-kerja-anggota-tim-pada-halaman-laporan-reports)
6. [Modul Absensi & Presensi Kerja (Attendance)](#6-modul-absensi--presensi-kerja-attendance)
   - 6.1 [Pencatatan 1-Click Clock In & Clock Out Harian dengan Live Timer](#61-pencatatan-1-click-clock-in--clock-out-harian-dengan-live-timer)
   - 6.2 [Status Kehadiran Fleksibel (Hadir, WFH, Sakit, Izin, Cuti, Dinas Luar)](#62-status-kehadiran-fleksibel-hadir-wfh-sakit-izin-cuti-dinas-luar)
   - 6.3 [Sinkronisasi Presensi Cerdas dari Tugas (8 Jam/Hari) & Penanganan Hari Kerja](#63-sinkronisasi-presensi-cerdas-dari-tugas-8-jamhari--penanganan-hari-kerja)
   - 6.4 [Matriks Kehadiran Bulanan Tim & Audit Harian (Rekonsiliasi Lengkap Seluruh Anggota)](#64-matriks-kehadiran-bulanan-tim--audit-harian-rekonsiliasi-lengkap-seluruh-anggota)
7. [Modul Kalender Kerja & Jadwal (Calendar)](#7-modul-kalender-kerja--jadwal-calendar)
   - 7.1 [Tampilan Kalender Berbasis Peran (RBAC Filter)](#71-tampilan-kalender-berbasis-peran-rbac-filter)
   - 7.2 [Fitur Khusus Administrator (Dropdown Semua Tugas vs Tugas Saya)](#72-fitur-khusus-administrator-dropdown-semua-tugas-vs-tugas-saya)
   - 7.3 [Deteksi Irisan Jadwal & Detail PIC](#73-deteksi-irisan-jadwal--detail-pic)
8. [Modul Catatan Kerja & Dokumentasi (Notes)](#8-modul-catatan-kerja--dokumentasi-notes)
   - 8.1 [Membuat Catatan dengan Rich-Text Editor](#81-membuat-catatan-dengan-rich-text-editor)
   - 8.2 [Menyematkan Catatan Penting (Pin Note)](#82-menyematkan-catatan-penting-pin-note)
   - 8.3 [Menghubungkan Catatan ke Tugas atau Proyek](#83-menghubungkan-catatan-ke-tugas-atau-proyek)
   - 8.4 [Mengunggah Berkas Lampiran](#84-mengunggah-berkas-lampiran)
   - 8.5 [Penyaringan Catatan Berdasarkan Tugas Terkait (/notes?taskId=...)](#85-penyaringan-catatan-berdasarkan-tugas-terkait-notestaskid)
9. [Modul JSON Payload Tools](#9-modul-json-payload-tools)
   - 9.1 [Merapikan Format JSON (Beautify)](#91-merapikan-format-json-beautify)
   - 9.2 [Validasi Sintaks & Minify JSON](#92-validasi-sintaks--minify-json)
   - 9.3 [Penyimpanan Template Payload Pengujian](#93-penyimpanan-template-payload-pengujian)
10. [Modul SQL Beautifier & Formatter Tools](#10-modul-sql-beautifier--formatter-tools)
    - 10.1 [Format & Beautify 15+ Dialek SQL Engine](#101-format--beautify-15-dialek-sql-engine)
    - 10.2 [Validasi Sintaks & Minifikasi Kueri](#102-validasi-sintaks--minifikasi-kueri)
    - 10.3 [Penyimpanan Snippet Kueri SQL Terkait Tugas](#103-penyimpanan-snippet-kueri-sql-terkait-tugas)
11. [Modul Laporan & Analitik Kinerja](#11-modul-laporan--analitik-kinerja)
12. [Modul Anggota Tim (Member), Grouping Perusahaan Admin, Pure Grid Card & Banner Cover](#12-modul-anggota-tim-member-grouping-perusahaan-admin-pure-grid-card--banner-cover)
13. [Modul Master Data, Konfigurasi 4-Tab, Sinkronisasi Multi-Instance & Backup](#13-modul-master-data-konfigurasi-4-tab-sinkronisasi-multi-instance--backup)
    - 13.1 [Arsitektur Konfigurasi Sistem 4-Tab Modular](#131-arsitektur-konfigurasi-sistem-4-tab-modular)
    - 13.2 [Master Kategori, Prioritas, dan Status](#132-master-kategori-prioritas-dan-status)
    - 13.3 [Master Milestone SDLC Waterfall](#133-master-milestone-sdlc-waterfall)
    - 13.4 [Master Hari Libur Nasional](#134-master-hari-libur-nasional)
    - 13.5 [Sinkronisasi Multi-Instance ke Host Induk (Online Streaming Base64 & Paket ZIP)](#135-sinkronisasi-multi-instance-ke-host-induk-online-streaming-base64--paket-zip)
    - 13.6 [Backup & Restore Database (.db & .sql)](#136-backup--restore-database-db--sql)
    - 13.7 [Integrasi Server Email (SMTP), Diagnostik Koneksi & 7 Template Event](#137-integrasi-server-email-smtp-diagnostik-koneksi--7-template-event)
    - 13.8 [Audit Trail, Line Chart CRUD Interaktif & Modal Detail Aktivitas](#138-audit-trail-line-chart-crud-interaktif--modal-detail-aktivitas)
14. [Modul Gamifikasi, Aturan Poin 15 & 30 Hari, Daily Check-In & Hadiah](#14-modul-gamifikasi-aturan-poin-15--30-hari-daily-check-in--hadiah)
    - 14.1 [Navigasi Terpadu Sub-Modul & 4 Kartu Metrik KPI Gamifikasi](#141-navigasi-terpadu-sub-modul--4-kartu-metrik-kpi-gamifikasi)
    - 14.2 [Saldo Awal Bulanan (0), Aturan Poin 15/30 Hari & Aturan Streak (Reset 2 Hari)](#142-saldo-awal-bulanan-0-aturan-poin-1530-hari--aturan-streak-reset-2-hari)
    - 14.3 [Milestone Bulanan (Streak 30 Hari) & Hadiah Spesial](#143-milestone-bulanan-streak-30-hari--hadiah-spesial)
    - 14.4 [Koleksi 42 Master Badge Gaul & Modern Anak Muda](#144-koleksi-42-master-badge-gaul--modern-anak-muda)
    - 14.5 [Katalog Hadiah & Penukaran Poin (1 Poin = Rp 100)](#145-katalog-hadiah--penukaran-poin-1-poin--rp-100)
    - 14.6 [Manajemen Master Hadiah & Persetujuan Klaim (Admin Approval)](#146-manajemen-master-hadiah--persetujuan-klaim-admin-approval)
15. [Tata Letak Studio Bentang Penuh (Full-Width Responsive Studio Layout)](#15-tata-letak-studio-bentang-penuh-full-width-responsive-studio-layout)
    - 15.1 [Prinsip Kerja Kanvas Studio 2-Kolom & Bilah Aksi Bawah](#151-prinsip-kerja-kanvas-studio-2-kolom--bilah-aksi-bawah)
    - 15.2 [Operasional Halaman Edit Tugas (/Task/Edit)](#152-operasional-halaman-edit-tugas-taskedit)
    - 15.3 [Operasional Halaman Edit Catatan (/Note/Edit)](#153-operasional-halaman-edit-catatan-noteedit)
    - 15.4 [Operasional Halaman Edit Anggota Tim (/Member/Edit)](#154-operasional-halaman-edit-anggota-tim-memberedit)
    - 15.5 [Operasional Halaman Edit Proyek (/Project/Edit)](#155-operasional-halaman-edit-proyek-projectedit)
    - 15.6 [Operasional Halaman Profil Akun (/Account/Profile)](#156-operasional-halaman-profil-akun-accountprofile)
16. [Panduan Pengujian Mutu (QA) & Pelacakan Test Case E2E Excel](#16-panduan-pengujian-mutu-qa--pelacakan-test-case-e2e-excel)
    - 16.1 [Struktur Paket Pengujian QA & Berkas Matriks](#161-struktur-paket-pengujian-qa--berkas-matriks)
    - 16.2 [Navigasi 4 Lembar Kerja Buku Tracking Excel](#162-navigasi-4-lembar-kerja-buku-tracking-excel)
    - 16.3 [Prosedur Eksekusi Pengujian & Pencatatan Bug (Defect Logging)](#163-prosedur-eksekusi-pengujian--pencatatan-bug-defect-logging)
17. [Tips & Pertanyaan Umum (FAQ)](#17-tips--pertanyaan-umum-faq)
18. [Panduan Menjalankan Aplikasi via Docker](#18-panduan-menjalankan-aplikasi-via-docker)
19. [Modul Pengumuman Resmi & Notifikasi Modal Popup](#19-modul-pengumuman-resmi--notifikasi-modal-popup)
20. [Pemeliharaan Basis Data & Kompaksi Ruang Penyimpanan (VACUUM)](#20-pemeliharaan-basis-data--kompaksi-ruang-penyimpanan-vacuum)
21. [Modul Deteksi Integritas, Peringatan Dashboard & Pembersihan Duplikasi Tugas Redundan](#21-modul-deteksi-integritas-peringatan-dashboard--pembersihan-duplikasi-tugas-redundan)
    - 21.1 [Peringatan Darurat Tugas Duplikat pada Dashboard](#211-peringatan-darurat-tugas-duplikat-pada-dashboard)
    - 21.2 [Pembersihan Otomatis 1-Klik & Modal Inspeksi Salinan](#212-pembersihan-otomatis-1-klik--modal-inspeksi-salinan)
    - 21.3 [Smart Re-linking Sesi Kerja, Catatan & Subtask](#213-smart-re-linking-sesi-kerja-catatan--subtask)
    - 21.4 [Proteksi Pencegahan Input Ganda](#214-proteksi-pencegahan-input-ganda)
22. [Konfigurasi Gamifikasi, Nilai Tukar Poin Rupiah & Plafon Anggaran Klaim](#22-konfigurasi-gamifikasi-nilai-tukar-poin-rupiah--plafon-anggaran-klaim)
    - 22.1 [Pengaturan Rasio Nilai Tukar Poin (Acuan 10 Poin = Rp 100) & Tombol Preset](#221-pengaturan-rasio-nilai-tukar-poin-acuan-10-poin--rp-100--tombol-preset)
    - 22.2 [Live Interactive Simulator Penukaran Hadiah](#222-live-interactive-simulator-penukaran-hadiah)
    - 22.3 [Plafon Anggaran Pengeluaran Bulanan & Progress Bar Utilisasi](#223-plafon-anggaran-pengeluaran-bulanan--progress-bar-utilisasi)
    - 22.4 [Metrik Keuangan Klaim Real-Time & Batasan Transaksi](#224-metrik-keuangan-klaim-real-time--batasan-transaksi)
23. [Modul Invoice & Penagihan Proyek](#23-modul-invoice--penagihan-proyek)
    - 23.1 [Pembaruan Status Invoice Real-Time pada UI Grid](#231-pembaruan-status-invoice-real-time-pada-ui-grid)
    - 23.2 [Registrasi Instan Perusahaan Baru dari Form/Dropdown Invoice](#232-registrasi-instan-perusahaan-baru-dari-formdropdown-invoice)
    - 23.3 [Katalog Master Item Tagihan & Jasa (MasterInvoiceItems)](#233-katalog-master-item-tagihan--jasa-masterinvoiceitems)
    - 23.4 [Pratinjau & Cetak Dokumen PDF Standar A4](#234-pratinjau--cetak-dokumen-pdf-standar-a4)
24. [Modul Kuota Penyimpanan Perusahaan & Batas Ukuran File](#24-modul-kuota-penyimpanan-perusahaan--batas-ukuran-file)
    - 24.1 [Manajemen Kuota Penyimpanan per Perusahaan](#241-manajemen-kuota-penyimpanan-per-perusahaan)
    - 24.2 [Batas Maksimal Ukuran Unggah Berkas](#242-batas-maksimal-ukuran-unggah-berkas)
25. [Modul Pembayaran Invoice & Kas Masuk](#25-modul-pembayaran-invoice--kas-masuk)
    - 25.1 [Ringkasan KPI Finansial Kas Masuk](#251-ringkasan-kpi-finansial-kas-masuk)
    - 25.2 [Mencatat Transaksi Pembayaran Baru](#252-mencatat-transaksi-pembayaran-baru)
    - 25.3 [Penyaringan, Pencarian & Ekspor Laporan (Excel, CSV, Cetak PDF)](#253-penyaringan-pencarian--ekspor-laporan-excel-csv-cetak-pdf)
26. [Kustomisasi Animasi Lottie & Branding Halaman Login](#26-kustomisasi-animasi-lottie--branding-halaman-login)
    - 26.1 [Mengunggah Animasi Lottie JSON Kustom](#261-mengunggah-animasi-lottie-json-kustom)
    - 26.2 [Penggunaan Gambar Grafis Biasa & Reset Bawaan](#262-penggunaan-gambar-grafis-biasa--reset-bawaan)
27. [Harmonisasi Tombol Simpan Konfigurasi (Single-Action Sticky Bar)](#27-harmonisasi-tombol-simpan-konfigurasi-single-action-sticky-bar)
28. [Prosedur Pengosongan Basis Data (Clean Data) & Impor Paket 500MB](#28-prosedur-pengosongan-basis-data-clean-data--impor-paket-500mb)
    - 28.1 [Fitur Pengosongan Data Operasional (Clean Data)](#281-fitur-pengosongan-data-operasional-clean-data)
    - 28.2 [Sinkronisasi Remote dengan Kunci Rahasia Host & Impor Paket 500MB](#282-sinkronisasi-remote-dengan-kunci-rahasia-host--impor-paket-500mb)
29. [Pembaruan v4.6: Fitur & Panduan Terbaru](#29-pembaruan-v46-fitur--panduan-terbaru)
30. [Pembaruan v4.7: Kolaborasi Client Proyek, Auto-Split Sync, CLI Import & Penyempurnaan](#30-pembaruan-v47-kolaborasi-client-proyek-auto-split-sync-cli-import--penyempurnaan)
31. [Pembaruan v4.8: Reset Parsial per Perusahaan Ber-Task, Ekspor Tugas Lengkap & Auto-Batch Sync](#31-pembaruan-v48-reset-parsial-per-perusahaan-ber-task-ekspor-tugas-lengkap--auto-batch-sync)

---

## 1. Pengenalan & Memulai Aplikasi

**Work Tracker Pro (TrackerKerja)** adalah aplikasi manajemen pekerjaan terpadu yang dirancang untuk mempermudah tim dalam merencanakan tugas, mencatat waktu kerja secara akurat (*timesheet*), mengelola absensi kehadiran, mendokumentasikan kendala dan solusi teknis, mengolah payload data/SQL, serta menghasilkan laporan kerja siap pakai.

### 1.1 Halaman Masuk (Login Modern Lottie, Registrasi Kode Perusahaan & Admin Approval)
1. **Masuk ke Aplikasi (Login)**:
   - Buka peramban web dan akses alamat aplikasi TrackerKerja.
   - Halaman login dilengkapi animasi visual **Lottie modern**, tombol sakelar instan **Mode Gelap / Terang** di pojok kanan atas tanpa reload, dan dropdown perusahaan bertenaga **Select2**.
   - Masukkan **Alamat Email** dan **Kata Sandi (Password)** Anda yang telah terverifikasi.
   - Beri tanda centang pada opsi **Ingat Saya (Remember Me)** jika Anda ingin sesi login tetap tersimpan pada perangkat pribadi.
   - Klik tombol **Masuk (Login)** untuk masuk ke Dashboard utama.
   - *Catatan Keamanan*: Jika sesi Anda kedaluwarsa karena tidak ada aktivitas selama 1 jam, sistem otomatis mengalihkan Anda kembali ke halaman ini dengan notifikasi kuning: *"Sesi Anda telah berakhir karena tidak ada aktivitas selama 1 jam. Silakan masuk kembali."*

   > 🔑 **Akun Bawaan Default Demo (PT. Demo Aplikasi Sejahtera - Kode: `DEMOAPP`)**:
   > Untuk kebutuhan pengujian, telah disiapkan akun demo dengan kata sandi: **`Password123!`**
   > - **Frontend Developer**: `user.ui@demo.com`
   > - **Backend Developer**: `user.backend@demo.com`
   > - **Project Manager**: `user.pm@demo.com`
   >
   > Akun Administrator MaktabIT Technology (Kode: `MAKTABIT`):
   > - **Super Administrator**: `admin@trackerkerja.local` / `AdminSecurePassword2026!`
   > - **System Administrator**: `admin@trackerkerja.com` / `AdminSecure@2026!!`

2. **Pendaftaran Pengguna Baru Berbasis Kode Perusahaan (Zero-Knowledge Privacy)**:
   - Pada halaman login, klik tombol **Daftar Akun Baru**.
   - Demi melindungi kerahasiaan bisnis dan mencegah kebocoran daftar klien perusahaan ke publik, formulir registrasi **tidak menampilkan daftar publik nama-nama perusahaan**.
   - Isi formulir pendaftaran:
     - **Nama Lengkap**: Nama lengkap Anda.
     - **Alamat Email**: Email aktif kantor atau pribadi.
     - **Jabatan / Posisi**: Peran kerja Anda (misal: *Lead Developer*, *Quality Assurance*, *System Analyst*).
     - **Pilihan Afiliasi Perusahaan**:
       1. **Masukkan Kode Perusahaan**: Pilih opsi ini jika kantor/tim Anda telah terdaftar. Masukkan **Kode Perusahaan** (contoh: `ELISTEC`, `ACME`). Sistem akan mencocokkan kode secara otomatis dengan huruf kapital (*case-insensitive*).
       2. **Daftarkan Perusahaan Baru**: Pilih opsi ini jika Anda adalah personel pertama yang mendaftarkan kantor/unit kerja baru. Masukkan **Nama Perusahaan** dan tentukan **Kode Perusahaan Baru** yang unik (minimal 3 karakter alfanumerik huruf kapital, misal: `CORP`). Kode ini nantinya dapat Anda bagikan kepada rekan tim agar mereka dapat bergabung ke tenant perusahaan Anda.
     - **Kata Sandi & Konfirmasi Kata Sandi**: Minimal 6 karakter dengan kombinasi huruf dan angka.
   - Klik **Daftar Sekarang**.
   - *Prinsip Isolasi Data*: Setelah akun aktif, Anda hanya dapat melihat dan mengelola tugas, proyek, presensi, timesheet, catatan, dan anggota tim milik perusahaan Anda sendiri.

3. **Alur Persetujuan Administrator (Admin Approval)**:
   - Setelah formulir registrasi dikirimkan, akun baru Anda akan berstatus **Menunggu Persetujuan (Pending Approval)**.
   - Anda **belum dapat login** ke aplikasi sampai Administrator meninjau dan menyetujui akun Anda.
   - Sistem akan secara otomatis mengirimkan notifikasi email ke Administrator.
   - Begitu Administrator menyetujui akun Anda, Anda akan menerima email pemberitahuan resmi bahwa akun telah aktif dan siap digunakan untuk login.
   - *(Bagi Administrator)*: Untuk meninjau pendaftaran baru, buka menu **Anggota Tim (`/Member`)**, buka tab **Menunggu Persetujuan**, lalu klik tombol hijau **Setujui (Approve)** atau tombol merah **Tolak (Reject)** jika pendaftaran tidak valid.

### 1.2 Tata Letak Antarmuka, Topbar Minimalis, Tur Layar & Paginasi Grid AJAX
Aplikasi TrackerKerja dirancang dengan antarmuka yang bersih, modern, dan ergonomis:
- **Bilah Samping (Sidebar)**: Pusat navigasi seluruh modul kerja (Dashboard, Tugas, Kanban, Proyek, Timesheet, Absensi, Kalender, Catatan, JSON Tools, SQL Tools, Laporan, Anggota Tim, Master Data, Konfigurasi Sistem, **Swagger API**, dan **Panduan Pengguna PDF**).
- **Bilah Atas (Topbar)**: Menampilkan judul halaman aktif, badge nama perusahaan/tim Anda, kotak pencarian cepat global, tombol aksi cepat *Import Excel*, lonceng notifikasi tugas cerdas, pemilih 40 tema dinamis & 5 font, serta kartu avatar profil akun dengan tombol dropdown navigasi lengkap.
- **Tur Interaktif Layar (*Interactive Onboarding Tour*)**:
  - Saat pertama kali menggunakan aplikasi atau kapan saja dibutuhkan, Anda dapat memulai tur interaktif 6 langkah yang menyoroti modul-modul esensial.
  - Untuk memulai tur, klik menu profil Anda lalu pilih **Mulai Tur Aplikasi**, atau klik tombol bantuan di halaman panduan pengguna.
- **Paginasi Grid Tabel AJAX (*Zero Reload* - `ajax-grid-manager.js`)**:
  - Seluruh tabel utama (Tugas, Anggota Tim, Presensi, Audit Trail, dan Timesheet) mendukung navigasi halaman instan tanpa perlu memuat ulang seluruh halaman peramban web (*zero page reload*).
  - Pilihan sorting kolom, pencarian, dan perpindahan nomor halaman terjadi secara mulus dengan tetap mempertahankan posisi scroll dan status filter.

### 1.3 Kustomisasi 40 Tema Tampilan & 5 Google Fonts Switcher
Aplikasi menyediakan 40 pilihan tema warna eye-friendly dan 5 opsi jenis huruf Google Fonts:
1. **Pemilih Tema Cepat (40 Tema)**:
   - Klik tombol **Tema** di bilah atas (Topbar) atau melalui menu profil.
   - **22 Tema Terang (Light Themes)**: Indigo Nebula, Emerald Forest, Ocean Azure, Sunset Crimson, Cyberpunk Neon, Royal Amethyst, Amber Gold, Slate Minimalist, Nordic Teal, Midnight Titanium, dan 12 tema eye-friendly lainnya.
   - **18 Tema Gelap (Dark Themes)**: Nordic Frost, Midnight OLED, Cyberpunk Synthwave, Emerald Matrix, Dracula Eclipse, Abyssal Ocean, Solar Ember, dan tema ramah mata malam hari lainnya.
   - Seluruh elemen warna berganti seketika (*instant CSS transition*).
2. **Global Font Switcher (5 Pilihan Google Fonts)**:
   - Pada panel tema, pilih jenis font yang paling nyaman untuk dibaca:
     - **Inter** (Default): Seimbang, tajam, dan sangat mudah dibaca di layar kerja.
     - **Plus Jakarta Sans**: Tipografi geometris modern bergaya enterprise SaaS.
     - **Outfit**: Sans-serif kontemporer dengan kurva visual halus berkelas.
     - **Poppins**: Rounded energik yang ramah dan nyaman dipindai mata.
     - **Roboto**: Presisi tinggi dengan keterbacaan data yang rapat dan rapi.
   - Pilihan tema dan font Anda otomatis disimpan di penyimpanan lokal peramban (*localStorage*) dan langsung aktif saat membuka halaman berikutnya tanpa kedipan layar (*Anti-FOUC*).

### 1.4 Keamanan Sesi, Peringatan 5 Menit & Auto-Logout Inaktivitas 1 Jam
Untuk melindungi kerahasiaan data proyek dan jam kerja dari akses tanpa izin pada perangkat yang ditinggalkan:
- **Deteksi Inaktivitas Cerdas (`session-manager.js`)**: Sistem secara konstan mendeteksi interaksi pengguna (pergerakan mouse, ketikan keyboard, scroll layar, dan sentuhan).
- **Peringatan 5 Menit Sebelum Logout**: Jika tidak terdeteksi aktivitas selama **55 menit**, sebuah dialog modal peringatan akan muncul di tengah layar menampilkan hitung mundur waktu tersisa (300 detik) dan tombol **"Lanjutkan Sesi"**.
- **Perpanjangan Sesi**: Cukup gerakkan kursor atau klik tombol "Lanjutkan Sesi", timer inaktivitas akan di-reset kembali ke awal (60 menit).
- **Auto-Logout Otomatis**: Jika pengguna tetap tidak merespons hingga menit ke-60, sesi kerja akan dikunci secara otomatis demi keamanan dan diarahkan ke halaman login dengan informasi sesi berakhir.

### 1.5 Prosedur Pengaturan Ulang Kata Sandi (Reset Password & User Claim Link)
Jika Anda lupa kata sandi akun TrackerKerja, sistem menyediakan mekanisme pemulihan mandiri yang aman:
1. **Mengakses Formulir Lupa Kata Sandi**:
   - Pada halaman login (`/Account/Login`), klik tautan **"Lupa Kata Sandi?"** di sebelah kanan label Kata Sandi.
   - Masukkan alamat email akun Anda yang terdaftar, lalu klik tombol **"Lanjutkan Reset Kata Sandi"**.
2. **Kondisi 1: Server Email (SMTP) Sudah Dikonfigurasi**:
   - Sistem akan secara otomatis mengirimkan pesan email resmi berisi tautan aman untuk menyetel kata sandi baru.
   - Buka pesan email Anda dan klik tombol **"Reset Kata Sandi Sekarang"**.
3. **Kondisi 2: Server Email (SMTP) Belum Disetting (User Claim Link)**:
   - Jika pengaturan SMTP email belum aktif atau belum diisi oleh Administrator, sistem secara cerdas mengalihkan ke mode **Tautan Klaim Pengguna (User Claim Link)**.
   - Layar akan menampilkan kotak **Secure Claim URL** lengkap dengan tombol **"Salin Tautan"** dan tombol langsung **"Buka Formulir Reset Kata Sandi Sekarang"**.
4. **Formulir Kata Sandi Baru & Aturan Re-Entry**:
   - Masukkan kata sandi baru (minimal 6 karakter) dan ulangi kata sandi pada kolom konfirmasi (*re-entry*).
   - Klik **Simpan Kata Sandi Baru**. Setelah berhasil, Anda dapat langsung masuk menggunakan kata sandi baru tersebut.
5. **Kebijakan Keamanan & Proteksi Penguncian Akun (Lockout Policy)**:
   - **Batas Kedaluwarsa 15 Menit**: Tautan reset kata sandi hanya berlaku selama **15 menit** demi mencegah penyalahgunaan token lama.
   - **Proteksi Salah Re-Entry (3 Kali Gagal)**: Jika konfirmasi kata sandi salah dimasukkan sebanyak **3 kali berturut-turut** atau jika tautan yang digunakan telah **kedaluwarsa**, akun pengguna akan secara otomatis **DIKUNCI selama 30 menit**.
   - Selama masa penguncian, akun tidak dapat digunakan untuk login maupun meminta reset ulang.
   - **Pembukaan Kunci oleh Administrator**: Jika akun terkunci, Administrator dapat membuka kunci akun secara instan melalui menu **Anggota Tim (`/Member`)** dengan tombol **Reset Password / Buka Kunci**.

---

## 2. Dashboard & Ringkasan Kinerja

Halaman Dashboard merupakan pusat informasi terpadu yang menyajikan ikhtisar aktivitas dan produktivitas Anda.

### 2.1 Kartu Metrik & Statistik Pribadi
- **Total Tugas**: Menampilkan jumlah seluruh tugas yang ditugaskan kepada Anda.
- **Tugas Sedang Dikerjakan (In Progress)**: Jumlah tugas yang saat ini aktif dalam proses pengerjaan.
- **Tugas Selesai (Done)**: Jumlah tugas yang telah tuntas dikerjakan.
- **Jam Kerja Hari Ini**: Akumulasi durasi waktu kerja yang telah Anda catat pada hari ini.
- **Kartu Daily Check-In & Streak**:
  - Menampilkan hitungan hari beruntun (*streak flame* 🔥) serta status apakah Anda telah melakukan check-in hari ini.
  - **Jika Belum Check-In**: Kartu menyorot status *Belum Check-In Hari Ini* dengan tombol aksi langsung **Check-In Sekarang (+10 Poin)** tanpa perlu berpindah halaman (*1-click AJAX check-in*).
  - **Jika Sudah Check-In**: Kartu menampilkan status *Sudah Check-In Hari Ini* beserta ringkasan progres target 30 hari menuju milestone hadiah bulanan.
- **Widget Spanduk Pengingat Check-In (Check-In Requirement Banner)**:
  - Spanduk cerdas beranimasi di bawah salam sambutan yang mengingatkan Anda bahwa check-in harian wajib dilakukan agar streak tidak terputus (peringatan toleransi 2 hari sebelum reset).
  - Dilengkapi ringkasan saldo poin tersedia dan tombol instan klaim poin.

### 2.2 Pemberitahuan & Notifikasi Lonceng
Klik ikon **Lonceng Notifikasi** pada bilah atas untuk melihat panel pemberitahuan cerdas:
- **Tab Semua**: Seluruh pemberitahuan sistem.
- **Tab Overdue**: Tugas-tugas yang telah melewati tenggat waktu agar segera diselesaikan.
- **Tab Mendekati Deadline**: Tugas yang memiliki batas waktu dalam 2–3 hari ke depan.
- **Tab Timesheet (Pengingat Cut-Off)**: Menampilkan daftar tugas aktif yang belum memiliki catatan jam kerja (*timesheet*), terutama saat mendekati periode cut-off bulanan tanggal 25.

### 2.3 Distribusi Tugas, Beban Kerja Proyek & Eksklusi Akun Administrator
Menampilkan diagram lingkaran (*doughnut chart*) dan grafik batang interaktif untuk melihat sebaran tugas per proyek, persentase penyelesaian, serta ringkasan aktivitas terbaru tim.

> [!NOTE]
> **Eksklusi Akun Administrator dari Analitik Tim**: Seluruh akun dengan peran **Administrator** secara otomatis tidak disertakan dalam grafik tren produktivitas kerja dan distribusi beban tugas tim di dashboard. Hal ini dirancang agar data yang ditampilkan murni mencerminkan kapasitas dan kontribusi anggota pelaksana operasional teknis tanpa terdistorsi oleh data administratif.

---

## 3. Modul Task (Manajemen Tugas Kerja)

Modul Tugas adalah inti pengelolaan pekerjaan sehari-hari.

### 3.1 Membuat Tugas Baru
1. Klik tombol **+ Tugas Baru** pada bilah atas atau di halaman Daftar Tugas (`/tasks`).
2. Isi formulir pembuatan tugas:
   - **Judul Tugas**: Nama ringkas aktivitas pekerjaan (contoh: *Pembuatan Dokumen FSD Integrasi API*).
   - **Kode Tugas (Task Code)**: Dihasilkan otomatis oleh sistem (contoh: `TSK-0732`).
   - **Proyek**: Pilih proyek yang menaungi tugas ini.
   - **Kategori**: Pilih kategori kerja (misal: *System Analysis*, *Frontend*, *Backend*, *Quality Assurance*, dll).
   - **Tingkat Prioritas**: Pilih *Low*, *Medium*, *High*, atau *Critical*.
   - **Milestone SDLC**: Pilih tahapan siklus kerja (misal: *Requirement Analysis*, *System Design*, *Implementation*, *Testing & QA*, *Deployment*, *Maintenance*).
   - **Penanggung Jawab (PIC / Assigned To)**: Tentukan anggota tim yang bertugas.
   - **Tanggal Mulai & Tenggat Waktu (Due Date)**: Tentukan batas waktu pengerjaan.
   - **Deskripsi Detail**: Uraikan ruang lingkup dan instruksi tugas.
3. Klik tombol **Simpan Tugas**.

### 3.2 Daftar Tugas, Visualisasi Distribusi Proyek, Pengurutan Hari Ini & Filter Tanggal Cepat
Pada halaman `/tasks` (dengan label antarmuka bersih **"Daftar Tugas"**), Anda disajikan antarmuka visual interaktif yang kaya fitur:

#### A. Grafik Interaktif Distribusi Tugas Proyek (Stacked Bar & Donut)
Tepat di atas tabel tugas, terdapat kartu analitik distribusi tugas per proyek:
- **Membaca Status Tugas**:
  - 🟢 **Selesai (Done)**: Ditampilkan dengan warna hijau emerald.
  - 🔵 **Sedang Berjalan (In Progress)**: Ditampilkan dengan warna biru sky.
  - 🟡 **Belum Selesai (To Do)**: Ditampilkan dengan warna kuning amber.
  - 🔴 **Terlambat (Overdue)**: Ditampilkan dengan warna merah rose untuk tugas aktif yang telah melewati batas waktu tenggat.
- **Beralih Mode Tampilan (Switcher)**:
  - Klik tombol **Stacked Bar** untuk melihat grafik batang bertumpuk proporsional per proyek.
  - Klik tombol **Donut** untuk melihat proporsi volume tugas dalam diagram donat melingkar.
- **Interaktivitas Click-to-Filter**:
  - Klik salah satu batang proyek atau irisan donat pada grafik. Sistem secara instan memfilter tabel daftar tugas di bawahnya untuk hanya menampilkan tugas-tugas milik proyek tersebut tanpa perlu memuat ulang halaman!
  - Untuk melihat kembali semua tugas, klik tombol **Reset Filter Proyek** atau pilih opsi "Semua Proyek" pada dropdown filter.
- **Lipat / Tampilkan Grafik (*Collapse Toggle*)**:
  - Klik tombol toggle panah di sudut kanan kartu untuk menyembunyikan grafik saat Anda ingin memprioritaskan ruang vertikal layar untuk membaca tabel data.

#### B. Logika Pengurutan Berbasis Hari Ini (Today-First Sorting)
- **Pengurutan Default Otomatis**: Saat pertama kali membuka halaman Daftar Tugas, sistem secara otomatis menerapkan pengurutan **Hari Ini / Sekarang** (`sortBy=today`).
- **Prioritas Tugas**: Tugas yang memiliki batas waktu hari ini atau sedang aktif dikerjakan hari ini secara otomatis ditempatkan di posisi paling atas tabel (Tier 0), kemudian diikuti oleh tugas-tugas dengan tenggat waktu terdekat.
- **Badge Hijau Menyala `Hari Ini`**: Setiap baris tugas yang jatuh tempo hari ini atau aktif hari ini ditandai dengan badge khusus berwarna hijau emerald dengan animasi cahaya lembut (*glowing pulse*) agar menarik perhatian dan membantu Anda memfokuskan prioritas kerja hari ini.

#### C. Chip Filter Tanggal Cepat & Pencarian
Di atas tabel tersedia tombol chip filter cepat:
- **`Semua Tanggal`**: Menampilkan seluruh tugas tanpa batasan rentang tanggal.
- **`Hari Ini / Sekarang`**: Menyaring hanya tugas yang memiliki batas waktu atau berstatus aktif pada hari ini.
- **`Minggu Ini`**: Menyaring tugas yang dijadwalkan jatuh tempo dalam minggu berjalan.
- **Pencarian & Filter Kolom**: Anda tetap dapat memfilter tugas berdasarkan kata kunci judul/deskripsi, Proyek, Status, Prioritas, dan Penanggung Jawab (PIC).

### 3.3 Memperbarui Status & Slider Kemajuan (0–100%)
Setiap tugas dilengkapi dengan slider persentase kemajuan (*progress bar*):
- Menggeser progress ke angka **1–99%** secara otomatis mengubah status tugas menjadi **In Progress**.
- Menggeser progress ke angka **100%** secara otomatis mengubah status tugas menjadi **Done (Selesai)**.
- Sebaliknya, mengubah status langsung ke *Done* akan otomatis mengisi progress menjadi 100%.

### 3.4 Sub-Task & Pencarian Tugas Induk (Parent Task) via Select2
Untuk memecah tugas besar menjadi bagian-bagian terukur atau menghubungkan tugas baru ke induknya:
1. **Pemilihan Tugas Induk Berbasis Select2**:
   - Pada halaman **Buat Tugas Baru** (`/Task/Create`) dan **Ubah Tugas** (`/Task/Edit/{id}`), bidang **Tugas Induk (Parent Task)** dilengkapi komponen pencarian bertenaga **Select2**.
   - Anda tidak perlu menggulir daftar ratusan tugas; cukup **ketikkan kata kunci nama tugas atau kode proyek**, dan sistem langsung memfilter pilihan tugas yang relevan secara real-time.
2. **Menambahkan Sub-Task dari Detail Tugas**:
   - Buka detail tugas utama (tugas induk / *parent task*).
   - Pada bagian **Sub-Tasks**, klik **Tambah Sub-Task**.
   - Masukkan judul, prioritas, dan PIC sub-task.
3. Kemajuan (*progress bar*) tugas induk akan mencerminkan rata-rata penyelesaian seluruh sub-task di bawahnya secara proporsional.

### 3.5 Mencatat Kendala (Obstacle) & Solusi Teknis
Fitur ini sangat berguna untuk mencatat hambatan (*blocker*) selama pengerjaan:
1. Buka form Edit Tugas atau Detail Tugas.
2. Isi kolom **Kendala / Hambatan (Obstacle)** (contoh: *Menunggu akses credential database server development*).
3. Isi kolom **Solusi / Tindak Lanjut (Solution)** (contoh: *Koordinasi dengan tim IT Infra via tiket permintaan akses*).
4. Catatan kendala dan solusi akan tampil dengan kartu informasi khusus berwarna peringatan agar mudah ditinjau saat rapat berkala.

### 3.6 Papan Kanban Interaktif (Geser & Letakkan)
Buka menu **Kanban** (`/Kanban`) untuk visualisasi alur kerja bergaya kartu:
- Tiga kolom utama: **To Do (Belum Dimulai)**, **In Progress (Sedang Dikerjakan)**, dan **Done (Selesai)**.
- **Drag & Drop**: Cukup klik dan tahan kartu tugas, lalu geser ke kolom status yang diinginkan. Status tugas di database akan otomatis diperbarui.
- **Tampilan Mobile**: Pada layar ponsel, tersedia tombol tab pintar di bagian atas untuk berpindah antar kolom secara cepat dan rapi.

### 3.7 Import Data Tugas dari Excel (Format Standar & Format ARMS)
Aplikasi mendukung impor banyak tugas sekaligus melalui berkas spreadsheet Excel `.xlsx` menggunakan dua standar format:
1. **Format Standar (9 Kolom)**: Sangat cocok untuk migrasi cepat daftar backlog tugas, dilengkapi wizard preview interaktif dan tombol penugasan massal (*Bulk Assign* PIC).
2. **Format ARMS Enterprise (21 Kolom)**: Format terstruktur enterprise yang memetakan kode tugas, modul, prioritas, status, PIC penugasan, stakeholder, kendala (*obstacle*), solusi (*solution*), catatan, serta tahapan siklus Waterfall SDLC Milestone.
3. **Migrasi Otomatis Catatan Kosong dari Excel**:
   - Jika kolom Catatan pada spreadsheet terisi dan tugas yang diimpor belum memiliki catatan di sistem (atau catatan lokal masih kosong), sistem akan secara otomatis membuat dan memindahkan data catatan tersebut ke modul Catatan Tugas.
4. **Cara Melakukan Impor**:
   - Buka menu **Import Task** (`/Import`).
   - Unduh template Excel yang diinginkan (*Template 9-Kolom* atau *Template ARMS 21-Kolom*).
   - Unggah berkas yang telah diisi, tinjau tabel pratinjau data, lalu klik **Konfirmasi Import Task**.

### 3.8 Re-upload Data Tugas Excel dengan Diff Engine & In-Place Update (Anti-Duplikasi)
Fitur unggulan v4.2 memungkinkan Anda **mengunggah kembali berkas Excel yang sama atau berkas revisi** tanpa khawatir data tugas terduplikasi:
1. **Mekanisme Pencocokan Multi-Kunci**:
   - Sistem secara cerdas memindai apakah tugas pada baris Excel sudah ada di database melalui:
     - Kode Tugas resmi sistem (misal: `TK-0025`).
     - Tag indexing `code:xxxx` yang tersimpan pada tugas.
     - Kode tugas asli lembar kerja (misal: `TASK-001`, `REQ-101`).
     - Kombinasi Proyek dan Normalisasi Judul Tugas.
2. **Deteksi Perbedaan Field-by-Field (Smart Diff)**:
   - Jika tugas ditemukan di sistem, sistem membandingkan seluruh field: *Proyek, Judul, Status, Progres, Prioritas, PIC (Penanggung Jawab), Tanggal Mulai, Tenggat Waktu (Due Date), Milestone SDLC, Kendala (Obstacle), Solusi (Solution), dan Deskripsi*.
   - Jika terdapat perbedaan nilai, baris tersebut ditandai dengan status **Diperbarui (Diff)** dan menampilkan badge pill spesifik yang menyorot field apa saja yang berubah (misal: `[Status]`, `[Progress: 40% → 100%]`, `[PIC]`).
   - Jika seluruh field sama persis, baris ditandai dengan status **Sama Persis (Unchanged)** dan tidak akan diubah sembarangan.
3. **Statistik Pratinjau & Tab Filter Cepat**:
   - Dialog pratinjau impor menampilkan 5 kartu statistik ringkas:
     - 📋 **Total Baris**: Jumlah baris valid dalam berkas.
     - ➕ **Tugas Baru**: Baris yang belum pernah ada dan akan dibuat baru.
     - 🔄 **Diperbarui (Diff)**: Baris yang cocok dengan tugas lama dan memiliki nilai ter-update.
     - ⏸️ **Sama Persis**: Baris yang sudah identik di database.
     - ⚠️ **Error**: Baris dengan validasi gagal.
   - Anda dapat mengeklik tab filter di atas tabel pratinjau untuk hanya melihat tugas yang diperbarui (*Diff*), tugas baru, atau tugas yang sama persis.
4. **Eksekusi In-Place Update Aman**:
   - Saat Anda mengeklik **Konfirmasi Import Task**, sistem melakukan *in-place update* langsung pada baris tugas lama. ID tugas, penugasan proyek, catatan terhubung, riwayat sesi kerja, dan kepemilikan perusahaan (`CompanyId`) tetap terjaga aman 100%.

### 3.9 Kartu Catatan & Dokumentasi Terkait pada Halaman Detail/Edit Tugas (`/tasks/[id]`)
Pada halaman rincian atau ubah tugas (contoh: `/tasks/1626`), kini tersedia panel dokumentasi terintegrasi:
1. **Letak Kartu Terpadu**:
   - Kartu **"Catatan & Dokumentasi Terkait"** terletak tepat di bawah riwayat sesi kerja (*Work Sessions*).
2. **Formulir Cepat Buat Catatan (Quick-Create Note)**:
   - Anda dapat langsung menulis catatan teknis tanpa meninggalkan halaman tugas.
   - Masukkan **Judul Catatan**, pilih **Kategori** (*Umum*, *Rapat*, *Teknis*, *Ide*, *Pengujian*), dan tulis konten ringkasan.
   - Catatan yang disimpan otomatis memiliki atribut `taskId` yang mengikatnya langsung pada tugas yang sedang aktif.
3. **Daftar Catatan Tertaut & Navigasi Cepat**:
   - Menampilkan kartu-kartu mini catatan yang telah terhubung ke tugas ini lengkap dengan nama pembuat dan waktu pembuatan.
   - Tersedia tombol **Lihat Semua di Modul Catatan** yang akan membuka halaman Catatan lengkap dengan URL terfilter: `/notes?taskId=[id]`.
   - Pada halaman `/notes`, spanduk filter biru interaktif akan memberitahukan bahwa daftar catatan sedang disaring khusus untuk tugas tersebut, disertai tombol **Reset Filter** untuk kembali melihat seluruh catatan.

### 3.10 Penyatuan Formulir Edit Tugas & Pengisian Jam Kerja Manual (Satu Tombol Simpan)
Untuk mempercepat alur kerja harian pengembang dan analis sistem:
- Pada halaman **Ubah Tugas** (`/Task/Edit/{id}`), selain memperbarui rincian tugas (judul, status, progress, kendala, solusi), formulir kini menyediakan seksi terintegrasi **Catat Jam Kerja Sesi Ini (Manual Timesheet)**.
- Anda dapat langsung mengisi:
  - **Durasi Jam & Menit**: Misal *2 Jam 30 Menit*.
  - **Tanggal Sesi Kerja**: Tanggal saat pekerjaan dilakukan (default: hari ini).
  - **Catatan Aktivitas Sesi**: Rincian teknis pekerjaan yang baru saja diselesaikan.
- **Tombol Aksi Tunggal ("Simpan Perubahan & Sesi Kerja Manual")**:
  - Cukup satu kali klik, sistem secara atomik akan memperbarui informasi tugas di tabel `WorkTasks` dan sekaligus membuat entri log sesi kerja baru di tabel `WorkSessions`.
  - Anda tidak perlu lagi berpindah bolak-balik antara menu Tugas dan menu Timesheet terpisah.

### 3.11 Hak Akses Edit Tugas untuk Project Manager (Sesama Perusahaan)
Pengguna dengan peran **Project Manager (PM)** diberikan wewenang tata kelola tugas tim yang lebih fleksibel:
- **Pengeditan Tugas Lintas Anggota Co-Worker**: Project Manager dapat membuka, mengubah rincian, memperbarui status, progress, target deadline, serta menyesuaikan alokasi PIC pada seluruh tugas yang dimiliki oleh rekan kerja satu perusahaannya (`CompanyId`).
- **Pencatatan Timesheet dan Timer**: PM dapat membantu mencatatkan sesi kerja atau penyesuaian jam kerja tugas untuk anggota perusahaannya.
- **Batasan Keamanan**: Hak akses ini secara ketat terisolasi pada lingkup perusahaan aktif yang sama. PM tidak dapat melihat atau mengedit tugas dari perusahaan/tenant lain.

### 3.12 Export Data Tugas ke Excel & Format Impor Ulang (RBAC Multi-Tenant)
Fitur ekspor spreadsheet Excel pada halaman Tugas (`/tasks`) dilengkapi kontrol akses multi-tenant dan format data yang siap diimpor kembali ke sistem:
1. **Cara Melakukan Ekspor Data Tugas**:
   - Buka menu **Daftar Tugas** (`/tasks`).
   - Klik tombol **Export Excel** di sudut kanan atas tabel tugas.
   - Pilih format berkas yang diinginkan:
     - **Format Standar (9 Kolom)**: Lembar kerja `"Daftar Tugas"` dengan kolom `No, Proyek, Judul Tugas, Prioritas, Status, Progres (%), PIC, Tenggat Waktu, Kendala & Solusi`.
     - **Format ARMS Enterprise (23 Kolom)**: Lembar kerja `"Template"` dan referensi validasi `"Lookup"` dengan kode tugas (`TK-xxxx`), modul, milestone SDLC, kendala, solusi terpisah, dan catatan.
   - Tentukan rentang waktu ekspor (default: **Semua Waktu** agar seluruh tugas historis terbawa).
   - Tentukan cakupan tugas (**Semua Tim** atau **Tugas Saya Sendiri**).
2. **Aturan Hak Akses Berbasis Peran (RBAC)**:
   - **Administrator / SuperAdmin**:
     - Memiliki **Full Access** ke seluruh tugas dan proyek lintas perusahaan (*cross-company*).
     - Tidak dibatasi oleh perusahaan aktif login admin, memastikan tidak ada baris kosong (*empty rows*) saat mengekspor tugas.
     - Disediakan dropdown **Filter Perusahaan** untuk mengekspor data seluruh perusahaan sekaligus ("Semua Perusahaan") atau memilih satu perusahaan spesifik.
   - **Project Manager (PM)**:
     - Dibatasi secara ketat (*Strict Scoping*) hanya untuk proyek dan perusahaan miliknya sendiri (`ProjectManagerId == currentUserId` atau proyek di bawah perusahaannya yang ia tangani).
     - Sistem secara otomatis menolak permintaan ekspor data dari perusahaan lain dengan kode `403 Forbidden`.
   - **Staff / Member**:
     - Dibatasi hanya untuk mengekspor tugas yang ditugaskan kepada dirinya sendiri dalam ruang lingkup perusahaannya.
3. **Kompatibilitas Penuh untuk Impor Ulang (Re-Import Ready)**:
   - Berkas spreadsheet yang diekspor dapat langsung diedit di aplikasi spreadsheet (Microsoft Excel / Google Sheets / LibreOffice) dan diunggah kembali melalui menu **Import Task** (`/Import`).
   - Sistem Diff Engine secara otomatis mengenali tugas lama melalui kode tugas atau kombinasi proyek + judul, membandingkan perubahannya, dan melakukan *in-place update* tanpa duplikasi.
   - Kolom gabungan `Kendala & Solusi` pada format standar berformat `[Kendala: ...] [Solusi: ...]` secara otomatis dipisahkan kembali oleh parser impor ke dalam atribut kendala dan solusi yang sesuai.

---

## 4. Modul Project (Manajemen Proyek, Finansial & Alokasi Massal Tugas)

### 4.1 Membuat & Mengelola Proyek (Client, PM, Budget & Actual Cost)
1. Buka menu **Proyek** (`/Project`).
2. Klik tombol **+ Proyek Baru**.
3. Isi formulir manajemen proyek lengkap:
   - **Nama Proyek**: Nama inisiatif atau deliverable sistem (contoh: *Integrasi TCES - TCIS Enterprise*).
   - **Nama Klien / Stakeholder**: Identitas klien pemilik proyek (contoh: *PT Telekomunikasi Indonesia*).
   - **Project Manager (PM)**: Pilih penanggung jawab utama proyek dari daftar anggota tim.
   - **Pagu Anggaran (Budget)**: Nilai total dana anggaran yang dialokasikan (dalam Rupiah).
   - **Biaya Aktual (Actual Cost)**: Nilai realisasi pengeluaran berjalan untuk proyek tersebut.
   - **Warna Identitas Proyek**: Palet warna unik yang digunakan sebagai penanda badge pada kartu tugas dan kalender.
   - **Batas Akhir Proyek (Deadline)**: Tanggal target penyelesaian deliverable.
   - **Deskripsi Proyek**: Ruang lingkup, arsitektur garis besar, atau catatan kerja sama.
4. Klik **Simpan Proyek**.

### 4.2 Analitik Finansial, Indikator Burn Rate & Linimasa Proyek
- **Visualisasi Financial Burn Rate (Serapan Biaya)**:
  - Setiap kartu proyek menampilkan persentase serapan biaya terhadap pagu anggaran:
    $$\text{Burn Rate} = \frac{\text{Actual Cost}}{\text{Budget}} \times 100\%$$
  - Dilengkapi indikator badge warna cerdas:
    - **Hijau (< 80%)**: Pengeluaran aman dan terkendali.
    - **Kuning / Amber (80% – 100%)**: Serapan biaya mendekati pagu anggaran maksimum.
    - **Merah / Rose (> 100%)**: Peringatan keras *Overbudget* (pengeluaran melebihi anggaran yang disepakati).
- **Standarisasi Tata Letak Lebar (Wide Layout)**:
  - Tampilan direktori proyek dan detail proyek dirancang mengikuti standar tata letak layar lebar (*full-width responsive layout*) serasi dengan modul Kalender dan Presensi.
- **Linimasa & Progres Tugas**:
  - Kartu proyek menampilkan rasio tugas selesai vs total tugas, rata-rata progres persentase, total durasi jam kerja tim, serta nama Project Manager yang memimpin.

### 4.3 Alokasi Massal Tugas ke Proyek (Bulk Task Assignment)
Untuk menghemat waktu saat merapikan tugas-tugas lepas ke dalam sebuah proyek:
1. Buka halaman detail proyek yang bersangkutan (`/Project/Details/{id}`).
2. Pada panel daftar tugas proyek, klik tombol **+ Alokasikan Tugas Massal**.
3. Jendela modal interaktif akan menampilkan daftar seluruh tugas aktif di perusahaan Anda yang **belum terikat pada proyek manapun**.
4. Beri tanda centang pada tugas-tugas yang ingin dimasukkan ke proyek ini (tersedia fitur pencarian cepat di dalam modal).
5. Klik tombol **Tugaskan ke Proyek**. Seluruh tugas terpilih akan otomatis terasosiasi dengan proyek tersebut dalam satu kali klik.

---

## 5. Modul Timesheet & Pelacakan Jam Kerja

Modul Timesheet mencatat waktu aktual yang dihabiskan untuk menyelesaikan setiap tugas secara transparan dan akurat.

### 5.1 Pencatatan Jam Otomatis (Live Timer / Clock In & Clock Out)
1. Buka menu **Timesheet** atau buka kartu tugas apa saja.
2. Klik tombol **Mulai Timer (Clock In)** berwarna hijau pada tugas yang akan dikerjakan.
3. Timer akan berjalan secara *real-time*. Durasi waktu yang berjalan dapat dilihat di panel samping maupun di bagian atas layar.
4. Setelah selesai bekerja, klik tombol **Hentikan Timer (Clock Out)** berwarna merah.
5. Anda dapat menambahkan catatan ringkas mengenai pekerjaan yang telah diselesaikan pada sesi tersebut.

### 5.2 Penggunaan Multi-Timer Bersamaan
Aplikasi mendukung **Multi-Timer Aktif** per pengguna:
- Jika Anda sedang mengerjakan tugas analisis sekaligus melakukan pemantauan deployment tugas lain, Anda dapat menjalankan timer untuk masing-masing tugas tersebut.
- Seluruh timer yang aktif akan tercatat secara independen dan dapat dihentikan satu per satu.

### 5.3 Pencatatan Jam Kerja Manual
Jika Anda lupa menyalakan timer saat bekerja:
1. Buka menu **Timesheet** (`/Timesheet`).
2. Klik tombol **+ Tambah Jam Kerja Manual**.
3. Pilih **Tugas**, **Tanggal Kerja**, **Jam Mulai**, **Jam Selesai**, serta isi **Catatan Aktivitas**.
4. Klik **Simpan Sesi**.

### 5.4 Notifikasi Pengingat Pengisian Timesheet (Cut-Off Tanggal 25)
- **Periode Cut-Off**: Jatuh pada **tanggal 25 setiap bulannya**.
- **Jendela Pengingat**: Mulai tanggal **18 hingga 25 setiap bulan**, sistem otomatis memindai seluruh tugas aktif yang ditugaskan kepada Anda namun **belum memiliki catatan jam kerja (0 jam)**.
- **Pemberitahuan**: Lonceng notifikasi pada topbar dan banner peringatan di halaman Timesheet akan menyala, menampilkan daftar tugas yang belum diisi jam kerjanya.

### 5.5 Export Laporan Excel Timesheet Resmi (Format Standar Elistec)
1. Buka menu **Timesheet** (`/Timesheet`).
2. Klik tombol **Export Timesheet Personal (Excel)**.
3. Pilih rentang tanggal (tersedia preset *Bulan Ini*, *Bulan Lalu*, *Minggu Ini*, atau rentang tanggal kustom).
4. Klik **Download Excel**.
- Format laporan mencakup konversi otomatis ke *Man-Days (MD)*, penandaan hari libur nasional, akhir pekan, dan formula kalkulasi grand total otomatis.

### 5.6 Grafik Batang Beban Kerja Anggota Tim pada Halaman Laporan (`/reports`)
Pada halaman laporan timesheet modern (`/reports`):
1. **Visualisasi Komparatif Jam Kerja**:
   - Di bagian atas ringkasan laporan, sistem secara otomatis merender diagram batang interaktif yang membandingkan akumulasi jam kerja nyata dari masing-masing anggota tim.
2. **Interpretasi Data untuk Manajemen & Lead**:
   - Memudahkan pimpinan tim dan manajer proyek mengidentifikasi beban kerja anggota secara visual tanpa harus menghitung manual dari baris tabel.
   - Sumbu X menampilkan nama atau email karyawan, sedangkan sumbu Y menampilkan total jam kerja desimal.
3. **Filter Sinkron**: Mengubah filter rentang tanggal pada halaman laporan otomatis memperbarui grafik batang seketika.

---

## 6. Modul Absensi & Presensi Kerja (Attendance)

Modul Presensi (`/attendance`) memudahkan pencatatan kehadiran kerja harian seluruh anggota tim, rekonsiliasi audit, dan sinkronisasi otomatis dari tugas:

### 6.1 Pencatatan 1-Click Clock In & Clock Out Harian dengan Live Timer
1. Buka menu **Presensi** (`/attendance`) pada bilah navigasi (tab *Presensi Mandiri*).
2. Pilih lokasi kerja (*WFO, WFH, Hybrid, Remote*) dan klik tombol **Clock In**.
3. Saat Clock In aktif, sistem menampilkan kartu status dengan badge **LIVE TIMER** yang berdetak setiap detik menghitung akumulasi durasi jam kerja secara real-time.
4. Klik tombol **Clock Out** saat mengakhiri hari kerja. Sistem langsung mengkalkulasi total jam kerja harian secara presisi.

### 6.2 Status Kehadiran Fleksibel & Pengajuan Izin
Pengguna dapat memilih atau mengajukan status kehadiran resmi:
- **Hadir (WFO / WFH / Hybrid / Remote)**: Kehadiran aktif harian.
- **Sakit (Sick)**: Izin sakit dengan pengisian keterangan medis.
- **Cuti (Leave)**: Cuti tahunan atau cuti bersama.
- **Izin (Permit)**: Izin keperluan pribadi mendesak.
- **Dinas Luar (Business Trip)**: Perjalanan dinas atau kunjungan kerja luar kota/kantor.
- **Libur (Holiday)**: Hari libur nasional resmi (otomatis terintegrasi dari master tabel `Holidays`).

### 6.3 Sinkronisasi Presensi Cerdas dari Tugas (8 Jam/Hari) & Penanganan Hari Kerja
Fitur otomatisasi v4.2 memungkinkan admin atau karyawan mengonversi beban kerja tugas menjadi rekaman presensi sah:
1. Klik tombol **Sinkronisasi Presensi dari Tugas** pada bagian atas layar.
2. **Kalkulasi Hari Kerja Otomatis**:
   - Sistem memindai seluruh tugas aktif yang ditugaskan kepada anggota tim.
   - Untuk setiap tanggal kerja aktif (Senin s.d. Jumat), sistem membuat atau memperbarui catatan kehadiran dengan tipe **Hadir (WFO)**, jam masuk 08:00 WIB, jam pulang 17:10 WIB, dan durasi penuh **8.0 Jam/hari**.
   - Sistem secara cerdas **melewati akhir pekan (Sabtu & Minggu)** dan seluruh hari libur nasional resmi yang tercatat di database.
3. **Dukungan Tugas Aktif Berjalan (In Progress Extension)**:
   - Tugas yang statusnya masih berjalan (*In Progress, Review, Todo*) dan belum selesai (*Done*) otomatis diperpanjang tanggal pengerjaannya hingga hari ini (*today*), sehingga presensi di bulan berjalan tetap ter-generate penuh.
4. **Inklusi Akun Administrator**:
   - Administrator yang memiliki penugasan tugas kini juga ikut disinkronkan kehadirannya, sehingga tabel riwayat kehadiran pribadi pada tab *Presensi Mandiri* terisi lengkap.

### 6.4 Matriks Kehadiran Bulanan Tim & Audit Harian (Rekonsiliasi Lengkap Seluruh Anggota)
Buka tab **Presensi & Rekonsiliasi Tim** untuk melihat pengawasan kehadiran terpadu:
1. **Matriks Kehadiran Bulanan (Monthly Grid Matrix)**:
   - Menyajikan seluruh personel tim dalam satu kisi matriks bulanan komprehensif.
   - Kolom ringkasan menampilkan: *Nama & Foto Anggota, Total Jam Kerja, Total Hari Hadir, Sakit, Izin, Cuti, dan Dinas Luar*.
   - Kolom tanggal 1 hingga 31 menampilkan status kehadiran harian dengan kode warna visual:
     - 🟢 Kotak Hijau: Hadir (WFO/WFH).
     - 🔴 Kotak Merah: Sakit.
     - 🟡 Kotak Kuning: Izin.
     - 🔵 Kotak Biru Sky: Cuti.
     - 🟣 Kotak Ungu: Dinas Luar.
   - **Multi-Tenant Inklusif**: Seluruh anggota yang telah disetujui (termasuk yang belum memiliki `CompanyId` atau bernilai `null`) tampil lengkap di dalam matriks.
2. **Audit Harian (Daily Audit Log)**:
   - Memilih tanggal spesifik untuk meninjau jam masuk, jam pulang, lokasi kerja, dan catatan presensi seluruh staf pada hari tersebut.
3. **Koreksi Data Presensi (Reconciliation Modal)**:
   - Administrator dapat mengoreksi jam masuk/pulang, mengubah tipe kehadiran, atau menambahkan catatan presensi manual untuk anggota tim.

---

## 7. Modul Kalender Kerja & Jadwal (Calendar)

Buka menu **Kalender** (`/Calendar`) untuk visualisasi jadwal tugas dan deadline interaktif:

### 7.1 Tampilan Kalender Berbasis Peran (RBAC Filter)
- **Member Reguler**: Kalender secara otomatis menyaring dan **hanya menampilkan tugas milik member yang sedang login** (*Tugas Saya*). Terdapat penanda badge *👤 Tugas Saya* di bagian atas.
- **Pilihan Tampilan**: Mendukung tampilan Bulanan (*Month*), Mingguan (*Week*), Harian (*Day*), dan Daftar Agenda (*List View*).

### 7.2 Fitur Khusus Administrator
- Pengguna dengan peran **Administrator** memiliki dropdown filter di header kalender:
  - **🌐 Semua Tugas Tim**: Menampilkan persebaran seluruh tugas dari semua anggota tim.
  - **👤 Tugas Saya Sendiri**: Menyaring kalender agar hanya menampilkan tugas yang ditugaskan ke Admin.
- Mengubah pilihan dropdown akan langsung memperbarui kalender (*AJAX refetch*) tanpa me-refresh seluruh halaman.

### 7.3 Deteksi Irisan Jadwal & Detail PIC
- **Peringatan Irisan (Overlap Warning)**: Sistem otomatis mendeteksi jika terdapat tugas-tugas yang memiliki rentang tanggal yang berbenturan dan menampilkan banner peringatan.
- **Task Detail Modal & Tooltip**: Mengklik salah satu event pada kalender akan membuka popup modal yang menampilkan informasi lengkap: Judul, Status, Prioritas, Proyek, Deadline, serta **Nama & Avatar PIC (Penanggung Jawab)**.

---

## 8. Modul Catatan Kerja & Dokumentasi (Notes)

Modul Catatan (`/Note`) berfungsi sebagai repositori dokumentasi teknis, notula rapat, dan referensi harian.

### 8.1 Membuat Catatan dengan Rich-Text Editor
1. Buka menu **Catatan** dan klik **+ Buat Catatan Baru**.
2. Masukkan **Judul Catatan**.
3. Gunakan editor (*Quill.js Rich-Text*) untuk teks berformat, heading, tabel, dan blok kode.
4. Pilih warna kartu catatan untuk mempermudah identifikasi visual.

### 8.2 Menyematkan Catatan Penting (Pin Note)
- Klik ikon pin pada kartu catatan agar catatan tersebut selalu berada di posisi paling atas halaman.

### 8.3 Menghubungkan Catatan ke Tugas atau Proyek
- Anda dapat mengaitkan catatan dengan tugas atau proyek tertentu agar otomatis tampil pada tab dokumentasi tugas/proyek tersebut.

### 8.4 Mengunggah Berkas Lampiran
- Lampirkan berkas dokumen (PDF, Word, Excel, gambar) ke dalam catatan. Berkas tersimpan rapi dan dapat diunduh kapan saja.

### 8.5 Penyaringan Catatan Berdasarkan Tugas Terkait (`/notes?taskId=...`)
- Halaman Catatan kini terintegrasi secara dinamis dengan parameter URL:
  - Mengakses `/notes?taskId=[ID_TUGAS]` akan langsung menyaring daftar catatan dan hanya menampilkan catatan yang tertaut pada ID tugas tersebut.
  - Di atas daftar catatan akan muncul spanduk informasi biru yang menandakan filter aktif (misal: *Menampilkan catatan terhubung untuk Tugas #1626*).
  - Terdapat tombol **Tampilkan Semua Catatan** pada spanduk untuk mereset filter dan melihat seluruh repositori catatan secara instan.
  - Saat modal buat catatan dibuka dalam kondisi filter aktif, bidang penugasan tugas otomatis terisi dengan ID tugas tersebut.

---

## 9. Modul JSON Payload Tools

Modul JSON Tools (`/JsonTools`) disediakan khusus untuk System Analyst, Developer, dan QA dalam mengolah data payload JSON saat pengujian integrasi API.

### 9.1 Merapikan Format JSON (Beautify)
- Tempel teks JSON ke dalam editor dan klik **Format JSON** untuk merapikan indentasi baris secara terstruktur.

### 9.2 Validasi Sintaks & Minify JSON
- **Validasi**: Mendeteksi kesalahan penulisan kurung, koma, kutip, atau struktur data JSON.
- **Minify**: Menghapus whitespace berlebih untuk menghasilkan payload ringkas siap pakai.

### 9.3 Penyimpanan Template Payload Pengujian
- Simpan snippet JSON pengujian yang sering digunakan ke dalam daftar template untuk dimuat ulang secara instan.

---

## 10. Modul SQL Beautifier & Formatter Tools

Modul SQL Beautifier (`/SqlTools`) dirancang untuk merapikan, memformat, memvalidasi, dan mengompres kueri SQL dengan standar engine database modern.

### 10.1 Format & Beautify 15+ Dialek SQL Engine
- Mendukung dialek SQL: Standard ANSI, PostgreSQL, MySQL, MariaDB, SQLite, Transact-SQL (SQL Server), Oracle (PL/SQL), BigQuery, Snowflake, Redshift, Spark SQL, DB2, Trino, Couchbase, dan SingleStore.
- Kustomisasi indentasi (2/4/8 spasi atau Tab) dan pengubahan kata kunci keyword menjadi `UPPERCASE` atau `lowercase`.
- Shortcut cepat: Tekan **Ctrl + Enter** untuk memformat kueri secara instan.

### 10.2 Validasi Sintaks & Minifikasi Kueri
- Memeriksa keseimbangan tanda kurung dan kutip secara otomatis.
- Menghapus komentar dan whitespace berlebih untuk kompresi kueri (*Minify*).

### 10.3 Penyimpanan Snippet Kueri SQL Terkait Tugas
- Simpan kueri ke database lokal dan hubungkan ke tugas kerja tertentu untuk dokumentasi tim.

---

## 11. Modul Laporan & Analitik Kinerja

Buka menu **Laporan** (`/Report`) untuk evaluasi produktivitas:
- **Grafik Distribusi Jam Kerja**: Rekapitulasi perbandingan total jam kerja per proyek.
- **Matriks Beban Kerja Tim (Workload Matrix)**: Memantau jumlah tugas aktif per anggota tim.
- **Linimasa Gantt**: Menampilkan urutan pengerjaan tugas dalam bentuk diagram batang linimasa.
- **Ekspor Laporan**: Fasilitas ekspor data rekapitulasi ke format Excel.

---

## 12. Modul Anggota Tim (Member), Grouping Perusahaan Admin, Pure Grid Card & Banner Cover

Buka menu **Anggota Tim** (`/Member`):
- **Pengelompokan Berdasarkan Nama Perusahaan (Khusus Login Administrator)**:
  - Saat Anda masuk sebagai **Administrator Sistem**, direktori anggota secara cerdas dikelompokkan (*grouped*) berdasarkan nama perusahaan masing-masing anggota.
  - Setiap grup entitas perusahaan memiliki kartu header tersendiri dengan:
    1. Ikon perusahaan.
    2. Nama Perusahaan dan badge Kode Perusahaan unik (misal: `[ELISTEC]`, `[ACME]`).
    3. Counter total personel yang tergabung dalam perusahaan tersebut.
    4. Indikator mini KPI teragregasi (rasio tugas terselesaikan vs total tugas, serta akumulasi total jam kerja tim).
  - *Untuk Member Biasa*: Tampilan tetap rapi dalam format grid terisolasi khusus untuk rekan tim di perusahaan Anda sendiri.
- **Komponen Kartu Anggota Modular (`_MemberCard.cshtml`)**:
  - Profil setiap anggota disajikan melalui kartu modular modern dengan avatar inisial berwarna, badge nama & email terproteksi anti-overflow (teks panjang dipotong rapi dengan tooltip *hover*), role badge, ringkasan jam kerja, rasio tugas selesai, dan tombol aksi detail.
- **Kustomisasi Banner Cover Profil Karyawan**:
  - Setiap pengguna dapat mempercantik tampilan profilnya melalui menu **Profil Akun** (`/Account/Profile`).
  - Unggah berkas gambar foto sampul (*Cover Banner*) dengan format JPG/PNG/WebP.
  - Tersedia opsi untuk menghapus cover kustom dan kembali ke banner vektor SVG default (`default-profile-cover.svg`).
- **Badge Prestasi & Gamifikasi**:
  - Anggota tim dapat meraih lencana prestasi (*badges*) otomatis berdasarkan produktivitas kerja dan pencapaian milestone.
- **Admin Direct Password Reset**:
  - Administrator dapat mereset kata sandi akun anggota secara langsung melalui antarmuka kartu anggota tanpa menunggu proses pemulihan email.
- **Hapus Permanen Akun (*Permanent User Deletion*)**:
  - Disediakan khusus bagi peran **Administrator** untuk membersihkan akun uji coba atau akun yang sudah tidak relevan.
  - **Mekanisme Proteksi Ganda (Double Verification)**:
    1. Klik tombol merah **Hapus Permanen** pada kartu atau detail anggota.
    2. Jendela modal konfirmasi keamanan akan terbuka dan mewajibkan Admin mengetikkan nama lengkap pengguna target secara persis.
    3. Masukkan kata sandi Administrator untuk mengesahkan tindakan.
    4. Sistem akan menghapus rekaman pengguna dari basis data ASP.NET Identity secara aman dan membebaskan penugasan tugas yang terkait.

---

## 13. Modul Master Data, Konfigurasi 4-Tab, Sinkronisasi Multi-Instance & Backup

Khusus untuk peran **Administrator**, menu **Master Data** (`/MasterData`) dan **Konfigurasi** (`/Configuration`):

### 13.1 Arsitektur Konfigurasi Sistem 4-Tab Modular
Halaman **Konfigurasi Sistem (`/Configuration`)** dirancang dengan tata kelola 4 Tab navigasi terpadu yang memisahkan ranah konfigurasi dan pemeliharaan teknis secara teratur:
1. **Tab 1: Sinkronisasi Host Induk & Cabang (`tab-cfg-sync`)**:
   - Pengaturan alamat host induk (`HostIndukUrl`), validasi API Key / Bearer Token, sakelar bypass SSL (*Allow Untrusted SSL*), dan tombol aksi *Push Sync*, *Pull Sync* beserta riwayat transaksi sinkronisasi.
2. **Tab 2: Database & Pemeliharaan (`tab-cfg-database`)**:
   - Metrik kapasitas basis data SQLite (ukuran file fisik, total halaman, mode WAL).
   - Tindakan pemeliharaan: Kompresi VACUUM (*Shrink Database*), pencadangan biner `.db`, serta ekspor dan impor skrip transaksi `.sql`.
3. **Tab 3: Server Email & Notifikasi (`tab-cfg-email`)**:
   - Konfigurasi server SMTP (Host, Port, SSL/TLS, Kredensial Pengirim), alat uji coba koneksi mandiri dengan pengukuran latensi milidetik (*latency ms*), dan editor template email event berbasis WYSIWYG lengkap dengan live preview.
4. **Tab 4: Umum & Swagger API (`tab-cfg-general`)**:
   - Konfigurasi alamat `GlobalBaseUrl`, ringkasan spesifikasi runtime sistem, serta tombol pintasan ke dokumentasi Swagger RESTful API interaktif.
- *Catatan Desain*: Tab personalisasi tema ditiadakan dari halaman ini karena fitur penyesuaian 40 tema warna dan 5 jenis Google Fonts kini telah dapat diakses langsung dari bilah atas (Topbar) di seluruh halaman aplikasi.

### 13.2 Master Kategori, Prioritas, dan Status
- Mengelola kategori tugas, prioritas (*Critical, High, Medium, Low*), dan status alur kerja.

### 13.3 Master Milestone SDLC Waterfall
- Mengatur tahapan siklus pengembangan perangkat lunak (Requirement, Design, Development, Testing, Deployment).

### 13.4 Master Hari Libur Nasional & Master Data Klien (Client) untuk Invoice
- **Master Hari Libur Nasional**: Mengelola daftar hari libur resmi yang terintegrasi otomatis dengan laporan Timesheet Excel dan sinkronisasi presensi.
- **Master Data Klien (`Client`) & Integrasi Penagihan Invoice (`/invoices`)**:
  1. Buka menu **Konfigurasi Sistem (`/configuration`)**, pilih tab **Master Data & SDLC**, lalu klik sub-tab **Klien (Client)**.
  2. **Sinkronisasi dari Tabel Perusahaan (`companies`)**: Klik tombol **"Ambil dari Tabel Perusahaan"** untuk menarik dan menyalin daftar perusahaan yang sudah ada di tabel `companies` menjadi data klien siap pakai.
  3. **Tambah / Edit Klien**: Klik **"+ Tambah Klien"**, pilih template dari perusahaan (opsional) atau isi Nama Klien, Kode Klien, Email Penagihan, Nomor Telepon, Kontak PIC, NPWP / Tax ID, dan Alamat Penagihan.
  4. **Penggunaan Saat Membuat Invoice (`/invoices`)**:
     - Buka menu **Penagihan & Invoice (`/invoices`)**, lalu klik **"+ Buat Invoice"**.
     - Pada kolom **Pilih Klien (Dari Tabel Clients / Companies)**, pilih klien dari grup **Master Data Client (`clients`)** atau **Tabel Perusahaan (`companies`)**.
     - Nama Klien, Email Klien, dan Alamat Penagihan akan terisi secara otomatis. Anda juga dapat mengetik manual dan mencentang **"Simpan juga ke Master Data Client"** agar klien baru langsung tersimpan ke master data.

### 13.5 Sinkronisasi Multi-Instance ke Host Induk (Online Streaming Base64 & Paket ZIP)
Fitur ini memungkinkan instance lokal atau laptop cabang melakukan sinkronisasi data pekerjaan dan seluruh berkas lampiran ke atau dari Server Host Induk terpusat:
- **1. Online Push Sync (Kirim ke Host)**:
  - Masukkan URL Host Induk (contoh: `https://host-tracker.perusahaan.com`) dan **API Secret Key** (`X-Sync-Key`) atau token JWT Bearer.
  - Aktifkan tombol toggle **"Sertakan Berkas Uploads & Lampiran"** agar seluruh berkas lampiran catatan (`uploads/notes/*`), avatar profil (`uploads/avatars/*`), dan banner sampul (`uploads/covers/*`) ikut dikemas (Base64 streaming) dan dikirimkan ke server induk.
  - Klik **"Test Koneksi"** untuk memverifikasi kesiapan host dan melihat statistik data/file di server tujuan.
  - Klik **"Mulai Push Sync ke Host"** untuk menjalankan sinkronisasi data dan berkas secara otomatis.
- **2. Online Pull Sync (Tarik dari Host)**:
  - Digunakan pada server child untuk menarik pembaruan tugas dan lampiran terbaru dari server induk.
  - Klik tombol **"Tarik Data dari Host (Pull Sync)"**.
- **3. Ekspor Paket Lengkap (.zip Offline)**:
  - Klik tombol **"Unduh Paket Sinkronisasi (.zip)"** pada tab *Ekspor Paket*.
  - Menghasilkan file `.zip` terstruktur berisi `manifest.json`, `sync_data.sql` DML terurut, dan seluruh folder berkas `uploads/` (catatan, avatar, cover).
- **4. Impor Paket (.zip / .sql)**:
  - Buka tab *Impor Data / Paket*, lalu unggah file `.zip` (Full Package) atau `.sql` (Dump SQL).
  - Sistem akan mengekstrak berkas lampiran ke folder target secara aman serta mengeksekusi script transaksi database secara otomatis.
- **5. Migrasi Cerdas Catatan Kosong (Empty Notes Auto-Migration)**:
  - Apabila pada sistem lokal catatan tugas (`WorkNote`), deskripsi tugas (`WorkTask.Description`), sesi kerja (`WorkSession.Notes`), atau presensi (`Attendance.Notes`) masih berstatus kosong (termasuk jika hanya berisi spasi atau tag HTML kosong editor `<p></p>`), dan pada payload sinkronisasi sistem lama ditemukan data catatan tersebut, sistem akan secara otomatis memindahkan dan memperbarui konten data catatan dari sistem lama ke sistem lokal, termasuk pemetaan relasi ID tugas dan berkas lampiran.

### 13.6 Backup & Restore Database (.db & .sql)
Fasilitas pencadangan dan pemulihan data instan untuk Administrator di menu **Konfigurasi Sistem (`/Configuration`)**:
1. **Pencadangan Data (Export / Backup)**:
   - **Export File Database (.db)**: Mengunduh berkas biner SQLite `.db` utuh untuk pencadangan offline (*full binary backup*).
   - **Export Script SQL (.sql)**: Mengunduh skrip DDL dan DML lengkap yang siap direstore ke database manapun.
   - **Kompresi Database (VACUUM)**: Mengoptimalkan dan mengklaim kembali ruang kosong file SQLite.
2. **Pemulihan Data (Restore Database)**:
   - Administrator dapat melakukan pemulihan (*restore*) database langsung melalui formulir upload pada tab konfigurasi.
   - Mendukung berkas **SQL Script (`.sql`)** untuk eksekusi script migrasi data secara atomik.
   - Mendukung berkas **SQLite Database (`.db`)** untuk pemulihan langsung database biner.
   - Terdapat konfirmasi pengamanan sebelum proses restore dieksekusi demi menjaga integritas data operasional.

### 13.7 Integrasi Server Email (SMTP), Diagnostik Koneksi & 7 Template Event
Modul ini memungkinkan sistem TrackerKerja mengirimkan email notifikasi otomatis kepada pengguna dan administrator untuk event-event krusial:
1. **Mengonfigurasi Server SMTP**:
   - Buka menu **Konfigurasi Sistem (`/Configuration`)**.
   - Pada tab **Server Email & Notifikasi**, masukkan parameter koneksi server email:
     - **Host SMTP / Mail Server**: Alamat host mail provider Anda (contoh: `smtp.gmail.com`, `smtp.office365.com`, atau `smtp.mailtrap.io`).
     - **Port SMTP**: Port koneksi (contoh: `587` untuk STARTTLS, `465` untuk SSL/TLS murni, atau `2525`).
     - **Email Pengirim**: Alamat email yang digunakan untuk mengirim pesan (contoh: `notifications@perusahaan.com`).
     - **Nama Pengirim**: Nama identitas pengirim email (contoh: `Work Tracker Notification Engine`).
     - **Kata Sandi Email (App Password)**: Password akun atau App Password khusus aplikasi. Kata sandi yang tersimpan akan disamarkan (`••••••••`).
     - **Aktifkan Enkripsi SSL / TLS**: Centang opsi ini untuk keamanan enkripsi data transmisi (sangat disarankan).
     - **Status Integrasi**: Pastikan sakelar aktif untuk mengizinkan sistem mengirimkan email secara otomatis.
   - Klik **Simpan Pengaturan SMTP**.

2. **Melakukan Uji Koneksi Email (Test Connection & Diagnostics)**:
   - Pada kartu **Uji Koneksi & Diagnostik SMTP**:
     - Masukkan alamat email tujuan pengujian pada kolom **Email Penerima Uji Coba**.
     - Klik tombol **Kirim Email Percobaan**.
     - Sistem akan melakukan *handshake* langsung ke server mail dan mengukur latensi pengiriman dalam milidetik (*latency ms*).
     - Hasil uji koneksi dan log diagnostik teknis (*Diagnostics Box*) akan ditampilkan langsung di layar (misal respon `250 OK` dan status enkripsi TLS).

3. **Manajemen Template Email Event & Live Preview**:
   - Sistem menyediakan sub-modul untuk mengatur format dan isi pesan email untuk 7 event bawaan:
     - *Autentikasi*: Registrasi akun, approval akun, penolakan registrasi, notifikasi reset password.
     - *Admin Alert*: Notifikasi instan pendaftaran pengguna baru kepada Administrator.
     - *Manajemen Tugas*: Penugasan PIC tugas baru dan perubahan status tugas.
   - Klik **Edit Template** untuk mengubah subjek, isi pesan HTML, atau menyisipkan chip placeholder variabel dinamis (`{FullName}`, `{TaskTitle}`, `{ProjectName}`, `{ActionUrl}`, dll.).
   - Klik **Pratinjau (Preview)** untuk melihat hasil render visual email secara real-time.

### 13.8 Audit Trail, Line Chart CRUD Interaktif & Modal Detail Aktivitas
Setiap aksi penting (pembuatan, perubahan, penghapusan, login, logout, dsb.) tercatat secara otomatis di menu **Audit Trail (`/audit-trail`)**:
1. **Grafik Garis Aktivitas CRUD Interaktif (Multi-Line Chart)**:
   - Di bagian atas halaman Audit Trail, disajikan visualisasi grafik garis bertenaga Recharts yang memetakan aktivitas sistem ke dalam 4 kuadran CRUD:
     - 🟢 **Create (Garis Hijau Emerald)**: Operasi penambahan atau pendaftaran data baru (misal registrasi akun, pembuatan tugas, penambahan catatan, presensi check-in).
     - 🔵 **Read (Garis Biru Sky)**: Operasi pembacaan, penelusuran, atau pengunduhan data (misal pencarian tugas, ekspor spreadsheet, tampilan detail).
     - 🟡 **Update (Garis Kuning Amber)**: Operasi pengubahan data (misal update progress slider tugas, pengubahan profil, verifikasi admin approval).
     - 🔴 **Delete (Garis Merah Rose)**: Operasi penghapusan data atau pembersihan log (misal hapus tugas, hapus catatan, pembersihan storage).
   - **Pemilih Rentang Waktu Fleksibel**:
     - Klik tombol **7 Hari Terakhir** (tampilan default untuk melihat tren mingguan).
     - Klik tombol **14 Hari Terakhir** atau **30 Hari Terakhir** untuk menganalisis tren aktivitas bulanan.
   - **Kartu Ringkasan Metrik Operasi**:
     - 4 kartu ringkasan di atas grafik menampilkan akumulasi total angka Create, Read, Update, dan Delete untuk periode yang sedang dipilih, mempermudah inspeksi cepat jika terjadi anomali lonjakan modifikasi atau penghapusan data.
2. **Inspeksi Detail Aktivitas via Popup Modal**:
   - Pada tabel log audit di bawah grafik, klik tombol **Lihat Detail** pada baris aktivitas yang diinginkan.
   - Sebuah popup modal elegan akan menampilkan informasi menyeluruh: waktu kejadian, user penanggung jawab, IP address, HTTP Method, URL request, Controller & Action, status HTTP (200, 400, 500), durasi eksekusi dalam milidetik, serta payload JSON/rincian perubahan data.
3. **Ekspor Data Audit Trail ke CSV**:
   - Gunakan tombol **Export CSV** untuk mengunduh seluruh rekaman log untuk dokumentasi kepatuhan audit internal atau eksternal.

---

## 14. Modul Gamifikasi, Syarat Aktivasi 2 Hari Berturut-turut, Aturan Poin 15 & 30 Hari, Daily Check-In & Hadiah

Modul **Gamifikasi** (`/gamification`) hadir untuk mendorong kedisiplinan dan produktivitas tim melalui pendekatan berbasis penghargaan (*gamified reward system*).

> [!IMPORTANT]
> **Syarat Kemunculan Menu Gamifikasi bagi Member (Mengisi Task 2 Hari Berturut-turut)**:
> - Bagi pengguna berstatus **Member / Staff**, menu **Gamifikasi & Hadiah** pada bilah samping (*Sidebar*) serta spanduk pengingat check-in pada Dashboard **tidak muncul pada saat pertama kali bergabung**.
> - Setelah member mengisi/mencatat tugas kerja (*task* atau *timesheet*) selama **2 hari kalender berturut-turut**, menu **Gamifikasi & Hadiah** akan otomatis muncul di sidebar dan seluruh fitur check-in harian, perolehan badge, serta penukaran reward dapat digunakan.
> - Bagi **Administrator** dan **Project Manager**, menu Gamifikasi & Hadiah selalu tampil setiap saat.

### 14.1 Navigasi Terpadu Sub-Modul & 4 Kartu Metrik KPI Gamifikasi
Seluruh sub-halaman pada modul gamifikasi telah distandarisasi untuk menghadirkan pengalaman visual yang seragam dan kohesif:
1. **Header Navigasi Terpadu & Tab Bersama**:
   - Di bagian atas layar terdapat banner spanduk hero beraksen *glassmorphic* dan bilah navigasi 3 tab horizontal:
     - 🏆 **Overview & Peringkat (`/gamification`)**: Papan peringkat (leaderboard) tim, riwayat perolehan poin, dan linimasa aktivitas gamifikasi.
     - 🎖️ **Koleksi Badge (`/gamification/badges`)**: Galeri 42 Master Badge gaul lengkap dengan status terkunci/terbuka, deskripsi gaul yang memotivasi, dan progress bar pemenuhan syarat.
     - 🎁 **Katalog Hadiah (`/gamification/rewards`)**: Etalase penukaran reward (pulsa, voucher e-wallet, merchandise), pemesanan reward, dan riwayat status klaim.
2. **4 Kartu Metrik KPI Standar**:
   - Setiap sub-halaman menampilkan 4 kartu metrik performa gamifikasi yang selalu tersinkronisasi:
     - 💰 **Saldo Poin**: Akumulasi poin tersedia yang siap ditukarkan beserta kalkulasi estimasi nilai dalam Rupiah (1 Poin = Rp 100).
     - ⚡ **Level / Peringkat**: Peringkat keaktifan dan liga performa pengguna.
     - 🔥 **Streak Hari**: Menampilkan rentang hari konsistensi check-in aktif beserta status keamanan streak (toleransi 2 hari sebelum reset).
     - 🛡️ **Total Lencana**: Jumlah lencana yang telah berhasil Anda raih dari total koleksi 42 Master Badge.

### 14.2 Saldo Awal Bulanan (0), Aturan Poin 15/30 Hari & Aturan Streak (Reset 2 Hari)
1. **Ketentuan Saldo Bulanan & Akumulasi Poin (Aturan 15 & 30 Hari)**:
   - **Saldo Poin Dimulai dari 0**: Pada awal setiap bulan kalender baru, saldo poin akumulasi check-in seluruh pengguna **dimulai kembali dari 0** guna menciptakan kompetisi yang segar dan menjaga komitmen disiplin kerja yang konsisten.
   - **Aturan Perolehan Poin Check-In**:
     - **Pencapaian 15 Hari**: Pengguna yang konsisten melakukan daily check-in selama 15 hari berhak memperoleh **1/2 (50%)** dari total akumulasi target poin check-in bulanan.
     - **Pencapaian 30 Hari (Penuh)**: Pengguna yang menyelesaikan daily check-in hingga 30 hari penuh berhak memperoleh **1x (100%)** total akumulasi poin bulanan secara utuh.
   - **Aturan Pembukaan Lencana & Poin Hadiah (Syarat Login & Klaim 22 Hari Bulanan)**:
     - **Mekanisme Gamifikasi Baru**: Perolehan lencana (*Badge*) **tidak otomatis langsung menambahkan ke saldo poin**. Poin diperoleh melalui login berkala dan klaim poin harian (*Daily Check-In*).
     - **Target 22 Hari Login Bulanan**: Jika pengguna login dan mengklaim poin minimal **22 hari dalam sebulan** (setara hari kerja efektif standar), maka seluruh lencana dan poin badge Anda otomatis terbuka dan dikreditkan ke saldo akun.
     - **Jika Belum Mencapai 22 Hari**: Lencana akan berstatus terkunci (*locked*) dan poin badge disimpan sementara (tidak dapat dicairkan) hingga target kehadiran bulanan tercapai.
     - **Pengaturan Administrator**: Kebijakan ini dapat dikonfigurasi melalui menu **Konfigurasi (`/configuration`) -> Tab Gamifikasi & Poin Hadiah**, termasuk pengaturan ambang batas hari (misal 15, 20, 22, 25 hari) dan opsi rule lama (*Poin Langsung Masuk*) jika organisasi menghendaki.

2. **Melakukan Check-In Harian**:
   - Buka menu **Daily Check-In & Hadiah** pada sidebar navigasi atau klik kartu metrik ke-5 di Dashboard utama.
   - Klik tombol **"Check-In Sekarang"** untuk mengklaim poin harian Anda (default: 10 Poin).
   - Pengguna hanya dapat melakukan check-in 1 kali per hari kalender.

3. **Aturan Streak Konsistensi & Reset 2 Hari**:
   - Jika Anda check-in setiap hari berturut-turut, hitungan **Streak** akan terus bertambah `+1` setiap hari.
   - **Aturan Reset 2 Hari**: Jika Anda tidak melakukan check-in selama **2 hari berturut-turut** (`gap >= 2 hari`), hitungan streak akan otomatis **kembali ke awal (Hari 1)**.
   - Indikator kobaran api (*streak flame counter*) dan roadmap visual hari 1–30 akan memperlihatkan status konsistensi Anda.

### 14.3 Milestone Bulanan (Streak 30 Hari) & Hadiah Spesial
- **Pencapaian 1 Bulan Penuh**: Pengguna yang berhasil mempertahankan streak hingga **30 hari berturut-turut (1 bulan)** akan membuka lencana pencapaian bulanan, memperoleh bonus poin besar (default: 500 Poin), serta berhak mengklaim reward berkategori **"Hadiah Khusus Streak 30 Hari"**.
- Setelah mencapai hari ke-30, roadmap akan memulai siklus bulan berikutnya dengan pencapaian yang tetap terekam dalam riwayat akun.

### 14.4 Koleksi 76 Master Badge Gaul & Modern Anak Muda (Kisaran Nilai 10 – 100 Poin)
Sistem menyediakan lebih dari 70 lencana prestasi dengan nama dan deskripsi berbahasa Indonesia gaya modern anak muda yang memotivasi. Setiap lencana memiliki **nilai poin permanen dalam kisaran 10 hingga 100 Poin** sesuai tingkat kelangkaannya (*Common*: 10–30 Poin, *Rare*: 45–60 Poin, *Epic*: 75–85 Poin, *Legendary*: 95–100 Poin):
- **Kategori Tugas (Tasks)**: *Awalan Nih Bos! 🐾*, *Sat-Set 10 Task ⚡*, *Si Paling Eksekutor ⚔️*, *Sepuh Produktif 100 🏆*, *Mulai Proyekan 📋*, *Juggling 25 Task 🗂️*, *Suhu Penugasan 🏗️*.
- **Kategori Waktu & Fokus (Timesheets)**: *Mode Fokus On 🔥*, *Kopi & Keringat ☕*, *Mulai Nyatet Waktu ⏱️*, *Jawara Timesheet ⏳*, *Speedrun Kerja 🚀*, *Dewa Waktu 🪐*.
- **Kategori Presensi (Attendance)**: *Hadir Bos! ⏰*, *Anti Mangkir Seminggu 📅*, *Sebulan No Bolos 🛡️*, *Duta Presensi 100 🌟*.
- **Kategori Dokumentasi (Notes)**: *Catet Biar Gak Lupa 📜*, *Gudang Catatan 🧠*, *Spill Daging 25 Info 📚*, *Kolektor Solusi 🏛️*.
- **Kategori Developer Tools**: *Format JSON Pertama 🧩*, *Pawang JSON 🔮*, *Sultan Payload JSON 🌐*, *Query Rapi Pertama 💾*, *Penyihir SQL 🧙‍♂️*, *Dewa Query SQL ⚡*.
- **Kategori Aktivitas & Work-Life Balance**: *Login Perdana 👋*, *Langganan Masuk 🔑*, *Member Garis Keras 🚪*, *Sultan Login 100 💎*, *Pamit Dulu Guys 🌇*, *Anti Lembur Club 🧘*, *Master Tenggo 50 🌅*.
- **Kategori Daily Check-In**: *Absen Poin Perdana 📅*, *On Fire 7 Hari 🔥*, *No Skip 14 Hari ⚡*, *Khatam Sebulan Penuh 🏆*, *Sultan Check-In 50 🎖️*.
- **Kategori Spesial**: *MVP Idola Kantor 🌟* (Pemberian manual dari Administrator).

### 14.5 Katalog Hadiah & Penukaran Poin (1 Poin = Rp 100)
1. **Sumber Poin Terbatas (Strict Balance)**:
   - Saldo poin yang dapat ditukarkan dihitung secara ketat hanya dari:
     $$\text{Saldo Poin} = (\text{Poin Badge} + \text{Poin Daily Check-In}) - \text{Poin Klaim yang Sedang/Sudah Diproses}$$
2. **Nilai Tukar Poin**:
   - Secara default: **1 Poin = Rp 100** (dapat disesuaikan oleh Admin pada Master Data).
   - Contoh: Hadiah bernilai 250 Poin setara dengan voucher Rp 25.000,-.
3. **Mengajukan Penukaran Hadiah**:
   - Pilih barang pada Katalog Hadiah, lalu klik tombol **Tukar Poin**.
   - Masukkan informasi pengiriman atau nomor kontak/e-wallet Anda.
   - Klik **Konfirmasi Penukaran**. Stok hadiah akan otomatis dipesan (*reserve*) dan saldo poin Anda akan diperbarui. Status klaim menjadi **Menunggu Review (Pending)**.

### 14.6 Manajemen Master Hadiah & Persetujuan Klaim (Admin Approval)
Khusus Administrator melalui menu **Master Data > Tab Poin & Hadiah (`/MasterData?tab=rewards`)**:
1. **Pengaturan Sistem Gamifikasi**:
   - Poin per Check-In (Default: 10 Poin).
   - Kurs Rupiah per Poin (Default: Rp 100).
   - Target Hari Streak Bulanan (Default: 30 Hari).
   - Bonus Poin Streak Bulanan (Default: 500 Poin).
   - Toleransi Hari Tanpa Check-in Sebelum Reset (Default: 2 Hari).
2. **Katalog Master Hadiah (CRUD)**:
   - Menambah, mengedit, dan menghapus item hadiah (Nama, Deskripsi, Biaya Poin, Stok, Kategori, Ikon FontAwesome, Warna, dan centang *Hadiah Khusus Streak 30 Hari*).
3. **Proses Pengajuan Klaim Pengguna**:
   - Meninjau daftar klaim masuk.
   - Klik tombol **Setujui (Approve)** jika klaim valid.
   - Klik tombol **Selesaikan (Completed)** setelah voucher/barang diserahkan ke pengguna.
   - Klik tombol **Tolak (Reject)** jika klaim tidak memenuhi syarat. Saat ditolak, sistem otomatis mengembalikan stok barang dan mengembalikan poin ke saldo pengguna.

---

## 15. Tata Letak Studio Bentang Penuh (Full-Width Responsive Studio Layout)

Mulai versi 3.8, Work Tracker Pro menghadirkan pengalaman visual baru dengan tata letak **Full-Width Responsive Studio Layout** pada lima halaman operasional utama. Tata letak ini menggantikan model formulir sempit terpusat lama menjadi kanvas studio profesional yang memaksimalkan area layar monitor lebar (*widescreen* / FHD / QHD) untuk kenyamanan bekerja multi-tasking.

### 15.1 Prinsip Kerja Kanvas Studio 2-Kolom & Bilah Aksi Bawah
Tata letak studio membagi ruang kerja menjadi dua area fungsional komplementer:
1. **Kanvas Utama Kiri (8 Kolom / Lebar ~66%)**:
   - Area terfokus untuk konten inti yang memerlukan ruang ketik dan pembacaan luas: Judul tugas, editor deskripsi dokumen, pencatatan kendala & solusi teknis, entri manual timesheet, dan manajemen sub-tugas.
2. **Bilah Pengawas Metadata Kanan (Sticky Metadata Inspector Sidebar - 4 Kolom / Lebar ~33%)**:
   - Berisi kartu-kartu atribut seperti pemilih Proyek, Assignee (PIC), Kategori, Prioritas, Status, Milestone, Slider Kemajuan, dan Pemilih Tanggal.
   - Bilah ini bersifat **mengambang lengket (*sticky*)** saat Anda menggulir halaman, sehingga Anda dapat mengubah status atau memeriksa deadline kapan saja tanpa harus menggulir ke atas kembali.
3. **Bilah Tombol Aksi Bawah Lengket (Sticky Bottom Action Bar)**:
   - Panel tombol aksi di bagian paling bawah layar dengan efek kaca (*backdrop-blur*) yang selalu melayang di atas footer.
   - Tombol **Simpan Perubahan**, **Kembali / Batal**, dan aksi utilitas sekunder selalu terlihat dan siap diklik secara instan.

### 15.2 Operasional Halaman Edit Tugas (`/Task/Edit`)
1. **Menyunting Konten & Kendala**:
   - Ketik atau perbarui deskripsi tugas pada kanvas kiri.
   - Jika menghadapi hambatan, isi kolom **Kendala (Obstacle)** dan **Solusi Teknis**.
2. **Pencatatan Jam Manual & Sub-Task**:
   - Pada kanvas kiri bawah, Anda dapat langsung menambahkan sesi jam kerja manual tanpa berpindah ke modul timesheet.
   - Tambahkan dan kelola daftar *sub-task* (anak tugas) secara hierarkis.
3. **Mengatur Metadata di Sisi Kanan**:
   - Ubah Status (Pending, In Progress, Review, Done) atau sesuaikan Slider Kemajuan (0–100%).
   - Tentukan tanggal mulai dan tenggat waktu (*Due Date*).
4. **Menyimpan**: Cukup klik tombol biru **Simpan Perubahan** pada bilah bawah lengket.

### 15.3 Operasional Halaman Edit Catatan (`/Note/Edit`)
1. **Penyusunan Catatan Dokumen**:
   - Kanvas kiri menyajikan editor catatan dokumen luas dengan format teks kaya (Rich-Text Editor) dan pengelola lampiran berkas multi-file.
2. **Panel Konfigurasi Kanan**:
   - Pilih palet warna visual kartu catatan (Putih, Biru, Hijau, Kuning, Merah, Ungu, dsb.).
   - Atur Kategori Catatan dan aktifkan sakelar **Sematkan Catatan (Pin Note)** agar catatan selalu berada di urutan teratas.
   - Hubungkan catatan ke tugas kerja tertentu melalui dropdown pencarian tugas.

### 15.4 Operasional Halaman Edit Anggota Tim (`/Member/Edit`)
1. **Informasi Profil Karyawan (Kanvas Kiri)**:
   - Mengubah Nama Lengkap, Alamat Email, Nomor WhatsApp/Telepon, Jabatan (*Job Title*), dan Divisi.
   - Mengatur hak akses peran (*Role Assignment*: Administrator atau User).
2. **Pengaturan Akun & Tenant (Panel Kanan)**:
   - Mengatur status persetujuan akun (*Approval Status*: Disetujui atau Menunggu Persetujuan).
   - Menetapkan afiliasi perusahaan (*Company Tenant*) untuk menjaga isolasi data.
   - Pratinjau avatar foto profil dan inisial warna.

### 15.5 Operasional Halaman Edit Proyek (`/Project/Edit`)
1. **Data Utama Proyek (Kanvas Kiri)**:
   - Memperbarui Nama Proyek, Deskripsi Ruang Lingkup (*Scope*), Klien (*Client Name*), serta Tagar Label Proyek.
2. **Indikator Finansial & Parameter (Panel Kanan)**:
   - Memantau dan mengubah Alokasi Anggaran (*Budget*) dan Biaya Aktual (*Actual Cost*).
   - Memantau persentase *Burn Rate* secara real-time.
   - Memilih Manajer Proyek (PM), Tanggal Tenggat Waktu (*Deadline*), Warna Identitas Proyek, dan Status Proyek.

### 15.6 Operasional Halaman Profil Akun (`/Account/Profile`)
1. **Kanvas Identitas Diri**:
   - Halaman profil kini membentang penuh (*full-width*) dengan tampilan banner cover dan foto profil modern.
   - Pengguna dapat mengganti foto avatar, memilih banner latar belakang, serta memperbarui bio dan kontak.
2. **Badge Perusahaan & Keamanan Akun**:
   - Menampilkan badge resmi nama perusahaan dan kode perusahaan tenant tempat Anda terdaftar.
   - Menyediakan panel instan ganti kata sandi dengan validasi keamanan ganda.

---

## 16. Panduan Pengujian Mutu (QA) & Pelacakan Test Case E2E Excel

Untuk memastikan kualitas, keandalan, dan stabilitas operasional sistem, Work Tracker Pro dilengkapi rangkaian dokumentasi dan alat pelacakan jaminan kualitas terpadu (*Quality Assurance Package*) pada folder `/QA`.

### 16.1 Struktur Paket Pengujian QA & Berkas Matriks
Paket QA terdiri dari:
1. **`QA/Tracking_Test_Case_E2E_TrackerKerja.xlsx`**: Berkas spreadsheet pelacak matriks pengujian end-to-end yang mencakup seluruh fungsionalitas sistem.
2. **`QA/README.md`**: Panduan SOP pengujian, tata kelola siklus rilis (*release cycles*), dan klasifikasi keparahan bug (*bug triage*).

### 16.2 Navigasi 4 Lembar Kerja Buku Tracking Excel
Buka berkas `Tracking_Test_Case_E2E_TrackerKerja.xlsx` menggunakan Microsoft Excel, WPS Office, atau LibreOffice:
1. **Lembar Kerja 1: `Dashboard & Metrik`**:
   - Menyajikan KPI eksekutif secara real-time: Total Test Cases, Jumlah Lolos (*Pass*), Gagal (*Fail*), Terhalang (*Blocked*), dan Belum Diuji (*Untested*).
   - Memperlihatkan persentase tingkat keberhasilan (*Pass Rate %*) dan ringkasan distribusi cacat berdasarkan tingkat urgensi.
2. **Lembar Kerja 2: `Master Test Case E2E`**:
   - Memuat lebih dari 65 skenario pengujian komprehensif yang mencakup 19 modul sistem:
     - Autentikasi & Registrasi Kode Perusahaan (`TC-AUTH`)
     - Tugas & Full-Width Studio (`TC-TSK`)
     - Proyek & Finansial (`TC-PRJ`)
     - Timesheet & Multi-Timer (`TC-TMS`)
     - Presensi Kehadiran (`TC-ATT`)
     - Kalender RBAC (`TC-CAL`)
     - Catatan & Lampiran (`TC-NOT`)
     - JSON & SQL Tools (`TC-JSON`, `TC-SQL`)
     - Laporan & Ekspor (`TC-RPT`)
     - Direktori Anggota & Tenant (`TC-MBR`)
     - Master Data & Konfigurasi 4-Tab (`TC-MST`, `TC-CFG`)
     - Sinkronisasi Multi-Instance (`TC-SYNC`)
     - Gamifikasi & Hadiah (`TC-GAM`)
     - Notifikasi & Audit Trail (`TC-NOTIF`, `TC-AUD`)
     - Impor Excel Standar/ARMS (`TC-IMP`)
     - RESTful Web API & Swagger (`TC-API`)
3. **Lembar Kerja 3: `Siklus Eksekusi`**:
   - Digunakan oleh tim QA untuk mencatat hasil pengujian bertahap: *Cycle 1 (Uji Asap / Smoke Test)*, *Cycle 2 (Uji Regresi Penuh)*, dan *Cycle 3 (Uji Penerimaan Pengguna / UAT)*.
4. **Lembar Kerja 4: `Defect Log`**:
   - Lembar pelacakan penemuan bug atau anomali. Setiap temuan dicatat lengkap dengan referensi Test Case, tingkat keparahan (*Critical, Major, Minor, Trivial*), penanggung jawab developer, dan status perbaikan.

### 16.3 Prosedur Eksekusi Pengujian & Pencatatan Bug (Defect Logging)
1. **Menjalankan Pengujian**:
   - Buka lembar kerja `Master Test Case E2E`.
   - Pilih modul yang akan diuji, ikuti kolom **Langkah Pengujian (Test Steps)** pada aplikasi peramban.
   - Cocokkan perilaku aplikasi dengan kolom **Hasil yang Diharapkan (Expected Result)**.
   - Ubah kolom **Status**:
     - Pilih **Pass** jika hasil sesuai ekspektasi.
     - Pilih **Fail** jika ditemukan kegagalan fungsi atau kesalahan tampilan.
     - Pilih **Blocked** jika pengujian terhambat oleh ketergantungan fitur lain.
   - Masukkan nama penguji di kolom **Tester** dan tanggal eksekusi di kolom **Execution Date**.
2. **Mencatat Temuan Masalah ke Defect Log**:
   - Jika suatu pengujian berstatus *Fail*, buka lembar `Defect Log`.
   - Tambahkan baris baru dengan ID cacat berurutan (contoh: `DEF-001`, `DEF-002`).
   - Tulis ringkasan kendala, langkah mereproduksi masalah, dan lampirkan catatan screenshot.
   - Tentukan tingkat keparahan (*Severity*) dan tetapkan developer terkait untuk segera ditindaklanjuti.

---

## 17. Tips & Pertanyaan Umum (FAQ)

### Q1: Bagaimana cara mencetak atau menyimpan panduan ini ke format PDF?
> **Jawaban**: Klik menu **📖 Panduan Pengguna** pada bilah samping (Sidebar) navigasi aplikasi di bagian bawah (*Akun & Bantuan*). Pada jendela modal panduan yang terbuka, klik tombol **🖨️ Cetak / Simpan PDF**. Pada jendela print peramban, pilih tujuan printer sebagai **Save as PDF (Simpan sebagai PDF)** dan klik **Save**.

### Q2: Mengapa di Kalender saya hanya melihat tugas milik saya sendiri?
> **Jawaban**: Untuk anggota tim reguler, kalender secara default disaring khusus untuk tugas yang ditugaskan kepada Anda agar Anda dapat fokus pada jadwal kerja pribadi. Administrator memiliki opsi dropdown untuk melihat tugas seluruh tim.

### Q3: Mengapa saya mendapatkan notifikasi pengingat Timesheet menjelang tanggal 25?
> **Jawaban**: Notifikasi tersebut merupakan pengingat otomatis bagi anggota tim yang memiliki tugas aktif namun belum mengisi catatan jam kerja (*timesheet*) agar seluruh jam kerja bulan berjalan terekam lengkap sebelum batas cut-off bulanan tanggal 25.

### Q4: Apakah saya bisa menjalankan timer untuk lebih dari satu tugas sekaligus?
> **Jawaban**: Ya. TrackerKerja mendukung multi-timer serentak. Anda dapat menekan tombol *Clock In* pada beberapa tugas berbeda dan seluruh sesi waktu akan dicatat secara akurat.

### Q5: Mengapa streak check-in harian saya kembali ke hari 1?
> **Jawaban**: Sistem menerapkan aturan toleransi absensi 2 hari. Jika Anda tidak melakukan check-in selama 2 hari berturut-turut (misal terakhir check-in hari Senin, lalu baru check-in kembali di hari Kamis), maka streak akan di-reset otomatis ke awal (Hari 1).

### Q6: Dari mana saja sumber poin yang bisa saya gunakan untuk klaim hadiah?
> **Jawaban**: Poin penukaran hadiah dibatasi secara ketat hanya dari akumulasi **Poin Master Badge yang telah Anda raih** ditambah **Poin Daily Check-In & Bonus Streak**. Poin tidak dapat dimanipulasi atau diisi secara manual.

### Q7: Mengapa menu "Gamifikasi & Hadiah" belum muncul di sidebar akun Member saya?
> **Jawaban**: Bagi pengguna berstatus Member, menu **Gamifikasi & Hadiah** tidak dimunculkan saat pertama kali akun dibuat. Anda cukup mengisi atau memperbarui tugas (*task*) kerja selama **2 hari berturut-turut**, maka menu **Gamifikasi & Hadiah** akan otomatis muncul di sidebar beserta akses check-in harian dan klaim hadiah.

---

## 18. Panduan Menjalankan Aplikasi via Docker

### 18.1 Menjalankan Kontainer via Helper Script
Pengguna sistem operasi Windows dapat mengoperasikan aplikasi secara instan menggunakan script `docker-run.ps1`:
```powershell
# Menjalankan seluruh kontainer (Frontend, Backend, Database)
.\docker-run.ps1 up

# Memeriksa kesehatan kontainer dan koneksi database
.\docker-run.ps1 init-data

# Melihat live streaming logs
.\docker-run.ps1 logs
```

### 18.2 Akses Aplikasi
- **Frontend Web UI**: [http://localhost:3000](http://localhost:3000)
- **Backend API & Swagger**: [http://localhost:5008/swagger](http://localhost:5008/swagger)
- **PostgreSQL Database**: Port `5571` (`trackerkerja_db`)

---

## 19. Modul Pengumuman Resmi & Notifikasi Modal Popup

### 19.1 Penayangan Pengumuman bagi Pengguna
- Pengumuman aktif yang disiarkan oleh Administrator akan otomatis muncul sebagai **Dialog Modal Popup** saat pengguna masuk ke aplikasi.
- **Kategori Pengumuman**:
  - *Informasi Penting*: Berwarna merah/rose dengan lencana darurat (*urgent*).
  - *Pengumuman Umum*: Berwarna ungu/indigo untuk informasi operasional reguler.
- **Opsi "Jangan Tampilkan Lagi"**: Pengguna dapat mencentang opsi ini agar pengumuman yang sudah dibaca tidak muncul kembali berulang kali.
- **Pencegahan Tumpang-Tindih (Anti-Overlap)**: Dialog pengumuman tidak akan pernah bertumpuk dengan panduan pengguna atau tur spotlight.

---

## 20. Pemeliharaan Basis Data & Kompaksi Ruang Penyimpanan (VACUUM)

Khusus pengguna dengan hak akses **Administrator**:
1. Buka menu **Konfigurasi** dari sidebar navigasi.
2. Klik tab **Pemeliharaan Data**.
3. Gulir ke **Bagian 4: Kompaksi & Defragmentasi Basis Data (VACUUM Engine)**.
4. Klik tombol **Jalankan Kompaksi (VACUUM)**.
5. Sistem akan menjalankan proses `VACUUM ANALYZE` (PostgreSQL) atau `VACUUM` (SQLite) untuk memulihkan ruang penyimpanan disk pasca pembersihan data dan menampilkan rincian kapasitas ruang yang berhasil dioptimalkan.

---

## 21. Modul Deteksi Integritas, Peringatan Dashboard & Pembersihan Duplikasi Tugas Redundan

### 21.1 Peringatan Darurat Tugas Duplikat pada Dashboard
- Jika terdapat tugas yang sama persis tanpa perbedaan sedikit pun (judul, proyek, personil penugasan, dan perusahaan sama), sistem akan memunculkan **Spanduk Peringatan Darurat (Redundancy Alert)** di bagian atas Dashboard.
- Spanduk ini menginformasikan secara transparan:
  - Jumlah total tugas duplikat yang redundan.
  - Jumlah kelompok kerja yang terdampak.
  - Sampel judul tugas duplikat.
- Spanduk dilengkapi dua tombol aksi langsung:
  - **Bersihkan Semua Otomatis**: Menghapus seluruh data salinan seketika dengan aman.
  - **Periksa Detail Duplikat**: Membuka dialog modal untuk melihat perbandingan rekaman asli dan salinan.

### 21.2 Pembersihan Otomatis 1-Klik & Modal Inspeksi Salinan
1. Klik tombol **Periksa Detail Duplikat** pada banner Dashboard.
2. Jendela modal akan menampilkan kelompok tugas duplikat:
   - Baris berlabel **Data Asli (Pertama Dibuat)**: Data yang akan tetap dipertahankan.
   - Baris berlabel **Salinan Duplikat**: Data redundan yang dapat dihapus.
3. Anda dapat menghapus salinan tertentu satu per satu dengan mengeklik tombol tempat sampah merah pada baris yang diinginkan, atau mengeklik **Bersihkan Semua Salinan Sekarang**.

### 21.3 Smart Re-linking Sesi Kerja, Catatan & Subtask
Sebelum salinan duplikat dihapus, sistem menjalankan mekanisme **Smart Re-linking**:
- Sesi jam kerja (*Timesheet Sessions*) pada tugas salinan otomatis dipindahkan ke tugas asli.
- Catatan kerja (*Notes*) pada tugas salinan otomatis dialihkan ke tugas asli.
- Sub-tugas (*Subtasks*) yang menginduk pada tugas salinan dialihkan ke tugas asli.
- Dengan demikian, tidak ada data historis waktu kerja atau dokumentasi yang hilang saat duplikat dibersihkan.

### 21.4 Proteksi Pencegahan Input Ganda
Sistem secara proaktif mencegah data tugas bertambah 2x lipat:
- **Formulir Tugas Manual**: Jika pengguna secara tidak sengaja menekan tombol buat tugas berkali-kali untuk tugas yang identik, sistem menolak duplikasi dan menampilkan pesan informasi.
- **Sinkronisasi Multi-Instance**: Layanan sinkronisasi memverifikasi keberadaan tugas sebelum melakukan insert agar proses replikasi antar server tidak melipatgandakan data.

---

## 22. Konfigurasi Gamifikasi, Nilai Tukar Poin Rupiah & Plafon Anggaran Klaim

### 22.1 Pengaturan Rasio Nilai Tukar Poin (Acuan 10 Poin = Rp 100) & Tombol Preset
Khusus pengguna **Administrator**:
1. Buka menu **Konfigurasi** dari sidebar.
2. Klik tab **Gamifikasi & Poin Hadiah**.
3. Pada panel **Nilai Tukar Poin & Konversi Rupiah**, Anda dapat mengubah rasio konversi:
   - Acuan bawaan: **10 Poin = Rp 100** (Rp 10 per poin).
   - Gunakan **Tombol Preset Cepat**:
     - *Standar Kantor (10 Poin = Rp 100)*: Cocok untuk operasional reguler tim.
     - *Menengah (10 Poin = Rp 250)*: Nilai Rp 25 per poin.
     - *Premium (10 Poin = Rp 500)*: Nilai Rp 50 per poin.
     - *Ultra Disiplin (10 Poin = Rp 1.000)*: Nilai Rp 100 per poin untuk apresiasi tinggi.
     - *Setara 1:1 (1 Poin = Rp 100)*: 1 poin bernilai langsung Rp 100.
4. Klik **Simpan Pengaturan Gamifikasi**.

### 22.2 Live Interactive Simulator Penukaran Hadiah
- Di bawah kolom input rasio, tersedia kalkulator simulasi interaktif yang merespons ketikan Anda secara langsung.
- Simulator menampilkan nilai Rupiah riil untuk 50 Poin, 100 Poin, 250 Poin, 500 Poin, dan 1.000 Poin sesuai rasio kurs yang sedang diuji.

### 22.3 Plafon Anggaran Pengeluaran Bulanan & Progress Bar Utilisasi
- **Plafon Anggaran Bulanan (`MonthlyClaimExpenseBudgetLimit`)**: Batas maksimal anggaran Rupiah yang disediakan perusahaan untuk penukaran reward karyawan setiap bulannya (misal: Rp 5.000.000 / bulan).
- **Progress Bar Utilisasi Real-Time**:
  - *Hijau*: Pemakaian aman (< 75% dari plafon).
  - *Kuning Warning*: Pemakaian mendekati batas (75% - 89%).
  - *Merah Kritis*: Pemakaian $\ge$ 90% atau melebihi kuota pagu.

### 22.4 Metrik Keuangan Klaim Real-Time & Batasan Transaksi
- **4 Kartu Metrik Keuangan**:
  1. *Sisa Kuota Anggaran Bulan Berjalan*: Dana yang masih aman untuk persetujuan klaim hadiah.
  2. *Pengeluaran Disetujui Bulan Ini*: Total Rupiah klaim berstatus Approved / Delivered pada bulan aktif.
  3. *Total Pengeluaran All-Time*: Akumulasi pengeluaran reward sepanjang masa.
  4. *Klaim Pending Review*: Jumlah antrean klaim karyawan yang menunggu persetujuan admin.
- **Batasan Transaksi**:
  - *Minimal Poin per Klaim*: Batas paling sedikit poin untuk mengajukan 1 voucher (contoh: 50 poin).
  - *Maksimal Poin per Transaksi*: Batas maksimal poin per satu kali penukaran (contoh: 5.000 poin).
  - *Toggle Klaim Aktif*: Sakelar untuk menonaktifkan atau mengaktifkan sementara modul klaim hadiah saat masa pemeliharaan anggaran.

### 22.5 Aturan Pembukaan Lencana & Syarat Login 22 Hari Bulanan
- **Syarat Login Bulanan (Require Monthly Login)**:
  - Administrator dapat mengaktifkan atau menonaktifkan kewajiban kehadiran/check-in bulanan untuk membuka badge.
  - Saat diaktifkan (default: Aktif), seluruh lencana dan poin badge akan berstatus terkunci hingga karyawan mencapai target hari login dalam bulan tersebut.
- **Target Hari Login & Klaim Bulanan**:
  - Secara default ditetapkan **22 Hari** (mengikuti standar hari kerja sebulan kalender).
  - Dilengkapi tombol preset cepat: **15 Hari**, **20 Hari**, **22 Hari (Default)**, **25 Hari**, dan **28 Hari**.
- **Opsi Rule Lama (Poin Badge Langsung Masuk)**:
  - Toggle alternatif jika perusahaan menghendaki poin lencana langsung masuk ke saldo karyawan seketika saat badge diraih tanpa menunggu target 22 hari login bulanan.

---

## 23. Modul Invoice & Penagihan Proyek

### 23.1 Pembaruan Status Invoice Real-Time pada UI Grid
- Pada halaman **Invoice** (`/invoices`), status tagihan (Draft, Terkirim, Sebagian, Lunas, Dibatalkan) dapat diperbarui dengan cepat melalui dropdown aksi.
- Grid data secara otomatis memperbarui label status dan warna badge seketika tanpa perlu memuat ulang peramban (*instant auto-refresh*), menyelesaikan kendala tampilan status lama.

### 23.2 Registrasi Instan Perusahaan Baru dari Form/Dropdown Invoice
- Saat membuat invoice baru (`/invoices/create`), jika nama perusahaan klien yang akan ditagihkan belum terdaftar di sistem:
  1. Buka dropdown pemilih perusahaan / klien.
  2. Klik tombol **"+ Tambah Perusahaan Baru"**.
  3. Modal popup pendaftaran perusahaan akan muncul di layar.
  4. Isi **Nama Perusahaan**, **Kode Perusahaan**, dan deskripsi singkat, lalu klik **Simpan Perusahaan**.
  5. Perusahaan baru langsung otomatis terpilih di formulir invoice tanpa mereset data isian yang sudah Anda ketik.
  6. Perusahaan yang baru dibuat dapat ditambahkan anggota tim, proyek, dan kontak PIC lebih lanjut di menu Perusahaan.

### 23.3 Katalog Master Item Tagihan & Jasa (MasterInvoiceItems) & Kategori Terpusat
- Pengguna dapat mengelola daftar standar jasa penagihan (misal: *Pengembangan Modul API*, *Jasa Desain UI/UX*, *Maintenance Server Bulanan*).
- Menentukan satuan kerja (Jam, Hari, Bulan, Paket) dan tarif standar per unit sehingga pengisian invoice menjadi lebih cepat dan terstandarisasi.
- **Kategori Item Jasa sebagai Master Data Terkonfigurasi**:
  1. Kategori pada formulir penambahan item katalog kini sepenuhnya terhubung dengan Master Data aplikasi.
  2. Administrator dapat mengelola daftar kategori ini melalui menu **Konfigurasi Sistem > Master Data & SDLC > Subtab Kategori Item & Jasa**.
  3. Setiap kategori dapat diatur nama, kode singkatan, warna identitas, ikon visual, urutan tampil, cakupan (Global atau khusus Perusahaan), dan status aktif.
  4. Perubahan nama kategori pada Master Data akan otomatis menyinkronkan item katalog terkait, dan kategori yang masih digunakan dilindungi dari penghapusan tidak sengaja.

### 23.4 Pratinjau & Cetak Dokumen PDF Standar A4
- Klik tombol **📄 Pratinjau PDF / Cetak** pada baris invoice yang diinginkan.
- Sistem menampilkan pratinjau dokumen penagihan profesional standar A4 dengan:
  - Kop resmi dan nomor invoice unik.
  - Tanggal terbit dan batas waktu pembayaran (*due date*).
  - Identitas lengkap klien penerima tagihan.
  - Tabel rincian layanan, kuantitas, harga satuan, diskon, PPN 11%, dan total pembayaran.
  - Petunjuk rekening bank transfer dan kolom tanda tangan otorisasi.
- Klik tombol **Cetak Invoice** untuk mencetak langsung ke printer fisik atau menyimpan sebagai berkas PDF.

---

## 24. Modul Kuota Penyimpanan Perusahaan & Batas Ukuran File

### 24.1 Manajemen Kuota Penyimpanan per Perusahaan
Khusus pengguna **Administrator**:
1. Buka menu **Konfigurasi** -> **Penyimpanan & Kuota Perusahaan**.
2. Anda dapat melihat statistik pemakaian ruang disk oleh masing-masing perusahaan (berkas lampiran catatan, avatar, dan dokumen).
3. Atur batas kuota maksimal per perusahaan (misal: 1.024 MB atau 5.120 MB). Jika kuota tercapai, sistem akan mengingatkan pengguna untuk membersihkan berkas lama.

### 24.2 Batas Maksimal Ukuran Unggah Berkas
- Tetapkan batas maksimal ukuran per file lampiran (default: 10 MB per berkas).
- Sistem memvalidasi ukuran berkas di peramban sebelum proses unggah dimulai, menghemat kuota internet dan mencegah kegagalan unggah.

---

## 25. Modul Pembayaran Invoice & Kas Masuk

Modul **Pembayaran Tagihan & Kas Masuk** (`/invoices/payments`) dirancang untuk mempermudah pencatatan penerimaan dana dari klien/pelanggan atas tagihan invoice yang diterbitkan. Sub-menu ini dapat diakses langsung melalui bilah samping (*Sidebar*): **Invoice & Tagihan** -> **Pembayaran Tagihan**.

### 25.1 Ringkasan KPI Finansial Kas Masuk
Di bagian atas halaman disajikan 4 kartu metrik utama yang menyajikan ringkasan keuangan real-time:
1. **Total Kas Masuk**: Akumulasi seluruh nominal pembayaran berstatus berhasil yang telah diterima sistem.
2. **Pembayaran Bulan Ini**: Total kas masuk khusus pada bulan kalender berjalan untuk memantau performa likuiditas bulanan.
3. **Rata-rata Pembayaran**: Rata-rata nominal per transaksi pembayaran yang masuk ke perusahaan.
4. **Total Transaksi**: Total frekuensi transaksi pembayaran yang tercatat di database.

### 25.2 Mencatat Transaksi Pembayaran Baru
Untuk mencatat pembayaran baru dari klien:
1. Klik tombol **"+ Catat Pembayaran"** pada bilah aksi kanan atas.
2. Jendela modal formulir pembayaran akan muncul di layar:
   - **Tanggal Pembayaran**: Pilih tanggal efektif penerimaan dana menggunakan pemilih tanggal (*Datepicker*).
   - **Nama Klien**: Pilih klien pembayar melalui dropdown yang terintegrasi dengan Master Data Klien dan Perusahaan.
   - **Metode Pembayaran**: Pilih salah satu metode baku:
     - `CASH` (Pembayaran Tunai)
     - `BANK TRANSFER` (Transfer Rekening Bank)
     - `CREDIT` (Kartu Kredit / Nota Kredit)
     - `OTHERS` (Metode Pembayaran Lainnya / Giro)
   - **Nominal (Rupiah)**: Masukkan jumlah uang yang dibayarkan (angka desimal presisi).
   - **Catatan Transaksi**: Ketik keterangan transaksi (hingga 1.500 karakter), seperti nomor referensi transfer bank, nomor bukti setor kasir, atau memo khusus.
3. Klik tombol **"Simpan Pembayaran"**. Nomor bukti transaksi unik (`PAY-YYYYMMDD-XXXX`) akan diterbitkan secara otomatis dan status invoice terkait disinkronkan ke status *Sebagian* atau *Lunas*.

### 25.3 Penyaringan, Pencarian & Ekspor Laporan (Excel, CSV, Cetak PDF)
- **Filter Rentang Tanggal**: Masukkan Tanggal Mulai dan Tanggal Selesai untuk melihat transaksi pada periode tertentu.
- **Filter Metode & Klien**: Gunakan dropdown filter metode pembayaran atau filter klien untuk mempersempit daftar.
- **Pencarian Cepat**: Ketik nomor referensi, nama klien, atau catatan pada kotak pencarian untuk menemukan data dalam hitungan milidetik.
- **Ekspor Dokumen**:
  - Klik **Excel** untuk mengunduh laporan spreadsheet resmi (`.xlsx`).
  - Klik **CSV** untuk kebutuhan integrasi data akuntansi lanjutan.
  - Klik **Cetak PDF** untuk melihat dan mencetak lembar rekapitulasi pembayaran kas masuk standar akuntansi.

---

## 26. Kustomisasi Animasi Lottie & Branding Halaman Login

Administrator sistem dapat mengubah tampilan visual halaman login agar sesuai dengan identitas korporat perusahaan tanpa perlu menyentuh kode program.

### 26.1 Mengunggah Animasi Lottie JSON Kustom
1. Buka menu **Konfigurasi** -> Tab **Pengaturan Profil Aplikasi & Entitas Perusahaan**.
2. Pada bagian **Branding & Animasi Halaman Login**, Anda akan melihat kartu pratinjau visual animasi aktif saat ini.
3. Klik tombol **"Pilih Berkas Lottie (.json)"** dan pilih berkas animasi Lottie yang telah disiapkan dari komputer Anda.
4. Sistem akan langsung menampilkan pratinjau animasi live pada antarmuka konfigurasi.
5. Gulir ke bawah dan klik tombol **"Simpan Seluruh Perubahan"** pada bilah simpan mengambang di bagian bawah layar. Berkas animasi akan diunggah dan disimpan ke direktori media sistem.

### 26.2 Penggunaan Gambar Grafis Biasa & Reset Bawaan
- Jika Anda tidak memiliki animasi Lottie berformat `.json`, Anda dapat mengeklik tombol **"Unggah Gambar Biasa"** untuk memilih berkas grafis (`.png`, `.jpg`, `.jpeg`, `.svg`, `.webp`). Sistem akan secara cerdas menampilkan gambar tersebut sebagai ilustrasi visual utama pada halaman login.
- Klik tombol **"Kembalikan ke Default"** jika Anda ingin mengembalikan visual halaman login ke animasi Lottie bawaan sistem Work Tracker Pro.

---

## 27. Harmonisasi Tombol Simpan Konfigurasi (Single-Action Sticky Bar)

Untuk menghadirkan pengalaman pengguna yang lebih bersih dan menghindari kebingungan tombol simpan ganda (*double save button issue*):
- Seluruh sub-halaman pada menu **Konfigurasi Sistem** (`/configuration`) kini menggunakan **Bilah Aksi Mengambang (Floating Sticky Save Bar)** yang membentang rapi di bagian bawah layar peramban.
- Anda dapat berpindah-pindah antar tab konfigurasi (Profil Aplikasi, Gamifikasi, Format Dokumen, Sinkronisasi Host, dan Kuota Penyimpanan) secara leluasa.
- Setelah selesai melakukan pengaturan di tab mana pun, cukup klik satu kali tombol **"Simpan Seluruh Perubahan"** di bilah bawah.
- Seluruh formulir pengaturan disimpan secara terpadu dan atomik ke basis data, disertai notifikasi toast konfirmasi sukses.

---

## 28. Prosedur Pengosongan Basis Data (Clean Data) & Impor Paket 500MB

### 28.1 Fitur Pengosongan Data Operasional (Clean Data)
Saat Anda ingin menyiapkan sistem untuk inisialisasi baru atau menerima pembaruan data penuh dari server induk tanpa bentrok:
1. Masuk sebagai **Administrator**, lalu buka menu **Konfigurasi** -> Tab **Sinkronisasi Multi-Instance**.
2. Pada panel *Tindakan Pemeliharaan*, temukan tombol **"Kosongkan Seluruh Data Operasional (Clean Data)"**.
3. Sistem akan memunculkan dialog konfirmasi keamanan bertingkat demi mencegah kesalahan klik.
4. Setelah konfirmasi diberikan, sistem akan mengosongkan seluruh data operasional (Tugas, Proyek, Presensi, Catatan, Invoice, Item, Pembayaran, Pesan, Dokumen) dengan **tetap melindungi akun Administrator utama** (`admin@trackerkerja.local`) dan entitas master perusahaan default (**MaktabIT Technology**).

### 28.2 Sinkronisasi Remote dengan Kunci Rahasia Host & Impor Paket 500MB
- **Sinkronisasi Tarik Data Otomatis (*Pull Sync*)**:
  1. Masukkan URL Host Induk (contoh: `https://tracker.saidilmuna.space`).
  2. Masukkan Kunci Rahasia Sinkronisasi (*Sync API Key*).
  3. Beri tanda centang pada opsi **"Clean & Fresh Import"** untuk mengosongkan data lama sebelum menyuntikkan data baru secara steril.
  4. Klik **"Tarik Data dari Host Induk"**. Sistem akan mengambil seluruh 12+ modul data beserta berkas lampirannya secara otomatis.
- **Unggah Paket Offline Air-Gapped (Hingga 500 MB)**:
  1. Pada kotak *Unggah Paket Sinkronisasi Offline*, klik tombol pilih berkas dan pilih paket arsip `.zip`.
  2. Berkat peningkatan arsitektur streaming proxy Next.js 16 (`500mb` & timeout 300 detik), Anda dapat mengunggah paket arsip berukuran puluhan hingga ratusan megabyte secara mulus tanpa kegagalan koneksi.
  3. Sistem akan mengekstrak berkas, memvalidasi dependensi kunci relasional, dan mengeksekusi skrip transaksi secara otomatis.

---

*(Buku Panduan Pengguna Work Tracker Pro — Diterbitkan untuk Efisiensi & Transparansi Kerja Tim)*


---

## 29. Pembaruan v4.6: Fitur & Panduan Terbaru

> Terakhir diperbarui: 10 Desember 2026.

### 29.1 Mengatur Preferensi Notifikasi
1. Buka **Profil → Preferensi Notifikasi** (`/profile/notification`).
2. Aktifkan / nonaktifkan toggle sesuai kebutuhan. Setiap perubahan **langsung tersimpan** (muncul toast konfirmasi) dan tetap berlaku setelah halaman dimuat ulang.

| Toggle | Bila Dimatikan |
| :--- | :--- |
| Penugasan & Perubahan Tugas | Anda tidak menerima notifikasi tugas/proyek baru. |
| Pengingat Batas Waktu (Due Date) | Tidak ada pengingat 24 jam sebelum tenggat. |
| Pengumuman Resmi Manajemen | Popup pengumuman tidak muncul saat login. |
| Peringatan Keamanan & Sesi | Tidak ada notifikasi login baru / percobaan login gagal. |

> Catatan: notifikasi dikirim di dalam aplikasi (lonceng & toast). Pengiriman melalui email belum tersedia.

### 29.2 Memeriksa Jumlah Data Sebelum Sinkronisasi (Administrator)
1. Buka **Konfigurasi → Sinkronisasi**, isi URL Host & API Key.
2. Klik **Push ke Host Induk** atau **Tarik / Impor Seluruh Data Host**.
3. Dialog **Perbandingan Jumlah Data** menampilkan jumlah data *Lokal (Child)* vs *Host Induk* beserta selisihnya.
4. Perhatikan peringatan kuning: artinya tujuan sinkronisasi memiliki data **lebih banyak** sehingga dapat tertimpa. Pastikan arah sinkronisasi benar, lalu pilih **Lanjutkan** / **Tetap Lanjutkan**, atau **Batal**.
5. Jika perbandingan gagal (mis. host tidak terjangkau), sinkronisasi tidak dijalankan.

> Perbandingan hanya membandingkan **jumlah** data, bukan isinya.

### 29.3 Durasi Tugas Sesuai Jam Kerja & Jadwal Presensi
- Di **Konfigurasi**, centang **"Sesuaikan dengan waktu kerja"** agar durasi pekerjaan pada Task ditempatkan dalam jam kerja Anda (default 08:00–17:00). Jika tidak dicentang, durasi dimulai dari waktu saat ini.
- Di **Presensi** (`/attendance`), atur jadwal jam masuk/pulang dan opsi acak (randomisasi) jam presensi sesuai kebutuhan.

### 29.4 Impor Excel: Membaca Indikasi Duplikasi & Selisih Jumlah
- Pada langkah **Preview**, perhatikan kartu **Duplikat File**, badge `Duplikat #Baris`, dan banner **Indikasi Selisih & Rekonsiliasi Data Excel**.
- Pada langkah **Hasil**, lihat *Baris Diproses, Tugas Baru Masuk, Diperbarui, Duplikat di File, Dilewati/Error* serta daftar **Rincian Selisih** (nomor baris, sheet, judul, alasan) untuk mencocokkan jumlah baris Excel dengan data yang masuk.

### 29.5 Cek Duplikasi Tugas
Pada **Daftar Tugas** (`/tasks`), klik **Cek Duplikasi** untuk menampilkan popup berisi nama tugas yang terduplikasi.

### 29.6 Riwayat Karir & Profil
- **Profil → Karir & Skill** (`/profile/career`): tambahkan riwayat pekerjaan; kolom *Posisi / Status Kerja* bersifat opsional.
- Foto profil tidak lagi bertabrakan dengan cover panoramik; pilih cover dari galeri bertema awan, gunung, perkebunan, pantai, kota modern, atau gurun.

### 29.7 Pembaruan Lainnya
- **Dashboard Project Manager**: chart *Pencapaian Pengerjaan Tim (Timesheet)* menampilkan seluruh anggota tim.
- **Kanban**: warna kartu tugas mengikuti tema sehingga mudah dibaca.
- **Impor ZIP**: berjalan di latar belakang; Anda dapat tetap memeriksa data. Pantau toast progres di bagian bawah layar dan **jangan melakukan reload paksa** selama proses berlangsung.
- **Ekspor ZIP/SQL**: memuat seluruh data kecuali audit trail.
- **Reward Store**: Administrator dapat menghapus katalog hadiah.
- **Ekspor Excel** pada Tugas, Timesheet, dan Laporan telah diperbaiki.
- Tab *Jejak Audit* tidak lagi ada pada Konfigurasi (gunakan menu **Audit Trail**).

---

## 30. Pembaruan v4.7: Kolaborasi Client Proyek, Auto-Split Sync, CLI Import & Penyempurnaan

> Terakhir diperbarui: 14 Desember 2026.

### 30.1 Kolaborasi & Sharing Proyek dengan Perusahaan Client (`/projects/[id]`)
1. Buka halaman **Detail Proyek** (`/projects/[id]`) sebagai Administrator atau Project Manager perusahaan pemilik proyek.
2. Pada panel **Kolaborasi & Sharing Client**, pilih nama perusahaan pada dropdown **Perusahaan Client**. Sistem kini menampilkan **seluruh perusahaan terdaftar** beserta jumlah user aktif yang dapat login.
3. Centang opsi **Izinkan perusahaan client mengakses proyek ini** (otomatis tercentang saat memilih perusahaan).
4. Pada daftar **User Client yang Dituju (Akses Login)**, tinjau user yang berstatus `Dapat Login` (hijau) dan pilih user yang ingin dikirimi notifikasi langsung.
5. Klik **Simpan Pengaturan Sharing**.
6. Ketika user perusahaan client tersebut **login**, proyek bersama akan otomatis muncul pada menu **Proyek** (`/projects`) dan dapat dibuka pada `/projects/[id]` untuk melihat ringkasan, progres, serta daftar tugas proyek (mode baca).

### 30.2 Pusat Notifikasi & Riwayat Aktivitas (`/notifications`)
- Administrator kini dapat menambahkan/mengirim **Broadcast Notifikasi** dan menghapus notifikasi tanpa error lintas perusahaan.
- Notifikasi yang sudah ditandai **Dibaca** atau **Dihapus** tidak akan kembali menjadi *belum terbaca* setelah halaman dimuat ulang.

### 30.3 Auto-Split Download Paket Sinkronisasi > 200 MB & CLI Import Server
- **Unduhan Otomatis Terpecah**: Jika paket ekspor `.ZIP` / `.SQL` pada **Konfigurasi → Sinkronisasi** melebihi **200 MB**, sistem otomatis memecahnya menjadi beberapa file **100 MB** (`Part 1`, `Part 2`, dst.) untuk diunduh secara aman per bagian.
- **Perbandingan Pre-Sync Lengkap**: Sebelum sinkronisasi, dialog perbandingan kini juga menampilkan jumlah **Invoice**, **Item Invoice**, **Pembayaran Invoice**, dan **Master Item Invoice**.
- **Impor via Terminal Server (CLI) — File Lokal & Server Induk**:
  - **Dari Server Induk (Remote Host)**: Administrator dapat menjalankan CLI import langsung dari server induk dengan 5 informasi: **1. Token** (`--token` / `-Token`), **2. Password Admin** (`--admin-password` / `-AdminPassword`), **3. Host Server Induk** (`--host` / `-HostUrl`), **4. SSL Enable (`true`/`false`)** (`--ssl` / `-Ssl`), dan **5. Pengosongan Data (`true`/`false`)** (`--clean` / `-Clean`), atau mode interaktif (`.\import-cli.ps1 -Remote` / `./import-cli.sh --remote`).
  - **Dari File Lokal**: Jalankan `.\import-cli.ps1 -File <file.zip|.sql>` (Windows) atau `./import-cli.sh <file.zip|.sql>` (Linux/Docker) langsung dari terminal tanpa timeout browser.

### 30.4 Impor/Ekspor Excel, Master Data & Developer Tools
- **Progress Bar Impor Excel**: Modal *Impor Tugas dari Excel* kini menampilkan progress bar selama proses unggah/analisis maupun penyimpanan data.
- **Format Ekspor Excel**: Ekspor format **Standar** mengikuti format 26-kolom multi-sheet `Task Tracker v2.xlsx`, dan format **ARMS** mengikuti template resmi `task_tracker_company_export`.
- **Master Data Rincian Item Invoice & Hari Libur**: Kelola master rincian item invoice melalui **Konfigurasi** atau `/invoices/items`; penambahan **Master Hari Libur** langsung memperbarui tabel grid secara instan.
- **Simpan Hasil Beautifier ke Catatan**: Pada **Developer Tools** (JSON & SQL Beautifier), klik tombol simpan untuk menyimpan hasil format langsung sebagai **Catatan Kerja**.
- **Akses Langsung Halaman Invoice**: URL `/invoices` dapat diakses langsung untuk peninjauan tagihan.

---

## 31. Pembaruan v4.8: Reset Parsial per Perusahaan Ber-Task, Ekspor Tugas Lengkap & Auto-Batch Sync

> Terakhir diperbarui: 17 Desember 2026.

### 31.1 Pembersihan Data (Purge) Parsial per Perusahaan yang Memiliki Task (`RESET-PARTIAL-<COMPANY ALIAS>`)
Pada halaman **Konfigurasi → Pemeliharaan Data** (`/configuration`), Administrator kini dapat melakukan pembersihan data tanpa harus mengosongkan seluruh perusahaan:
1. **Opsi 1: Reset Total Data Operasional (`RESET-TOTAL`)**
   - Menghapus seluruh data operasional di semua perusahaan sekaligus, namun tetap mempertahankan akun Administrator, Master Data, dan Pengumuman.
2. **Opsi 2: Reset Parsial per Perusahaan (`RESET-PARTIAL-<COMPANY ALIAS>`)**
   - Dropdown perusahaan **hanya menampilkan perusahaan yang memiliki data tugas (task)** aktif saat ini.
   - Pilih perusahaan target, tentukan kategori data operasional perusahaan tersebut yang ingin dibersihkan (**Tugas, Subtugas & Sesi Kerja** wajib dicentang; opsional: **Proyek Perusahaan**, **Catatan Kerja**, **Presensi Karyawan**, dan **User Non-Admin Perusahaan**).
   - Klik **Reset Parsial**, lalu ketik kode konfirmasi sesuai alias perusahaan yang tampil di layar, misalnya `RESET-PARTIAL-ELISTEC` atau `RESET-PARTIAL-MAKTABIT`.
   - **Keunggulan Utama**: Seluruh data milik perusahaan lain yang sedang di-*maintain* tetap **100% aman dan utuh**, sehingga Administrator **tidak perlu melakukan proses eksport dan import ulang**.
3. **Opsi 3: Pembersihan Modular Global (`KONFIRMASI`)**
   - Membersihkan kategori data tertentu secara selektif lintas perusahaan.

### 31.2 Kelengkapan Kolom Ekspor Tugas ke Excel
Hasil ekspor data tugas ke Excel (baik **Format Standar `Task Tracker v2`**, **Format `ARMS`**, maupun pada menu **Laporan** `/reports`) kini selalu mengisi keenam kolom operasional secara lengkap:
1. `start_date` (tanggal mulai pengerjaan tugas)
2. `jenis_task` (kategori/tipe pekerjaan tugas)
3. `module_name` (nama modul atau nama proyek terkait)
4. `complete_date` / `completed_date` (tanggal penyelesaian pada tugas berstatus selesai)
5. `kendala` (catatan hambatan teknis / *obstacle*)
6. `solusi` (catatan solusi atau tindak lanjut teknis)

Seluruh kolom di atas juga otomatis dikenali dan dipertahankan saat berkas Excel diimpor kembali ke sistem.

### 31.3 Pembagian Batch Otomatis pada Sinkronisasi & Impor Data Besar
- Apabila volume data sinkronisasi/impor sangat besar (misalnya ratusan megabyte yang sebelumnya memicu pesan *`The JSON value of length ... is too large and not supported`*), sistem secara otomatis membagi pengiriman menjadi beberapa **batch terstruktur per kategori data dan periode waktu bulanan (`yyyy-MM`)** serta mengalirkan berkas lampiran per potongan `20 MB`.
- Proses berjalan otomatis tanpa perlu memecah data secara manual.

### 31.4 Panduan CLI Import melalui Server Induk (5 Informasi Wajib)
Administrator dapat menjalankan impor langsung dari **Server Induk** melalui terminal server menggunakan `import-cli.ps1` (Windows) atau `import-cli.sh` (Linux/Docker) dengan menyertakan 5 informasi:
1. **Token** (`-Token` / `--token`): Sync API Key atau JWT Bearer Token server induk.
2. **Password Admin** (`-AdminPassword` / `--admin-password`): Kata sandi akun Administrator aktif untuk verifikasi otorisasi lokal.
3. **Host Server Induk** (`-HostUrl` / `--host`): Alamat URL server induk (contoh: `https://tracker.saidilmuna.space`).
4. **SSL Enable** (`-Ssl` / `--ssl`): `true` atau `false`.
5. **Pengosongan Data** (`-Clean` / `--clean`): `true` (kosongkan data sebelum impor) atau `false` (gabungkan/*upsert*).


---

## 32. Pembaruan v4.9: Gantt & Workload Planner, UAT & BAST Digital, serta Penyempurnaan Lainnya

> Terakhir diperbarui: 19 Desember 2026.

### 32.1 Gantt Chart, Ketergantungan Tugas & Kapasitas Tim (`/workload-planner`)
Menu: **OPERASIONAL KERJA → Gantt & Beban Kerja**.
1. **Gantt Chart**: lihat bar jadwal tiap tugas. Gunakan filter proyek, PIC, status, dan pencarian. Tugas berlabel *Blocked* menunggu tugas pendahulu selesai; label *Konflik Jadwal* berarti jadwal tugas penerus bertabrakan dengan tugas pendahulunya.
2. **Menambah ketergantungan**: klik **Tambah Ketergantungan**, pilih tugas pendahulu dan penerus, tipe (`FinishToStart`, `StartToStart`, `FinishToFinish`, `Blocker`), *lag* (hari), dan catatan. Sistem menolak relasi ke diri sendiri, relasi ganda, dan relasi melingkar.
3. **Kapasitas Tim**: pilih minggu dengan tombol navigasi. Kapasitas standar **40 jam/minggu**. Status: **Available** (< 70%), **Optimal** (70–100%), **Overloaded** (> 100%). Saring anggota berdasarkan **skill**.
4. **Alokasi tugas**: pada daftar *tugas belum ditugaskan*, pilih anggota untuk mengalokasikan tugas dalam satu klik.
5. **Excel**: tombol **Ekspor Excel**, **Template**, dan **Impor Excel** (impor ketergantungan; kolom: PredecessorTaskId, PredecessorTitle, SuccessorTaskId, SuccessorTitle, DependencyType, LagDays, Notes).

> Modul tampil bila diaktifkan oleh Administrator pada **Konfigurasi → Matriks Modul Perusahaan** (kolom *Gantt & Workload*).

### 32.2 UAT & BAST Digital (`/sign-offs`)
Menu: **OPERASIONAL KERJA → UAT & BAST Digital**.
1. **Membuat dokumen**: klik **Buat Dokumen**, isi judul, tipe (UAT / BAST / UAT & BAST), proyek, perusahaan klien, milestone, PIC klien, dan checklist deliverable. Simpan sebagai **Draft** atau langsung **Ajukan ke Klien**. Nomor dokumen dibuat otomatis (`BAST-YYYYMM-XXXX` / `UAT-YYYYMM-XXXX`).
2. **Mengajukan**: pada dokumen Draft atau *Revisi Diminta*, klik **Ajukan**.
3. **Keputusan klien**: user perusahaan klien (atau PM/Admin untuk dokumen internal) memilih **Setujui**, **Minta Revisi**, atau **Tolak**. Revisi dan penolakan wajib diberi catatan.
4. **Revisi**: pembuat memperbaiki dokumen lalu mengajukan ulang; jumlah revisi bertambah otomatis.
5. **Segel digital**: dokumen yang disetujui terkunci dan mendapat hash **SHA-256**. Buka **Sertifikat BAST** untuk pratinjau dan cetak. Riwayat persetujuan ditampilkan sebagai timeline.
6. **Excel**: **Ekspor Excel**, **Template**, dan **Impor Excel** (impor membuat dokumen berstatus Draft).

### 32.3 Matriks Modul Perusahaan (Administrator)
Di **Konfigurasi → Matriks Modul Perusahaan** tersedia sakelar per perusahaan (DMS, Ticketing, Invoicing, **Gantt & Workload**, **UAT & BAST**) beserta tombol aktif/nonaktif massal. Klik **Simpan Matriks** setelah mengubah.

### 32.4 Penyempurnaan Lainnya
- **Tanggal mulai tugas**: bila dikosongkan saat membuat tugas, otomatis diisi dengan tanggal pembuatan.
- **Timesheet – Generate otomatis 8 jam**: (1) satu tugas dengan tanggal akhir hari itu → 8 jam penuh; (2) dua tugas atau lebih dengan tanggal akhir sama → 8 jam dibagi di antara tugas; (3) tugas beririsan dengan tanggal akhir berbeda → 8 jam hari itu dibagi bersama tugas yang beririsan.
- **Pesan & profil lintas perusahaan**: user perusahaan pembuat dan perusahaan client dapat berkirim pesan dan melihat profil satu sama lain; proyek pembuat dapat dibagikan ke client.
- **Invoice, Item, dan Pembayaran**: hanya dapat dibuka oleh **Project Manager ke atas**.
- **Pembayaran kurang bayar**: isi kolom **Nominal**. Bila kurang dari tagihan, pembayaran tetap tersimpan dan selisih tampil pada kartu **Selisih** di halaman Invoice (di antara *Menunggu Pembayaran* dan *Overdue*) sampai dilunasi.
- **Repositori Dokumen**: berkas `.zip` diizinkan selama tidak melebihi batas ukuran file perusahaan; dokumen MS Office tidak dipratinjau (tombol tengah berfungsi sebagai **Unduh**); dokumen Markdown (`.md`) dipratinjau dalam format Markdown; pengunggah dapat mengedit dokumennya, sedangkan **PM hingga Admin** dapat mengedit dan menghapus.
- **Profil**: lengkapi **Jenis Kelamin** (Laki-laki/Perempuan), **Agama**, dan **Hobi**; tab **Karir** menampilkan riwayat pekerjaan dalam bentuk timeline (perusahaan, bulan/tahun masuk dan keluar, jabatan, posisi); **Skill** maksimal 10 dengan persentase berbentuk progress bar. Cover profil kini lebih besar.
- **Profil publik** (`/profile/[id]`): dapat dibuka dari direktori anggota; menampilkan foto & cover, *last login*, ringkasan tugas, proyek, dan chart.

---

## 33. Pembaruan v4.10: Sinkronisasi Resumable (Checkpoint) & Notifikasi Invoice ke Client

> Terakhir diperbarui: 23 Desember 2026.

### 33.1 Melanjutkan Sinkronisasi yang Gagal di Tengah Jalan (Checkpoint & Resume)
1. Jika proses **Push Multi-Batch**, pengiriman berkas besar, atau **Impor ZIP** gagal/terputus di tengah jalan, progres batch yang sudah berhasil akan tersimpan otomatis.
2. Buka **Konfigurasi → Sinkronisasi**. Bila ada checkpoint belum tuntas, banner **Checkpoint Sinkronisasi Tersedia** akan muncul beserta informasi jumlah batch yang sudah selesai dan yang tersisa.
3. Klik **Lanjutkan (Resume)** untuk mengirimkan/memproses **hanya bagian yang belum terimport** saja tanpa mengulang dari awal.
4. Gunakan tombol **Reset & Mulai Ulang** jika Anda memang ingin memulai ulang seluruh sinkronisasi dari batch pertama.

### 33.2 Notifikasi Invoice Terkirim (`Sent`) & Melihat Invoice dari Perusahaan Lain
1. **Sisi Perusahaan Pengirim**: Buka menu **Invoice** (`/invoices`), lalu ubah status invoice dari *Draft* menjadi **`Sent` (Terkirim)** (melalui dropdown status atau form edit).
2. **Sisi Perusahaan Client**: Seluruh user aktif & disetujui pada perusahaan client tersebut otomatis menerima **notifikasi di lonceng & `/notifications`** dengan informasi nama perusahaan pengirim, nomor invoice, nominal, dan tanggal jatuh tempo.
3. **Membuka View Invoice (Mode Baca)**: Klik notifikasi tersebut (membuka `/invoices?viewInvoiceId={id}`) atau buka menu **Invoice** (untuk PM/Admin client). Invoice tampil dalam **mode baca (*read-only*)** dan dapat dicetak/diunduh sebagai PDF, tanpa hak mengubah status, mengedit, menambah pembayaran, atau menghapus.
