"use client";

import React, { useState, useEffect } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import {
  Copy,
  AlertTriangle,
  CheckCircle2,
  Loader2,
  Trash2,
  RefreshCw,
  ExternalLink,
  FolderKanban,
  User,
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
import Link from "next/link";

interface CheckDuplicatesDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  projectId?: string;
  onlyMyTasks?: boolean;
}

export function CheckDuplicatesDialog({
  open,
  onOpenChange,
  projectId,
  onlyMyTasks = false,
}: CheckDuplicatesDialogProps) {
  const queryClient = useQueryClient();
  const [matchMode, setMatchMode] = useState<"exact" | "title">("exact");
  const [confirmCleanupAll, setConfirmCleanupAll] = useState(false);

  useEffect(() => {
    if (!open) {
      setConfirmCleanupAll(false);
    }
  }, [open]);

  const {
    data: duplicateSummary,
    isLoading,
    isFetching,
    refetch,
  } = useQuery<any>({
    queryKey: ["tasksDuplicateCheck", projectId || "all", onlyMyTasks, matchMode],
    queryFn: async () => {
      const params = new URLSearchParams();
      if (projectId && projectId !== "all") params.set("projectId", projectId);
      if (onlyMyTasks) params.set("filter", "mine");
      params.set("matchMode", matchMode);

      const res = await apiClient.get(`/tasks/duplicates?${params.toString()}`);
      return res.data?.data;
    },
    enabled: open,
    staleTime: 0,
    gcTime: 0,
  });

  const cleanupMutation = useMutation({
    mutationFn: async (duplicateTaskIds?: number[]) => {
      const res = await apiClient.post("/tasks/duplicates/cleanup", {
        duplicateTaskIds: duplicateTaskIds && duplicateTaskIds.length > 0 ? duplicateTaskIds : null,
      });
      return res.data;
    },
    onSuccess: (data) => {
      toast.success(data?.message || "Tugas duplikat berhasil dibersihkan!");
      setConfirmCleanupAll(false);
      refetch();
      queryClient.invalidateQueries({ queryKey: ["tasksList"] });
      queryClient.invalidateQueries({ queryKey: ["kanbanTasks"] });
      queryClient.invalidateQueries({ queryKey: ["tasksProjectChart"] });
      queryClient.invalidateQueries({ queryKey: ["dashboardStats"] });
      queryClient.invalidateQueries({ queryKey: ["calendarTasks"] });
    },
    onError: (err: any) => {
      toast.error(err.response?.data?.message || "Gagal membersihkan tugas duplikat");
    },
  });

  const groups: any[] = duplicateSummary?.groups || [];
  const totalGroups = duplicateSummary?.totalDuplicateGroups || 0;
  const totalRedundant = duplicateSummary?.totalRedundantTasks || 0;

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-3xl rounded-2xl border border-card-border bg-card-background text-text-primary shadow-2xl">
        <DialogHeader>
          <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between pr-6">
            <DialogTitle className="flex items-center gap-2.5 text-base font-extrabold text-text-primary">
              <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-amber-500/15 text-amber-600 dark:text-amber-400">
                <Copy className="h-5 w-5" />
              </div>
              <div>
                <span>Hasil Pengecekan Duplikasi Tugas</span>
                <p className="text-[11px] font-normal text-text-secondary">
                  Memeriksa data tugas yang sudah masuk untuk mendeteksi nama tugas yang terduplikasi.
                </p>
              </div>
            </DialogTitle>

            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => refetch()}
              disabled={isFetching}
              className="gap-1.5 text-xs shrink-0 self-start sm:self-center"
            >
              <RefreshCw className={`h-3.5 w-3.5 ${isFetching ? "animate-spin" : ""}`} />
              Periksa Ulang
            </Button>
          </div>
        </DialogHeader>

        <DialogBody className="space-y-4 max-h-[72vh] overflow-y-auto pt-2">
          {/* Mode Pengecekan */}
          <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-card-border bg-card-surface-area px-3.5 py-2.5">
            <span className="text-xs font-semibold text-text-secondary">
              Kriteria Pengecekan:
            </span>
            <div className="flex items-center gap-1 rounded-lg bg-gray-200/70 p-0.5 dark:bg-white/10">
              <button
                type="button"
                onClick={() => setMatchMode("exact")}
                className={`rounded-md px-2.5 py-1 text-[11px] font-bold transition ${
                  matchMode === "exact"
                    ? "bg-white text-indigo-600 shadow-xs dark:bg-card-background dark:text-primary-400"
                    : "text-text-secondary hover:text-text-primary"
                }`}
              >
                Identik (Judul + Proyek + PIC)
              </button>
              <button
                type="button"
                onClick={() => setMatchMode("title")}
                className={`rounded-md px-2.5 py-1 text-[11px] font-bold transition ${
                  matchMode === "title"
                    ? "bg-white text-indigo-600 shadow-xs dark:bg-card-background dark:text-primary-400"
                    : "text-text-secondary hover:text-text-primary"
                }`}
              >
                Semua Judul Sama (Lintas Proyek/PIC)
              </button>
            </div>
          </div>

          {isLoading || isFetching ? (
            <div className="flex flex-col items-center justify-center py-12 gap-2.5 text-text-secondary">
              <Loader2 className="h-7 w-7 animate-spin text-primary-500" />
              <p className="text-xs font-bold text-text-primary">
                Sedang memindai seluruh data tugas...
              </p>
              <p className="text-[11px]">
                Mencocokkan judul, proyek, dan penanggung jawab tugas yang telah tersimpan.
              </p>
            </div>
          ) : totalGroups === 0 ? (
            <div className="flex flex-col items-center justify-center rounded-2xl border border-emerald-500/30 bg-emerald-500/10 py-10 px-4 text-center">
              <CheckCircle2 className="h-10 w-10 text-emerald-500 mb-2.5" />
              <p className="text-sm font-extrabold text-text-primary">
                Tidak Ditemukan Duplikasi Tugas!
              </p>
              <p className="mt-1 text-xs text-text-secondary max-w-md">
                {matchMode === "exact"
                  ? "Seluruh data tugas pada cakupan ini bersih dari duplikasi identik (Judul, Proyek, dan PIC)."
                  : "Tidak ada nama tugas yang kembar pada seluruh data tugas yang dipindai."}
              </p>
            </div>
          ) : (
            <div className="space-y-4">
              {/* Banner Peringatan & Daftar Ringkas Nama Task Terduplikasi */}
              <div className="rounded-2xl border border-rose-500/35 bg-rose-500/10 p-4 space-y-2.5">
                <div className="flex items-start gap-2.5">
                  <AlertTriangle className="h-5 w-5 shrink-0 text-rose-500 mt-0.5" />
                  <div className="space-y-0.5">
                    <p className="text-xs sm:text-sm font-extrabold text-rose-700 dark:text-rose-300">
                      Terdeteksi {totalGroups} Nama Tugas Terduplikasi ({totalRedundant} Salinan Redundan)
                    </p>
                    <p className="text-[11px] text-rose-700/90 dark:text-rose-200/90">
                      Berikut daftar nama tugas yang terdeteksi masuk lebih dari satu kali:
                    </p>
                  </div>
                </div>

                {/* Daftar Ringkas Nama Task */}
                <ul className="space-y-1 pl-7 list-disc text-xs font-bold text-text-primary">
                  {groups.map((grp: any) => (
                    <li key={`summary-${grp.groupKey}`}>
                      <span>{grp.title}</span>{" "}
                      <span className="ml-1 inline-flex items-center rounded-full bg-rose-600 px-2 py-0.5 text-[10px] font-black text-white">
                        {grp.totalCopies}x muncul
                      </span>
                    </li>
                  ))}
                </ul>
              </div>

              {/* Detail Per Grup Duplikasi */}
              <div className="space-y-3">
                {groups.map((group: any) => (
                  <div
                    key={group.groupKey}
                    className="rounded-xl border border-card-border bg-card-surface-area p-3.5 space-y-2.5"
                  >
                    <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between border-b border-card-border pb-2.5">
                      <div className="min-w-0">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="text-xs sm:text-sm font-extrabold text-text-primary">
                            {group.title}
                          </span>
                          <span className="rounded-md bg-rose-500/15 border border-rose-500/30 px-1.5 py-0.5 text-[10px] font-black text-rose-600 dark:text-rose-300">
                            {group.totalCopies}x Terduplikasi
                          </span>
                        </div>
                        <div className="mt-1 flex flex-wrap items-center gap-3 text-[11px] text-text-secondary">
                          <span className="inline-flex items-center gap-1">
                            <FolderKanban className="h-3 w-3 text-primary-500" />
                            Proyek: <strong className="text-text-primary">{group.projectName || "Tanpa Proyek"}</strong>
                          </span>
                          <span className="inline-flex items-center gap-1">
                            <User className="h-3 w-3 text-primary-500" />
                            PIC: <strong className="text-text-primary">{group.assignedToUserName || "Belum Ditugaskan"}</strong>
                          </span>
                        </div>
                      </div>

                      {matchMode === "exact" && (
                        <Button
                          type="button"
                          onClick={() => {
                            const dupIds = group.duplicateCopies.map((d: any) => d.id);
                            cleanupMutation.mutate(dupIds);
                          }}
                          disabled={cleanupMutation.isPending}
                          variant="outline"
                          size="sm"
                          className="h-7 gap-1 border-rose-500/40 text-rose-600 hover:bg-rose-500/10 dark:text-rose-300 text-[11px] shrink-0"
                        >
                          <Trash2 className="h-3 w-3" />
                          Hapus Salinan ({group.redundantCopiesCount})
                        </Button>
                      )}
                    </div>

                    {/* Data Asli vs Salinan Duplikat */}
                    <div className="space-y-1.5 text-xs">
                      <div className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-emerald-500/30 bg-emerald-500/10 px-2.5 py-1.5">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="rounded bg-emerald-600 px-1.5 py-0.5 text-[9px] font-black text-white uppercase tracking-wider">
                            Asli
                          </span>
                          <Link
                            href={`/tasks/${group.primaryTask.id}`}
                            onClick={() => onOpenChange(false)}
                            className="inline-flex items-center gap-1 font-bold text-text-primary hover:text-primary-500 hover:underline"
                          >
                            #{group.primaryTask.id}
                            <ExternalLink className="h-3 w-3" />
                          </Link>
                          <span className="text-[11px] text-text-secondary">
                            {group.primaryTask.projectName} • {group.primaryTask.assignedToUserName}
                          </span>
                        </div>
                        <span className="text-[10px] font-semibold text-emerald-700 dark:text-emerald-300">
                          {new Date(group.primaryTask.createdAt).toLocaleString("id-ID")} • {group.primaryTask.status}
                        </span>
                      </div>

                      {group.duplicateCopies.map((dup: any) => (
                        <div
                          key={dup.id}
                          className="flex flex-wrap items-center justify-between gap-2 rounded-lg border border-rose-500/30 bg-rose-500/10 px-2.5 py-1.5"
                        >
                          <div className="flex flex-wrap items-center gap-2">
                            <span className="rounded bg-rose-600 px-1.5 py-0.5 text-[9px] font-black text-white uppercase tracking-wider">
                              Duplikat
                            </span>
                            <Link
                              href={`/tasks/${dup.id}`}
                              onClick={() => onOpenChange(false)}
                              className="inline-flex items-center gap-1 font-bold text-text-primary hover:text-primary-500 hover:underline"
                            >
                              #{dup.id}
                              <ExternalLink className="h-3 w-3" />
                            </Link>
                            <span className="text-[11px] text-text-secondary">
                              {dup.projectName} • {dup.assignedToUserName}
                            </span>
                          </div>

                          <div className="flex items-center gap-2">
                            <span className="text-[10px] text-rose-700 dark:text-rose-300">
                              {new Date(dup.createdAt).toLocaleString("id-ID")} • {dup.status}
                            </span>
                            {matchMode === "exact" && (
                              <Button
                                type="button"
                                onClick={() => cleanupMutation.mutate([dup.id])}
                                disabled={cleanupMutation.isPending}
                                variant="ghost"
                                size="sm"
                                className="h-6 px-2 text-[11px] text-rose-600 hover:bg-rose-500/15 dark:text-rose-300"
                              >
                                <Trash2 className="h-3 w-3 mr-1" />
                                Hapus
                              </Button>
                            )}
                          </div>
                        </div>
                      ))}
                    </div>
                  </div>
                ))}
              </div>
            </div>
          )}

          {/* Footer */}
          <div className="flex flex-wrap items-center justify-between gap-2 pt-3 border-t border-card-border">
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => onOpenChange(false)}
              className="text-xs"
            >
              Tutup
            </Button>

            {matchMode === "exact" && totalRedundant > 0 && (
              confirmCleanupAll ? (
                <div className="flex items-center gap-2">
                  <span className="text-[11px] font-semibold text-rose-600 dark:text-rose-400">
                    Hapus {totalRedundant} salinan duplikat?
                  </span>
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
                    onClick={() => setConfirmCleanupAll(false)}
                    className="h-7 text-xs"
                  >
                    Batal
                  </Button>
                  <Button
                    type="button"
                    size="sm"
                    disabled={cleanupMutation.isPending}
                    onClick={() => cleanupMutation.mutate(undefined)}
                    className="h-7 gap-1 bg-rose-600 text-xs font-bold text-white hover:bg-rose-700"
                  >
                    {cleanupMutation.isPending ? (
                      <Loader2 className="h-3.5 w-3.5 animate-spin" />
                    ) : (
                      <Trash2 className="h-3.5 w-3.5" />
                    )}
                    Ya, Bersihkan Semua
                  </Button>
                </div>
              ) : (
                <Button
                  type="button"
                  size="sm"
                  disabled={cleanupMutation.isPending}
                  onClick={() => setConfirmCleanupAll(true)}
                  className="gap-1.5 bg-rose-600 text-xs font-bold text-white hover:bg-rose-700"
                >
                  <Trash2 className="h-3.5 w-3.5" />
                  Bersihkan Semua Duplikat ({totalRedundant})
                </Button>
              )
            )}
          </div>
        </DialogBody>
      </DialogContent>
    </Dialog>
  );
}
