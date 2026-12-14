"use client";

import React, { useState } from "react";
import { useQuery } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import {
  FileSpreadsheet,
  Download,
  Calendar,
  Layers,
  FolderKanban,
  Users,
  User,
  CheckCircle2,
  Briefcase,
  Loader2,
  FileText,
  Clock,
  Sparkles,
  Building2,
  ShieldAlert,
} from "lucide-react";
import { Button } from "@/components/tailgrids/core/button";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogBody,
} from "@/components/tailgrids/core/dialog";
import { toast } from "sonner";
import { useCurrentUser } from "@/hooks/use-current-user";

interface ExportTasksDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
}

export function ExportTasksDialog({ open, onOpenChange }: ExportTasksDialogProps) {
  const { isAdmin: hookIsAdmin, isProjectManager: hookIsPm } = useCurrentUser();
  const [format, setFormat] = useState<"standard" | "arms">("standard");
  const [datePreset, setDatePreset] = useState<"all" | "thisMonth" | "30d" | "7d" | "today" | "daily" | "custom">("all");
  const [dailyDate, setDailyDate] = useState<string>(() => new Date().toISOString().slice(0, 10));
  const [customStartDate, setCustomStartDate] = useState<string>("");
  const [customEndDate, setCustomEndDate] = useState<string>("");
  const [selectedCompanyId, setSelectedCompanyId] = useState<string>("all");
  const [selectedProjectId, setSelectedProjectId] = useState<string>("all");
  const [selectedStatus, setSelectedStatus] = useState<string>("all");
  const [scope, setScope] = useState<"all" | "mine">("all");
  const [isExporting, setIsExporting] = useState(false);

  const handleSelectFormat = (selectedFormat: "standard" | "arms") => {
    setFormat(selectedFormat);
  };

  // 1. Fetch User Profile to check Admin and PM RBAC
  const { data: userProfile } = useQuery<any>({
    queryKey: ["currentUserProfileForExport"],
    queryFn: async () => {
      const res = await apiClient.get("/profile");
      return res.data.data;
    },
    enabled: open,
  });

  const isAdmin =
    hookIsAdmin ||
    userProfile?.isAdmin ||
    userProfile?.isSuperAdmin ||
    userProfile?.roles?.some((r: string) => ["Administrator", "Admin", "SuperAdmin"].includes(r)) ||
    userProfile?.jobTitle?.toLowerCase().includes("admin") ||
    false;

  const isProjectManager =
    !isAdmin &&
    (hookIsPm ||
     userProfile?.isProjectManager ||
     userProfile?.roles?.some((r: string) => ["Project Manager", "ProjectManager", "PM"].includes(r)) ||
     userProfile?.jobTitle?.toLowerCase().includes("project manager") ||
     userProfile?.jobTitle?.toLowerCase() === "pm" ||
     false);

  // 2. Fetch Companies for Admin Dropdown Filter
  const { data: companies = [] } = useQuery<any[]>({
    queryKey: ["companiesListForExport"],
    queryFn: async () => {
      const res = await apiClient.get("/companies");
      return res.data.data || [];
    },
    enabled: open && isAdmin,
  });

  // 3. Fetch Projects for Dropdown Filter
  const { data: projects = [] } = useQuery<any[]>({
    queryKey: ["projectsListForExport", selectedCompanyId],
    queryFn: async () => {
      const qs = isAdmin && selectedCompanyId !== "all" ? `?companyId=${selectedCompanyId}` : "";
      const res = await apiClient.get(`/projects${qs}`);
      return res.data.data || [];
    },
    enabled: open,
  });

  const handleExport = async () => {
    try {
      setIsExporting(true);

      const params: Record<string, string> = {
        format,
        scope: isAdmin || isProjectManager ? scope : "mine",
      };

      if (isAdmin && selectedCompanyId !== "all") {
        params.companyId = selectedCompanyId;
      }

      if (selectedProjectId !== "all") {
        params.projectId = selectedProjectId;
      }

      if (selectedStatus !== "all") {
        params.status = selectedStatus;
      }

      // Compute date boundaries based on preset
      const now = new Date();
      if (datePreset === "daily") {
        const selected = dailyDate || now.toISOString().slice(0, 10);
        params.startDate = `${selected}T00:00:00.000Z`;
        params.endDate = `${selected}T23:59:59.999Z`;
      } else if (datePreset === "today") {
        const todayStr = now.toISOString().slice(0, 10);
        params.startDate = `${todayStr}T00:00:00.000Z`;
        params.endDate = `${todayStr}T23:59:59.999Z`;
      } else if (datePreset === "7d") {
        const start = new Date();
        start.setDate(now.getDate() - 7);
        params.startDate = start.toISOString();
        params.endDate = now.toISOString();
      } else if (datePreset === "30d") {
        const start = new Date();
        start.setDate(now.getDate() - 30);
        params.startDate = start.toISOString();
        params.endDate = now.toISOString();
      } else if (datePreset === "thisMonth") {
        const start = new Date(now.getFullYear(), now.getMonth(), 1);
        const end = new Date(now.getFullYear(), now.getMonth() + 1, 0, 23, 59, 59);
        params.startDate = start.toISOString();
        params.endDate = end.toISOString();
      } else if (datePreset === "custom") {
        if (customStartDate) {
          params.startDate = new Date(customStartDate).toISOString();
        }
        if (customEndDate) {
          const end = new Date(customEndDate);
          end.setHours(23, 59, 59, 999);
          params.endDate = end.toISOString();
        }
      }
      // Notice: when datePreset === "all", no startDate or endDate is sent, exporting all tasks across all dates!

      toast.loading("Mempersiapkan dokumen spreadsheet...", { id: "exportTaskExcel" });

      const res = await apiClient.get("/tasks/export", {
        params,
        responseType: "blob",
      });

      const blob = new Blob([res.data], {
        type: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
      });

      const exportDateStr =
        datePreset === "daily"
          ? dailyDate
          : datePreset === "today"
          ? now.toISOString().slice(0, 10)
          : customStartDate || now.toISOString().slice(0, 10);

      let fileName =
        format === "arms"
          ? `task_tracker_company_export_Start_${exportDateStr}.xlsx`
          : `Laporan_Tugas_${Date.now()}.xlsx`;

      const contentDisposition = res.headers["content-disposition"];
      if (contentDisposition) {
        const utf8Match = contentDisposition.match(/filename\*=UTF-8''([^;]+)/i);
        const plainMatch = contentDisposition.match(/filename="?([^";]+)"?/i);
        const extracted = utf8Match?.[1]
          ? decodeURIComponent(utf8Match[1].trim())
          : plainMatch?.[1]?.trim();
        if (extracted) {
          fileName = extracted;
        }
      }

      const url = window.URL.createObjectURL(blob);
      const link = document.createElement("a");
      link.href = url;
      link.setAttribute("download", fileName);
      document.body.appendChild(link);
      link.click();
      link.remove();
      window.URL.revokeObjectURL(url);

      toast.success("Berkas Excel berhasil diunduh!", { id: "exportTaskExcel" });
      onOpenChange(false);
    } catch (err: any) {
      let errMsg = "Gagal mengunduh berkas laporan Excel";
      if (err?.response?.data instanceof Blob) {
        try {
          const text = await err.response.data.text();
          const parsed = JSON.parse(text);
          if (parsed?.message) errMsg = parsed.message;
        } catch {
          // ignore
        }
      } else if (err?.response?.data?.message) {
        errMsg = err.response.data.message;
      }
      toast.error(errMsg, {
        id: "exportTaskExcel",
      });
    } finally {
      setIsExporting(false);
    }
  };

  return (
    <Dialog isOpen={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-2xl">
        <DialogHeader>
          <div className="flex items-center gap-2">
            <span className="flex h-8 w-8 items-center justify-center rounded-lg bg-emerald-100 text-emerald-700 dark:bg-emerald-950/60 dark:text-emerald-400">
              <FileSpreadsheet className="h-4 w-4" />
            </span>
            <div>
              <DialogTitle className="text-lg font-black text-gray-900 dark:text-white">
                Ekspor Laporan Tugas ke Excel
              </DialogTitle>
              <p className="text-xs text-gray-500">
                Pilih format standar operasional atau format ARMS Enterprise berstandar SDLC Waterfall.
              </p>
            </div>
          </div>
        </DialogHeader>

        <DialogBody className="space-y-4">
          {/* 1. Format Selection Cards */}
          <div>
            <label className="mb-2 block text-xs font-bold text-gray-700 dark:text-gray-300">
              Pilih Format Spreadsheet:
            </label>
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div
                onClick={() => handleSelectFormat("standard")}
                className={`cursor-pointer rounded-xl border p-3.5 transition ${
                  format === "standard"
                    ? "border-indigo-600 bg-indigo-50/30 ring-2 ring-indigo-500 dark:border-indigo-500 dark:bg-indigo-950/20"
                    : "border-gray-200 bg-white hover:bg-gray-50 dark:border-gray-800 dark:bg-gray-900 dark:hover:bg-gray-800/50"
                }`}
              >
                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-2">
                    <FileText className="h-4 w-4 text-indigo-600 dark:text-indigo-400" />
                    <span className="text-xs font-bold text-gray-900 dark:text-white">
                      Format Standar (26 Kolom)
                    </span>
                  </div>
                  <span className="rounded bg-indigo-100 px-2 py-0.5 text-[10px] font-bold text-indigo-700 dark:bg-indigo-950 dark:text-indigo-300">
                    Siap Impor
                  </span>
                </div>
                <p className="mt-2 text-[11px] text-gray-500 line-clamp-2">
                  Format template standar aplikasi: 26 kolom lengkap dengan kode task, PIC email, dan kendala/solusi yang dapat langsung diimpor kembali.
                </p>
              </div>

              <div
                onClick={() => handleSelectFormat("arms")}
                className={`cursor-pointer rounded-xl border p-3.5 transition ${
                  format === "arms"
                    ? "border-blue-600 bg-blue-50/30 ring-2 ring-blue-500 dark:border-blue-500 dark:bg-blue-950/20"
                    : "border-gray-200 bg-white hover:bg-gray-50 dark:border-gray-800 dark:bg-gray-900 dark:hover:bg-gray-800/50"
                }`}
              >
                <div className="flex items-center justify-between">
                  <div className="flex items-center gap-2">
                    <Briefcase className="h-4 w-4 text-blue-600 dark:text-blue-400" />
                    <span className="text-xs font-bold text-gray-900 dark:text-white">
                      ARMS Enterprise (23 Kolom)
                    </span>
                  </div>
                  <span className="rounded bg-blue-100 px-2 py-0.5 text-[10px] font-bold text-blue-700 dark:bg-blue-950 dark:text-blue-300">
                    Template Resmi
                  </span>
                </div>
                <p className="mt-2 text-[11px] text-gray-500 line-clamp-2">
                  Format ARMS resmi: Sheet Template (23 kolom) + Sheet Lookup, validasi dropdown, dan kompatibel penuh untuk diimpor kembali.
                </p>
              </div>
            </div>
          </div>

          {/* Company Filter (Admin Only) */}
          {isAdmin && (
            <div>
              <div className="mb-1.5 flex items-center justify-between">
                <label className="text-xs font-bold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                  <Building2 className="h-3.5 w-3.5 text-indigo-500" />
                  Filter Entitas Perusahaan:
                </label>
                <span className="rounded bg-emerald-100 px-1.5 py-0.5 text-[10px] font-bold text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300">
                  Full Akses Administrator
                </span>
              </div>
              <select
                value={selectedCompanyId}
                onChange={(e) => {
                  setSelectedCompanyId(e.target.value);
                  setSelectedProjectId("all");
                }}
                className="w-full rounded-lg border border-gray-300 bg-white px-2.5 py-1.5 text-xs text-gray-900 outline-none focus:border-indigo-500 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              >
                <option value="all">Semua Perusahaan (Akses Penuh Seluruh Entitas)</option>
                {companies.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.name} {c.code ? `(${c.code})` : ""}
                  </option>
                ))}
              </select>
            </div>
          )}

          {isProjectManager && (
            <div className="rounded-lg border border-blue-200 bg-blue-50/70 p-2.5 text-xs text-blue-900 dark:border-blue-900/60 dark:bg-blue-950/30 dark:text-blue-200 flex items-center gap-2">
              <Briefcase className="h-4 w-4 text-blue-600 shrink-0" />
              <span>
                <strong>Hak Akses Project Manager:</strong> Ekspor dibatasi khusus untuk proyek dan perusahaan Anda sendiri ({userProfile?.companyName || "Perusahaan Terkait"}).
              </span>
            </div>
          )}

          {/* 2. Date Range Filter & Presets */}
          <div>
            <div className="mb-2 flex items-center justify-between">
              <label className="block text-xs font-bold text-gray-700 dark:text-gray-300">
                Rentang Tanggal (Berdasarkan Tenggat/Mulai):
              </label>
            </div>
            <div className="flex flex-wrap gap-1.5">
              {[
                { id: "all", label: "Semua Waktu" },
                { id: "thisMonth", label: "Bulan Ini" },
                { id: "30d", label: "30 Hari Terakhir" },
                { id: "7d", label: "7 Hari Terakhir" },
                { id: "today", label: "Hari Ini" },
                { id: "daily", label: "Harian (Pilih Tanggal)" },
                { id: "custom", label: "Rentang Kustom" },
              ].map((p) => (
                <button
                  key={p.id}
                  type="button"
                  onClick={() => setDatePreset(p.id as any)}
                  className={`rounded-lg px-2.5 py-1 text-xs font-semibold transition ${
                    datePreset === p.id
                      ? "bg-indigo-600 text-white shadow-2xs"
                      : "border border-gray-200 bg-white text-gray-700 hover:bg-gray-50 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300"
                  }`}
                >
                  {p.label}
                </button>
              ))}
            </div>

            {datePreset === "daily" && (
              <div className="mt-2.5 rounded-lg border border-blue-200 bg-blue-50/50 p-3 dark:border-blue-900/50 dark:bg-blue-950/20">
                <div className="flex flex-wrap items-center justify-between gap-1">
                  <span className="text-xs font-semibold text-blue-900 dark:text-blue-200 flex items-center gap-1.5">
                    <Calendar className="h-3.5 w-3.5 text-blue-600 dark:text-blue-400" />
                    Pilih Tanggal Periode Harian:
                  </span>
                  <span className="text-[10px] text-blue-600 dark:text-blue-400 font-mono">
                    task_tracker_company_export_Start_{dailyDate}.xlsx
                  </span>
                </div>
                <input
                  type="date"
                  value={dailyDate}
                  onChange={(e) => setDailyDate(e.target.value)}
                  className="mt-1.5 w-full rounded-lg border border-gray-300 bg-white px-2.5 py-1.5 text-xs text-gray-900 outline-none focus:border-blue-500 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
                />
                <p className="mt-1 text-[11px] text-blue-700/80 dark:text-blue-300/80">
                  Sesuai spesifikasi ARMS, ekspor dilakukan per periode harian untuk menangkap seluruh aktivitas task pada tanggal tersebut.
                </p>
              </div>
            )}

            {datePreset === "today" && (
              <div className="mt-2.5 rounded-lg border border-gray-200 bg-gray-50 p-2.5 dark:border-gray-800 dark:bg-gray-900/40">
                <p className="text-xs text-gray-600 dark:text-gray-400">
                  Mengekspor data periode hari ini: <span className="font-semibold text-gray-900 dark:text-white">{new Date().toLocaleDateString("id-ID", { weekday: "long", year: "numeric", month: "long", day: "numeric" })}</span>
                </p>
              </div>
            )}

            {datePreset === "custom" && (
              <div className="mt-2.5 grid grid-cols-2 gap-2">
                <div>
                  <span className="text-[11px] text-gray-400 font-medium">Dari Tanggal:</span>
                  <input
                    type="date"
                    value={customStartDate}
                    onChange={(e) => setCustomStartDate(e.target.value)}
                    className="mt-1 w-full rounded-lg border border-gray-300 bg-white px-2.5 py-1.5 text-xs text-gray-900 outline-none focus:border-indigo-500 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
                  />
                </div>
                <div>
                  <span className="text-[11px] text-gray-400 font-medium">Sampai Tanggal:</span>
                  <input
                    type="date"
                    value={customEndDate}
                    onChange={(e) => setCustomEndDate(e.target.value)}
                    className="mt-1 w-full rounded-lg border border-gray-300 bg-white px-2.5 py-1.5 text-xs text-gray-900 outline-none focus:border-indigo-500 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
                  />
                </div>
              </div>
            )}
          </div>

          {/* 3. Project & Status Filters */}
          <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
            <div>
              <label className="mb-1.5 block text-xs font-bold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                <FolderKanban className="h-3.5 w-3.5 text-gray-400" />
                Filter Proyek:
              </label>
              <select
                value={selectedProjectId}
                onChange={(e) => setSelectedProjectId(e.target.value)}
                className="w-full rounded-lg border border-gray-300 bg-white px-2.5 py-1.5 text-xs text-gray-900 outline-none focus:border-indigo-500 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              >
                <option value="all">Semua Proyek</option>
                {projects.map((p) => (
                  <option key={p.id} value={p.id}>
                    {p.name}
                  </option>
                ))}
              </select>
            </div>

            <div>
              <label className="mb-1.5 block text-xs font-bold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                <Layers className="h-3.5 w-3.5 text-gray-400" />
                Filter Status Tugas:
              </label>
              <select
                value={selectedStatus}
                onChange={(e) => setSelectedStatus(e.target.value)}
                className="w-full rounded-lg border border-gray-300 bg-white px-2.5 py-1.5 text-xs text-gray-900 outline-none focus:border-indigo-500 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              >
                <option value="all">Semua Status</option>
                <option value="0">To Do</option>
                <option value="1">In Progress</option>
                <option value="2">Done</option>
                <option value="3">Overdue</option>
              </select>
            </div>
          </div>

          {/* 4. RBAC Scope Switcher */}
          <div>
            <label className="mb-1.5 block text-xs font-bold text-gray-700 dark:text-gray-300">
              Cakupan Personil (RBAC Scope):
            </label>
            {isAdmin || isProjectManager ? (
              <div className="flex items-center gap-2">
                <button
                  type="button"
                  onClick={() => setScope("all")}
                  className={`flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-semibold transition ${
                    scope === "all"
                      ? "bg-indigo-600 text-white shadow-2xs"
                      : "border border-gray-200 bg-white text-gray-700 hover:bg-gray-50 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300"
                  }`}
                >
                  <Users className="h-3.5 w-3.5" />
                  Semua Tim
                </button>
                <button
                  type="button"
                  onClick={() => setScope("mine")}
                  className={`flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-semibold transition ${
                    scope === "mine"
                      ? "bg-indigo-600 text-white shadow-2xs"
                      : "border border-gray-200 bg-white text-gray-700 hover:bg-gray-50 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300"
                  }`}
                >
                  <User className="h-3.5 w-3.5" />
                  Tugas Saya Sendiri
                </button>
              </div>
            ) : (
              <div className="flex items-center gap-2 rounded-lg border border-gray-200 bg-gray-50 px-3 py-2 text-xs text-gray-600 dark:border-gray-800 dark:bg-gray-800/50 dark:text-gray-400">
                <User className="h-3.5 w-3.5 text-indigo-500" />
                <span>Khusus Tugas Saya Sendiri (Otorisasi terbatas oleh hak akses peran)</span>
              </div>
            )}
          </div>

          {/* Action Buttons */}
          <div className="mt-5 flex items-center justify-end gap-2 border-t border-gray-100 pt-3 dark:border-gray-800">
            <Button
              variant="outline"
              size="sm"
              disabled={isExporting}
              onClick={() => onOpenChange(false)}
            >
              Batal
            </Button>
            <Button
              size="sm"
              disabled={isExporting}
              onClick={handleExport}
              className="gap-2 bg-emerald-600 font-bold text-white shadow-xs hover:bg-emerald-700"
            >
              {isExporting ? (
                <>
                  <Loader2 className="h-3.5 w-3.5 animate-spin" />
                  Mengunduh...
                </>
              ) : (
                <>
                  <Download className="h-3.5 w-3.5" />
                  Unduh Berkas Excel
                </>
              )}
            </Button>
          </div>
        </DialogBody>
      </DialogContent>
    </Dialog>
  );
}
