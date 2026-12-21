"use client";

import React, { useState, useMemo, useEffect, useRef } from "react";
import Link from "next/link";
import {
  BookOpen,
  Search,
  Layers,
  ShieldCheck,
  User,
  Sparkles,
  Clock,
  Calendar,
  CheckSquare,
  Briefcase,
  Flame,
  Award,
  Bell,
  Code2,
  FileSpreadsheet,
  Settings,
  ChevronRight,
  ChevronLeft,
  ArrowUp,
  ExternalLink,
  Info,
  AlertTriangle,
  Lightbulb,
  CheckCircle2,
  Copy,
  Check,
  Bookmark,
  Share2,
  Sliders,
  HelpCircle,
  FileText,
  Key,
  Database,
  Mail,
  Zap,
  Building,
  GitBranch,
  FileCheck2,
} from "lucide-react";
import { useCurrentUser } from "@/hooks/use-current-user";
import { useIsMobileDevice } from "@/hooks/use-is-mobile";
import { useRouter } from "next/navigation";
import { cn } from "@/utils/cn";
import { toast } from "sonner";

// Definisi Interface Bab & Panduan
interface SubSection {
  id: string;
  title: string;
  targetRole: "all" | "user" | "admin";
  content: React.ReactNode;
}

interface Chapter {
  id: string;
  chapterNumber: number;
  title: string;
  shortTitle: string;
  icon: React.ReactNode;
  category:
    | "Dasar & Navigasi"
    | "Operasional Tugas"
    | "Waktu & Kehadiran"
    | "Kolaborasi & Tim"
    | "Finansial & Enterprise"
    | "Utilitas & Developer"
    | "Administrasi & Sistem";
  targetRole: "all" | "user" | "admin";
  summary: string;
  quickActionUrl?: string;
  quickActionLabel?: string;
  subsections: SubSection[];
}

