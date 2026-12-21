"use client";

import React, { useState, useEffect } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import { Clock, Calendar, Loader2, CheckCircle2, Sparkles, Info } from "lucide-react";
import { Button } from "@/components/tailgrids/core/button";
import { Input } from "@/components/tailgrids/core/input";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
} from "@/components/tailgrids/core/dialog";
import { toast } from "sonner";

interface AddDurationDialogProps {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  task: {
    id: number;
    title: string;
    assignedToUserId?: string | null;
    assignedToUserName?: string | null;
    totalDurationSeconds?: number;
  } | null;
}

const DURATION_PRESETS = [
  { label: "+30 Menit", minutes: 30 },
  { label: "+1 Jam", minutes: 60 },
  { label: "+2 Jam", minutes: 120 },
  { label: "+4 Jam", minutes: 240 },
  { label: "+8 Jam", minutes: 480 },
];

export function AddDurationDialog({ open, onOpenChange, task }: AddDurationDialogProps) {
  const queryClient = useQueryClient();
  const todayStr = new Date().toISOString().split("T")[0];

  const [hours, setHours] = useState<number>(1);
  const [minutes, setMinutes] = useState<number>(0);
  const [workDate, setWorkDate] = useState<string>(todayStr);
  const [notes, setNotes] = useState<string>("");

  const totalMinutes = Math.max(0, (Number(hours) || 0) * 60 + (Number(minutes) || 0));

  useEffect(() => {
    if (open) {
      setHours(1);
      setMinutes(0);
      setWorkDate(new Date().toISOString().split("T")[0]);
      setNotes("");
    }
  }, [open, task?.id]);

  const { data: preview, isFetching: loadingPreview } = useQuery<any>({
    queryKey: ["taskDurationPreview", totalMinutes, workDate, task?.assignedToUserId],
    queryFn: async () => {
      const params = new URLSearchParams({
        durationMinutes: String(Math.max(1, totalMinutes)),
      });
      if (workDate) params.set("workDate", workDate);
      if (task?.assignedToUserId) params.set("userId", task.assignedToUserId);
      const res = await apiClient.get(`/tasks/duration-preview?${params.toString()}`);
      return res.data?.data;
    },
    enabled: open && !!task && totalMinutes > 0,
  });

  const addDurationMutation = useMutation({
    mutationFn: async () => {
      if (!task) throw new Error("Tugas tidak ditemukan.");
      if (totalMinutes <= 0) {
        throw new Error("Durasi pekerjaan harus lebih dari 0 menit.");
      }
      const res = await apiClient.post(`/tasks/${task.id}/duration`, {
        durationMinutes: totalMinutes,
        workDate: workDate || null,
        notes: notes.trim() || null,
      });
      return res.data;
    },
    onSuccess: (data) => {
      toast.success(data?.message || "Durasi pekerjaan berhasil ditambahkan!");
      onOpenChange(false);
      queryClient.invalidateQueries({ queryKey: ["tasksList"] });
      queryClient.invalidateQueries({ queryKey: ["kanbanTasks"] });
      queryClient.invalidateQueries({ queryKey: ["taskDetail", task?.id] });
      queryClient.invalidateQueries({ queryKey: ["dashboardStats"] });
      queryClient.invalidateQueries({ queryKey: ["timesheetSessions"] });
    },
    onError: (err: any) => {
      toast.error(err.response?.data?.message || err.message || "Gagal menambahkan durasi pekerjaan");
    },
  });

  const applyPreset = (mins: number) => {
    setHours(Math.floor(mins / 60));
    setMinutes(mins % 60);
  };

  const formatTimeLabel = (iso?: string) => {
    if (!iso) return "-";
    const d = new Date(iso);
    if (isNaN(d.getTime())) return "-";
    return d.toLocaleString("id-ID", {
      day: "2-digit",
      month: "short",
      hour: "2-digit",
      minute: "2-digit",
    });
  };

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-lg rounded-2xl bg-white p-6 shadow-2xl dark:bg-gray-900">
        <DialogHeader>
          <div className="flex items-center gap-2.5">
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-indigo-50 text-indigo-600 dark:bg-indigo-950/80 dark:text-indigo-400">
              <Clock className="h-5 w-5" />
            </div>
            <div className="min-w-0">
              <DialogTitle className="text-base font-bold text-gray-900 dark:text-white">
                Tambah Durasi Pekerjaan
              </DialogTitle>
              <p className="text-xs text-gray-500 dark:text-gray-400 truncate max-w-sm">
                {task?.title || "Tugas"}
              </p>
            </div>
          </div>
        </DialogHeader>

        <form
          onSubmit={(e) => {
            e.preventDefault();
            addDurationMutation.mutate();
          }}
          className="mt-4 space-y-4"
        >
          {/* Mode Info Banner */}
          <div
            className={`rounded-xl border p-3 text-xs ${
              preview?.alignedWithWorkingHours === false
                ? "border-amber-200 bg-amber-50/70 text-amber-900 dark:border-amber-900/60 dark:bg-amber-950/30 dark:text-amber-200"
                : "border-emerald-200 bg-emerald-50/70 text-emerald-900 dark:border-emerald-900/60 dark:bg-emerald-950/30 dark:text-emerald-200"
            }`}
          >
            <div className="flex items-center justify-between gap-2">
              <span className="flex items-center gap-1.5 font-bold">
                <Sparkles className="h-3.5 w-3.5" />
                {preview?.alignedWithWorkingHours === false
                  ? "Mode: Mulai dari Waktu Saat Ini"
                  : `Mode: Sesuai Jam Kerja (${preview?.workStartTime || "08:00"} - ${preview?.workEndTime || "17:00"})`}
              </span>
              {loadingPreview && <Loader2 className="h-3.5 w-3.5 animate-spin" />}
            </div>
            {preview && (
              <p className="mt-1 text-[11px] opacity-90">
                Estimasi sesi tercatat:{" "}
                <strong className="font-mono">
                  {formatTimeLabel(preview.startTime)} &rarr; {formatTimeLabel(preview.endTime)}
                </strong>
              </p>
            )}
          </div>

          {/* Preset Cepat */}
          <div>
            <label className="block text-xs font-bold text-gray-700 dark:text-gray-300 mb-1.5">
              Pilih Durasi Cepat
            </label>
            <div className="flex flex-wrap gap-1.5">
              {DURATION_PRESETS.map((p) => {
                const active = totalMinutes === p.minutes;
                return (
                  <button
                    key={p.minutes}
                    type="button"
                    onClick={() => applyPreset(p.minutes)}
                    className={`rounded-lg border px-2.5 py-1.5 text-xs font-bold transition ${
                      active
                        ? "border-indigo-600 bg-indigo-600 text-white shadow-xs"
                        : "border-gray-200 bg-white text-gray-700 hover:bg-indigo-50 hover:border-indigo-300 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                    }`}
                  >
                    {p.label}
                  </button>
                );
              })}
            </div>
          </div>

          {/* Input Jam & Menit + Tanggal */}
          <div className="grid grid-cols-3 gap-3">
            <div>
              <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Jam
              </label>
              <Input
                type="number"
                min={0}
                max={24}
                value={hours}
                onChange={(e) => setHours(Math.max(0, Math.min(24, Number(e.target.value) || 0)))}
                className="mt-1 text-xs font-bold"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Menit
              </label>
              <Input
                type="number"
                min={0}
                max={59}
                value={minutes}
                onChange={(e) => setMinutes(Math.max(0, Math.min(59, Number(e.target.value) || 0)))}
                className="mt-1 text-xs font-bold"
              />
            </div>

            <div>
              <label className="flex items-center gap-1 text-xs font-semibold text-gray-700 dark:text-gray-300">
                <Calendar className="h-3 w-3 text-indigo-500" />
                Tanggal
              </label>
              <Input
                type="date"
                value={workDate}
                onChange={(e) => setWorkDate(e.target.value)}
                disabled={preview?.alignedWithWorkingHours === false}
                className="mt-1 text-xs"
              />
            </div>
          </div>

          {/* Catatan */}
          <div>
            <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
              Catatan Pengerjaan (Opsional)
            </label>
            <Input
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              placeholder="Contoh: Implementasi API, perbaikan bug, atau testing..."
              className="mt-1 text-xs"
            />
          </div>

          <div className="flex items-center gap-1.5 text-[11px] text-gray-500 dark:text-gray-400">
            <Info className="h-3.5 w-3.5 shrink-0 text-indigo-500" />
            <span>
              Aturan penyesuaian jam kerja dapat diatur pada menu <strong>Konfigurasi &rarr; Umum</strong>, sedangkan jadwal kerja pribadi di halaman <strong>Presensi</strong>.
            </span>
          </div>

          <div className="flex justify-end gap-2 pt-2 border-t border-gray-100 dark:border-gray-800">
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => onOpenChange(false)}
              disabled={addDurationMutation.isPending}
              className="text-xs"
            >
              Batal
            </Button>
            <Button
              type="submit"
              size="sm"
              disabled={addDurationMutation.isPending || totalMinutes <= 0}
              className="gap-1.5 bg-indigo-600 text-xs font-bold text-white hover:bg-indigo-700 shadow-xs"
            >
              {addDurationMutation.isPending ? (
                <Loader2 className="h-3.5 w-3.5 animate-spin" />
              ) : (
                <CheckCircle2 className="h-3.5 w-3.5" />
              )}
              Simpan Durasi ({hours > 0 ? `${hours}j ` : ""}{minutes > 0 ? `${minutes}m` : hours === 0 ? "0m" : ""})
            </Button>
          </div>
        </form>
      </DialogContent>
    </Dialog>
  );
}
