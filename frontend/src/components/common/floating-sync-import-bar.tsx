"use client";

import React, { useState, useEffect, useCallback } from "react";
import { useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import { useCurrentUser } from "@/hooks/use-current-user";
import {
  Loader2,
  CheckCircle2,
  XCircle,
  AlertTriangle,
  ChevronDown,
  ChevronUp,
  Database,
  X,
  UploadCloud,
} from "lucide-react";
import { toast } from "sonner";

export interface LocalSyncImportState {
  jobId?: string;
  fileName: string;
  fileSizeBytes: number;
  phase: "uploading" | "Running" | "Completed" | "Failed";
  uploadPercent?: number;
  progressPercent: number;
  currentPhase: string;
  message?: string;
  recordsProcessed?: number;
  filesExtracted?: number;
  errorMessage?: string;
  startedAt: number;
}

export const SYNC_IMPORT_STORAGE_KEY = "wtp_active_sync_import";
export const SYNC_IMPORT_EVENT = "wtp:sync_import_changed";

export function setSyncImportToastState(state: LocalSyncImportState | null) {
  if (typeof window === "undefined") return;
  if (!state) {
    localStorage.removeItem(SYNC_IMPORT_STORAGE_KEY);
  } else {
    localStorage.setItem(SYNC_IMPORT_STORAGE_KEY, JSON.stringify(state));
  }
  window.dispatchEvent(new Event(SYNC_IMPORT_EVENT));
}

export function getSyncImportToastState(): LocalSyncImportState | null {
  if (typeof window === "undefined") return null;
  try {
    const raw = localStorage.getItem(SYNC_IMPORT_STORAGE_KEY);
    if (!raw) return null;
    return JSON.parse(raw) as LocalSyncImportState;
  } catch {
    return null;
  }
}

export function FloatingSyncImportBar() {
  const queryClient = useQueryClient();
  const { isAdmin } = useCurrentUser();
  const [jobState, setJobState] = useState<LocalSyncImportState | null>(null);
  const [isMinimized, setIsMinimized] = useState(false);

  const syncFromStorage = useCallback(() => {
    setJobState(getSyncImportToastState());
  }, []);

  useEffect(() => {
    syncFromStorage();
    window.addEventListener(SYNC_IMPORT_EVENT, syncFromStorage);
    window.addEventListener("storage", syncFromStorage);
    return () => {
      window.removeEventListener(SYNC_IMPORT_EVENT, syncFromStorage);
      window.removeEventListener("storage", syncFromStorage);
    };
  }, [syncFromStorage]);

  // On mount, if Admin and no local state (or after page reload), check backend for any active job
  useEffect(() => {
    if (!isAdmin) return;
    let cancelled = false;

    const checkBackendJob = async () => {
      try {
        const currentLocal = getSyncImportToastState();
        const qs = currentLocal?.jobId ? `?jobId=${encodeURIComponent(currentLocal.jobId)}` : "";
        const res = await apiClient.get(`/sync/import-status${qs}`);
        const srv = res.data?.data;
        if (!cancelled && srv && (srv.status === "Running" || currentLocal)) {
          const nextState: LocalSyncImportState = {
            jobId: srv.jobId,
            fileName: srv.fileName || currentLocal?.fileName || "Paket Sinkronisasi",
            fileSizeBytes: srv.fileSizeBytes || currentLocal?.fileSizeBytes || 0,
            phase: srv.status,
            progressPercent: srv.progressPercent ?? 10,
            currentPhase: srv.currentPhase || "Memproses pemulihan data...",
            message: srv.message,
            recordsProcessed: srv.recordsProcessed ?? 0,
            filesExtracted: srv.filesExtracted ?? 0,
            errorMessage: srv.errorMessage,
            startedAt: currentLocal?.startedAt || Date.now(),
          };
          setSyncImportToastState(nextState);
        }
      } catch {
        // ignore
      }
    };

    checkBackendJob();
    return () => {
      cancelled = true;
    };
  }, [isAdmin]);

  // Poll backend while phase === "Running"
  useEffect(() => {
    if (!jobState || jobState.phase !== "Running") return;

    const interval = setInterval(async () => {
      try {
        const qs = jobState.jobId ? `?jobId=${encodeURIComponent(jobState.jobId)}` : "";
        const res = await apiClient.get(`/sync/import-status${qs}`);
        const srv = res.data?.data;
        if (!srv) return;

        const prevStatus = jobState.phase;
        const nextState: LocalSyncImportState = {
          ...jobState,
          jobId: srv.jobId || jobState.jobId,
          fileName: srv.fileName || jobState.fileName,
          fileSizeBytes: srv.fileSizeBytes || jobState.fileSizeBytes,
          phase: srv.status,
          progressPercent: srv.progressPercent ?? jobState.progressPercent,
          currentPhase: srv.currentPhase || jobState.currentPhase,
          message: srv.message || jobState.message,
          recordsProcessed: srv.recordsProcessed ?? jobState.recordsProcessed,
          filesExtracted: srv.filesExtracted ?? jobState.filesExtracted,
          errorMessage: srv.errorMessage,
        };

        setSyncImportToastState(nextState);

        if (prevStatus === "Running" && srv.status === "Completed") {
          toast.success(srv.message || "Impor & pemulihan paket ZIP di latar belakang selesai!");
          queryClient.invalidateQueries();
        } else if (prevStatus === "Running" && srv.status === "Failed") {
          toast.error(srv.errorMessage || srv.message || "Proses impor paket gagal.");
        }
      } catch {
        // Keep polling on transient network delay
      }
    }, 1500);

    return () => clearInterval(interval);
  }, [jobState, queryClient]);

  // Warn user on browser unload if uploading or running
  useEffect(() => {
    if (!jobState || (jobState.phase !== "uploading" && jobState.phase !== "Running")) return;

    const handleBeforeUnload = (e: BeforeUnloadEvent) => {
      e.preventDefault();
      e.returnValue = "Proses impor dan pemulihan data sedang berjalan. Mohon jangan lakukan reload paksa halaman.";
      return e.returnValue;
    };

    window.addEventListener("beforeunload", handleBeforeUnload);
    return () => window.removeEventListener("beforeunload", handleBeforeUnload);
  }, [jobState]);

  const handleDismiss = async () => {
    const id = jobState?.jobId;
    setSyncImportToastState(null);
    if (id) {
      try {
        await apiClient.post(`/sync/import-status/dismiss?jobId=${encodeURIComponent(id)}`);
      } catch {
        // ignore
      }
    }
  };

  if (!jobState) return null;

  const isRunning = jobState.phase === "uploading" || jobState.phase === "Running";
  const isCompleted = jobState.phase === "Completed";
  const isFailed = jobState.phase === "Failed";
  const percent = Math.min(100, Math.max(0, Math.round(jobState.progressPercent || 0)));

  return (
    <aside
      aria-label="Status Proses Impor Latar Belakang"
      className="fixed bottom-4 right-4 sm:right-6 z-[60] w-[94%] max-w-md transition-all duration-300 animate-in fade-in slide-in-from-bottom-5"
    >
      <div className="relative overflow-hidden rounded-2xl border border-gray-200/90 bg-white/95 p-4 shadow-2xl backdrop-blur-md dark:border-gray-800 dark:bg-gray-900/95">
        {/* Top Accent Progress Strip */}
        <div
          className={`absolute inset-x-0 top-0 h-1 transition-all duration-500 ${
            isCompleted
              ? "bg-emerald-500"
              : isFailed
              ? "bg-rose-500"
              : "bg-gradient-to-r from-indigo-500 via-blue-500 to-emerald-500"
          }`}
        />

        {/* Header Row */}
        <div className="flex items-center justify-between gap-2">
          <div className="flex items-center gap-2.5 min-w-0">
            {isRunning && (
              <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-xl bg-indigo-50 text-indigo-600 dark:bg-indigo-950/60 dark:text-indigo-400">
                {jobState.phase === "uploading" ? (
                  <UploadCloud className="h-4 w-4 animate-bounce" />
                ) : (
                  <Loader2 className="h-4 w-4 animate-spin" />
                )}
              </div>
            )}
            {isCompleted && (
              <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-xl bg-emerald-50 text-emerald-600 dark:bg-emerald-950/60 dark:text-emerald-400">
                <CheckCircle2 className="h-4 w-4" />
              </div>
            )}
            {isFailed && (
              <div className="flex h-8 w-8 shrink-0 items-center justify-center rounded-xl bg-rose-50 text-rose-600 dark:bg-rose-950/60 dark:text-rose-400">
                <XCircle className="h-4 w-4" />
              </div>
            )}

            <div className="min-w-0">
              <div className="flex items-center gap-2">
                <h4 className="text-xs font-extrabold text-gray-900 dark:text-white truncate">
                  {jobState.phase === "uploading"
                    ? "Mengunggah Paket Impor..."
                    : isRunning
                    ? "Restore Data Latar Belakang"
                    : isCompleted
                    ? "Impor & Restore Data Selesai"
                    : "Impor Paket Gagal"}
                </h4>
                <span
                  className={`rounded-full px-2 py-0.5 font-mono text-[10px] font-bold ${
                    isCompleted
                      ? "bg-emerald-100 text-emerald-700 dark:bg-emerald-950 dark:text-emerald-300"
                      : isFailed
                      ? "bg-rose-100 text-rose-700 dark:bg-rose-950 dark:text-rose-300"
                      : "bg-indigo-100 text-indigo-700 dark:bg-indigo-950 dark:text-indigo-300"
                  }`}
                >
                  {percent}%
                </span>
              </div>
              <p className="text-[11px] text-gray-500 dark:text-gray-400 truncate font-mono">
                {jobState.fileName}
              </p>
            </div>
          </div>

          <div className="flex items-center gap-1 shrink-0">
            <button
              type="button"
              onClick={() => setIsMinimized((prev) => !prev)}
              title={isMinimized ? "Tampilkan rincian" : "Minimalkan"}
              className="flex h-7 w-7 items-center justify-center rounded-lg text-gray-400 hover:bg-gray-100 hover:text-gray-700 dark:hover:bg-gray-800 dark:hover:text-gray-200"
            >
              {isMinimized ? <ChevronUp className="h-4 w-4" /> : <ChevronDown className="h-4 w-4" />}
            </button>
            {!isRunning && (
              <button
                type="button"
                onClick={handleDismiss}
                title="Tutup"
                className="flex h-7 w-7 items-center justify-center rounded-lg text-gray-400 hover:bg-rose-50 hover:text-rose-600 dark:hover:bg-rose-950/40"
              >
                <X className="h-4 w-4" />
              </button>
            )}
          </div>
        </div>

        {/* Progress Bar */}
        <div className="mt-3 h-2 w-full overflow-hidden rounded-full bg-gray-100 dark:bg-gray-800">
          <div
            className={`h-full rounded-full transition-all duration-500 ${
              isCompleted
                ? "bg-emerald-500"
                : isFailed
                ? "bg-rose-500"
                : "bg-gradient-to-r from-indigo-600 via-blue-500 to-emerald-500"
            }`}
            style={{ width: `${percent}%` }}
          />
        </div>

        {!isMinimized && (
          <div className="mt-3 space-y-2.5">
            {/* Phase & Records Info */}
            <div className="flex items-center justify-between gap-2 text-[11px]">
              <span className="font-medium text-gray-700 dark:text-gray-300 line-clamp-1">
                {isFailed
                  ? jobState.errorMessage || jobState.message || "Terjadi kesalahan saat memproses paket."
                  : isCompleted
                  ? jobState.message || "Seluruh data telah berhasil disinkronkan."
                  : jobState.currentPhase}
              </span>
              {(jobState.recordsProcessed ?? 0) > 0 && (
                <span className="inline-flex items-center gap-1 shrink-0 font-mono font-bold text-indigo-600 dark:text-indigo-400">
                  <Database className="h-3 w-3" />
                  {jobState.recordsProcessed?.toLocaleString("id-ID")} rekod
                </span>
              )}
            </div>

            {/* Warning Notice Not to Force Reload */}
            {isRunning && (
              <div className="flex items-start gap-2 rounded-xl border border-amber-200/80 bg-amber-50/80 p-2.5 text-[11px] text-amber-900 dark:border-amber-900/50 dark:bg-amber-950/40 dark:text-amber-200">
                <AlertTriangle className="h-4 w-4 shrink-0 text-amber-600 dark:text-amber-400 mt-0.5" />
                <div className="leading-relaxed">
                  <strong className="font-bold">Jangan lakukan reload paksa halaman (Ctrl+F5)</strong> selama proses berlangsung. Anda tetap dapat berpindah menu dan mengecek data lain secara <em>multi-tasking</em>.
                </div>
              </div>
            )}
          </div>
        )}
      </div>
    </aside>
  );
}