export default function UserGuidePage() {
  const { user, isAdmin } = useCurrentUser();
  const isMobile = useIsMobileDevice();
  const router = useRouter();

  useEffect(() => {
    if (isMobile) {
      toast.info("Panduan pengguna dinonaktifkan pada perangkat mobile.");
      router.replace("/dashboard");
    }
  }, [isMobile, router]);

  // State Kontrol Navigasi & Filter
  const [searchQuery, setSearchQuery] = useState("");
  const [roleFilter, setRoleFilter] = useState<"all" | "user" | "admin">("all");
  const [activeChapterId, setActiveChapterId] = useState<string>("bab-1");
  const [readingMode, setReadingMode] = useState<"continuous" | "chapter">("continuous");
  const [copiedId, setCopiedId] = useState<string | null>(null);
  const [readingProgress, setReadingProgress] = useState(0);
  const [showBackToTop, setShowBackToTop] = useState(false);

  const contentContainerRef = useRef<HTMLDivElement>(null);

  // Pantau scroll untuk reading progress bar & back to top
  useEffect(() => {
    const handleScroll = () => {
      const el = document.querySelector("main");
      if (!el) return;
      const totalScroll = el.scrollHeight - el.clientHeight;
      if (totalScroll > 0) {
        const currentProgress = (el.scrollTop / totalScroll) * 100;
        setReadingProgress(Math.min(100, Math.max(0, currentProgress)));
      }
      setShowBackToTop(el.scrollTop > 400);
    };

    const mainEl = document.querySelector("main");
    if (mainEl) {
      mainEl.addEventListener("scroll", handleScroll);
      return () => mainEl.removeEventListener("scroll", handleScroll);
    }
  }, []);

  const scrollToTop = () => {
    const mainEl = document.querySelector("main");
    if (mainEl) {
      mainEl.scrollTo({ top: 0, behavior: "smooth" });
    }
  };

  const scrollToSection = (sectionId: string) => {
    if (readingMode === "chapter") {
      // Find chapter containing this subsection
      const parent = chaptersData.find(
        (c) => c.id === sectionId || c.subsections.some((s) => s.id === sectionId)
      );
      if (parent) {
        setActiveChapterId(parent.id);
      }
    }
    setTimeout(() => {
      const target = document.getElementById(sectionId);
      if (target) {
        target.scrollIntoView({ behavior: "smooth", block: "start" });
      }
    }, 100);
  };

  const copySectionLink = (id: string) => {
    const url = `${window.location.origin}/guide#${id}`;
    navigator.clipboard.writeText(url);
    setCopiedId(id);
    toast.success("Tautan bab panduan disalin ke clipboard!");
    setTimeout(() => setCopiedId(null), 2500);
  };

  // Data Panduan Lengkap (16 Bab Komprehensif Berbasis USER_GUIDE.md)
  const chaptersData: Chapter[] = useMemo(
    () => [
      {
        id: "bab-1",
        chapterNumber: 1,
        title: "Pengenalan & Memulai Aplikasi",
        shortTitle: "Pengenalan & Login",
        icon: <Sparkles className="h-4 w-4 text-indigo-500" />,
        category: "Dasar & Navigasi",
        targetRole: "all",
        summary:
          "Memulai akses ke TrackerKerja Modern, alur login Lottie, registrasi kode tenant perusahaan, persetujuan admin, navigasi topbar, dan keamanan sesi 1 jam.",
        quickActionUrl: "/profile",
        quickActionLabel: "Buka Profil",
        subsections: [
          {
            id: "sub-1-1",
            title: "1.1 Halaman Masuk, Registrasi Kode Perusahaan & Admin Approval",
            targetRole: "all",
            content: (
              <div className="space-y-4">
                <p>
                  Work Tracker Pro (TrackerKerja) dilengkapi tampilan halaman masuk modern bertenaga animasi Lottie yang responsif.
                </p>
                <div className="rounded-xl border border-indigo-100 bg-indigo-50/60 p-4 dark:border-indigo-900/40 dark:bg-indigo-950/20">
                  <h5 className="font-bold text-indigo-900 dark:text-indigo-300 text-xs flex items-center gap-2">
                    <Building className="h-4 w-4 text-indigo-600 dark:text-indigo-400" />
                    Registrasi Mandiri dengan Kode Perusahaan (Company Code)
                  </h5>
                  <p className="mt-1 text-xs text-indigo-800 dark:text-indigo-300/90 leading-relaxed">
                    Saat mendaftar akun baru di <code>/register</code>, pengguna wajib memasukkan <strong>Kode Perusahaan</strong> unik (contoh: <code>WAHANA</code> atau <code>ELISTEC</code>) yang diberikan oleh pimpinan organisasi. Sistem secara otomatis menautkan akun ke entitas perusahaan tersebut untuk menjamin isolasi data multi-tenant.
                  </p>
                </div>
                <div className="rounded-xl border border-amber-100 bg-amber-50/60 p-4 dark:border-amber-900/40 dark:bg-amber-950/20">
                  <h5 className="font-bold text-amber-900 dark:text-amber-300 text-xs flex items-center gap-2">
                    <ShieldCheck className="h-4 w-4 text-amber-600 dark:text-amber-400" />
                    Alur Persetujuan Admin (Admin Approval Workflow)
                  </h5>
                  <p className="mt-1 text-xs text-amber-800 dark:text-amber-300/90 leading-relaxed">
                    Akun yang baru didaftarkan berada dalam status <em>Pending Approval</em>. Pengguna belum dapat masuk ke ruang kerja hingga <strong>Administrator</strong> menyetujui akun tersebut melalui menu Direktori Anggota. Sistem akan menampilkan layar tunggu yang ramah serta mengirimkan notifikasi persetujuan via email.
                  </p>
                </div>
              </div>
            ),
          },
          {
            id: "sub-1-2",
            title: "1.2 Navigasi Topbar, Kustomisasi 40 Tema & 5 Google Fonts",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p>
                  Antarmuka TrackerKerja mengusung <strong>Topbar Minimalis</strong> dengan tombol cepat yang dapat diakses kapan pun:
                </p>
                <ul className="list-disc pl-5 space-y-1.5 text-xs text-gray-600 dark:text-gray-300">
                  <li><strong>Badge Tenant Perusahaan:</strong> Menampilkan nama dan logo perusahaan aktif tempat Anda bernaung.</li>
                  <li><strong>Active Timers Widget:</strong> Indikator berapa timer sesi kerja yang sedang aktif berjalan detik ini.</li>
                  <li><strong>Tombol Panduan & Bantuan:</strong> Ikon tanda tanya (<code>?</code>) untuk membuka modal panduan interaktif atau halaman dokumentasi ini.</li>
                  <li><strong>Theme Customizer (40 Tema Tampilan):</strong> Pilih dari 40 palet warna curated modern (Midnight, Cyberpunk, Emerald, Sakura, dsb.).</li>
                  <li><strong>Font Switcher (5 Google Fonts):</strong> Ubah tipografi sistem secara realtime (Inter, Plus Jakarta Sans, Outfit, Roboto, Poppins).</li>
                </ul>
              </div>
            ),
          },
          {
            id: "sub-1-3",
            title: "1.3 Keamanan Sesi, Peringatan 5 Menit & Auto-Logout 1 Jam",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p>
                  Demi melindungi kerahasiaan data operasional perusahaan, sistem menerapkan kebijakan keamanan sesi berbasis aktivitas mouse/keyboard:
                </p>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
                  <div className="p-3.5 rounded-xl border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <span className="font-bold text-gray-900 dark:text-white flex items-center gap-1.5">
                      <Clock className="h-4 w-4 text-amber-500" />
                      Inaktivitas 55 Menit
                    </span>
                    <p className="mt-1 text-gray-500 dark:text-gray-400">
                      Muncul jendela modal peringatan dengan hitung mundur 5 menit. Klik &quot;Perpanjang Sesi&quot; untuk melanjutkan pekerjaan.
                    </p>
                  </div>
                  <div className="p-3.5 rounded-xl border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <span className="font-bold text-gray-900 dark:text-white flex items-center gap-1.5">
                      <Key className="h-4 w-4 text-rose-500" />
                      Inaktivitas 60 Menit
                    </span>
                    <p className="mt-1 text-gray-500 dark:text-gray-400">
                      Sesi secara otomatis diakhiri (auto-logout), cookie/token dihapus, dan dialihkan kembali ke halaman login secara aman.
                    </p>
                  </div>
                </div>
              </div>
            ),
          },
          {
            id: "sub-1-4",
            title: "1.4 Profil Karir, Galeri Cover Panoramik & Preferensi Notifikasi",
            targetRole: "all",
            content: (
              <div className="space-y-3 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Melalui menu <strong>Profil Akun</strong> (<code>/profile</code>), Anda dapat melengkapi portofolio serta mengendalikan saluran notifikasi pribadi:
                </p>
                <ul className="list-disc pl-5 space-y-1.5">
                  <li><strong>Riwayat Karir &amp; Keahlian (<code>/profile/career</code>):</strong> Catat pengalaman kerja dan daftar keahlian teknis (kolom posisi bersifat fleksibel/opsional).</li>
                  <li><strong>Galeri Cover Panoramik:</strong> Pilih cover profil bertema <em>awan, gunung, perkebunan, pantai, kota modern,</em> atau <em>gurun</em> dengan tata letak yang tidak menutupi foto profil.</li>
                  <li><strong>Preferensi Notifikasi Fungsional (<code>/profile/notification</code>):</strong> Aktifkan/matikan toggle <em>Penugasan &amp; Perubahan Tugas</em>, <em>Pengingat Batas Waktu (24 jam sebelum tenggat)</em>, <em>Pengumuman Resmi Manajemen</em>, dan <em>Peringatan Keamanan &amp; Sesi</em> secara langsung.</li>
                </ul>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-2",
        chapterNumber: 2,
        title: "Dashboard & Ringkasan Kinerja",
        shortTitle: "Dashboard Metrik",
        icon: <Layers className="h-4 w-4 text-emerald-500" />,
        category: "Dasar & Navigasi",
        targetRole: "all",
        summary:
          "Memahami kartu statistik utama, visualisasi beban kerja proyek, pengingat check-in harian, dan panel notifikasi lonceng cerdas.",
        quickActionUrl: "/dashboard",
        quickActionLabel: "Buka Dashboard",
        subsections: [
          {
            id: "sub-2-1",
            title: "2.1 Kartu Metrik Personal & Spanduk Pengingat Check-In",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p>
                  Dashboard utama menyajikan 5 kartu metrik eksekutif yang disesuaikan secara personal:
                </p>
                <div className="grid grid-cols-2 sm:grid-cols-5 gap-2.5 text-xs text-center font-medium">
                  <div className="p-3 rounded-xl border border-blue-100 bg-blue-50/50 dark:border-blue-900/30 dark:bg-blue-950/20">
                    <div className="text-blue-600 dark:text-blue-400 font-bold">Total Tasks</div>
                    <div className="text-gray-500 text-[11px] mt-0.5">Semua Tugas</div>
                  </div>
                  <div className="p-3 rounded-xl border border-amber-100 bg-amber-50/50 dark:border-amber-900/30 dark:bg-amber-950/20">
                    <div className="text-amber-600 dark:text-amber-400 font-bold">In Progress</div>
                    <div className="text-gray-500 text-[11px] mt-0.5">Sedang Dikerjakan</div>
                  </div>
                  <div className="p-3 rounded-xl border border-emerald-100 bg-emerald-50/50 dark:border-emerald-900/30 dark:bg-emerald-950/20">
                    <div className="text-emerald-600 dark:text-emerald-400 font-bold">Done</div>
                    <div className="text-gray-500 text-[11px] mt-0.5">Tuntas Selesai</div>
                  </div>
                  <div className="p-3 rounded-xl border border-purple-100 bg-purple-50/50 dark:border-purple-900/30 dark:bg-purple-950/20">
                    <div className="text-purple-600 dark:text-purple-400 font-bold">Jam Hari Ini</div>
                    <div className="text-gray-500 text-[11px] mt-0.5">Timesheet Tercatat</div>
                  </div>
                  <div className="p-3 rounded-xl border border-rose-100 bg-rose-50/50 dark:border-rose-900/30 dark:bg-rose-950/20 col-span-2 sm:col-span-1">
                    <div className="text-rose-600 dark:text-rose-400 font-bold">Streak 🔥</div>
                    <div className="text-gray-500 text-[11px] mt-0.5">Daily Check-In</div>
                  </div>
                </div>
                <p className="text-xs text-gray-500 dark:text-gray-400">
                  Kartu ke-5 memiliki tombol aksi cepat <strong>&quot;Check-In Sekarang (+10 Poin)&quot;</strong> yang memungkinkan pengguna mengklaim poin harian langsung dalam 1 klik tanpa berpindah halaman (*instant AJAX*).
                </p>
              </div>
            ),
          },
          {
            id: "sub-2-2",
            title: "2.2 Pusat Notifikasi (/notifications), Chart Tim PM & Deteksi Duplikasi",
            targetRole: "all",
            content: (
              <div className="space-y-2.5 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Dashboard dan Pusat Notifikasi (<code>/notifications</code>) terintegrasi secara real-time untuk menjaga visibilitas kerja tim:
                </p>
                <ul className="list-disc pl-5 space-y-1.5">
                  <li><strong>Chart Pencapaian Pengerjaan Tim (Timesheet):</strong> Bagi <strong>Administrator</strong> maupun <strong>Project Manager</strong>, grafik menampilkan distribusi jam kerja seluruh anggota tim dalam perusahaan.</li>
                  <li><strong>Spanduk Peringatan Tugas Duplikat:</strong> Mendeteksi tugas identik 100% dan menyediakan pembersihan otomatis dengan <em>Smart Re-linking</em> (memindahkan sesi kerja, catatan, dan subtugas ke tugas utama tanpa kehilangan data).</li>
                  <li><strong>Pusat Notifikasi &amp; Broadcast Admin:</strong> Status notifikasi yang sudah dibaca atau dihapus tersimpan permanen di server; Administrator juga dapat mengirimkan <em>Broadcast Notifikasi</em> langsung dari halaman <code>/notifications</code>.</li>
                </ul>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-3",
        chapterNumber: 3,
        title: "Modul Task, Kanban Board & Kendala",
        shortTitle: "Tugas & Kanban",
        icon: <CheckSquare className="h-4 w-4 text-blue-500" />,
        category: "Operasional Tugas",
        targetRole: "all",
        summary:
          "Manajemen siklus hidup tugas kerja, hierarki sub-task, pencatatan kendala (obstacle) dan solusi teknis, Kanban drag & drop, serta impor spreadsheet Excel.",
        quickActionUrl: "/tasks",
        quickActionLabel: "Buka Modul Tugas",
        subsections: [
          {
            id: "sub-3-1",
            title: "3.1 Membuat & Mengatur Metadata Tugas Kerja",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Setiap tugas memiliki parameter terstruktur untuk menjamin akuntabilitas:
                </p>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5 text-xs">
                  <div className="p-3 rounded-lg border border-gray-100 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong>Kode Tugas & Judul:</strong> Diberikan kode otomatis unik (contoh: <code>TSK-0841</code>) dan nama inisiatif kerja yang jelas.
                  </div>
                  <div className="p-3 rounded-lg border border-gray-100 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong>Milestone SDLC Waterfall:</strong> Tahapan siklus pengembangan (Requirement, System Design, Implementation, Testing & QA, Deployment, Maintenance).
                  </div>
                  <div className="p-3 rounded-lg border border-gray-100 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong>Penanggung Jawab (PIC):</strong> Anggota tim pelaksana utama yang bertanggung jawab menyelesaikan deliverable.
                  </div>
                  <div className="p-3 rounded-lg border border-gray-100 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong>Slider Kemajuan (0–100%):</strong> Menyesuaikan estimasi kemajuan pengerjaan tugas secara granular dan visual.
                  </div>
                </div>
              </div>
            ),
          },
          {
            id: "sub-3-2",
            title: "3.2 Sub-Task Hierarkis, Kendala (Obstacle) & Solusi Teknis",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Tugas berukuran besar dapat dipecah menjadi anak tugas (<em>sub-tasks</em>) dengan persentase bobot tersendiri.
                </p>
                <div className="rounded-xl border border-rose-100 bg-rose-50/60 p-3.5 dark:border-rose-900/30 dark:bg-rose-950/20 text-xs">
                  <span className="font-bold text-rose-900 dark:text-rose-300 flex items-center gap-1.5">
                    <AlertTriangle className="h-4 w-4 text-rose-500" />
                    Pencatatan Kendala (Obstacle) & Solusi Teknis
                  </span>
                  <p className="mt-1 text-rose-800 dark:text-rose-300/80 leading-relaxed">
                    Jika pekerjaan Anda terhambat oleh faktor eksternal (misal: <em>&quot;Akses VPN staging belum disetujui&quot;</em>), isi kolom <strong>Kendala (Obstacle)</strong> dan <strong>Solusi Teknis / Tindak Lanjut</strong> pada form edit tugas. Kartu tugas akan menampilkan badge peringatan mencolok sehingga Lead dan PM dapat segera memberikan asistensi pada sesi standup meeting.
                  </p>
                </div>
              </div>
            ),
          },
          {
            id: "sub-3-3",
            title: "3.3 Papan Kanban Selaras Tema & Tombol Cek Duplikasi Tugas",
            targetRole: "all",
            content: (
              <div className="space-y-2 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Pada menu <strong>Kanban Board</strong> (<code>/tasks/kanban</code>), kartu tugas menggunakan permukaan dan kontras teks yang mengikuti tema aktif (terang maupun gelap) serta dapat digeser (<em>Drag &amp; Drop</em>) antar kolom status secara instan.
                </p>
                <p>
                  Pada halaman <strong>Daftar Tugas</strong> (<code>/tasks</code>), klik tombol <strong>Cek Duplikasi</strong> di bilah atas untuk memindai daftar tugas dan menampilkan popup berisi nama-nama tugas yang terduplikasi beserta opsi pembersihan cepat.
                </p>
              </div>
            ),
          },
          {
            id: "sub-3-4",
            title: "3.4 Impor Excel Ber-Progress Bar & Ekspor Lengkap (Task Tracker v2 & ARMS)",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Modal <strong>Impor Tugas dari Excel</strong> menampilkan <strong>Progress Bar real-time</strong> saat analisis maupun penyimpanan, dilengkapi laporan rekonsiliasi jumlah baris (<em>Tugas Baru, Diperbarui, Duplikat di File, Baris Kosong/Dilewati</em>).
                </p>
                <ul className="list-disc pl-5 text-xs space-y-1.5 text-gray-600 dark:text-gray-300">
                  <li><strong>Ekspor Format Standar (<code>Task Tracker v2.xlsx</code>):</strong> Struktur multi-sheet 26 kolom siap re-import dengan penamaan file UTF-8 bersih.</li>
                  <li><strong>Ekspor Format ARMS Enterprise:</strong> Mengikuti struktur resmi <code>task_tracker_company_export</code>.</li>
                  <li><strong>Kelengkapan 6 Kolom Operasional:</strong> Seluruh hasil ekspor tugas (Standar, ARMS, &amp; Laporan) selalu mengisi kolom <code>start_date</code>, <code>jenis_task</code>, <code>module_name</code>, <code>complete_date</code>, <code>kendala</code>, dan <code>solusi</code>.</li>
                </ul>
              </div>
            ),
          },
          {
            id: "sub-3-5",
            title: "3.5 Durasi Pekerjaan Sesuai Jam Kerja & Timesheet Manual 1-Klik",
            targetRole: "all",
            content: (
              <div className="space-y-2 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Pengguna dapat langsung menambahkan <strong>durasi pekerjaan</strong> saat membuat atau menyunting tugas. Bila opsi <strong>&quot;Sesuaikan dengan waktu kerja&quot;</strong> diaktifkan pada Konfigurasi, durasi otomatis ditempatkan di dalam jam kerja pengguna (default 08:00–17:00); bila tidak dicentang, waktu dimulai dari jam saat ini.
                </p>
                <p>
                  Pada halaman ubah tugas (<code>/tasks/[id]</code>), gunakan tombol simpan terpadu untuk memperbarui metadata tugas sekaligus mencatat entri jam kerja manual dalam satu transaksi atomik.
                </p>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-4",
        chapterNumber: 4,
        title: "Modul Proyek, Finansial & Alokasi Massal",
        shortTitle: "Proyek & Budget",
        icon: <Briefcase className="h-4 w-4 text-cyan-500" />,
        category: "Operasional Tugas",
        targetRole: "all",
        summary:
          "Pengelolaan inisiatif proyek, pelacakan pagu anggaran vs biaya aktual, indikator burn rate finansial, serta alokasi tugas massal (Bulk Assignment).",
        quickActionUrl: "/projects",
        quickActionLabel: "Buka Proyek",
        subsections: [
          {
            id: "sub-4-1",
            title: "4.1 Membuat & Mengelola Proyek (Client, PM, Budget & Actual Cost)",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Setiap proyek diatur dengan parameter finansial dan operasional:
                </p>
                <div className="grid grid-cols-1 sm:grid-cols-3 gap-2.5 text-xs text-center">
                  <div className="p-3 rounded-xl border border-gray-100 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong className="block text-gray-900 dark:text-white">Budget (Pagu)</strong>
                    <span className="text-gray-500 text-[11px]">Nilai pagu anggaran proyek</span>
                  </div>
                  <div className="p-3 rounded-xl border border-gray-100 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong className="block text-gray-900 dark:text-white">Actual Cost</strong>
                    <span className="text-gray-500 text-[11px]">Biaya pengeluaran berjalan</span>
                  </div>
                  <div className="p-3 rounded-xl border border-gray-100 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong className="block text-gray-900 dark:text-white">Burn Rate %</strong>
                    <span className="text-gray-500 text-[11px]">Persentase penyerapan dana</span>
                  </div>
                </div>
              </div>
            ),
          },
          {
            id: "sub-4-2",
            title: "4.2 Alokasi Massal Tugas ke Proyek (Bulk Task Assignment)",
            targetRole: "all",
            content: (
              <div className="space-y-2">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Pada detail proyek, Project Manager atau Administrator dapat mencentang puluhan tugas sekaligus dan memindahkannya ke proyek lain, mengubah PIC massal, atau menyelaraskan target milestone dalam 1 kali eksekusi (*bulk transaction*).
                </p>
              </div>
            ),
          },
          {
            id: "sub-4-3",
            title: "4.3 Kolaborasi & Sharing Proyek dengan Perusahaan Client (/projects/[id])",
            targetRole: "all",
            content: (
              <div className="space-y-2.5 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Administrator atau Project Manager perusahaan pemilik proyek dapat membagikan visibilitas proyek ke <strong>Perusahaan Client</strong> melalui kartu <strong>Kolaborasi &amp; Sharing Client</strong> pada detail proyek (<code>/projects/[id]</code>):
                </p>
                <ol className="list-decimal pl-5 space-y-1">
                  <li>Pilih perusahaan client dari daftar seluruh perusahaan terdaftar.</li>
                  <li>Tinjau daftar user pada perusahaan client yang berstatus <strong>Dapat Login</strong>, lalu pilih user tujuan notifikasi.</li>
                  <li>Klik <strong>Simpan Pengaturan Sharing</strong>. Saat user client tersebut login, proyek bersama otomatis tampil di <code>/projects</code> dan dapat dipantau secara <em>read-only</em> tanpa membuka data internal perusahaan lainnya.</li>
                </ol>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-5",
        chapterNumber: 5,
        title: "Modul Timesheet, Multi-Timer & Laporan Excel",
        shortTitle: "Timesheet & Timer",
        icon: <Clock className="h-4 w-4 text-purple-500" />,
        category: "Waktu & Kehadiran",
        targetRole: "all",
        summary:
          "Pencatatan jam kerja live multi-timer serentak, floating bottom bar, notifikasi cut-off tanggal 25, dan ekspor spreadsheet resmi format Elistec.",
        quickActionUrl: "/timesheets",
        quickActionLabel: "Buka Timesheet",
        subsections: [
          {
            id: "sub-5-1",
            title: "5.1 Multi-Timer Serentak & Floating Timer Bar",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  TrackerKerja mendukung pengoperasian <strong>banyak timer pengerjaan tugas secara bersamaan</strong> (misal sedang menunggu kompilasi build pada tugas A sambil mengerjakan telaah dokumen pada tugas B).
                </p>
                <div className="rounded-xl border border-purple-100 bg-purple-50/60 p-3.5 dark:border-purple-900/30 dark:bg-purple-950/20 text-xs">
                  <span className="font-bold text-purple-900 dark:text-purple-300 flex items-center gap-1.5">
                    <Clock className="h-4 w-4 text-purple-600 dark:text-purple-400" />
                    Floating Timer Bar di Bawah Layar
                  </span>
                  <p className="mt-1 text-purple-800 dark:text-purple-300/80 leading-relaxed">
                    Setiap kali Anda menekan tombol <strong>Start Timer</strong> pada kartu tugas, bilah pengatur waktu mengambang (*floating bar*) akan muncul di dasar layar. Anda dapat memantau detik jam berjalan, menjeda (pause), melanjutkan (resume), atau menghentikan (stop) timer dan langsung memasukkan catatan aktivitas.
                  </p>
                </div>
              </div>
            ),
          },
          {
            id: "sub-5-2",
            title: "5.2 Pengingat Cut-Off Tanggal 25 & Ekspor Excel Resmi",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Setiap tanggal 20–25 setiap bulannya, sistem akan mengaktifkan spanduk dan pemberitahuan cut-off agar anggota tim melengkapi rekaman jam kerja bulanan.
                </p>
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Melalui tombol <strong>Ekspor Timesheet</strong>, pengguna dapat mengunduh berkas laporan spreadsheet <code>.xlsx</code> resmi berstandar korporat yang telah menyertakan identitas proyek, rekapitulasi jam kerja, hari libur nasional, dan kolom tanda tangan persetujuan atasan.
                </p>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-6",
        chapterNumber: 6,
        title: "Modul Presensi Kehadiran & Rekonsiliasi",
        shortTitle: "Presensi Tim",
        icon: <Calendar className="h-4 w-4 text-emerald-500" />,
        category: "Waktu & Kehadiran",
        targetRole: "all",
        summary:
          "Check-in & Check-out kehadiran harian, status WFH/WFO/Izin/Cuti, kalender absensi bulanan tim, dan form rekonsiliasi manual.",
        quickActionUrl: "/attendance",
        quickActionLabel: "Buka Presensi",
        subsections: [
          {
            id: "sub-6-1",
            title: "6.1 Check-In/Out Harian, Jadwal Default (08:00–17:00) & Randomisasi Jam",
            targetRole: "all",
            content: (
              <div className="space-y-2.5">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Buka menu <strong>Presensi Kehadiran</strong> (<code>/attendance</code>) saat memulai hari kerja dan pilih status kehadiran:
                </p>
                <div className="flex flex-wrap gap-2 text-xs">
                  <span className="px-2.5 py-1 rounded-md bg-emerald-100 text-emerald-800 dark:bg-emerald-950 dark:text-emerald-300 font-semibold">Hadir (WFO)</span>
                  <span className="px-2.5 py-1 rounded-md bg-blue-100 text-blue-800 dark:bg-blue-950 dark:text-blue-300 font-semibold">Work From Home (WFH)</span>
                  <span className="px-2.5 py-1 rounded-md bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-300 font-semibold">Izin / Sakit</span>
                  <span className="px-2.5 py-1 rounded-md bg-purple-100 text-purple-800 dark:bg-purple-950 dark:text-purple-300 font-semibold">Cuti Resmi</span>
                </div>
                <p className="text-xs text-gray-600 dark:text-gray-300 mt-2">
                  Secara bawaan jadwal kerja disetel pada <strong>Clock-In 08:00</strong> dan <strong>Clock-Out 17:00</strong>. Pada halaman <code>/attendance</code>, pengguna dapat mengubah jadwal masuk/pulang serta mengaktifkan fitur <strong>Randomisasi Jam Presensi</strong> dalam rentang menit sesuai kebutuhan operasional.
                </p>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-7",
        chapterNumber: 7,
        title: "Modul Kalender Tugas & RBAC Scoping",
        shortTitle: "Kalender Jadwal",
        icon: <Calendar className="h-4 w-4 text-blue-500" />,
        category: "Waktu & Kehadiran",
        targetRole: "all",
        summary:
          "Visualisasi jadwal tugas interaktif FullCalendar v6 (Bulan, Minggu, Hari, Agenda), modal rincian acara, dan isolasi filter berbasis peran.",
        quickActionUrl: "/calendar",
        quickActionLabel: "Buka Kalender",
        subsections: [
          {
            id: "sub-7-1",
            title: "7.1 Tampilan Kalender & Kontrol Akses Berbasis Peran (RBAC Scoping)",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Menampilkan linimasa pengerjaan tugas berdasarkan rentang tanggal mulai dan tanggal jatuh tempo:
                </p>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
                  <div className="p-3.5 rounded-xl border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <span className="font-bold text-gray-900 dark:text-white flex items-center gap-1.5">
                      <User className="h-4 w-4 text-blue-500" />
                      Pengguna Non-Admin (Staff / Member)
                    </span>
                    <p className="mt-1 text-gray-500 dark:text-gray-400">
                      Otomatis terkunci pada cakupan <strong>&quot;Tugas Saya&quot;</strong> (<code>filter=mine</code>). Hanya tugas yang ditugaskan ke Anda yang akan muncul demi menjaga privasi dan fokus kerja.
                    </p>
                  </div>
                  <div className="p-3.5 rounded-xl border border-indigo-200 dark:border-indigo-800 bg-indigo-50/50 dark:bg-indigo-950/20">
                    <span className="font-bold text-indigo-900 dark:text-indigo-300 flex items-center gap-1.5">
                      <ShieldCheck className="h-4 w-4 text-indigo-600 dark:text-indigo-400" />
                      Khusus Administrator
                    </span>
                    <p className="mt-1 text-indigo-800 dark:text-indigo-300/80">
                      Tersedia dropdown pemilih filter live di toolbar: <strong>&quot;Semua Tugas Tim&quot;</strong> (melihat beban kerja seluruh anggota dengan avatar PIC) atau <strong>&quot;Tugas Saya Sendiri&quot;</strong>.
                    </p>
                  </div>
                </div>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-8",
        chapterNumber: 8,
        title: "Modul Catatan Kerja & Multi-File Upload",
        shortTitle: "Catatan & SOP",
        icon: <BookOpen className="h-4 w-4 text-amber-500" />,
        category: "Kolaborasi & Tim",
        targetRole: "all",
        summary:
          "Dokumentasi teknis teks kaya WYSIWYG Quill.js, kartu catatan berwarna, pin note, relasi tugas/proyek, dan unggah berkas multi-file terorganisir folder.",
        quickActionUrl: "/notes",
        quickActionLabel: "Buka Catatan",
        subsections: [
          {
            id: "sub-8-1",
            title: "8.1 Penyusunan Catatan Rich-Text, Kartu Warna & Pin Note",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Modul Catatan (<code>/notes</code>) menjadi repositori pengetahuan (knowledge base) dan dokumentasi SOP teknis:
                </p>
                <ul className="list-disc pl-5 text-xs space-y-1.5 text-gray-600 dark:text-gray-300">
                  <li><strong>Editor Teks Kaya (WYSIWYG):</strong> Format heading, list, kutipan, tabel, dan blok kode dengan penyorotan sintaksis.</li>
                  <li><strong>Penyematan Penting (Pin Note):</strong> Mengaktifkan sakelar pin agar catatan prioritas selalu berada di jajaran teratas.</li>
                  <li><strong>Palet Warna Visual:</strong> Memberi aksen warna kartu (Putih, Biru, Hijau, Kuning, Merah, Ungu) untuk kategorisasi cepat.</li>
                  <li><strong>Pengorganisasian Lampiran Berkas:</strong> Berkas yang diunggah disimpan rapi pada folder terisolasi <code>/uploads/notes/{"{id}"}/</code>.</li>
                </ul>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-9",
        chapterNumber: 9,
        title: "Modul Developer Tools (JSON & SQL)",
        shortTitle: "Developer Tools",
        icon: <Code2 className="h-4 w-4 text-indigo-500" />,
        category: "Utilitas & Developer",
        targetRole: "all",
        summary:
          "Peralatan pengembang bawaan terintegrasi: JSON Formatter & Minifier, serta SQL Beautifier & Validator untuk 15+ dialek database engine.",
        quickActionUrl: "/dev-tools/sql",
        quickActionLabel: "Buka SQL Tools",
        subsections: [
          {
            id: "sub-9-1",
            title: "9.1 JSON Payload Formatter, Validator & Minifier",
            targetRole: "all",
            content: (
              <div className="space-y-2">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Buka menu <code>/dev-tools/json</code> untuk merapikan (beautify) respons REST API yang berantakan, memvalidasi sintaks objek JSON, atau mengompres (minify) payload menjadi satu baris hemat karakter.
                </p>
              </div>
            ),
          },
          {
            id: "sub-9-2",
            title: "9.2 SQL Beautifier (15+ Dialek) & Simpan Langsung sebagai Catatan Kerja",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Buka menu <code>/dev-tools/sql</code> atau <code>/dev-tools/json</code> untuk merapikan kueri database maupun payload JSON, lalu klik tombol <strong>Simpan sebagai Catatan</strong> agar hasil format langsung tersimpan ke modul <strong>Catatan Kerja (WorkNotes)</strong> dan dapat dikaitkan ke tugas/proyek.
                </p>
                <div className="flex flex-wrap gap-1.5 text-[11px] font-mono">
                  {["PostgreSQL", "MySQL", "SQL Server (T-SQL)", "Oracle PL/SQL", "SQLite", "MariaDB", "Snowflake", "BigQuery", "Spark SQL"].map((d) => (
                    <span key={d} className="px-2 py-0.5 rounded bg-gray-100 dark:bg-gray-800 text-gray-700 dark:text-gray-300 border border-gray-200 dark:border-gray-700">
                      {d}
                    </span>
                  ))}
                </div>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-10",
        chapterNumber: 10,
        title: "Modul Anggota Tim (Member) & Direktori",
        shortTitle: "Anggota Tim",
        icon: <User className="h-4 w-4 text-teal-500" />,
        category: "Kolaborasi & Tim",
        targetRole: "all",
        summary:
          "Direktori anggota berbasis Pure Grid Card, kustomisasi cover banner profil, persetujuan akun, grouping perusahaan admin, dan aksi hapus akun.",
        quickActionUrl: "/members",
        quickActionLabel: "Buka Anggota",
        subsections: [
          {
            id: "sub-10-1",
            title: "10.1 Direktori Pure Grid Card, Anti-Truncation & Kustomisasi Cover Profil",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Halaman <code>/members</code> menyajikan kartu profil seluruh personel tim dengan visual kartu modern, avatar inisial berwarna, badge jabatan, dan akumulasi jam kerja.
                </p>
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Setiap pengguna dapat mengunggah <strong>Gambar Sampul Profil (Cover Banner)</strong> di halaman <code>/profile</code> untuk memberikan sentuhan personal pada kartu akunnya.
                </p>
              </div>
            ),
          },
          {
            id: "sub-10-2",
            title: "10.2 Khusus Administrator: Grouping Perusahaan, Reset Password & Hapus Akun",
            targetRole: "admin",
            content: (
              <div className="space-y-3">
                <div className="rounded-xl border border-indigo-200 bg-indigo-50/50 p-3.5 dark:border-indigo-900/30 dark:bg-indigo-950/20 text-xs">
                  <span className="font-bold text-indigo-900 dark:text-indigo-300 flex items-center gap-1.5">
                    <ShieldCheck className="h-4 w-4 text-indigo-600 dark:text-indigo-400" />
                    Grouping Anggota Berdasarkan Perusahaan
                  </span>
                  <p className="mt-1 text-indigo-800 dark:text-indigo-300/80 leading-relaxed">
                    Khusus login Administrator, direktori anggota otomatis dikelompokkan (*grouped*) berdasarkan entitas perusahaan dengan kartu ringkasan KPI (rasio tugas selesai dan total jam kerja tim per tenant).
                  </p>
                </div>
                <div className="rounded-xl border border-rose-200 bg-rose-50/50 p-3.5 dark:border-rose-900/30 dark:bg-rose-950/20 text-xs">
                  <span className="font-bold text-rose-900 dark:text-rose-300 flex items-center gap-1.5">
                    <AlertTriangle className="h-4 w-4 text-rose-600 dark:text-rose-400" />
                    Fitur Hapus Permanen Pengguna (Double Confirmation)
                  </span>
                  <p className="mt-1 text-rose-800 dark:text-rose-300/80 leading-relaxed">
                    Admin dapat menghapus akun secara permanen melalui modal proteksi ganda (wajib mengetikkan nama lengkap pengguna target dan kata sandi admin) untuk mencegah ketidaksengajaan.
                  </p>
                </div>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-11",
        chapterNumber: 11,
        title: "Modul Gamifikasi, Streak & Hadiah",
        shortTitle: "Gamifikasi & Hadiah",
        icon: <Flame className="h-4 w-4 text-amber-500" />,
        category: "Kolaborasi & Tim",
        targetRole: "all",
        summary:
          "Sistem motivasi kerja: saldo awal bulanan (0), aturan poin 15/30 hari, aturan streak (reset 2 hari), 40+ lencana gaul, dan penukaran saldo reward nyata.",
        quickActionUrl: "/gamification",
        quickActionLabel: "Buka Gamifikasi",
        subsections: [
          {
            id: "sub-11-1",
            title: "11.1 Saldo Awal Bulanan (0), Aturan Poin 15 & 30 Hari, dan Reset Streak 2 Hari",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
                  <div className="p-3.5 rounded-xl border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong className="block text-gray-900 dark:text-white mb-1">Ketentuan Saldo Bulanan & 15/30 Hari:</strong>
                    <ul className="list-disc pl-4 space-y-1 text-gray-500 dark:text-gray-400">
                      <li>Setiap awal bulan baru, saldo akumulasi check-in dimulai dari <strong>0</strong>.</li>
                      <li>Check-in 15 hari berhak atas <strong>50%</strong> poin bulanan.</li>
                      <li>Check-in 30 hari penuh berhak atas <strong>100%</strong> poin bulanan penuh.</li>
                      <li>Poin dari Lencana Prestasi (<em>Badges</em>) bersifat permanen dan ditambahkan di atas saldo check-in.</li>
                    </ul>
                  </div>
                  <div className="p-3.5 rounded-xl border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong className="block text-gray-900 dark:text-white mb-1">Aturan Streak (Reset 2 Hari):</strong>
                    <p className="text-gray-500 dark:text-gray-400 leading-relaxed">
                      Lakukan check-in setiap hari untuk menaikkan hitungan Streak (+1). Jika Anda absen selama <strong>2 hari berturut-turut</strong> (gap &ge; 2 hari), hitungan streak akan otomatis <strong>kembali ke hari ke-1</strong>.
                    </p>
                  </div>
                </div>
              </div>
            ),
          },
          {
            id: "sub-11-2",
            title: "11.2 Koleksi 40+ Master Badge Gaul & Reward Store (1 Poin = Rp 100)",
            targetRole: "all",
            content: (
              <div className="space-y-3">
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Sistem mengevaluasi otomatis pencapaian kerja Anda untuk membuka lencana dengan nama-nama gaul anak muda:
                  <em> Sat-Set 10 Task ⚡</em>, <em>Sepuh Produktif 100 🏆</em>, <em>Speedrun Kerja 🚀</em>, <em>Anti Lembur Club 🧘</em>, <em>Pawang JSON 🔮</em>, dll.
                </p>
                <p className="text-xs text-gray-600 dark:text-gray-300">
                  Tukarkan poin yang terkumpul di <strong>Reward Store</strong> (<code>/gamification/rewards</code>) untuk klaim voucher e-wallet, pulsa, atau merchandise kantor (kurs default: <strong>1 Poin = Rp 100</strong>).
                </p>
              </div>
            ),
          },
          {
            id: "sub-11-3",
            title: "11.3 Khusus Administrator: Nilai Tukar Dinamis, Plafon Anggaran & Hapus Katalog Hadiah",
            targetRole: "admin",
            content: (
              <div className="space-y-2 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Pada <strong>Konfigurasi &gt; Gamifikasi</strong> serta halaman <strong>Reward Store</strong> (<code>/gamification/rewards</code>), Administrator dapat mengatur rasio nilai tukar poin ke Rupiah secara dinamis, menetapkan plafon anggaran klaim bulanan, mengatur syarat 22 hari login bulanan pembuka poin badge, menyetujui/menolak klaim, serta <strong>menambah, menyunting, dan menghapus item katalog hadiah</strong> secara langsung.
                </p>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-12",
        chapterNumber: 12,
        title: "Modul Pengumuman Resmi (Announcements)",
        shortTitle: "Pengumuman",
        icon: <Bell className="h-4 w-4 text-rose-500" />,
        category: "Kolaborasi & Tim",
        targetRole: "all",
        summary:
          "Penyampaian maklumat resmi pimpinan tim, modal pop-up darurat, tanggal kedaluwarsa otomatis, dan pelacakan daftar pembaca (Read Receipts).",
        quickActionUrl: "/announcements",
        quickActionLabel: "Buka Pengumuman",
        subsections: [
          {
            id: "sub-12-1",
            title: "12.1 Pengumuman Mendesak, Modal Pop-Up Otomatis & Pelacakan Pembaca",
            targetRole: "all",
            content: (
              <div className="space-y-2 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Pengumuman bertipe <strong>&quot;Mendesak / Darurat&quot;</strong> akan secara otomatis membuka jendela modal pop-up di layar pengguna saat login. Pengguna wajib mengklik tombol <em>&quot;Saya Telah Membaca & Memahami&quot;</em>.
                </p>
                <p>
                  Pembuat pengumuman dan Administrator dapat melihat daftar nama siapa saja yang telah membaca pengumuman lengkap beserta waktu bacanya (*Read Receipts*).
                </p>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-13",
        chapterNumber: 13,
        title: "Modul Invoice, Master Item Tagihan & Pembayaran Kas Masuk",
        shortTitle: "Invoice & Pembayaran",
        icon: <FileSpreadsheet className="h-4 w-4 text-violet-500" />,
        category: "Finansial & Enterprise",
        targetRole: "all",
        summary:
          "Pengelolaan tagihan klien (/invoices), cetak dokumen PDF A4, Master Data Rincian Item Invoice (/invoices/items), serta pencatatan Pembayaran Tagihan & Kas Masuk (/invoices/payments).",
        quickActionUrl: "/invoices",
        quickActionLabel: "Buka Invoice",
        subsections: [
          {
            id: "sub-13-1",
            title: "13.1 Pembuatan Invoice, Registrasi Instan Client & Cetak PDF A4",
            targetRole: "all",
            content: (
              <div className="space-y-2.5 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Modul <strong>Invoice &amp; Penagihan</strong> (<code>/invoices</code>, mendukung akses URL langsung) memfasilitasi penerbitan tagihan jasa proyek dengan pembaruan status real-time (<em>Draft, Sent, Paid, Overdue, Cancelled</em>), registrasi cepat perusahaan client baru dari formulir tagihan, serta pratinjau cetak dokumen standar <strong>PDF A4</strong>.
                </p>
              </div>
            ),
          },
          {
            id: "sub-13-2",
            title: "13.2 Master Data Rincian Item Invoice (/invoices/items)",
            targetRole: "all",
            content: (
              <div className="space-y-2 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Katalog <strong>Master Rincian Item Invoice</strong> dapat dikelola dengan mudah melalui menu <code>/invoices/items</code> maupun tab <strong>Master Data</strong> di halaman Konfigurasi. Pengguna cukup memilih item jasa/produk tersimpan saat menyusun baris rincian invoice agar deskripsi, satuan, dan harga satuan terisi konsisten.
                </p>
              </div>
            ),
          },
          {
            id: "sub-13-3",
            title: "13.3 Modul Pembayaran Tagihan & Buku Besar Kas Masuk (/invoices/payments)",
            targetRole: "all",
            content: (
              <div className="space-y-2 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Halaman <code>/invoices/payments</code> menampilkan 4 kartu KPI finansial real-time (<em>Total Kas Masuk, Pembayaran Bulan Ini, Rata-rata Pembayaran, Total Transaksi</em>) dengan metode pembayaran terstandarisasi (<code>CASH</code>, <code>BANK TRANSFER</code>, <code>CREDIT</code>, <code>OTHERS</code>) serta ekspor laporan ke Excel, CSV, dan PDF.
                </p>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-14",
        chapterNumber: 14,
        title: "Modul Dokumen (DMS), Issue Ticketing & Pesan Internal",
        shortTitle: "DMS, Tiket & Pesan",
        icon: <FileText className="h-4 w-4 text-sky-500" />,
        category: "Finansial & Enterprise",
        targetRole: "all",
        summary:
          "Repositori dokumen perusahaan berkuota (/documents), pelacakan tiket isu proyek (/issues), serta komunikasi pesan langsung (/messages) dengan lampiran file.",
        quickActionUrl: "/documents",
        quickActionLabel: "Buka Dokumen",
        subsections: [
          {
            id: "sub-14-1",
            title: "14.1 Manajemen Dokumen Perusahaan (DMS) & Kuota Penyimpanan",
            targetRole: "all",
            content: (
              <div className="space-y-2 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Unggah dan kelola dokumen kontrak, BAST, SOP, atau lampiran proyek di <code>/documents</code>. Setiap unggahan dipantau terhadap batas ukuran berkas maksimal dan kuota penyimpanan perusahaan yang diatur Administrator di Konfigurasi.
                </p>
              </div>
            ),
          },
          {
            id: "sub-14-2",
            title: "14.2 Issue Ticketing (/issues) & Pesan Langsung (/messages)",
            targetRole: "all",
            content: (
              <div className="space-y-2 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Gunakan <code>/issues</code> untuk melaporkan bug atau tiket kendala terkait proyek lengkap dengan diskusi komentar berulir, serta gunakan <code>/messages</code> untuk percakapan langsung antar personel dilengkapi indikator badge pesan belum dibaca dan batas aman ukuran lampiran chat.
                </p>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-15",
        chapterNumber: 15,
        title: "Konfigurasi Sistem, Sinkronisasi Batch/CLI & Purge Parsial (Khusus Admin)",
        shortTitle: "Konfigurasi & Purge",
        icon: <Settings className="h-4 w-4 text-indigo-500" />,
        category: "Administrasi & Sistem",
        targetRole: "admin",
        summary:
          "Pusat kendali enterprise: pengaturan jam kerja & branding Lottie, Master Data, Sinkronisasi Auto-Batch/Auto-Split 100 MB, CLI Import Server Induk, serta Purge RESET-TOTAL dan RESET-PARTIAL-<COMPANY ALIAS>.",
        quickActionUrl: "/configuration",
        quickActionLabel: "Buka Konfigurasi",
        subsections: [
          {
            id: "sub-15-1",
            title: "15.1 Konfigurasi Multi-Tab, Master Data & Sticky Floating Save Bar",
            targetRole: "admin",
            content: (
              <div className="space-y-3 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Halaman <code>/configuration</code> menyediakan tab terintegrasi dengan satu tombol simpan melayang (<em>Single-Action Floating Save Bar</em>):
                </p>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                  <div className="p-3 rounded-lg border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong>Umum, Jam Kerja &amp; Branding Login:</strong> Pengaturan checkbox <em>&quot;Sesuaikan dengan waktu kerja&quot;</em>, batas lampiran chat, serta unggah ilustrasi halaman login (Lottie <code>.json</code> atau gambar).
                  </div>
                  <div className="p-3 rounded-lg border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong>Master Data Terpadu:</strong> Kelola Perusahaan, Prioritas, Status, Milestone SDLC, Kategori, Template Timesheet, <strong>Master Hari Libur</strong>, Klien, serta <strong>Master Rincian Item Invoice</strong>.
                  </div>
                  <div className="p-3 rounded-lg border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong>Matriks Modul &amp; Kuota Storage:</strong> Aktifkan/nonaktifkan modul DMS, Ticketing, dan Invoicing serta batas kuota penyimpanan per perusahaan.
                  </div>
                  <div className="p-3 rounded-lg border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                    <strong>Keamanan, SMTP &amp; Audit Trail:</strong> Kebijakan lockout login, konfigurasi SMTP email, serta pemantauan aktivitas lengkap melalui menu khusus <code>/audit-trail</code>.
                  </div>
                </div>
              </div>
            ),
          },
          {
            id: "sub-15-2",
            title: "15.2 Sinkronisasi: Perbandingan Pre-Sync, Background ZIP, Auto-Split 100 MB & Auto-Batch",
            targetRole: "admin",
            content: (
              <div className="space-y-2.5 text-xs text-gray-600 dark:text-gray-300">
                <ul className="list-disc pl-5 space-y-1.5">
                  <li><strong>Perbandingan Jumlah Data Pre-Sync:</strong> Sebelum Push/Pull, sistem menampilkan perbandingan jumlah rekod Lokal vs Host Induk (termasuk <em>Invoice, Item Invoice, Pembayaran Invoice,</em> dan <em>Master Item Invoice</em>) untuk mencegah data tertimpa tanpa sengaja.</li>
                  <li><strong>Background ZIP Import &amp; Floating Progress Toast:</strong> Unggah dan restore paket <code>.zip</code> berjalan di latar belakang sehingga pengguna tetap bisa bekerja multi-tasking; pantau toast progres di bagian bawah layar dan <strong>hindari reload paksa</strong> selama proses berjalan.</li>
                  <li><strong>Auto-Split Unduhan &gt; 200 MB:</strong> Paket ekspor <code>.ZIP</code> / <code>.SQL</code> di atas 200 MB otomatis dipecah menjadi beberapa bagian (<em>part</em>) berukuran <strong>100 MB</strong>.</li>
                  <li><strong>Auto-Batching Anti-Overflow JSON:</strong> Payload sinkronisasi raksasa (&gt; 289 MB) otomatis dipartisi per kategori domain data &amp; jendela waktu bulanan (<code>yyyy-MM</code>) beserta streaming chunk berkas <code>20 MB</code>.</li>
                </ul>
              </div>
            ),
          },
          {
            id: "sub-15-3",
            title: "15.3 Impor Data via CLI Server (File Lokal & Langsung dari Server Induk)",
            targetRole: "admin",
            content: (
              <div className="space-y-2.5 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Untuk paket data sangat besar di server produksi/Docker tanpa batas timeout browser, jalankan <code>import-cli.ps1</code> (Windows) atau <code>import-cli.sh</code> (Linux/Docker):
                </p>
                <ul className="list-disc pl-5 space-y-1">
                  <li><strong>Mode Server Induk (Remote Host):</strong> Masukkan 5 parameter otorisasi: <strong>1. Token</strong>, <strong>2. Password Admin</strong> (diverifikasi terhadap akun Admin aktif), <strong>3. Host Server Induk</strong>, <strong>4. SSL Enable (<code>true</code>/<code>false</code>)</strong>, dan <strong>5. Pengosongan Data (<code>true</code>/<code>false</code>)</strong>.</li>
                  <li><strong>Mode File Lokal:</strong> Impor langsung berkas <code>.zip</code> atau <code>.sql</code> yang tersimpan di server.</li>
                </ul>
              </div>
            ),
          },
          {
            id: "sub-15-4",
            title: "15.4 Pembersihan Data (Purge): RESET-TOTAL vs RESET-PARTIAL-<COMPANY ALIAS> & VACUUM",
            targetRole: "admin",
            content: (
              <div className="space-y-3 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Pada tab <strong>Pemeliharaan Data</strong> di <code>/configuration</code>, tersedia 3 mode pembersihan data operasional ditambah optimasi <strong>VACUUM</strong> PostgreSQL/SQLite:
                </p>
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                  <div className="rounded-xl border border-rose-200 bg-rose-50/60 p-3.5 dark:border-rose-900/40 dark:bg-rose-950/20">
                    <strong className="block text-rose-900 dark:text-rose-300 font-mono">RESET-TOTAL</strong>
                    <p className="mt-1 text-rose-800 dark:text-rose-300/90 leading-relaxed">
                      Menghapus seluruh data operasional di semua perusahaan sekaligus. Akun Administrator, Master Data, dan Pengumuman tetap aman dipertahankan.
                    </p>
                  </div>
                  <div className="rounded-xl border border-indigo-200 bg-indigo-50/60 p-3.5 dark:border-indigo-900/40 dark:bg-indigo-950/20">
                    <strong className="block text-indigo-900 dark:text-indigo-300 font-mono">RESET-PARTIAL-&lt;COMPANY ALIAS&gt;</strong>
                    <p className="mt-1 text-indigo-800 dark:text-indigo-300/90 leading-relaxed">
                      <strong>Hanya menampilkan perusahaan yang memiliki task.</strong> Menghapus tugas &amp; data operasional terpilih milik satu perusahaan saja (contoh: <code>RESET-PARTIAL-ELISTEC</code>), sehingga seluruh data perusahaan lain yang sedang di-<em>maintain</em> tetap 100% utuh tanpa perlu eksport/import ulang.
                    </p>
                  </div>
                </div>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-16",
        chapterNumber: 16,
        title: "Panduan Khusus Non-Admin, Tim Pelaksana & User Client",
        shortTitle: "Khusus Non-Admin",
        icon: <User className="h-4 w-4 text-emerald-500" />,
        category: "Kolaborasi & Tim",
        targetRole: "user",
        summary:
          "SOP harian terbaik untuk Staff, Developer, System Analyst, Technical Writer, QA, serta panduan pemantauan proyek bagi User Perusahaan Client.",
        quickActionUrl: "/dashboard",
        quickActionLabel: "Mulai Bekerja",
        subsections: [
          {
            id: "sub-16-1",
            title: "16.1 Alur Kerja Harian Ideal Tim Pelaksana (5 Langkah Sat-Set)",
            targetRole: "user",
            content: (
              <div className="space-y-3">
                <ol className="list-decimal pl-5 space-y-2 text-xs text-gray-600 dark:text-gray-300">
                  <li><strong>Langkah 1 (Pagi): Presensi &amp; Check-In</strong> — Buka Dashboard, klik <em>&quot;Check-In Sekarang (+10 Poin)&quot;</em> untuk menjaga streak, lalu cek/sesuaikan jadwal presensi (default 08:00–17:00) di <code>/attendance</code>.</li>
                  <li><strong>Langkah 2: Tinjau Tugas &amp; Kalender</strong> — Cek prioritas di Kanban Board atau Kalender Jadwal, serta atur preferensi notifikasi pribadi di <code>/profile/notification</code>.</li>
                  <li><strong>Langkah 3: Jalankan Multi-Timer atau Input Durasi</strong> — Klik <em>Start Timer</em> atau masukkan durasi pekerjaan pada tugas.</li>
                  <li><strong>Langkah 4: Dokumentasikan Kendala, Solusi &amp; Snippet Teknis</strong> — Isi kolom Kendala &amp; Solusi pada tugas, dan simpan hasil SQL/JSON Beautifier langsung sebagai Catatan Kerja.</li>
                  <li><strong>Langkah 5 (Sore): Simpan &amp; Check-Out</strong> — Hentikan timer aktif, tinjau rekap jam kerja hari ini, lalu lakukan check-out presensi.</li>
                </ol>
              </div>
            ),
          },
          {
            id: "sub-16-2",
            title: "16.2 Panduan Akses Proyek Bersama untuk User Perusahaan Client",
            targetRole: "user",
            content: (
              <div className="space-y-2 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Apabila perusahaan Anda ditautkan sebagai <strong>Client</strong> pada suatu proyek dan akun Anda telah berstatus disetujui (<em>Dapat Login</em>), cukup login dan buka menu <strong>Proyek</strong> (<code>/projects</code>). Proyek yang dibagikan akan otomatis muncul lengkap dengan ringkasan progres, milestone, dan daftar tugas dalam mode baca (<em>read-only</em>).
                </p>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-17",
        chapterNumber: 17,
        title: "Panduan Khusus Administrator & Project Manager",
        shortTitle: "Khusus Admin & PM",
        icon: <ShieldCheck className="h-4 w-4 text-rose-500" />,
        category: "Administrasi & Sistem",
        targetRole: "admin",
        summary:
          "SOP tata kelola organisasi, persetujuan akun, sharing proyek client, strategi sinkronisasi aman, serta penggunaan RESET-PARTIAL-<COMPANY ALIAS>.",
        quickActionUrl: "/configuration",
        quickActionLabel: "Kelola Sistem",
        subsections: [
          {
            id: "sub-17-1",
            title: "17.1 SOP Persetujuan Registrasi Akun Baru & Sharing Proyek Client",
            targetRole: "admin",
            content: (
              <div className="space-y-2 text-xs text-gray-600 dark:text-gray-300">
                <ol className="list-decimal pl-5 space-y-1.5">
                  <li>Buka menu <strong>Anggota Tim</strong> (<code>/members</code>), tinjau akun berstatus <em>Pending Approval</em>, verifikasi afiliasi perusahaan, lalu setujui akun agar berstatus <strong>Dapat Login</strong>.</li>
                  <li>Untuk membuka akses pantau proyek bagi klien, buka <code>/projects/[id]</code> &rarr; kartu <strong>Kolaborasi &amp; Sharing Client</strong>, pilih perusahaan client beserta user tujuan notifikasi, lalu simpan.</li>
                </ol>
              </div>
            ),
          },
          {
            id: "sub-17-2",
            title: "17.2 Kapan Menggunakan RESET-PARTIAL-<COMPANY ALIAS> vs RESET-TOTAL?",
            targetRole: "admin",
            content: (
              <div className="space-y-2 text-xs text-gray-600 dark:text-gray-300">
                <ul className="list-disc pl-5 space-y-1.5">
                  <li>Gunakan <strong><code>RESET-PARTIAL-&lt;COMPANY ALIAS&gt;</code></strong> ketika Anda ingin membersihkan atau mengulang data tugas/operasional milik <strong>satu perusahaan tertentu yang memiliki task</strong> tanpa mengganggu data perusahaan lain yang sudah rapi di-<em>maintain</em> (tidak perlu eksport/import ulang).</li>
                  <li>Gunakan <strong><code>RESET-TOTAL</code></strong> hanya ketika Anda ingin mengosongkan seluruh data operasional lintas perusahaan pada instance baru/staging, diikuti tombol <strong>VACUUM</strong> untuk mereklamasi ruang penyimpanan database.</li>
                </ul>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-18",
        chapterNumber: 18,
        title: "Pusat Tanya Jawab & Bantuan Teknis (FAQ v4.8)",
        shortTitle: "FAQ & Bantuan",
        icon: <HelpCircle className="h-4 w-4 text-amber-500" />,
        category: "Dasar & Navigasi",
        targetRole: "all",
        summary:
          "Pertanyaan umum seputar RESET-PARTIAL-<COMPANY ALIAS>, CLI Import Server Induk, sinkronisasi batch besar, ekspor Excel lengkap, dan kolaborasi proyek client.",
        subsections: [
          {
            id: "sub-18-1",
            title: "18.1 Pertanyaan Sering Diajukan (Frequently Asked Questions)",
            targetRole: "all",
            content: (
              <div className="space-y-3 text-xs">
                <div className="p-3.5 rounded-xl border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                  <strong className="block text-gray-900 dark:text-white mb-0.5">
                    Q: Bagaimana cara menghapus data tugas satu perusahaan saja tanpa menghapus perusahaan lain yang sedang di-maintain?
                  </strong>
                  <p className="text-gray-500 dark:text-gray-400">
                    A: Buka <strong>Konfigurasi &gt; Pemeliharaan Data</strong>, pilih perusahaan pada kartu <strong>Opsi 2: Reset Parsial per Perusahaan</strong> (hanya perusahaan yang memiliki task yang ditampilkan), sesuaikan cakupan data, lalu ketik kode konfirmasi <code>RESET-PARTIAL-&lt;COMPANY ALIAS&gt;</code> (misalnya <code>RESET-PARTIAL-ELISTEC</code>). Seluruh perusahaan lain tetap 100% utuh tanpa perlu eksport/import ulang.
                  </p>
                </div>
                <div className="p-3.5 rounded-xl border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                  <strong className="block text-gray-900 dark:text-white mb-0.5">
                    Q: Bagaimana jika sinkronisasi atau impor data berukuran sangat besar (&gt; 200 MB)?
                  </strong>
                  <p className="text-gray-500 dark:text-gray-400">
                    A: Sistem menangani ukuran besar secara otomatis: (1) hasil ekspor ZIP/SQL &gt; 200 MB dipecah otomatis menjadi file per <strong>100 MB</strong>; (2) pengiriman sinkronisasi online otomatis dipartisi per <strong>batch kategori data &amp; bulan (<code>yyyy-MM</code>)</strong> agar tidak terkena batas ukuran JSON; dan (3) Admin juga dapat menjalankan <strong>CLI Import</strong> dari terminal (lokal maupun langsung dari server induk dengan Token, Password Admin, URL Host, SSL, dan opsi pengosongan data).
                  </p>
                </div>
                <div className="p-3.5 rounded-xl border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                  <strong className="block text-gray-900 dark:text-white mb-0.5">
                    Q: Apakah hasil ekspor Excel tugas sudah mencakup tanggal mulai, jenis task, modul, tanggal selesai, kendala, dan solusi?
                  </strong>
                  <p className="text-gray-500 dark:text-gray-400">
                    A: Ya. Baik pada ekspor format Standar (<code>Task Tracker v2.xlsx</code>), format <code>ARMS</code>, maupun pada menu Laporan (<code>/reports</code>), keenam kolom (<code>start_date</code>, <code>jenis_task</code>, <code>module_name</code>, <code>complete_date</code>, <code>kendala</code>, dan <code>solusi</code>) terisi lengkap dan terjaga saat diimpor ulang.
                  </p>
                </div>
                <div className="p-3.5 rounded-xl border border-gray-200 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
                  <strong className="block text-gray-900 dark:text-white mb-0.5">
                    Q: Mengapa sebuah perusahaan tidak muncul pada pilihan Reset Parsial per Perusahaan?
                  </strong>
                  <p className="text-gray-500 dark:text-gray-400">
                    A: Sesuai kebijakan keamanan pemeliharaan data, hanya perusahaan yang <strong>memiliki minimal 1 data tugas (task)</strong> aktif yang muncul dan diizinkan untuk menjalankan <code>RESET-PARTIAL-&lt;COMPANY ALIAS&gt;</code>.
                  </p>
                </div>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-19",
        chapterNumber: 19,
        title: "Gantt Chart, Ketergantungan Tugas & Kapasitas Beban Kerja Tim",
        shortTitle: "Gantt & Workload",
        icon: <GitBranch className="h-4 w-4 text-violet-500" />,
        category: "Operasional Tugas",
        targetRole: "all",
        summary:
          "Timeline Gantt, relasi ketergantungan tugas anti-melingkar, perencana kapasitas tim 40 jam/minggu, alokasi tugas 1-klik, serta ekspor/impor Excel.",
        quickActionUrl: "/workload-planner",
        quickActionLabel: "Buka Gantt & Beban Kerja",
        subsections: [
          {
            id: "sub-19-1",
            title: "19.1 Gantt Chart & Ketergantungan Tugas (Task Dependency)",
            targetRole: "all",
            content: (
              <div className="space-y-2.5 text-xs text-gray-600 dark:text-gray-300">
                <p>
                  Buka menu <strong>Gantt &amp; Beban Kerja</strong> (<code>/workload-planner</code>) untuk melihat bar jadwal seluruh tugas. Saring berdasarkan proyek, PIC, status, atau kata kunci.
                </p>
                <ul className="list-disc pl-5 space-y-1.5">
                  <li><strong>Tambah Ketergantungan:</strong> pilih tugas pendahulu &amp; penerus, tipe (<code>FinishToStart</code>, <code>StartToStart</code>, <code>FinishToFinish</code>, <code>Blocker</code>), <em>lag</em> hari, dan catatan.</li>
                  <li><strong>Proteksi:</strong> relasi ke diri sendiri, relasi ganda, dan relasi melingkar (langsung maupun bertingkat) otomatis ditolak.</li>
                  <li><strong>Penanda:</strong> <em>Blocked</em> bila tugas pendahulu belum selesai; <em>Konflik Jadwal</em> bila jadwal penerus bertabrakan dengan pendahulunya.</li>
                </ul>
              </div>
            ),
          },
          {
            id: "sub-19-2",
            title: "19.2 Perencana Kapasitas Beban Kerja Tim & Ekspor/Impor Excel",
            targetRole: "all",
            content: (
              <div className="space-y-2.5 text-xs text-gray-600 dark:text-gray-300">
                <ul className="list-disc pl-5 space-y-1.5">
                  <li>Kapasitas standar <strong>40 jam/minggu</strong>; status <strong>Available</strong> (&lt; 70%), <strong>Optimal</strong> (70–100%), <strong>Overloaded</strong> (&gt; 100%).</li>
                  <li>Saring anggota berdasarkan <strong>skill</strong>, pindah minggu dengan tombol navigasi, dan alokasikan <em>tugas belum ditugaskan</em> dalam satu klik.</li>
                  <li>Tombol <strong>Ekspor Excel</strong>, <strong>Template</strong>, dan <strong>Impor Excel</strong> tersedia di header halaman (impor ketergantungan tugas).</li>
                  <li>Modul diaktifkan Administrator pada <strong>Konfigurasi &rarr; Matriks Modul Perusahaan</strong>.</li>
                </ul>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-20",
        chapterNumber: 20,
        title: "UAT & BAST Digital (Sign-Off Deliverable Klien)",
        shortTitle: "UAT & BAST Digital",
        icon: <FileCheck2 className="h-4 w-4 text-emerald-500" />,
        category: "Finansial & Enterprise",
        targetRole: "all",
        summary:
          "Dokumen serah terima UAT/BAST dengan checklist, persetujuan perusahaan klien, alur revisi, segel digital SHA-256, dan sertifikat cetak.",
        quickActionUrl: "/sign-offs",
        quickActionLabel: "Buka UAT & BAST",
        subsections: [
          {
            id: "sub-20-1",
            title: "20.1 Membuat, Mengajukan & Memutuskan Dokumen Sign-Off",
            targetRole: "all",
            content: (
              <div className="space-y-2.5 text-xs text-gray-600 dark:text-gray-300">
                <ol className="list-decimal pl-5 space-y-1.5">
                  <li><strong>Buat Dokumen</strong> di <code>/sign-offs</code>: judul, tipe, proyek, perusahaan klien, milestone, PIC klien, dan checklist deliverable. Nomor <code>BAST-YYYYMM-XXXX</code> / <code>UAT-YYYYMM-XXXX</code> dibuat otomatis.</li>
                  <li><strong>Ajukan</strong> ke klien (dari status Draft atau Revisi Diminta).</li>
                  <li>Perwakilan perusahaan klien memilih <strong>Setujui</strong>, <strong>Minta Revisi</strong>, atau <strong>Tolak</strong>; revisi dan penolakan wajib disertai catatan.</li>
                  <li>Setelah direvisi, ajukan ulang; hitungan revisi bertambah otomatis.</li>
                </ol>
              </div>
            ),
          },
          {
            id: "sub-20-2",
            title: "20.2 Segel Digital SHA-256, Sertifikat BAST & Ekspor/Impor Excel",
            targetRole: "all",
            content: (
              <div className="space-y-2.5 text-xs text-gray-600 dark:text-gray-300">
                <ul className="list-disc pl-5 space-y-1.5">
                  <li>Dokumen yang disetujui <strong>terkunci</strong> dan disegel hash <strong>SHA-256</strong>; buka <em>Sertifikat BAST</em> untuk pratinjau &amp; cetak.</li>
                  <li>Riwayat persetujuan tampil sebagai timeline (dibuat, diajukan, revisi, disetujui/ditolak).</li>
                  <li><strong>Ekspor Excel</strong>, <strong>Template</strong>, dan <strong>Impor Excel</strong> (impor membuat dokumen berstatus Draft).</li>
                  <li>Seluruh aktivitas tercatat di <strong>Audit Trail</strong> pada modul <em>UAT &amp; BAST Digital</em>.</li>
                </ul>
              </div>
            ),
          },
        ],
      },
      {
        id: "bab-21",
        chapterNumber: 21,
        title: "Ringkasan Pembaruan v4.9 (Timesheet, Invoice, Dokumen & Profil)",
        shortTitle: "Pembaruan v4.9",
        icon: <Sparkles className="h-4 w-4 text-amber-500" />,
        category: "Dasar & Navigasi",
        targetRole: "all",
        summary:
          "Tanggal mulai tugas otomatis, generate 8 jam timesheet, akses invoice PM+, selisih pembayaran, aturan repositori dokumen, profil lengkap & profil publik.",
        quickActionUrl: "/profile",
        quickActionLabel: "Buka Profil",
        subsections: [
          {
            id: "sub-21-1",
            title: "21.1 Tugas, Timesheet Otomatis 8 Jam & Invoice",
            targetRole: "all",
            content: (
              <div className="space-y-2.5 text-xs text-gray-600 dark:text-gray-300">
                <ul className="list-disc pl-5 space-y-1.5">
                  <li><strong>Tanggal mulai tugas</strong> otomatis terisi tanggal pembuatan bila tidak diisi.</li>
                  <li><strong>Generate 8 jam:</strong> satu tugas dengan tanggal akhir hari itu = 8 jam penuh; dua tugas atau lebih dengan tanggal akhir sama dibagi hingga 8 jam; tugas beririsan dibagi bersama tugas hari itu hingga 8 jam.</li>
                  <li><strong>Invoice, Item &amp; Pembayaran</strong> hanya untuk Project Manager ke atas.</li>
                  <li><strong>Pembayaran kurang bayar</strong> tetap tersimpan; selisih tampil pada kartu <em>Selisih</em> di halaman Invoice.</li>
                </ul>
              </div>
            ),
          },
          {
            id: "sub-21-2",
            title: "21.2 Repositori Dokumen, Pesan Lintas Perusahaan & Profil",
            targetRole: "all",
            content: (
              <div className="space-y-2.5 text-xs text-gray-600 dark:text-gray-300">
                <ul className="list-disc pl-5 space-y-1.5">
                  <li><strong>Dokumen:</strong> ZIP diizinkan dalam batas ukuran perusahaan; MS Office tanpa pratinjau (tombol unduh); Markdown dipratinjau terformat; pengunggah dapat mengedit, PM hingga Admin dapat mengedit &amp; menghapus.</li>
                  <li><strong>Pesan &amp; profil:</strong> user perusahaan pembuat dan client dapat berkirim pesan dan melihat profil; proyek dapat dibagikan ke client.</li>
                  <li><strong>Profil:</strong> jenis kelamin, agama, hobi; timeline karir; maksimal 10 skill ber-progress bar; cover lebih besar; profil publik <code>/profile/[id]</code> berisi ringkasan tugas, <em>last login</em>, proyek, dan chart.</li>
                </ul>
              </div>
            ),
          },
        ],
      },
    ],
    []
  );

  // Filter bab berdasarkan role & pencarian
  const filteredChapters = useMemo(() => {
    return chaptersData
      .filter((chap) => {
        if (roleFilter === "user" && chap.targetRole === "admin") return false;
        if (roleFilter === "admin" && chap.targetRole === "user") return false;
        return true;
      })
      .filter((chap) => {
        if (!searchQuery.trim()) return true;
        const q = searchQuery.toLowerCase();
        const matchTitle = chap.title.toLowerCase().includes(q);
        const matchSummary = chap.summary.toLowerCase().includes(q);
        const matchSub = chap.subsections.some((s) => s.title.toLowerCase().includes(q));
        return matchTitle || matchSummary || matchSub;
      });
  }, [chaptersData, roleFilter, searchQuery]);

  // Current active chapter object for single chapter mode
  const currentChapter = useMemo(() => {
    return chaptersData.find((c) => c.id === activeChapterId) || chaptersData[0];
  }, [chaptersData, activeChapterId]);

  const currentIndex = useMemo(() => {
    return filteredChapters.findIndex((c) => c.id === currentChapter?.id);
  }, [filteredChapters, currentChapter]);

  const prevChapter = currentIndex > 0 ? filteredChapters[currentIndex - 1] : null;
  const nextChapter = currentIndex < filteredChapters.length - 1 ? filteredChapters[currentIndex + 1] : null;

  if (isMobile) {
    return (
      <div className="flex min-h-[60vh] flex-col items-center justify-center p-6 text-center">
        <div className="rounded-2xl border border-gray-200 bg-white p-8 shadow-sm dark:border-gray-800 dark:bg-gray-900 max-w-md">
          <BookOpen className="mx-auto h-12 w-12 text-indigo-500 mb-4" />
          <h2 className="text-lg font-bold text-gray-900 dark:text-white">
            Panduan Pengguna Khusus Desktop
          </h2>
          <p className="mt-2 text-sm text-gray-500 dark:text-gray-400">
            Halaman Panduan Pengguna dan dokumentasi sistem dinonaktifkan pada perangkat seluler. Silakan buka aplikasi melalui komputer atau laptop Anda.
          </p>
          <button
            onClick={() => router.replace("/dashboard")}
            className="mt-6 w-full rounded-xl bg-indigo-600 px-4 py-2 text-sm font-semibold text-white hover:bg-indigo-700 transition-colors"
          >
            Kembali ke Dashboard
          </button>
        </div>
      </div>
    );
  }

  return (
    <div className="w-full min-h-screen bg-gray-50/50 dark:bg-gray-950/40 text-gray-900 dark:text-gray-100 pb-20">
      {/* Top Reading Progress Bar */}
      <div className="sticky top-0 z-40 h-1 w-full bg-gray-200 dark:bg-gray-800">
        <div
          className="h-full bg-linear-to-r from-indigo-500 via-purple-500 to-pink-500 transition-all duration-150"
          style={{ width: `${readingProgress}%` }}
        />
      </div>

      {/* Hero Header Section */}
      <div className="relative border-b border-gray-200 bg-white dark:border-gray-800 dark:bg-gray-900 py-8 px-4 sm:px-8">
        <div className="mx-auto max-w-7xl flex flex-col md:flex-row md:items-center justify-between gap-6">
          <div className="space-y-2">
            <div className="inline-flex items-center gap-2 px-3 py-1 rounded-full text-xs font-semibold bg-indigo-50 text-indigo-700 dark:bg-indigo-950/60 dark:text-indigo-300 border border-indigo-200/60 dark:border-indigo-800/50">
              <BookOpen className="h-3.5 w-3.5" />
              Pusat Panduan &amp; Dokumentasi Resmi Aplikasi (v4.9)
            </div>
            <h1 className="text-2xl sm:text-3xl font-black tracking-tight text-gray-900 dark:text-white">
              Buku Panduan Pengguna (User Guide)
            </h1>
            <p className="text-xs sm:text-sm text-gray-500 dark:text-gray-400 max-w-2xl leading-relaxed">
              Panduan interaktif lengkap 21 Bab mencakup operasional tugas, Gantt &amp; Workload Planner, UAT &amp; BAST Digital, kolaborasi proyek client, invoice &amp; kas masuk, DMS/ticketing, sinkronisasi auto-batch &amp; CLI, serta pembersihan data parsial TrackerKerja Modern v4.9.
            </p>
          </div>

          {/* Quick Stats / Filter Indicator */}
          <div className="flex flex-wrap items-center gap-3">
            <div className="flex rounded-xl bg-gray-100 p-1 dark:bg-gray-800 border border-gray-200 dark:border-gray-700">
              <button
                onClick={() => setRoleFilter("all")}
                className={cn(
                  "px-3 py-1.5 rounded-lg text-xs font-bold transition-all",
                  roleFilter === "all"
                    ? "bg-white text-gray-900 shadow-sm dark:bg-gray-900 dark:text-white"
                    : "text-gray-500 hover:text-gray-900 dark:hover:text-white"
                )}
              >
                Semua Panduan
              </button>
              <button
                onClick={() => setRoleFilter("user")}
                className={cn(
                  "px-3 py-1.5 rounded-lg text-xs font-bold transition-all flex items-center gap-1",
                  roleFilter === "user"
                    ? "bg-white text-emerald-600 shadow-sm dark:bg-gray-900 dark:text-emerald-400"
                    : "text-gray-500 hover:text-gray-900 dark:hover:text-white"
                )}
              >
                <User className="h-3.5 w-3.5" />
                Khusus Tim / Non-Admin
              </button>
              <button
                onClick={() => setRoleFilter("admin")}
                className={cn(
                  "px-3 py-1.5 rounded-lg text-xs font-bold transition-all flex items-center gap-1",
                  roleFilter === "admin"
                    ? "bg-white text-indigo-600 shadow-sm dark:bg-gray-900 dark:text-indigo-400"
                    : "text-gray-500 hover:text-gray-900 dark:hover:text-white"
                )}
              >
                <ShieldCheck className="h-3.5 w-3.5" />
                Khusus Administrator
              </button>
            </div>

            {/* Mode Switcher */}
            <div className="flex rounded-xl bg-gray-100 p-1 dark:bg-gray-800 border border-gray-200 dark:border-gray-700">
              <button
                onClick={() => setReadingMode("continuous")}
                title="Baca Pelan-Pelan seperti Dokumen Utuh"
                className={cn(
                  "px-3 py-1.5 rounded-lg text-xs font-medium transition-all flex items-center gap-1.5",
                  readingMode === "continuous"
                    ? "bg-white text-indigo-600 shadow-sm dark:bg-gray-900 dark:text-indigo-400 font-bold"
                    : "text-gray-500 hover:text-gray-900 dark:hover:text-white"
                )}
              >
                <FileText className="h-3.5 w-3.5" />
                Mode Dokumen
              </button>
              <button
                onClick={() => setReadingMode("chapter")}
                title="Pilih Bab Langsung Satu Per Satu"
                className={cn(
                  "px-3 py-1.5 rounded-lg text-xs font-medium transition-all flex items-center gap-1.5",
                  readingMode === "chapter"
                    ? "bg-white text-indigo-600 shadow-sm dark:bg-gray-900 dark:text-indigo-400 font-bold"
                    : "text-gray-500 hover:text-gray-900 dark:hover:text-white"
                )}
              >
                <Sliders className="h-3.5 w-3.5" />
                Mode Per Bab
              </button>
            </div>
          </div>
        </div>
      </div>

      {/* Main Layout: Sidebar Navigation + Content Body */}
      <div className="mx-auto max-w-7xl px-4 sm:px-8 mt-6">
        <div className="grid grid-cols-1 lg:grid-cols-12 gap-8 items-start">
          {/* Left Sticky Sidebar: Navigation & Table of Contents */}
          <aside className="lg:col-span-4 xl:col-span-3 sticky top-6 z-20 space-y-4">
            <div className="rounded-2xl border border-gray-200 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900">
              {/* Search Box */}
              <div className="relative mb-4">
                <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-gray-400" />
                <input
                  type="text"
                  placeholder="Cari topik panduan..."
                  value={searchQuery}
                  onChange={(e) => setSearchQuery(e.target.value)}
                  className="w-full pl-9 pr-4 py-2 text-xs rounded-xl border border-gray-200 bg-gray-50 dark:border-gray-700 dark:bg-gray-800 dark:text-white focus:outline-hidden focus:ring-2 focus:ring-indigo-500"
                />
              </div>

              {/* Navigation Header */}
              <div className="flex items-center justify-between px-1 mb-2">
                <span className="text-[11px] font-black uppercase tracking-wider text-gray-400 dark:text-gray-500">
                  Daftar Isi Panduan ({filteredChapters.length} Bab)
                </span>
                <span className="text-[10px] font-semibold text-indigo-600 dark:text-indigo-400">
                  {roleFilter === "all" ? "Semua Peran" : roleFilter === "admin" ? "Admin Only" : "Non-Admin"}
                </span>
              </div>

              {/* Chapters List */}
              <div className="max-h-[calc(100vh-280px)] overflow-y-auto space-y-1 pr-1 scrollbar-thin">
                {filteredChapters.map((chap) => {
                  const isActive = activeChapterId === chap.id;
                  return (
                    <div key={chap.id} className="space-y-0.5">
                      <button
                        onClick={() => {
                          setActiveChapterId(chap.id);
                          if (readingMode === "continuous") {
                            scrollToSection(chap.id);
                          }
                        }}
                        className={cn(
                          "w-full flex items-center justify-between px-3 py-2.5 rounded-xl text-left text-xs font-semibold transition-all group",
                          isActive
                            ? "bg-indigo-600 text-white shadow-sm shadow-indigo-500/20"
                            : "text-gray-700 hover:bg-gray-100 dark:text-gray-300 dark:hover:bg-gray-800/60"
                        )}
                      >
                        <div className="flex items-center gap-2.5 min-w-0">
                          <span
                            className={cn(
                              "flex h-6 w-6 shrink-0 items-center justify-center rounded-lg text-[10px] font-bold",
                              isActive
                                ? "bg-white/20 text-white"
                                : "bg-gray-100 text-gray-600 dark:bg-gray-800 dark:text-gray-400"
                            )}
                          >
                            {chap.chapterNumber}
                          </span>
                          <span className="truncate">{chap.shortTitle}</span>
                        </div>

                        {chap.targetRole === "admin" && (
                          <span
                            className={cn(
                              "text-[9px] px-1.5 py-0.5 rounded font-bold uppercase shrink-0",
                              isActive
                                ? "bg-white/25 text-white"
                                : "bg-purple-100 text-purple-700 dark:bg-purple-950 dark:text-purple-300"
                            )}
                          >
                            Admin
                          </span>
                        )}
                      </button>

                      {/* Sub-sections dropdown preview if active */}
                      {isActive && readingMode === "chapter" && (
                        <div className="pl-8 pr-2 py-1 space-y-1">
                          {chap.subsections.map((sub) => (
                            <button
                              key={sub.id}
                              onClick={() => scrollToSection(sub.id)}
                              className="w-full text-left text-[11px] py-1 px-2 rounded hover:bg-gray-100 dark:hover:bg-gray-800 text-gray-500 hover:text-gray-900 dark:text-gray-400 dark:hover:text-white truncate block transition-colors"
                            >
                              {sub.title}
                            </button>
                          ))}
                        </div>
                      )}
                    </div>
                  );
                })}

                {filteredChapters.length === 0 && (
                  <div className="p-4 text-center text-xs text-gray-400">
                    Tidak ditemukan topik panduan dengan kata kunci tersebut.
                  </div>
                )}
              </div>
            </div>

            {/* Quick Links Card */}
            <div className="rounded-2xl border border-gray-200 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900 space-y-3">
              <h4 className="text-xs font-bold text-gray-900 dark:text-white flex items-center gap-2">
                <Lightbulb className="h-4 w-4 text-amber-500" />
                Pintasan Langsung Aplikasi
              </h4>
              <div className="grid grid-cols-2 gap-2 text-xs">
                <Link
                  href="/tasks"
                  className="p-2 rounded-lg border border-gray-100 dark:border-gray-800 hover:bg-gray-50 dark:hover:bg-gray-800 text-center font-medium text-gray-700 dark:text-gray-300"
                >
                  Modul Tugas
                </Link>
                <Link
                  href="/projects"
                  className="p-2 rounded-lg border border-gray-100 dark:border-gray-800 hover:bg-gray-50 dark:hover:bg-gray-800 text-center font-medium text-gray-700 dark:text-gray-300"
                >
                  Proyek &amp; Sharing
                </Link>
                <Link
                  href="/timesheets"
                  className="p-2 rounded-lg border border-gray-100 dark:border-gray-800 hover:bg-gray-50 dark:hover:bg-gray-800 text-center font-medium text-gray-700 dark:text-gray-300"
                >
                  Timesheet
                </Link>
                <Link
                  href="/invoices"
                  className="p-2 rounded-lg border border-gray-100 dark:border-gray-800 hover:bg-gray-50 dark:hover:bg-gray-800 text-center font-medium text-gray-700 dark:text-gray-300"
                >
                  Invoice &amp; Bayar
                </Link>
                <Link
                  href="/gamification"
                  className="p-2 rounded-lg border border-gray-100 dark:border-gray-800 hover:bg-gray-50 dark:hover:bg-gray-800 text-center font-medium text-gray-700 dark:text-gray-300"
                >
                  Gamifikasi
                </Link>
                <Link
                  href="/configuration"
                  className="p-2 rounded-lg border border-gray-100 dark:border-gray-800 hover:bg-gray-50 dark:hover:bg-gray-800 text-center font-medium text-gray-700 dark:text-gray-300"
                >
                  Konfigurasi
                </Link>
              </div>
            </div>
          </aside>

          {/* Right Main Content Panel */}
          <main className="lg:col-span-8 xl:col-span-9 space-y-8" ref={contentContainerRef}>
            {/* CONTINUOUS MODE: Render all filtered chapters sequentially */}
            {readingMode === "continuous" && (
              <div className="space-y-10">
                {filteredChapters.map((chap) => (
                  <section
                    key={chap.id}
                    id={chap.id}
                    className="scroll-mt-20 rounded-3xl border border-gray-200 bg-white p-6 sm:p-8 shadow-xs dark:border-gray-800 dark:bg-gray-900 space-y-6"
                  >
                    {/* Chapter Header */}
                    <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-gray-100 pb-5 dark:border-gray-800">
                      <div className="flex items-start gap-4">
                        <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-indigo-50 text-indigo-600 dark:bg-indigo-950/60 dark:text-indigo-400 border border-indigo-200/50 dark:border-indigo-800/40 font-black text-lg">
                          {chap.chapterNumber}
                        </div>
                        <div>
                          <div className="flex items-center gap-2">
                            <span className="text-[11px] font-bold uppercase tracking-wider text-indigo-600 dark:text-indigo-400">
                              {chap.category}
                            </span>
                            {chap.targetRole === "admin" && (
                              <span className="px-2 py-0.5 rounded text-[10px] font-black uppercase bg-purple-100 text-purple-700 dark:bg-purple-950 dark:text-purple-300">
                                Khusus Administrator
                              </span>
                            )}
                            {chap.targetRole === "user" && (
                              <span className="px-2 py-0.5 rounded text-[10px] font-black uppercase bg-emerald-100 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300">
                                Khusus Non-Admin
                              </span>
                            )}
                          </div>
                          <h2 className="text-xl sm:text-2xl font-black text-gray-900 dark:text-white mt-1">
                            Bab {chap.chapterNumber}: {chap.title}
                          </h2>
                          <p className="text-xs sm:text-sm text-gray-500 dark:text-gray-400 mt-1">
                            {chap.summary}
                          </p>
                        </div>
                      </div>

                      {/* Header Actions */}
                      <div className="flex items-center gap-2 self-start sm:self-center">
                        {chap.quickActionUrl && (
                          <Link
                            href={chap.quickActionUrl}
                            className="inline-flex items-center gap-1.5 px-3 py-1.5 rounded-xl text-xs font-bold bg-gray-100 hover:bg-gray-200 text-gray-800 dark:bg-gray-800 dark:hover:bg-gray-700 dark:text-gray-200 transition-colors"
                          >
                            {chap.quickActionLabel || "Buka Halaman"}
                            <ExternalLink className="h-3.5 w-3.5" />
                          </Link>
                        )}
                        <button
                          onClick={() => copySectionLink(chap.id)}
                          title="Salin Tautan Bab"
                          className="p-1.5 rounded-xl border border-gray-200 text-gray-400 hover:text-gray-700 hover:bg-gray-50 dark:border-gray-700 dark:hover:text-white dark:hover:bg-gray-800 transition-colors"
                        >
                          {copiedId === chap.id ? (
                            <Check className="h-4 w-4 text-emerald-500" />
                          ) : (
                            <Copy className="h-4 w-4" />
                          )}
                        </button>
                      </div>
                    </div>

                    {/* Subsections Content */}
                    <div className="space-y-6 divide-y divide-gray-100 dark:divide-gray-800/60">
                      {chap.subsections.map((sub, sIdx) => (
                        <div
                          key={sub.id}
                          id={sub.id}
                          className={cn("scroll-mt-24 space-y-3", sIdx > 0 && "pt-6")}
                        >
                          <div className="flex items-center justify-between">
                            <h3 className="text-base font-bold text-gray-900 dark:text-white flex items-center gap-2">
                              {sub.title}
                            </h3>
                            {sub.targetRole === "admin" && (
                              <span className="text-[10px] font-bold px-2 py-0.5 rounded bg-purple-50 text-purple-700 dark:bg-purple-950/60 dark:text-purple-300 border border-purple-200 dark:border-purple-800">
                                Administrator Only
                              </span>
                            )}
                          </div>
                          <div className="text-xs sm:text-sm text-gray-700 dark:text-gray-300 leading-relaxed">
                            {sub.content}
                          </div>
                        </div>
                      ))}
                    </div>
                  </section>
                ))}
              </div>
            )}

            {/* SINGLE CHAPTER FOCUS MODE: Render one chapter at a time */}
            {readingMode === "chapter" && currentChapter && (
              <div className="rounded-3xl border border-gray-200 bg-white p-6 sm:p-8 shadow-xs dark:border-gray-800 dark:bg-gray-900 space-y-6">
                {/* Chapter Banner */}
                <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 border-b border-gray-100 pb-5 dark:border-gray-800">
                  <div className="flex items-start gap-4">
                    <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-indigo-600 text-white font-black text-lg shadow-md shadow-indigo-500/20">
                      {currentChapter.chapterNumber}
                    </div>
                    <div>
                      <div className="flex items-center gap-2">
                        <span className="text-[11px] font-bold uppercase tracking-wider text-indigo-600 dark:text-indigo-400">
                          {currentChapter.category}
                        </span>
                        {currentChapter.targetRole === "admin" && (
                          <span className="px-2 py-0.5 rounded text-[10px] font-black uppercase bg-purple-100 text-purple-700 dark:bg-purple-950 dark:text-purple-300">
                            Khusus Administrator
                          </span>
                        )}
                        {currentChapter.targetRole === "user" && (
                          <span className="px-2 py-0.5 rounded text-[10px] font-black uppercase bg-emerald-100 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300">
                            Khusus Non-Admin
                          </span>
                        )}
                      </div>
                      <h2 className="text-xl sm:text-2xl font-black text-gray-900 dark:text-white mt-1">
                        Bab {currentChapter.chapterNumber}: {currentChapter.title}
                      </h2>
                      <p className="text-xs sm:text-sm text-gray-500 dark:text-gray-400 mt-1">
                        {currentChapter.summary}
                      </p>
                    </div>
                  </div>

                  {currentChapter.quickActionUrl && (
                    <Link
                      href={currentChapter.quickActionUrl}
                      className="inline-flex items-center gap-1.5 px-4 py-2 rounded-xl text-xs font-bold bg-indigo-600 hover:bg-indigo-700 text-white shadow-sm transition-colors"
                    >
                      {currentChapter.quickActionLabel || "Buka Halaman"}
                      <ExternalLink className="h-3.5 w-3.5" />
                    </Link>
                  )}
                </div>

                {/* Subsections Content */}
                <div className="space-y-6 divide-y divide-gray-100 dark:divide-gray-800/60">
                  {currentChapter.subsections.map((sub, sIdx) => (
                    <div
                      key={sub.id}
                      id={sub.id}
                      className={cn("space-y-3", sIdx > 0 && "pt-6")}
                    >
                      <h3 className="text-base font-bold text-gray-900 dark:text-white">
                        {sub.title}
                      </h3>
                      <div className="text-xs sm:text-sm text-gray-700 dark:text-gray-300 leading-relaxed">
                        {sub.content}
                      </div>
                    </div>
                  ))}
                </div>

                {/* Previous & Next Chapter Navigator Buttons */}
                <div className="flex items-center justify-between pt-8 border-t border-gray-100 dark:border-gray-800">
                  {prevChapter ? (
                    <button
                      onClick={() => {
                        setActiveChapterId(prevChapter.id);
                        scrollToTop();
                      }}
                      className="inline-flex items-center gap-2 px-4 py-2 rounded-xl border border-gray-200 dark:border-gray-700 text-xs font-bold text-gray-700 dark:text-gray-300 hover:bg-gray-50 dark:hover:bg-gray-800 transition-colors"
                    >
                      <ChevronLeft className="h-4 w-4" />
                      Bab {prevChapter.chapterNumber}: {prevChapter.shortTitle}
                    </button>
                  ) : (
                    <div />
                  )}

                  {nextChapter ? (
                    <button
                      onClick={() => {
                        setActiveChapterId(nextChapter.id);
                        scrollToTop();
                      }}
                      className="inline-flex items-center gap-2 px-4 py-2 rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-bold shadow-sm transition-colors"
                    >
                      Bab {nextChapter.chapterNumber}: {nextChapter.shortTitle}
                      <ChevronRight className="h-4 w-4" />
                    </button>
                  ) : (
                    <div />
                  )}
                </div>
              </div>
            )}
          </main>
        </div>
      </div>

      {/* Floating Back to Top Button */}
      {showBackToTop && (
        <button
          onClick={scrollToTop}
          title="Kembali ke Atas"
          className="fixed bottom-6 right-6 z-40 flex h-11 w-11 items-center justify-center rounded-full bg-indigo-600 text-white shadow-lg shadow-indigo-500/30 hover:bg-indigo-700 transition-all hover:scale-105"
        >
          <ArrowUp className="h-5 w-5" />
        </button>
      )}
    </div>
  );
}
