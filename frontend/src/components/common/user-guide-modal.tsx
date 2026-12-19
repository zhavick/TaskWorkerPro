"use client";

import React, { useState, useEffect } from "react";
import Link from "next/link";
import {
  HelpCircle,
  X,
  BookOpen,
  Calendar,
  Clock,
  Layers,
  Sparkles,
  ShieldCheck,
  Code2,
  FileSpreadsheet,
  Flame,
  CheckCircle2,
  ArrowRight,
  Command,
  Laptop,
  Check,
  ExternalLink,
} from "lucide-react";
import { Button } from "@/components/tailgrids/core/button";
import { cn } from "@/utils/cn";

export function UserGuideModal({
  isOpen,
  onClose,
}: {
  isOpen: boolean;
  onClose: () => void;
}) {
  const [activeTab, setActiveTab] = useState<
    "overview" | "modules" | "shortcuts" | "rbac"
  >("overview");

  useEffect(() => {
    if (isOpen) {
      window.dispatchEvent(new CustomEvent("wtp:panduan_opened"));
    }
  }, [isOpen]);

  const handleClose = () => {
    window.dispatchEvent(new CustomEvent("wtp:panduan_closed"));
    onClose();
  };

  if (!isOpen) return null;

  return (
    <div
      id="userGuideModalBackdrop"
      className="fixed inset-0 z-50 flex items-center justify-center p-3 sm:p-5 backdrop-blur-sm bg-black/60 animate-in fade-in transition-all duration-300"
    >
      <div className="relative flex flex-col w-full max-w-4xl max-h-[90vh] overflow-hidden rounded-3xl border border-gray-200 bg-white shadow-2xl dark:border-gray-800 dark:bg-gray-900">
        {/* Header */}
        <div className="flex items-center justify-between border-b border-gray-100 bg-linear-to-r from-indigo-50/70 via-white to-purple-50/70 px-6 py-5 dark:border-gray-800 dark:from-indigo-950/20 dark:via-gray-900 dark:to-purple-950/20">
          <div className="flex items-center gap-3">
            <div className="flex h-11 w-11 items-center justify-center rounded-2xl bg-indigo-600 font-bold text-white shadow-md shadow-indigo-500/25">
              <BookOpen className="h-5 w-5" />
            </div>
            <div>
              <h2 className="text-xl font-black tracking-tight text-gray-900 dark:text-white">
                Panduan Sistem & Pusat Bantuan
              </h2>
              <p className="text-xs text-gray-500 dark:text-gray-400">
                Dokumentasi fitur terpadu, alur kerja rekayasa, dan tips produktivitas TrackerKerja Pro.
              </p>
            </div>
          </div>

          <div className="flex items-center gap-2">
            <Link
              href="/guide"
              onClick={handleClose}
              className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-bold bg-indigo-50 hover:bg-indigo-100 text-indigo-700 dark:bg-indigo-950/60 dark:hover:bg-indigo-900/60 dark:text-indigo-300 border border-indigo-200/50 dark:border-indigo-800/40 transition-colors"
            >
              <ExternalLink className="h-3.5 w-3.5" />
              Buka Dokumen Lengkap
            </Link>
            <button
              id="closeUserGuideModalBtn"
              onClick={handleClose}
              aria-label="Tutup Panduan"
              className="rounded-full p-2 text-gray-400 hover:bg-gray-100 hover:text-gray-700 dark:hover:bg-gray-800 dark:hover:text-gray-200 transition-colors"
            >
              <X className="h-5 w-5" />
            </button>
          </div>
        </div>

        {/* Tab Navigator */}
        <div className="flex border-b border-gray-100 bg-gray-50/60 px-6 overflow-x-auto dark:border-gray-800 dark:bg-gray-800/40">
          <button
            onClick={() => setActiveTab("overview")}
            className={cn(
              "flex items-center gap-2 border-b-2 py-3.5 px-3 text-xs font-bold transition-colors whitespace-nowrap",
              activeTab === "overview"
                ? "border-indigo-600 text-indigo-600 dark:border-indigo-400 dark:text-indigo-400"
                : "border-transparent text-gray-500 hover:text-gray-800 dark:hover:text-gray-200"
            )}
          >
            <Sparkles className="h-3.5 w-3.5" />
            Ringkasan Platform
          </button>

          <button
            onClick={() => setActiveTab("modules")}
            className={cn(
              "flex items-center gap-2 border-b-2 py-3.5 px-3 text-xs font-bold transition-colors whitespace-nowrap",
              activeTab === "modules"
                ? "border-indigo-600 text-indigo-600 dark:border-indigo-400 dark:text-indigo-400"
                : "border-transparent text-gray-500 hover:text-gray-800 dark:hover:text-gray-200"
            )}
          >
            <Layers className="h-3.5 w-3.5" />
            Modul Utama
          </button>

          <button
            onClick={() => setActiveTab("shortcuts")}
            className={cn(
              "flex items-center gap-2 border-b-2 py-3.5 px-3 text-xs font-bold transition-colors whitespace-nowrap",
              activeTab === "shortcuts"
                ? "border-indigo-600 text-indigo-600 dark:border-indigo-400 dark:text-indigo-400"
                : "border-transparent text-gray-500 hover:text-gray-800 dark:hover:text-gray-200"
            )}
          >
            <Command className="h-3.5 w-3.5" />
            Tips & Pintasan Cepat
          </button>

          <button
            onClick={() => setActiveTab("rbac")}
            className={cn(
              "flex items-center gap-2 border-b-2 py-3.5 px-3 text-xs font-bold transition-colors whitespace-nowrap",
              activeTab === "rbac"
                ? "border-indigo-600 text-indigo-600 dark:border-indigo-400 dark:text-indigo-400"
                : "border-transparent text-gray-500 hover:text-gray-800 dark:hover:text-gray-200"
            )}
          >
            <ShieldCheck className="h-3.5 w-3.5" />
            Hak Akses & Keamanan
          </button>
        </div>

        {/* Content Body */}
        <div className="flex-1 overflow-y-auto p-6 text-sm text-gray-700 dark:text-gray-300">
          {activeTab === "overview" && (
            <div className="space-y-6">
              <div className="rounded-2xl border border-indigo-100 bg-indigo-50/50 p-5 dark:border-indigo-900/40 dark:bg-indigo-950/20">
                <h3 className="font-bold text-indigo-900 dark:text-indigo-300 text-base">
                  Selamat Datang di Work Tracker Pro Modern (v4.9)
                </h3>
                <p className="mt-1 text-xs text-indigo-800/80 dark:text-indigo-300/80 leading-relaxed">
                  Platform enterprise manajemen tugas & multi-tenancy yang memadukan multi-timer jam kerja, presensi fleksibel, kolaborasi proyek lintas perusahaan client, Gantt Chart & Workload Planner, UAT & BAST Digital bersegel SHA-256, penagihan invoice & pembayaran kas masuk, DMS & ticketing, utilitas SQL/JSON, sinkronisasi multi-batch/CLI, serta pembersihan data terisolasi per perusahaan.
                </p>
              </div>

              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <div className="rounded-2xl border border-gray-100 p-4 dark:border-gray-800 space-y-2">
                  <div className="flex items-center gap-2 font-bold text-gray-900 dark:text-white text-xs">
                    <Clock className="h-4 w-4 text-emerald-500" />
                    Multi-Timer & Durasi Sesuai Jam Kerja
                  </div>
                  <p className="text-xs text-gray-500 dark:text-gray-400 leading-normal">
                    Jalankan beberapa timer tugas serentak di floating bar bawah layar, atau selaraskan input durasi pekerjaan otomatis dengan jam kerja pengguna (08:00–17:00).
                  </p>
                </div>

                <div className="rounded-2xl border border-gray-100 p-4 dark:border-gray-800 space-y-2">
                  <div className="flex items-center gap-2 font-bold text-gray-900 dark:text-white text-xs">
                    <Layers className="h-4 w-4 text-indigo-500" />
                    Kolaborasi Client, Invoice & Pembayaran
                  </div>
                  <p className="text-xs text-gray-500 dark:text-gray-400 leading-normal">
                    Bagikan akses pantau proyek ke user perusahaan client yang dapat login, kelola Master Rincian Item Invoice, cetak tagihan PDF A4, dan catat kas masuk pembayaran.
                  </p>
                </div>

                <div className="rounded-2xl border border-gray-100 p-4 dark:border-gray-800 space-y-2">
                  <div className="flex items-center gap-2 font-bold text-gray-900 dark:text-white text-xs">
                    <FileSpreadsheet className="h-4 w-4 text-emerald-600" />
                    Impor Progress Bar & Ekspor Excel Lengkap
                  </div>
                  <p className="text-xs text-gray-500 dark:text-gray-400 leading-normal">
                    Impor Excel ber-progress bar dengan rekonsiliasi duplikat, serta ekspor format Task Tracker v2 (26 kolom) & ARMS lengkap dengan start_date, jenis_task, module_name, complete_date, kendala, dan solusi.
                  </p>
                </div>

                <div className="rounded-2xl border border-gray-100 p-4 dark:border-gray-800 space-y-2">
                  <div className="flex items-center gap-2 font-bold text-gray-900 dark:text-white text-xs">
                    <ShieldCheck className="h-4 w-4 text-rose-500" />
                    Sync Auto-Batch, CLI Import & Purge Parsial
                  </div>
                  <p className="text-xs text-gray-500 dark:text-gray-400 leading-normal">
                    Sinkronisasi otomatis terbagi per batch domain/bulan & split 100 MB, CLI import dari server induk, serta purge parsial per perusahaan ber-task (RESET-PARTIAL-&lt;ALIAS&gt;) tanpa eksport/import ulang perusahaan lain.
                  </p>
                </div>
              </div>
            </div>
          )}

          {activeTab === "modules" && (
            <div className="space-y-3.5">
              <div className="border-l-4 border-indigo-500 pl-4 py-1">
                <h4 className="font-bold text-gray-900 dark:text-white text-sm">
                  1. Studio Tugas, Kanban Tema Aktif & Cek Duplikasi
                </h4>
                <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
                  Kelola hierarki tugas & subtugas, kendala & solusi teknis, deteksi duplikasi 1-klik, impor Excel ber-progress bar, serta ekspor lengkap format Task Tracker v2 & ARMS.
                </p>
              </div>

              <div className="border-l-4 border-cyan-500 pl-4 py-1">
                <h4 className="font-bold text-gray-900 dark:text-white text-sm">
                  2. Proyek, Anggaran & Sharing Perusahaan Client
                </h4>
                <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
                  Pantau pagu anggaran vs burn rate proyek, alokasi tugas massal, serta bagikan proyek secara aman ke perusahaan client dan user client yang memiliki akses login.
                </p>
              </div>

              <div className="border-l-4 border-emerald-500 pl-4 py-1">
                <h4 className="font-bold text-gray-900 dark:text-white text-sm">
                  3. Timesheet Multi-Timer, Presensi Fleksibel & Laporan
                </h4>
                <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
                  Pencatatan sesi kerja otomatis/manual, jadwal jam kerja default 08:00–17:00 dengan opsi pengubahan & randomisasi di Presensi, serta ekspor laporan analitik tim.
                </p>
              </div>

              <div className="border-l-4 border-violet-500 pl-4 py-1">
                <h4 className="font-bold text-gray-900 dark:text-white text-sm">
                  4. Invoice, Master Rincian Item & Pembayaran Kas Masuk
                </h4>
                <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
                  Kelola tagihan & cetak PDF A4, katalog Master Rincian Item Invoice, serta buku besar Pembayaran Tagihan (CASH, BANK TRANSFER, CREDIT, OTHERS) lengkap dengan 4 KPI finansial.
                </p>
              </div>

              <div className="border-l-4 border-sky-500 pl-4 py-1">
                <h4 className="font-bold text-gray-900 dark:text-white text-sm">
                  5. Dokumen (DMS), Issue Ticketing & Pesan Internal
                </h4>
                <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
                  Penyimpanan dokumen berkuota per perusahaan, tiket pelaporan isu proyek, catatan kerja WYSIWYG, serta percakapan langsung antar anggota dengan lampiran file.
                </p>
              </div>

              <div className="border-l-4 border-amber-500 pl-4 py-1">
                <h4 className="font-bold text-gray-900 dark:text-white text-sm">
                  6. Developer Tools (SQL & JSON Beautifier &rarr; Catatan Kerja)
                </h4>
                <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
                  Format 15+ dialek SQL dan validasi payload JSON, lalu simpan hasilnya langsung sebagai Catatan Kerja (WorkNotes) untuk dokumentasi tim.
                </p>
              </div>

              <div className="border-l-4 border-rose-500 pl-4 py-1">
                <h4 className="font-bold text-gray-900 dark:text-white text-sm">
                  7. Konfigurasi, Sinkronisasi Auto-Batch/CLI & Purge Parsial
                </h4>
                <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
                  Perbandingan data pre-sync, background ZIP restore ber-toast progres, auto-split &gt; 200 MB, CLI import dari server induk, serta purge RESET-TOTAL atau RESET-PARTIAL-&lt;COMPANY ALIAS&gt;.
                </p>
              </div>

              <div className="border-l-4 border-violet-500 pl-4 py-1">
                <h4 className="font-bold text-gray-900 dark:text-white text-sm">
                  8. Gantt Chart, Ketergantungan Tugas & Kapasitas Tim
                </h4>
                <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
                  Timeline Gantt, relasi ketergantungan anti-melingkar, kapasitas 40 jam/minggu per anggota, filter skill, dan alokasi tugas 1-klik di menu Gantt & Beban Kerja.
                </p>
              </div>

              <div className="border-l-4 border-teal-500 pl-4 py-1">
                <h4 className="font-bold text-gray-900 dark:text-white text-sm">
                  9. UAT & BAST Digital (Client Acceptance)
                </h4>
                <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
                  Dokumen serah terima dengan checklist, persetujuan/revisi/penolakan perusahaan client, segel digital SHA-256, dan sertifikat BAST siap cetak.
                </p>
              </div>
            </div>
          )}

          {activeTab === "shortcuts" && (
            <div className="space-y-4">
              <h4 className="text-xs font-bold uppercase tracking-wider text-gray-400">
                Pintasan Navigasi & Aksi Cepat
              </h4>

              <div className="divide-y divide-gray-100 rounded-2xl border border-gray-100 dark:divide-gray-800 dark:border-gray-800 text-xs">
                <div className="flex items-center justify-between p-3.5">
                  <span className="font-medium">Pencarian Global Cepat</span>
                  <kbd className="rounded-md border border-gray-200 bg-gray-50 px-2 py-1 font-mono text-[11px] font-semibold text-gray-600 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300">
                    Ctrl + K
                  </kbd>
                </div>

                <div className="flex items-center justify-between p-3.5">
                  <span className="font-medium">Cek Duplikasi Tugas Instan</span>
                  <span className="text-gray-500 dark:text-gray-400">
                    Buka Daftar Tugas (/tasks) &rarr; Klik tombol Cek Duplikasi
                  </span>
                </div>

                <div className="flex items-center justify-between p-3.5">
                  <span className="font-medium">Simpan SQL/JSON ke Catatan</span>
                  <span className="text-gray-500 dark:text-gray-400">
                    Format di Developer Tools &rarr; Klik Simpan sebagai Catatan
                  </span>
                </div>

                <div className="flex items-center justify-between p-3.5">
                  <span className="font-medium">Preferensi Saluran Notifikasi</span>
                  <span className="text-gray-500 dark:text-gray-400">
                    Atur toggle kategori notifikasi di /profile/notification
                  </span>
                </div>

                <div className="flex items-center justify-between p-3.5">
                  <span className="font-medium">Purge Parsial Perusahaan Ber-Task</span>
                  <span className="font-mono text-[11px] text-indigo-600 dark:text-indigo-400">
                    RESET-PARTIAL-&lt;COMPANY ALIAS&gt;
                  </span>
                </div>
              </div>
            </div>
          )}

          {activeTab === "rbac" && (
            <div className="space-y-4">
              <div className="rounded-2xl border border-gray-100 p-4 dark:border-gray-800 space-y-3">
                <h4 className="text-xs font-bold uppercase tracking-wider text-gray-400">
                  Matriks Hak Akses Peran & Isolasi Multi-Tenant
                </h4>

                <div className="space-y-2.5 text-xs">
                  <div className="flex items-start gap-2">
                    <CheckCircle2 className="h-4 w-4 text-emerald-500 shrink-0 mt-0.5" />
                    <div>
                      <span className="font-bold text-gray-900 dark:text-white">
                        SuperAdmin & Administrator
                      </span>
                      : Kendali penuh atas konfigurasi sistem, matriks modul & kuota storage perusahaan, master data & item invoice, broadcast notifikasi, sinkronisasi host/CLI, serta pembersihan data (<code>RESET-TOTAL</code> maupun <code>RESET-PARTIAL-&lt;COMPANY ALIAS&gt;</code>).
                    </div>
                  </div>

                  <div className="flex items-start gap-2">
                    <CheckCircle2 className="h-4 w-4 text-cyan-500 shrink-0 mt-0.5" />
                    <div>
                      <span className="font-bold text-gray-900 dark:text-white">
                        Project Manager (PM)
                      </span>
                      : Mengelola proyek & anggaran, melihat chart pencapaian timesheet seluruh anggota tim pada Dashboard, mengalokasikan tugas, serta mengatur Kolaborasi & Sharing Proyek ke perusahaan client.
                    </div>
                  </div>

                  <div className="flex items-start gap-2">
                    <CheckCircle2 className="h-4 w-4 text-indigo-500 shrink-0 mt-0.5" />
                    <div>
                      <span className="font-bold text-gray-900 dark:text-white">
                        Anggota Tim (Member)
                      </span>
                      : Mengelola tugas dalam perusahaan, menjalankan multi-timer, mengatur jadwal presensi check-in/out, menyimpan snippet SQL/JSON ke catatan, daily check-in gamifikasi, dan klaim reward.
                    </div>
                  </div>

                  <div className="flex items-start gap-2">
                    <CheckCircle2 className="h-4 w-4 text-amber-500 shrink-0 mt-0.5" />
                    <div>
                      <span className="font-bold text-gray-900 dark:text-white">
                        User Perusahaan Client (Shared Project)
                      </span>
                      : Saat login, dapat melihat ringkasan proyek dan progres tugas dalam mode baca (<em>read-only</em>) khusus pada proyek yang dibagikan kepadanya.
                    </div>
                  </div>
                </div>
              </div>
            </div>
          )}
        </div>

        {/* Footer */}
        <div className="flex items-center justify-between border-t border-gray-100 bg-gray-50/50 px-6 py-4 dark:border-gray-800 dark:bg-gray-900/60">
          <div className="text-xs text-gray-500 dark:text-gray-400 flex items-center gap-1.5">
            <Check className="h-3.5 w-3.5 text-emerald-500" />
            TrackerKerja Modern v4.9 Production Ready
          </div>

          <div className="flex items-center gap-2">
            <Button
              id="startTourFromGuideBtn"
              variant="outline"
              onClick={() => {
                handleClose();
                window.dispatchEvent(new CustomEvent("wtp:start_onboarding_tour"));
              }}
              className="gap-1.5 border-indigo-200 text-indigo-700 hover:bg-indigo-50 dark:border-indigo-800 dark:text-indigo-300 dark:hover:bg-indigo-950/40"
            >
              <Sparkles className="h-4 w-4 text-amber-500" />
              Mulai Tur Layar (6 Spotlight)
            </Button>

            <Button
              id="closeUserGuideOkBtn"
              onClick={handleClose}
              className="bg-indigo-600 font-bold text-white shadow-md hover:bg-indigo-700"
            >
              Tutup Panduan
            </Button>
          </div>
        </div>
      </div>
    </div>
  );
}
