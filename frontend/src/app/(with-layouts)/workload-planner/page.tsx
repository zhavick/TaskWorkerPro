"use client";

import React, { useMemo, useRef, useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import { useCurrentUser } from "@/hooks/use-current-user";
import {
  GitBranch,
  Calendar,
  Users,
  AlertTriangle,
  Lock,
  Plus,
  Trash2,
  Download,
  Upload,
  FileSpreadsheet,
  Search,
  CheckCircle2,
  Clock,
  ChevronLeft,
  ChevronRight,
  Sliders,
  Award,
  ArrowRight,
  Loader2,
  ShieldAlert,
} from "lucide-react";
import { Button } from "@/components/tailgrids/core/button";
import { Input } from "@/components/tailgrids/core/input";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogFooter,
} from "@/components/tailgrids/core/dialog";
import { toast } from "sonner";

interface GanttProject {
  id: number;
  name: string;
  color: string;
  status: string;
  deadline?: string | null;
}

interface GanttTask {
  id: number;
  title: string;
  status: string;
  priority: string;
  progress: number;
  milestone?: string | null;
  projectId?: number | null;
  projectName: string;
  projectColor: string;
  assignedToUserId?: string | null;
  assignedToName: string;
  assignedToAvatarColor: string;
  assignedToPictureUrl?: string | null;
  startDate: string;
  dueDate: string;
  durationDays: number;
  isBlocked: boolean;
  hasScheduleConflict: boolean;
  predecessorIds: number[];
  successorIds: number[];
}

interface TaskDependencyItem {
  id: number;
  companyId: number;
  projectId?: number | null;
  predecessorTaskId: number;
  predecessorTitle: string;
  predecessorStatus: string;
  successorTaskId: number;
  successorTitle: string;
  successorStatus: string;
  dependencyType: string;
  lagDays: number;
  notes?: string | null;
  isBlockingActive: boolean;
  hasScheduleConflict: boolean;
  createdAt: string;
}

interface GanttResponse {
  timelineStart: string;
  timelineEnd: string;
  projects: GanttProject[];
  tasks: GanttTask[];
  dependencies: TaskDependencyItem[];
  summary: {
    totalTasks: number;
    completedTasks: number;
    totalDependencies: number;
    blockedTasksCount: number;
    conflictCount: number;
  };
}

interface MemberCapacityItem {
  userId: string;
  fullName: string;
  jobTitle: string;
  avatarColor: string;
  profilePictureUrl?: string | null;
  companyName?: string | null;
  skills: { name: string; percentage: number }[];
  activeTasksCount: number;
  completedTasksCount: number;
  overdueTasksCount: number;
  estimatedWeekHours: number;
  loggedWeekHours: number;
  capacityHours: number;
  availableHours: number;
  utilizationPercent: number;
  capacityStatus: "Available" | "Optimal" | "Overloaded";
  activeTasks: {
    id: number;
    title: string;
    projectName?: string | null;
    projectColor: string;
    priority: string;
    status: string;
    progress: number;
    dueDate?: string | null;
  }[];
}

interface UnassignedTaskItem {
  id: number;
  title: string;
  projectId?: number | null;
  projectName: string;
  projectColor: string;
  priority: string;
  status: string;
  startDate: string;
  dueDate?: string | null;
}

interface CapacityResponse {
  weekStart: string;
  weekEnd: string;
  weeklyStandardCapacityHours: number;
  availableSkills: string[];
  members: MemberCapacityItem[];
  unassignedTasks: UnassignedTaskItem[];
  summary: {
    totalMembers: number;
    overloadedCount: number;
    optimalCount: number;
    availableCount: number;
    unassignedTasksCount: number;
    averageUtilization: number;
  };
}

const DEPENDENCY_LABELS: Record<string, string> = {
  FinishToStart: "Finish-to-Start (FS)",
  StartToStart: "Start-to-Start (SS)",
  FinishToFinish: "Finish-to-Finish (FF)",
  Blocker: "Hard Blocker",
};

const INDONESIAN_MONTHS = [
  "Januari",
  "Februari",
  "Maret",
  "April",
  "Mei",
  "Juni",
  "Juli",
  "Agustus",
  "September",
  "Oktober",
  "November",
  "Desember",
];

const INDONESIAN_MONTHS_SHORT = [
  "Jan",
  "Feb",
  "Mar",
  "Apr",
  "Mei",
  "Jun",
  "Jul",
  "Agu",
  "Sep",
  "Okt",
  "Nov",
  "Des",
];

type GanttTimeScale = "daily" | "weekly" | "monthly";

interface GanttMonthGroup {
  key: string;
  label: string;
  shortLabel: string;
  year: number;
  monthIndex: number;
  dayCount: number;
}

interface GanttTimelineUnit {
  key: string;
  topLabel: string;
  mainLabel: string;
  tooltip: string;
  startDate: Date;
  endDate: Date;
  dayCount: number;
  isWeekend: boolean;
  containsToday: boolean;
}

function formatYm(year: number, monthIndex0: number): string {
  return `${year}-${String(monthIndex0 + 1).padStart(2, "0")}`;
}

function parseYm(ym: string): { year: number; monthIndex: number } {
  const [yStr, mStr] = ym.split("-");
  const year = Number(yStr) || new Date().getFullYear();
  const monthIndex = Math.min(11, Math.max(0, (Number(mStr) || 1) - 1));
  return { year, monthIndex };
}

function addMonthsYm(ym: string, deltaMonths: number): string {
  const { year, monthIndex } = parseYm(ym);
  const d = new Date(year, monthIndex + deltaMonths, 1);
  return formatYm(d.getFullYear(), d.getMonth());
}

function monthDiffYm(startYm: string, endYm: string): number {
  const s = parseYm(startYm);
  const e = parseYm(endYm);
  return (e.year - s.year) * 12 + (e.monthIndex - s.monthIndex);
}

function toLocalDay(dateInput: string | Date): Date {
  const d = typeof dateInput === "string" ? new Date(dateInput) : dateInput;
  return new Date(d.getFullYear(), d.getMonth(), d.getDate());
}

function toUtcDayMs(d: Date): number {
  return Date.UTC(d.getFullYear(), d.getMonth(), d.getDate());
}

function getMondayIso(offsetWeeks = 0): string {
  const now = new Date();
  const day = now.getDay();
  const diff = (day + 6) % 7;
  const monday = new Date(now);
  monday.setHours(0, 0, 0, 0);
  monday.setDate(now.getDate() - diff + offsetWeeks * 7);
  return monday.toISOString();
}

export default function WorkloadPlannerPage() {
  const queryClient = useQueryClient();
  const { isAdmin, enableWorkload } = useCurrentUser();
  const fileInputRef = useRef<HTMLInputElement>(null);

  const [activeTab, setActiveTab] = useState<"gantt" | "dependencies" | "capacity">("gantt");
  const [projectFilter, setProjectFilter] = useState<string>("ALL");
  const [search, setSearch] = useState("");
  const [skillFilter, setSkillFilter] = useState<string>("");
  const [weekOffset, setWeekOffset] = useState<number>(0);

  // Gantt Time Scale & Month Range (Bulan X ke Bulan Y)
  const [timeScale, setTimeScale] = useState<GanttTimeScale>("daily");
  const [startYm, setStartYm] = useState<string>(() => {
    const now = new Date();
    return formatYm(now.getFullYear(), now.getMonth());
  });
  const [endYm, setEndYm] = useState<string>(() => {
    const now = new Date();
    const end = new Date(now.getFullYear(), now.getMonth() + 1, 1);
    return formatYm(end.getFullYear(), end.getMonth());
  });
  const hasAutoInitializedRange = useRef(false);

  // Add Dependency Modal
  const [isDepModalOpen, setIsDepModalOpen] = useState(false);
  const [predTaskId, setPredTaskId] = useState<string>("");
  const [succTaskId, setSuccTaskId] = useState<string>("");
  const [depType, setDepType] = useState<string>("FinishToStart");
  const [lagDays, setLagDays] = useState<number>(0);
  const [depNotes, setDepNotes] = useState<string>("");

  // Edit Schedule Modal
  const [editingTask, setEditingTask] = useState<GanttTask | null>(null);
  const [editStartDate, setEditStartDate] = useState<string>("");
  const [editDueDate, setEditDueDate] = useState<string>("");
  const [editProgress, setEditProgress] = useState<number>(0);
  const [editAssigneeId, setEditAssigneeId] = useState<string>("");

  const [isExporting, setIsExporting] = useState(false);
  const [isImporting, setIsImporting] = useState(false);

  const weekStartIso = useMemo(() => getMondayIso(weekOffset), [weekOffset]);

  const { data: ganttData, isLoading: loadingGantt } = useQuery<GanttResponse>({
    queryKey: ["workloadGantt", projectFilter, search],
    queryFn: async () => {
      const params: Record<string, any> = {};
      if (projectFilter !== "ALL") params.projectId = Number(projectFilter);
      if (search.trim()) params.search = search.trim();
      const res = await apiClient.get("/workload-planner/gantt", { params });
      return res.data.data;
    },
    enabled: isAdmin || enableWorkload,
  });

  const { data: capacityData, isLoading: loadingCapacity } = useQuery<CapacityResponse>({
    queryKey: ["workloadCapacity", projectFilter, skillFilter, weekStartIso],
    queryFn: async () => {
      const params: Record<string, any> = { weekStart: weekStartIso };
      if (projectFilter !== "ALL") params.projectId = Number(projectFilter);
      if (skillFilter) params.skill = skillFilter;
      const res = await apiClient.get("/workload-planner/capacity", { params });
      return res.data.data;
    },
    enabled: isAdmin || enableWorkload,
  });

  const createDepMutation = useMutation({
    mutationFn: async () => {
      const res = await apiClient.post("/workload-planner/dependencies", {
        predecessorTaskId: Number(predTaskId),
        successorTaskId: Number(succTaskId),
        dependencyType: depType,
        lagDays,
        notes: depNotes.trim() || null,
      });
      return res.data;
    },
    onSuccess: (res) => {
      toast.success(res.message || "Ketergantungan tugas berhasil ditambahkan!");
      setIsDepModalOpen(false);
      setPredTaskId("");
      setSuccTaskId("");
      setLagDays(0);
      setDepNotes("");
      queryClient.invalidateQueries({ queryKey: ["workloadGantt"] });
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal menambahkan ketergantungan tugas.");
    },
  });

  const deleteDepMutation = useMutation({
    mutationFn: async (id: number) => {
      const res = await apiClient.delete(`/workload-planner/dependencies/${id}`);
      return res.data;
    },
    onSuccess: (res) => {
      toast.success(res.message || "Ketergantungan tugas dihapus.");
      queryClient.invalidateQueries({ queryKey: ["workloadGantt"] });
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal menghapus ketergantungan.");
    },
  });

  const updateScheduleMutation = useMutation({
    mutationFn: async (payload: {
      taskId: number;
      startDate?: string;
      dueDate?: string;
      progress?: number;
      assignedToUserId?: string;
    }) => {
      const res = await apiClient.put(`/workload-planner/tasks/${payload.taskId}/schedule`, {
        startDate: payload.startDate ? new Date(payload.startDate).toISOString() : undefined,
        dueDate: payload.dueDate ? new Date(payload.dueDate).toISOString() : undefined,
        progress: payload.progress,
        assignedToUserId: payload.assignedToUserId,
      });
      return res.data;
    },
    onSuccess: (res) => {
      toast.success(res.message || "Jadwal & alokasi tugas diperbarui!");
      setEditingTask(null);
      queryClient.invalidateQueries({ queryKey: ["workloadGantt"] });
      queryClient.invalidateQueries({ queryKey: ["workloadCapacity"] });
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal memperbarui jadwal tugas.");
    },
  });

  const handleDownloadBlob = async (url: string, fallbackName: string) => {
    setIsExporting(true);
    try {
      const res = await apiClient.get(url, { responseType: "blob" });
      const blobUrl = window.URL.createObjectURL(new Blob([res.data]));
      const link = document.createElement("a");
      link.href = blobUrl;
      link.setAttribute("download", fallbackName);
      document.body.appendChild(link);
      link.click();
      link.remove();
      window.URL.revokeObjectURL(blobUrl);
      toast.success(`Berkas ${fallbackName} berhasil diunduh.`);
    } catch (err: any) {
      toast.error("Gagal mengunduh berkas Excel.");
    } finally {
      setIsExporting(false);
    }
  };

  const handleImportExcel = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;
    setIsImporting(true);
    try {
      const formData = new FormData();
      formData.append("file", file);
      const res = await apiClient.post("/workload-planner/import-excel", formData, {
        headers: { "Content-Type": "multipart/form-data" },
      });
      toast.success(res.data?.message || "Impor Excel berhasil!");
      queryClient.invalidateQueries({ queryKey: ["workloadGantt"] });
      queryClient.invalidateQueries({ queryKey: ["workloadCapacity"] });
    } catch (err: any) {
      toast.error(err?.response?.data?.message || "Gagal mengimpor berkas Excel.");
    } finally {
      setIsImporting(false);
      if (fileInputRef.current) fileInputRef.current.value = "";
    }
  };

  // Auto-initialize month range once from loaded tasks so existing schedules are immediately visible
  React.useEffect(() => {
    const tasks = ganttData?.tasks;
    if (!tasks || tasks.length === 0 || hasAutoInitializedRange.current) return;
    hasAutoInitializedRange.current = true;

    const startDates = tasks.map((t) => toLocalDay(t.startDate).getTime());
    const endDates = tasks.map((t) => toLocalDay(t.dueDate).getTime());
    const earliest = new Date(Math.min(...startDates));
    const latest = new Date(Math.max(...endDates));

    const minTaskYm = formatYm(earliest.getFullYear(), earliest.getMonth());
    const maxTaskYm = formatYm(latest.getFullYear(), latest.getMonth());
    const spanMonths = monthDiffYm(minTaskYm, maxTaskYm) + 1;

    if (spanMonths <= 12) {
      setStartYm(minTaskYm);
      setEndYm(maxTaskYm);
      setTimeScale(spanMonths <= 2 ? "daily" : spanMonths <= 6 ? "weekly" : "monthly");
    } else {
      // Focus on latest 6 months when tasks span multiple years
      setEndYm(maxTaskYm);
      setStartYm(addMonthsYm(maxTaskYm, -5));
      setTimeScale("weekly");
    }
  }, [ganttData?.tasks]);

  const availableYears = useMemo(() => {
    const curYear = new Date().getFullYear();
    let minYear = curYear - 2;
    let maxYear = curYear + 3;
    for (const t of ganttData?.tasks || []) {
      const sy = toLocalDay(t.startDate).getFullYear();
      const ey = toLocalDay(t.dueDate).getFullYear();
      if (sy < minYear) minYear = sy;
      if (ey > maxYear) maxYear = ey;
    }
    const sY = parseYm(startYm).year;
    const eY = parseYm(endYm).year;
    if (sY < minYear) minYear = sY;
    if (eY > maxYear) maxYear = eY;

    const years: number[] = [];
    for (let y = minYear; y <= maxYear; y++) {
      years.push(y);
    }
    return years;
  }, [ganttData?.tasks, startYm, endYm]);

  const handleStartYmChange = (nextStartYm: string) => {
    hasAutoInitializedRange.current = true;
    setStartYm(nextStartYm);
    if (monthDiffYm(nextStartYm, endYm) < 0) {
      setEndYm(nextStartYm);
    }
  };

  const handleEndYmChange = (nextEndYm: string) => {
    hasAutoInitializedRange.current = true;
    setEndYm(nextEndYm);
    if (monthDiffYm(startYm, nextEndYm) < 0) {
      setStartYm(nextEndYm);
    }
  };

  const applyMonthPreset = (preset: "1m" | "3m" | "6m" | "12m" | "all") => {
    hasAutoInitializedRange.current = true;
    const now = new Date();
    const curYm = formatYm(now.getFullYear(), now.getMonth());

    if (preset === "all") {
      const tasks = ganttData?.tasks || [];
      if (tasks.length > 0) {
        const startDates = tasks.map((t) => toLocalDay(t.startDate).getTime());
        const endDates = tasks.map((t) => toLocalDay(t.dueDate).getTime());
        const earliest = new Date(Math.min(...startDates));
        const latest = new Date(Math.max(...endDates));
        const minTaskYm = formatYm(earliest.getFullYear(), earliest.getMonth());
        const maxTaskYm = formatYm(latest.getFullYear(), latest.getMonth());
        const span = monthDiffYm(minTaskYm, maxTaskYm) + 1;
        setStartYm(minTaskYm);
        setEndYm(maxTaskYm);
        setTimeScale(span <= 2 ? "daily" : span <= 6 ? "weekly" : "monthly");
        return;
      }
    }

    if (preset === "1m") {
      setStartYm(curYm);
      setEndYm(curYm);
      setTimeScale("daily");
    } else if (preset === "3m") {
      setStartYm(curYm);
      setEndYm(addMonthsYm(curYm, 2));
      setTimeScale("weekly");
    } else if (preset === "6m") {
      setStartYm(curYm);
      setEndYm(addMonthsYm(curYm, 5));
      setTimeScale("weekly");
    } else if (preset === "12m") {
      const janYm = formatYm(now.getFullYear(), 0);
      const decYm = formatYm(now.getFullYear(), 11);
      setStartYm(janYm);
      setEndYm(decYm);
      setTimeScale("monthly");
    }
  };

  const shiftMonthWindow = (deltaMonths: number) => {
    hasAutoInitializedRange.current = true;
    setStartYm((prev) => addMonthsYm(prev, deltaMonths));
    setEndYm((prev) => addMonthsYm(prev, deltaMonths));
  };

  // Compute Gantt Timeline based on selected Month X -> Month Y and Time Scale (Harian / Mingguan / Bulanan)
  const ganttTimeline = useMemo(() => {
    const s = parseYm(startYm);
    const e = monthDiffYm(startYm, endYm) >= 0 ? parseYm(endYm) : s;

    const minDate = new Date(s.year, s.monthIndex, 1);
    const maxDate = new Date(e.year, e.monthIndex + 1, 0);
    const today = toLocalDay(new Date());
    const todayUtc = toUtcDayMs(today);

    const monthGroups: GanttMonthGroup[] = [];
    const units: GanttTimelineUnit[] = [];
    let totalDays = 0;

    let curY = s.year;
    let curM = s.monthIndex;

    while (curY < e.year || (curY === e.year && curM <= e.monthIndex)) {
      const daysInMonth = new Date(curY, curM + 1, 0).getDate();
      const monthKey = formatYm(curY, curM);
      const monthLabel = `${INDONESIAN_MONTHS[curM]} ${curY}`;
      const shortMonthLabel = `${INDONESIAN_MONTHS_SHORT[curM]} ${curY}`;

      monthGroups.push({
        key: monthKey,
        label: monthLabel,
        shortLabel: shortMonthLabel,
        year: curY,
        monthIndex: curM,
        dayCount: daysInMonth,
      });
      totalDays += daysInMonth;

      if (timeScale === "daily") {
        for (let d = 1; d <= daysInMonth; d++) {
          const dayDate = new Date(curY, curM, d);
          const dow = dayDate.getDay();
          units.push({
            key: `${monthKey}-D${d}`,
            topLabel: INDONESIAN_MONTHS_SHORT[curM],
            mainLabel: String(d),
            tooltip: dayDate.toLocaleDateString("id-ID", {
              weekday: "long",
              day: "numeric",
              month: "long",
              year: "numeric",
            }),
            startDate: dayDate,
            endDate: dayDate,
            dayCount: 1,
            isWeekend: dow === 0 || dow === 6,
            containsToday: toUtcDayMs(dayDate) === todayUtc,
          });
        }
      } else if (timeScale === "weekly") {
        // 4 pekan terstruktur per bulan (1-7, 8-14, 15-21, 22-akhir bulan) agar sejajar presisi dengan batas bulan
        const weekRanges: [number, number][] = [
          [1, Math.min(7, daysInMonth)],
          [8, Math.min(14, daysInMonth)],
          [15, Math.min(21, daysInMonth)],
          [22, daysInMonth],
        ];
        weekRanges.forEach(([wStart, wEnd], wIdx) => {
          if (wStart > daysInMonth) return;
          const wsDate = new Date(curY, curM, wStart);
          const weDate = new Date(curY, curM, wEnd);
          const span = wEnd - wStart + 1;
          const hasToday =
            todayUtc >= toUtcDayMs(wsDate) && todayUtc <= toUtcDayMs(weDate);

          units.push({
            key: `${monthKey}-W${wIdx + 1}`,
            topLabel: `Pekan ${wIdx + 1}`,
            mainLabel: `${wStart}–${wEnd}`,
            tooltip: `${monthLabel} • Pekan ${wIdx + 1} (${wStart}–${wEnd} ${INDONESIAN_MONTHS_SHORT[curM]} ${curY})`,
            startDate: wsDate,
            endDate: weDate,
            dayCount: span,
            isWeekend: false,
            containsToday: hasToday,
          });
        });
      } else {
        // Monthly scale
        const msDate = new Date(curY, curM, 1);
        const meDate = new Date(curY, curM, daysInMonth);
        const hasToday =
          todayUtc >= toUtcDayMs(msDate) && todayUtc <= toUtcDayMs(meDate);

        units.push({
          key: `${monthKey}-M`,
          topLabel: String(curY),
          mainLabel: INDONESIAN_MONTHS_SHORT[curM],
          tooltip: `${monthLabel} (${daysInMonth} hari)`,
          startDate: msDate,
          endDate: meDate,
          dayCount: daysInMonth,
          isWeekend: false,
          containsToday: hasToday,
        });
      }

      curM++;
      if (curM > 11) {
        curM = 0;
        curY++;
      }
    }

    const minTrackWidthPx =
      timeScale === "daily"
        ? Math.max(640, totalDays * 34)
        : timeScale === "weekly"
        ? Math.max(640, units.length * 74)
        : Math.max(640, units.length * 105);

    const minUtc = toUtcDayMs(minDate);
    const maxUtc = toUtcDayMs(maxDate);
    const todayOffsetPct =
      todayUtc >= minUtc && todayUtc <= maxUtc
        ? (((todayUtc - minUtc) / 86400000 + 0.5) / Math.max(1, totalDays)) * 100
        : null;

    return {
      minDate,
      maxDate,
      monthGroups,
      units,
      totalDays: Math.max(1, totalDays),
      totalMonths: monthGroups.length,
      minTrackWidthPx,
      todayOffsetPct,
    };
  }, [startYm, endYm, timeScale]);

  const visibleGanttTasks = useMemo(() => {
    const all = ganttData?.tasks || [];
    const minUtc = toUtcDayMs(ganttTimeline.minDate);
    const maxUtc = toUtcDayMs(ganttTimeline.maxDate);

    return all.filter((task) => {
      const tStart = toLocalDay(task.startDate);
      const rawEnd = toLocalDay(task.dueDate);
      const tEnd = rawEnd < tStart ? tStart : rawEnd;
      return toUtcDayMs(tEnd) >= minUtc && toUtcDayMs(tStart) <= maxUtc;
    });
  }, [ganttData?.tasks, ganttTimeline.minDate, ganttTimeline.maxDate]);

  if (!isAdmin && !enableWorkload) {
    return (
      <div className="mx-auto max-w-xl py-20 px-4 text-center space-y-4">
        <div className="mx-auto flex size-14 items-center justify-center rounded-2xl bg-amber-50 text-amber-600 dark:bg-amber-950/50 dark:text-amber-400">
          <ShieldAlert className="h-7 w-7" />
        </div>
        <h1 className="text-lg font-bold text-gray-900 dark:text-white">
          Modul Gantt Chart & Workload Planner Nonaktif
        </h1>
        <p className="text-xs text-gray-500 dark:text-gray-400 leading-relaxed">
          Modul ini saat ini dinonaktifkan pada Matriks Modul Perusahaan Anda. Hubungi Administrator Sistem untuk mengaktifkannya di menu Konfigurasi Sistem.
        </p>
      </div>
    );
  }

  const summary = ganttData?.summary;
  const capSummary = capacityData?.summary;

  const openTaskScheduleModal = (task: GanttTask) => {
    setEditingTask(task);
    setEditStartDate(task.startDate.slice(0, 10));
    setEditDueDate(task.dueDate.slice(0, 10));
    setEditProgress(task.progress);
    setEditAssigneeId(task.assignedToUserId || "");
  };

  return (
    <div className="space-y-6 px-2 lg:px-6 pb-12 mt-2">
      {/* Header */}
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
        <div>
          <div className="flex items-center gap-2.5">
            <div className="flex size-10 items-center justify-center rounded-xl bg-violet-600 text-white shadow-md shadow-violet-600/25">
              <GitBranch className="h-5 w-5" />
            </div>
            <div>
              <h1 className="text-xl font-bold text-gray-900 dark:text-white">
                Gantt Chart, Task Dependency & Workload Planner
              </h1>
              <p className="text-xs text-gray-500 dark:text-gray-400">
                Visualisasi jadwal tugas, deteksi blocker/ketergantungan, serta perencanaan kapasitas beban kerja & skill tim
              </p>
            </div>
          </div>
        </div>

        {/* Import / Export & Add Dependency Actions */}
        <div className="flex flex-wrap items-center gap-2">
          <input
            ref={fileInputRef}
            type="file"
            accept=".xlsx"
            onChange={handleImportExcel}
            className="hidden"
          />
          <Button
            size="sm"
            variant="outline"
            disabled={isExporting}
            onClick={() =>
              handleDownloadBlob(
                "/workload-planner/import-template",
                "Template_Import_Task_Dependencies.xlsx"
              )
            }
            className="gap-1.5 text-xs"
          >
            <FileSpreadsheet className="h-3.5 w-3.5 text-indigo-500" />
            <span>Template</span>
          </Button>

          <Button
            size="sm"
            variant="outline"
            disabled={isImporting}
            onClick={() => fileInputRef.current?.click()}
            className="gap-1.5 text-xs"
          >
            {isImporting ? (
              <Loader2 className="h-3.5 w-3.5 animate-spin" />
            ) : (
              <Upload className="h-3.5 w-3.5 text-emerald-600" />
            )}
            <span>Import Excel</span>
          </Button>

          <Button
            size="sm"
            variant="outline"
            disabled={isExporting}
            onClick={() => {
              const q = projectFilter !== "ALL" ? `?projectId=${projectFilter}` : "";
              handleDownloadBlob(
                `/workload-planner/export-excel${q}`,
                `Gantt_Workload_Planner_${new Date().toISOString().slice(0, 10)}.xlsx`
              );
            }}
            className="gap-1.5 text-xs"
          >
            <Download className="h-3.5 w-3.5 text-sky-600" />
            <span>Export Excel</span>
          </Button>

          <Button
            size="sm"
            onClick={() => setIsDepModalOpen(true)}
            className="gap-1.5 bg-violet-600 hover:bg-violet-700 text-white text-xs font-semibold"
          >
            <Plus className="h-3.5 w-3.5" />
            <span>Tambah Dependency</span>
          </Button>
        </div>
      </div>

      {/* KPI Summary Cards */}
      <div className="grid grid-cols-2 sm:grid-cols-4 gap-3.5">
        <div className="rounded-2xl border border-card-border bg-card-background p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-gray-400">
            <span className="font-semibold uppercase text-[10px]">Total Jadwal Tugas</span>
            <Calendar className="h-4 w-4 text-violet-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-gray-900 dark:text-white">
              {summary?.totalTasks ?? 0}
            </span>
            <span className="text-xs text-emerald-600 font-semibold">
              {summary?.completedTasks ?? 0} selesai
            </span>
          </div>
        </div>

        <div className="rounded-2xl border border-card-border bg-card-background p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-gray-400">
            <span className="font-semibold uppercase text-[10px]">Task Dependencies</span>
            <GitBranch className="h-4 w-4 text-indigo-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-indigo-600 dark:text-indigo-400">
              {summary?.totalDependencies ?? 0}
            </span>
            <span className="text-xs text-gray-400">relasi aktif</span>
          </div>
        </div>

        <div className="rounded-2xl border border-card-border bg-card-background p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-gray-400">
            <span className="font-semibold uppercase text-[10px]">Tertahan / Konflik</span>
            <AlertTriangle className="h-4 w-4 text-amber-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-amber-600 dark:text-amber-400">
              {summary?.blockedTasksCount ?? 0}
            </span>
            <span className="text-xs text-rose-500 font-semibold">
              {summary?.conflictCount ?? 0} konflik tanggal
            </span>
          </div>
        </div>

        <div className="rounded-2xl border border-card-border bg-card-background p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-gray-400">
            <span className="font-semibold uppercase text-[10px]">Utilisasi Kapasitas Tim</span>
            <Users className="h-4 w-4 text-emerald-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-emerald-600 dark:text-emerald-400">
              {capSummary?.averageUtilization ?? 0}%
            </span>
            <span className="text-xs text-gray-400">
              {capSummary?.overloadedCount ?? 0} overload • {capSummary?.availableCount ?? 0} available
            </span>
          </div>
        </div>
      </div>

      {/* Filter Bar & Sub-Navigation Tabs */}
      <div className="rounded-2xl border border-card-border bg-card-background p-4 shadow-2xs space-y-3">
        <div className="flex flex-col md:flex-row md:items-center justify-between gap-3">
          {/* Tabs */}
          <div className="flex items-center gap-1.5 rounded-xl bg-gray-100 dark:bg-gray-800/80 p-1 overflow-x-auto">
            <button
              type="button"
              onClick={() => setActiveTab("gantt")}
              className={`flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-bold transition whitespace-nowrap ${
                activeTab === "gantt"
                  ? "bg-white text-violet-600 shadow-xs dark:bg-gray-900 dark:text-violet-400"
                  : "text-gray-600 hover:text-gray-900 dark:text-gray-400 dark:hover:text-white"
              }`}
            >
              <Calendar className="h-3.5 w-3.5" />
              <span>Timeline Gantt Chart</span>
            </button>

            <button
              type="button"
              onClick={() => setActiveTab("dependencies")}
              className={`flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-bold transition whitespace-nowrap ${
                activeTab === "dependencies"
                  ? "bg-white text-violet-600 shadow-xs dark:bg-gray-900 dark:text-violet-400"
                  : "text-gray-600 hover:text-gray-900 dark:text-gray-400 dark:hover:text-white"
              }`}
            >
              <GitBranch className="h-3.5 w-3.5" />
              <span>Task Dependencies ({summary?.totalDependencies ?? 0})</span>
            </button>

            <button
              type="button"
              onClick={() => setActiveTab("capacity")}
              className={`flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-bold transition whitespace-nowrap ${
                activeTab === "capacity"
                  ? "bg-white text-violet-600 shadow-xs dark:bg-gray-900 dark:text-violet-400"
                  : "text-gray-600 hover:text-gray-900 dark:text-gray-400 dark:hover:text-white"
              }`}
            >
              <Users className="h-3.5 w-3.5" />
              <span>Kapasitas Beban Kerja Tim ({capSummary?.totalMembers ?? 0})</span>
            </button>
          </div>

          {/* Filters */}
          <div className="flex flex-wrap items-center gap-2">
            <select
              value={projectFilter}
              onChange={(e) => setProjectFilter(e.target.value)}
              className="rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 px-3 py-2 text-xs font-medium text-gray-800 dark:text-gray-200"
            >
              <option value="ALL">Semua Proyek</option>
              {(ganttData?.projects || []).map((p) => (
                <option key={p.id} value={String(p.id)}>
                  {p.name}
                </option>
              ))}
            </select>

            {activeTab !== "capacity" && (
              <div className="relative w-56">
                <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-3.5 w-3.5 text-gray-400" />
                <Input
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                  placeholder="Cari tugas / anggota..."
                  className="pl-8 text-xs"
                />
              </div>
            )}

            {activeTab === "capacity" && (
              <select
                value={skillFilter}
                onChange={(e) => setSkillFilter(e.target.value)}
                className="rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 px-3 py-2 text-xs font-medium text-gray-800 dark:text-gray-200"
              >
                <option value="">Semua Skill Profil</option>
                {(capacityData?.availableSkills || []).map((sk) => (
                  <option key={sk} value={sk}>
                    Skill: {sk}
                  </option>
                ))}
              </select>
            )}
          </div>
        </div>
      </div>

      {/* TAB 1: GANTT CHART */}
      {activeTab === "gantt" && (
        <div className="rounded-2xl border border-card-border bg-card-background shadow-2xs overflow-hidden">
          {/* Pengaturan Skala Waktu & Rentang Bulan (Dari Bulan X ke Bulan Y) */}
          <div className="border-b border-gray-200 dark:border-gray-800 bg-gray-50/70 dark:bg-gray-900/40 px-4 py-3.5 space-y-3">
            <div className="flex flex-col xl:flex-row xl:items-center justify-between gap-3">
              {/* Pemilih Rentang Bulan X ke Bulan Y */}
              <div className="flex flex-wrap items-center gap-2">
                <div className="inline-flex items-center gap-1.5 text-xs font-bold text-gray-700 dark:text-gray-200 mr-1">
                  <Sliders className="h-3.5 w-3.5 text-violet-600 dark:text-violet-400" />
                  <span>Rentang Waktu:</span>
                </div>

                <button
                  type="button"
                  onClick={() => shiftMonthWindow(-1)}
                  title="Geser mundur 1 bulan"
                  className="inline-flex h-8 w-8 items-center justify-center rounded-lg border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 text-gray-600 dark:text-gray-300 hover:bg-gray-100 dark:hover:bg-gray-700 transition"
                >
                  <ChevronLeft className="h-4 w-4" />
                </button>

                {/* Dari Bulan X */}
                <div className="inline-flex items-center gap-1 rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 px-2.5 py-1">
                  <span className="text-[10px] font-bold uppercase text-gray-400 mr-0.5">
                    Dari
                  </span>
                  <select
                    aria-label="Bulan Mulai"
                    value={parseYm(startYm).monthIndex}
                    onChange={(e) =>
                      handleStartYmChange(
                        formatYm(parseYm(startYm).year, Number(e.target.value))
                      )
                    }
                    className="bg-transparent text-xs font-bold text-gray-800 dark:text-gray-100 focus:outline-none cursor-pointer"
                  >
                    {INDONESIAN_MONTHS.map((mName, idx) => (
                      <option key={mName} value={idx} className="dark:bg-gray-800">
                        {mName}
                      </option>
                    ))}
                  </select>
                  <select
                    aria-label="Tahun Mulai"
                    value={parseYm(startYm).year}
                    onChange={(e) =>
                      handleStartYmChange(
                        formatYm(Number(e.target.value), parseYm(startYm).monthIndex)
                      )
                    }
                    className="bg-transparent text-xs font-bold text-violet-600 dark:text-violet-400 focus:outline-none cursor-pointer"
                  >
                    {availableYears.map((yr) => (
                      <option key={yr} value={yr} className="dark:bg-gray-800">
                        {yr}
                      </option>
                    ))}
                  </select>
                </div>

                <ArrowRight className="h-3.5 w-3.5 text-gray-400 shrink-0" />

                {/* Ke Bulan Y */}
                <div className="inline-flex items-center gap-1 rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 px-2.5 py-1">
                  <span className="text-[10px] font-bold uppercase text-gray-400 mr-0.5">
                    Ke
                  </span>
                  <select
                    aria-label="Bulan Akhir"
                    value={parseYm(endYm).monthIndex}
                    onChange={(e) =>
                      handleEndYmChange(
                        formatYm(parseYm(endYm).year, Number(e.target.value))
                      )
                    }
                    className="bg-transparent text-xs font-bold text-gray-800 dark:text-gray-100 focus:outline-none cursor-pointer"
                  >
                    {INDONESIAN_MONTHS.map((mName, idx) => (
                      <option key={mName} value={idx} className="dark:bg-gray-800">
                        {mName}
                      </option>
                    ))}
                  </select>
                  <select
                    aria-label="Tahun Akhir"
                    value={parseYm(endYm).year}
                    onChange={(e) =>
                      handleEndYmChange(
                        formatYm(Number(e.target.value), parseYm(endYm).monthIndex)
                      )
                    }
                    className="bg-transparent text-xs font-bold text-violet-600 dark:text-violet-400 focus:outline-none cursor-pointer"
                  >
                    {availableYears.map((yr) => (
                      <option key={yr} value={yr} className="dark:bg-gray-800">
                        {yr}
                      </option>
                    ))}
                  </select>
                </div>

                <button
                  type="button"
                  onClick={() => shiftMonthWindow(1)}
                  title="Geser maju 1 bulan"
                  className="inline-flex h-8 w-8 items-center justify-center rounded-lg border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 text-gray-600 dark:text-gray-300 hover:bg-gray-100 dark:hover:bg-gray-700 transition"
                >
                  <ChevronRight className="h-4 w-4" />
                </button>

                {/* Preset Rentang Cepat */}
                <div className="flex flex-wrap items-center gap-1 ml-1">
                  <button
                    type="button"
                    onClick={() => applyMonthPreset("1m")}
                    className="rounded-lg border border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-800 px-2.5 py-1 text-[11px] font-semibold text-gray-600 dark:text-gray-300 hover:border-violet-400 hover:text-violet-600 transition"
                  >
                    Bulan Ini
                  </button>
                  <button
                    type="button"
                    onClick={() => applyMonthPreset("3m")}
                    className="rounded-lg border border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-800 px-2.5 py-1 text-[11px] font-semibold text-gray-600 dark:text-gray-300 hover:border-violet-400 hover:text-violet-600 transition"
                  >
                    3 Bulan
                  </button>
                  <button
                    type="button"
                    onClick={() => applyMonthPreset("6m")}
                    className="rounded-lg border border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-800 px-2.5 py-1 text-[11px] font-semibold text-gray-600 dark:text-gray-300 hover:border-violet-400 hover:text-violet-600 transition"
                  >
                    6 Bulan
                  </button>
                  <button
                    type="button"
                    onClick={() => applyMonthPreset("12m")}
                    className="rounded-lg border border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-800 px-2.5 py-1 text-[11px] font-semibold text-gray-600 dark:text-gray-300 hover:border-violet-400 hover:text-violet-600 transition"
                  >
                    1 Tahun
                  </button>
                  <button
                    type="button"
                    onClick={() => applyMonthPreset("all")}
                    className="rounded-lg border border-violet-200 dark:border-violet-800 bg-violet-50 dark:bg-violet-950/50 px-2.5 py-1 text-[11px] font-bold text-violet-700 dark:text-violet-300 hover:bg-violet-100 dark:hover:bg-violet-900/60 transition"
                  >
                    Semua Tugas
                  </button>
                </div>
              </div>

              {/* Pengaturan Skala Waktu (Harian / Mingguan / Bulanan) */}
              <div className="flex items-center gap-2 self-start xl:self-auto">
                <span className="text-[11px] font-bold text-gray-500 dark:text-gray-400">
                  Skala Waktu:
                </span>
                <div className="inline-flex items-center rounded-xl bg-gray-200/70 dark:bg-gray-800 p-1">
                  {(
                    [
                      { id: "daily", label: "Harian" },
                      { id: "weekly", label: "Mingguan" },
                      { id: "monthly", label: "Bulanan" },
                    ] as { id: GanttTimeScale; label: string }[]
                  ).map((opt) => (
                    <button
                      key={opt.id}
                      type="button"
                      onClick={() => setTimeScale(opt.id)}
                      className={`rounded-lg px-3 py-1 text-xs font-bold transition ${
                        timeScale === opt.id
                          ? "bg-violet-600 text-white shadow-xs"
                          : "text-gray-600 hover:text-gray-900 dark:text-gray-300 dark:hover:text-white"
                      }`}
                    >
                      {opt.label}
                    </button>
                  ))}
                </div>
              </div>
            </div>

            {/* Info Ringkas Rentang Aktif */}
            <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] text-gray-500 dark:text-gray-400">
              <div>
                Periode aktif:{" "}
                <span className="font-bold text-gray-800 dark:text-gray-200">
                  {INDONESIAN_MONTHS[parseYm(startYm).monthIndex]} {parseYm(startYm).year}
                </span>{" "}
                s/d{" "}
                <span className="font-bold text-gray-800 dark:text-gray-200">
                  {INDONESIAN_MONTHS[parseYm(endYm).monthIndex]} {parseYm(endYm).year}
                </span>{" "}
                ({ganttTimeline.totalMonths} bulan • {ganttTimeline.totalDays} hari)
              </div>
              <div>
                Menampilkan{" "}
                <span className="font-bold text-violet-600 dark:text-violet-400">
                  {visibleGanttTasks.length}
                </span>{" "}
                dari {ganttData?.tasks.length ?? 0} tugas
              </div>
            </div>
          </div>

          {loadingGantt ? (
            <div className="py-20 text-center">
              <Loader2 className="mx-auto h-7 w-7 animate-spin text-violet-600" />
              <p className="mt-2 text-xs text-gray-500">Memuat timeline Gantt Chart...</p>
            </div>
          ) : (ganttData?.tasks.length ?? 0) === 0 ? (
            <div className="py-20 text-center text-xs text-gray-400">
              Belum ada jadwal tugas untuk filter proyek ini.
            </div>
          ) : visibleGanttTasks.length === 0 ? (
            <div className="py-16 px-4 text-center space-y-3">
              <p className="text-xs text-gray-500 dark:text-gray-400">
                Tidak ada tugas yang dijadwalkan pada rentang{" "}
                <span className="font-bold text-gray-800 dark:text-gray-200">
                  {INDONESIAN_MONTHS[parseYm(startYm).monthIndex]} {parseYm(startYm).year} –{" "}
                  {INDONESIAN_MONTHS[parseYm(endYm).monthIndex]} {parseYm(endYm).year}
                </span>
                .
              </p>
              <Button
                size="sm"
                variant="outline"
                onClick={() => applyMonthPreset("all")}
                className="text-xs"
              >
                Tampilkan Rentang Semua Tugas ({ganttData?.tasks.length ?? 0})
              </Button>
            </div>
          ) : (
            <div className="overflow-x-auto">
              <div
                className="inline-block min-w-full align-top"
                style={{ minWidth: `${340 + ganttTimeline.minTrackWidthPx}px` }}
              >
                {/* Timeline Header (Sticky Left Task Column + Two-Level Month & Scale Unit Header) */}
                <div className="flex border-b border-gray-200 dark:border-gray-800 bg-gray-50 dark:bg-gray-800/60 text-[11px] font-bold text-gray-500">
                  <div className="sticky left-0 z-20 w-[340px] shrink-0 py-3 px-4 border-r border-gray-200 dark:border-gray-800 bg-gray-50 dark:bg-gray-900 flex flex-col justify-center">
                    <span className="text-gray-800 dark:text-gray-100">
                      Tugas, Proyek & Penanggung Jawab
                    </span>
                    <span className="text-[10px] font-normal text-gray-400 mt-0.5">
                      Klik baris untuk ubah jadwal • Skala{" "}
                      {timeScale === "daily"
                        ? "Harian"
                        : timeScale === "weekly"
                        ? "Mingguan"
                        : "Bulanan"}
                    </span>
                  </div>

                  <div
                    className="flex-1"
                    style={{ minWidth: `${ganttTimeline.minTrackWidthPx}px` }}
                  >
                    {/* Top Row: Month & Year Group Headers */}
                    {timeScale !== "monthly" && (
                      <div className="flex border-b border-gray-200/80 dark:border-gray-800">
                        {ganttTimeline.monthGroups.map((mg) => (
                          <div
                            key={mg.key}
                            style={{
                              width: `${(mg.dayCount / ganttTimeline.totalDays) * 100}%`,
                            }}
                            className="py-1.5 px-2 text-center text-[10px] font-extrabold uppercase tracking-wide text-violet-700 dark:text-violet-300 border-r border-gray-200 dark:border-gray-700/80 bg-violet-50/50 dark:bg-violet-950/25 truncate"
                            title={`${mg.label} (${mg.dayCount} hari)`}
                          >
                            {mg.label}
                          </div>
                        ))}
                      </div>
                    )}

                    {/* Second Row: Scale Units (Daily / Weekly / Monthly) */}
                    <div className="flex">
                      {ganttTimeline.units.map((u) => (
                        <div
                          key={u.key}
                          title={u.tooltip}
                          style={{
                            width: `${(u.dayCount / ganttTimeline.totalDays) * 100}%`,
                          }}
                          className={`py-1.5 text-center border-r border-gray-100 dark:border-gray-800/80 overflow-hidden ${
                            u.containsToday
                              ? "bg-violet-100 text-violet-800 dark:bg-violet-950 dark:text-violet-300"
                              : u.isWeekend
                              ? "bg-gray-100/70 text-gray-400 dark:bg-gray-900/40"
                              : ""
                          }`}
                        >
                          <div className="text-[9px] uppercase opacity-75 truncate px-0.5">
                            {u.topLabel}
                          </div>
                          <div className="text-[11px] font-extrabold truncate px-0.5">
                            {u.mainLabel}
                          </div>
                        </div>
                      ))}
                    </div>
                  </div>
                </div>

                {/* Gantt Rows */}
                <div className="divide-y divide-gray-100 dark:divide-gray-800">
                  {visibleGanttTasks.map((task) => {
                    const tStart = toLocalDay(task.startDate);
                    const rawEnd = toLocalDay(task.dueDate);
                    const tEnd = rawEnd < tStart ? tStart : rawEnd;

                    const minUtc = toUtcDayMs(ganttTimeline.minDate);
                    const maxUtc = toUtcDayMs(ganttTimeline.maxDate);
                    const tStartUtc = toUtcDayMs(tStart);
                    const tEndUtc = toUtcDayMs(tEnd);

                    const clippedLeft = tStartUtc < minUtc;
                    const clippedRight = tEndUtc > maxUtc;
                    const visStartUtc = Math.max(minUtc, tStartUtc);
                    const visEndUtc = Math.min(maxUtc, tEndUtc);

                    const startOffsetDays = (visStartUtc - minUtc) / 86400000;
                    const visibleSpanDays = Math.max(
                      1,
                      (visEndUtc - visStartUtc) / 86400000 + 1
                    );

                    const leftPct = Math.max(
                      0,
                      Math.min(99, (startOffsetDays / ganttTimeline.totalDays) * 100)
                    );
                    const widthPct = Math.max(
                      0.8,
                      Math.min(
                        100 - leftPct,
                        (visibleSpanDays / ganttTimeline.totalDays) * 100
                      )
                    );

                    return (
                      <div
                        key={task.id}
                        onClick={() => openTaskScheduleModal(task)}
                        className="group flex items-stretch hover:bg-gray-50/80 dark:hover:bg-gray-800/40 cursor-pointer transition"
                      >
                        {/* Left Sticky Info Column */}
                        <div className="sticky left-0 z-10 w-[340px] shrink-0 py-3 px-4 border-r border-gray-200 dark:border-gray-800 bg-white dark:bg-gray-900 group-hover:bg-gray-50 dark:group-hover:bg-gray-800/90 space-y-1 transition-colors">
                          <div className="flex items-center gap-1.5 flex-wrap">
                            <span className="font-mono text-[10px] text-gray-400">
                              #{task.id}
                            </span>
                            <span
                              className="rounded px-1.5 py-0.5 text-[9px] font-bold text-white"
                              style={{ backgroundColor: task.projectColor }}
                            >
                              {task.projectName}
                            </span>
                            {task.isBlocked && (
                              <span
                                title="Tertahan oleh tugas pendahulu yang belum selesai"
                                className="inline-flex items-center gap-0.5 rounded bg-rose-100 px-1.5 py-0.5 text-[9px] font-bold text-rose-700 dark:bg-rose-950 dark:text-rose-300"
                              >
                                <Lock className="h-2.5 w-2.5" /> Blocked
                              </span>
                            )}
                            {task.hasScheduleConflict && (
                              <span
                                title="Konflik jadwal dengan tugas pendahulu"
                                className="inline-flex items-center gap-0.5 rounded bg-amber-100 px-1.5 py-0.5 text-[9px] font-bold text-amber-700 dark:bg-amber-950 dark:text-amber-300"
                              >
                                <AlertTriangle className="h-2.5 w-2.5" /> Konflik
                              </span>
                            )}
                          </div>
                          <p className="text-xs font-bold text-gray-900 dark:text-white truncate">
                            {task.title}
                          </p>
                          <div className="flex items-center justify-between text-[11px] text-gray-500">
                            <span className="truncate max-w-[180px]">
                              {task.assignedToName}
                            </span>
                            <span className="font-mono text-[10px] text-gray-400">
                              {tStart.toLocaleDateString("id-ID", {
                                day: "2-digit",
                                month: "short",
                              })}{" "}
                              –{" "}
                              {tEnd.toLocaleDateString("id-ID", {
                                day: "2-digit",
                                month: "short",
                              })}{" "}
                              •{" "}
                              <strong className="text-gray-700 dark:text-gray-200">
                                {task.progress}%
                              </strong>
                            </span>
                          </div>
                        </div>

                        {/* Right Bar Area */}
                        <div
                          className="flex-1 relative min-h-[58px] flex items-center"
                          style={{ minWidth: `${ganttTimeline.minTrackWidthPx}px` }}
                        >
                          {/* Vertical Grid Lines */}
                          <div className="absolute inset-0 flex pointer-events-none">
                            {ganttTimeline.units.map((u) => (
                              <div
                                key={u.key}
                                style={{
                                  width: `${(u.dayCount / ganttTimeline.totalDays) * 100}%`,
                                }}
                                className={`h-full border-r border-gray-100/80 dark:border-gray-800/50 ${
                                  u.containsToday
                                    ? "bg-violet-500/5"
                                    : u.isWeekend
                                    ? "bg-gray-50/60 dark:bg-gray-900/30"
                                    : ""
                                }`}
                              />
                            ))}
                          </div>

                          {/* Precise Today Marker Line */}
                          {ganttTimeline.todayOffsetPct !== null && (
                            <div
                              style={{ left: `${ganttTimeline.todayOffsetPct}%` }}
                              className="absolute inset-y-0 w-0.5 bg-violet-500/60 pointer-events-none z-[5]"
                              title="Hari Ini"
                            />
                          )}

                          {/* Task Bar */}
                          <div
                            style={{
                              left: `${leftPct}%`,
                              width: `${widthPct}%`,
                              backgroundColor:
                                task.status === "Done"
                                  ? "#10B981"
                                  : task.isBlocked
                                  ? "#F43F5E"
                                  : task.projectColor || "#6366F1",
                            }}
                            className={`relative z-10 h-7 shadow-xs overflow-hidden flex items-center px-2 text-[10px] font-bold text-white ${
                              clippedLeft && clippedRight
                                ? "rounded-none"
                                : clippedLeft
                                ? "rounded-r-lg"
                                : clippedRight
                                ? "rounded-l-lg"
                                : "rounded-lg"
                            }`}
                            title={`${task.title} (${tStart.toLocaleDateString(
                              "id-ID"
                            )} - ${tEnd.toLocaleDateString("id-ID")})`}
                          >
                            <div
                              className="absolute inset-y-0 left-0 bg-black/20"
                              style={{ width: `${task.progress}%` }}
                            />
                            <span className="relative z-10 truncate">
                              {clippedLeft ? "◀ " : ""}
                              {task.predecessorIds.length > 0 &&
                                `←#${task.predecessorIds.join(",")} `}
                              {task.title} ({task.progress}%)
                              {clippedRight ? " ▶" : ""}
                            </span>
                          </div>
                        </div>
                      </div>
                    );
                  })}
                </div>
              </div>
            </div>
          )}
        </div>
      )}

      {/* TAB 2: TASK DEPENDENCIES */}
      {activeTab === "dependencies" && (
        <div className="rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs space-y-4">
          <div className="flex items-center justify-between border-b border-gray-100 dark:border-gray-800 pb-3">
            <div>
              <h3 className="text-sm font-bold text-gray-900 dark:text-white">
                Daftar Relasi Ketergantungan Tugas (Task Dependencies)
              </h3>
              <p className="text-xs text-gray-500">
                Sistem otomatis mencegah ketergantungan melingkar (circular dependency) dan menandai konflik tanggal mulai
              </p>
            </div>
            <Button
              size="sm"
              onClick={() => setIsDepModalOpen(true)}
              className="gap-1.5 bg-violet-600 hover:bg-violet-700 text-white text-xs font-semibold"
            >
              <Plus className="h-3.5 w-3.5" />
              <span>Tambah Dependency</span>
            </Button>
          </div>

          {(ganttData?.dependencies.length ?? 0) === 0 ? (
            <div className="py-16 text-center text-xs text-gray-400 border border-dashed border-gray-200 dark:border-gray-800 rounded-xl">
              Belum ada ketergantungan antar-tugas yang terdaftar.
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs">
                <thead className="bg-gray-50 dark:bg-gray-800/60 text-[10px] font-bold uppercase text-gray-500">
                  <tr>
                    <th className="py-3 px-3 rounded-l-lg">Tugas Pendahulu (Predecessor)</th>
                    <th className="py-3 px-3 text-center">Tipe Relasi</th>
                    <th className="py-3 px-3">Tugas Penerus (Successor)</th>
                    <th className="py-3 px-3">Status & Validasi Jadwal</th>
                    <th className="py-3 px-3">Catatan</th>
                    <th className="py-3 px-3 text-right rounded-r-lg">Aksi</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-gray-100 dark:divide-gray-800">
                  {ganttData!.dependencies.map((dep) => (
                    <tr key={dep.id} className="hover:bg-gray-50/50 dark:hover:bg-gray-800/30">
                      <td className="py-3 px-3">
                        <span className="font-mono text-[10px] text-gray-400">
                          #{dep.predecessorTaskId}
                        </span>
                        <div className="font-bold text-gray-900 dark:text-white">
                          {dep.predecessorTitle}
                        </div>
                        <span className="text-[10px] text-gray-500">
                          Status: {dep.predecessorStatus}
                        </span>
                      </td>
                      <td className="py-3 px-3 text-center">
                        <span className="inline-flex items-center gap-1 rounded-full bg-violet-50 dark:bg-violet-950/60 border border-violet-200 dark:border-violet-800 px-2.5 py-0.5 text-[11px] font-bold text-violet-700 dark:text-violet-300">
                          {DEPENDENCY_LABELS[dep.dependencyType] || dep.dependencyType}
                          {dep.lagDays !== 0 && ` (${dep.lagDays > 0 ? "+" : ""}${dep.lagDays}h)`}
                        </span>
                      </td>
                      <td className="py-3 px-3">
                        <span className="font-mono text-[10px] text-gray-400">
                          #{dep.successorTaskId}
                        </span>
                        <div className="font-bold text-gray-900 dark:text-white">
                          {dep.successorTitle}
                        </div>
                        <span className="text-[10px] text-gray-500">
                          Status: {dep.successorStatus}
                        </span>
                      </td>
                      <td className="py-3 px-3 space-y-1">
                        {dep.isBlockingActive ? (
                          <span className="inline-flex items-center gap-1 rounded-full bg-rose-50 px-2 py-0.5 text-[10px] font-bold text-rose-700 dark:bg-rose-950/60 dark:text-rose-300">
                            <Lock className="h-3 w-3" /> Menahan Tugas Penerus
                          </span>
                        ) : (
                          <span className="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2 py-0.5 text-[10px] font-bold text-emerald-700 dark:bg-emerald-950/60 dark:text-emerald-300">
                            <CheckCircle2 className="h-3 w-3" /> Pendahulu Selesai
                          </span>
                        )}
                        {dep.hasScheduleConflict && (
                          <div className="text-[10px] font-semibold text-amber-600 flex items-center gap-1">
                            <AlertTriangle className="h-3 w-3" /> Tanggal mulai mendahului due date pendahulu
                          </div>
                        )}
                      </td>
                      <td className="py-3 px-3 text-gray-500">{dep.notes || "-"}</td>
                      <td className="py-3 px-3 text-right">
                        <button
                          type="button"
                          onClick={() => deleteDepMutation.mutate(dep.id)}
                          className="p-1.5 rounded-lg text-gray-400 hover:text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-950/50 transition"
                          title="Hapus ketergantungan"
                        >
                          <Trash2 className="h-4 w-4" />
                        </button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      )}

      {/* TAB 3: WORKLOAD & CAPACITY PLANNER */}
      {activeTab === "capacity" && (
        <div className="space-y-6">
          {/* Week Navigator */}
          <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 rounded-2xl border border-card-border bg-card-background p-4 shadow-2xs">
            <div className="flex items-center gap-2 text-xs font-bold text-gray-800 dark:text-gray-200">
              <Clock className="h-4 w-4 text-violet-500" />
              <span>
                Periode Mingguan:{" "}
                {capacityData?.weekStart
                  ? `${new Date(capacityData.weekStart).toLocaleDateString("id-ID", {
                      day: "numeric",
                      month: "short",
                      year: "numeric",
                    })} — ${new Date(capacityData.weekEnd).toLocaleDateString("id-ID", {
                      day: "numeric",
                      month: "short",
                      year: "numeric",
                    })}`
                  : "Minggu Ini"}{" "}
                (Standar 40 Jam / Minggu)
              </span>
            </div>

            <div className="flex items-center gap-1.5">
              <Button
                size="sm"
                variant="outline"
                onClick={() => setWeekOffset((w) => w - 1)}
                className="h-8 px-2.5 text-xs"
              >
                <ChevronLeft className="h-3.5 w-3.5" />
                <span>Minggu Lalu</span>
              </Button>
              <Button
                size="sm"
                variant="outline"
                onClick={() => setWeekOffset(0)}
                className="h-8 px-3 text-xs font-bold"
              >
                Minggu Ini
              </Button>
              <Button
                size="sm"
                variant="outline"
                onClick={() => setWeekOffset((w) => w + 1)}
                className="h-8 px-2.5 text-xs"
              >
                <span>Minggu Depan</span>
                <ChevronRight className="h-3.5 w-3.5" />
              </Button>
            </div>
          </div>

          {loadingCapacity ? (
            <div className="py-20 text-center">
              <Loader2 className="mx-auto h-7 w-7 animate-spin text-violet-600" />
              <p className="mt-2 text-xs text-gray-500">Menghitung kapasitas beban kerja tim...</p>
            </div>
          ) : (
            <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
              {/* Member Capacity Cards (8 cols) */}
              <div className="lg:col-span-8 grid grid-cols-1 md:grid-cols-2 gap-4">
                {(capacityData?.members || []).map((m) => {
                  const statusColor =
                    m.capacityStatus === "Overloaded"
                      ? "bg-rose-50 text-rose-700 border-rose-200 dark:bg-rose-950/60 dark:text-rose-300 dark:border-rose-800"
                      : m.capacityStatus === "Optimal"
                      ? "bg-sky-50 text-sky-700 border-sky-200 dark:bg-sky-950/60 dark:text-sky-300 dark:border-sky-800"
                      : "bg-emerald-50 text-emerald-700 border-emerald-200 dark:bg-emerald-950/60 dark:text-emerald-300 dark:border-emerald-800";

                  const barColor =
                    m.capacityStatus === "Overloaded"
                      ? "#F43F5E"
                      : m.capacityStatus === "Optimal"
                      ? "#0EA5E9"
                      : "#10B981";

                  return (
                    <div
                      key={m.userId}
                      className="rounded-2xl border border-card-border bg-card-background p-4.5 shadow-2xs space-y-3.5"
                    >
                      <div className="flex items-start justify-between gap-2">
                        <div className="flex items-center gap-3 min-w-0">
                          {m.profilePictureUrl ? (
                            <img
                              src={m.profilePictureUrl}
                              alt={m.fullName}
                              className="size-10 rounded-xl object-cover shrink-0"
                            />
                          ) : (
                            <div
                              style={{ backgroundColor: m.avatarColor || "#6366F1" }}
                              className="size-10 rounded-xl flex items-center justify-center text-white font-bold text-xs shrink-0"
                            >
                              {m.fullName.slice(0, 2).toUpperCase()}
                            </div>
                          )}
                          <div className="min-w-0">
                            <h4 className="font-bold text-sm text-gray-900 dark:text-white truncate">
                              {m.fullName}
                            </h4>
                            <p className="text-[11px] text-gray-500 truncate">{m.jobTitle}</p>
                          </div>
                        </div>

                        <span
                          className={`rounded-full border px-2.5 py-0.5 text-[10px] font-bold shrink-0 ${statusColor}`}
                        >
                          {m.capacityStatus === "Overloaded"
                            ? "Overload"
                            : m.capacityStatus === "Optimal"
                            ? "Optimal"
                            : "Available"}
                        </span>
                      </div>

                      {/* Utilization Bar */}
                      <div className="space-y-1">
                        <div className="flex items-center justify-between text-xs">
                          <span className="text-gray-500 font-medium">
                            Estimasi: <strong>{m.estimatedWeekHours}j</strong> • Log:{" "}
                            <strong>{m.loggedWeekHours}j</strong> / {m.capacityHours}j
                          </span>
                          <span className="font-mono font-extrabold text-gray-900 dark:text-white">
                            {m.utilizationPercent}%
                          </span>
                        </div>
                        <div className="h-2 w-full rounded-full bg-gray-100 dark:bg-gray-800 overflow-hidden">
                          <div
                            className="h-full rounded-full transition-all duration-500"
                            style={{
                              width: `${Math.min(100, m.utilizationPercent)}%`,
                              backgroundColor: barColor,
                            }}
                          />
                        </div>
                        <div className="flex justify-between text-[10px] text-gray-400">
                          <span>{m.activeTasksCount} tugas aktif</span>
                          <span>Sisa kapasitas: {m.availableHours} jam</span>
                        </div>
                      </div>

                      {/* Skills Tags */}
                      {m.skills.length > 0 && (
                        <div className="flex flex-wrap gap-1 pt-1">
                          {m.skills.slice(0, 5).map((sk) => (
                            <span
                              key={sk.name}
                              className="inline-flex items-center gap-1 rounded-md bg-violet-50 dark:bg-violet-950/50 border border-violet-200/70 dark:border-violet-800 px-2 py-0.5 text-[10px] font-semibold text-violet-700 dark:text-violet-300"
                            >
                              <Award className="h-2.5 w-2.5" />
                              {sk.name} ({sk.percentage}%)
                            </span>
                          ))}
                        </div>
                      )}

                      {/* Active Tasks Mini List */}
                      {m.activeTasks.length > 0 && (
                        <div className="border-t border-gray-100 dark:border-gray-800 pt-2.5 space-y-1.5">
                          {m.activeTasks.slice(0, 3).map((t) => (
                            <div
                              key={t.id}
                              className="flex items-center justify-between gap-2 text-[11px]"
                            >
                              <span className="truncate text-gray-700 dark:text-gray-300 font-medium">
                                • {t.title}
                              </span>
                              <span className="font-mono text-[10px] text-gray-400 shrink-0">
                                {t.progress}%
                              </span>
                            </div>
                          ))}
                        </div>
                      )}
                    </div>
                  );
                })}
              </div>

              {/* Unassigned Tasks Quick-Allocation Panel (4 cols) */}
              <div className="lg:col-span-4 rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs space-y-4">
                <div className="border-b border-gray-100 dark:border-gray-800 pb-3">
                  <h3 className="text-sm font-bold text-gray-900 dark:text-white flex items-center justify-between">
                    <span>Antrean Tugas Belum Ditugaskan</span>
                    <span className="rounded-full bg-amber-100 dark:bg-amber-950 px-2 py-0.5 text-xs font-bold text-amber-700 dark:text-amber-300">
                      {capacityData?.unassignedTasks.length ?? 0}
                    </span>
                  </h3>
                  <p className="text-[11px] text-gray-500 mt-0.5">
                    Alokasikan langsung ke anggota yang berstatus Available sesuai kecocokan Skill
                  </p>
                </div>

                {(capacityData?.unassignedTasks.length ?? 0) === 0 ? (
                  <div className="py-10 text-center text-xs text-emerald-600 font-medium">
                    Semua tugas aktif sudah memiliki penanggung jawab.
                  </div>
                ) : (
                  <div className="space-y-3 max-h-[520px] overflow-y-auto pr-1">
                    {capacityData!.unassignedTasks.map((ut) => (
                      <div
                        key={ut.id}
                        className="rounded-xl border border-gray-100 dark:border-gray-800 bg-gray-50/70 dark:bg-gray-800/40 p-3 space-y-2"
                      >
                        <div className="flex items-center justify-between gap-2">
                          <span
                            className="rounded px-1.5 py-0.5 text-[9px] font-bold text-white"
                            style={{ backgroundColor: ut.projectColor }}
                          >
                            {ut.projectName}
                          </span>
                          <span className="text-[10px] font-semibold text-gray-400">
                            {ut.priority}
                          </span>
                        </div>
                        <p className="text-xs font-bold text-gray-900 dark:text-white">
                          {ut.title}
                        </p>
                        <select
                          defaultValue=""
                          onChange={(e) => {
                            if (e.target.value) {
                              updateScheduleMutation.mutate({
                                taskId: ut.id,
                                assignedToUserId: e.target.value,
                              });
                            }
                          }}
                          className="w-full rounded-lg border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-900 px-2.5 py-1.5 text-xs font-medium"
                        >
                          <option value="">+ Tugaskan ke anggota...</option>
                          {(capacityData?.members || []).map((m) => (
                            <option key={m.userId} value={m.userId}>
                              {m.fullName} ({m.utilizationPercent}% - {m.capacityStatus})
                            </option>
                          ))}
                        </select>
                      </div>
                    ))}
                  </div>
                )}
              </div>
            </div>
          )}
        </div>
      )}

      {/* MODAL TAMBAH DEPENDENCY */}
      <Dialog isOpen={isDepModalOpen} onOpenChange={setIsDepModalOpen}>
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle className="text-base font-bold flex items-center gap-2">
              <GitBranch className="h-5 w-5 text-violet-600" />
              <span>Tambah Ketergantungan Tugas (Task Dependency)</span>
            </DialogTitle>
          </DialogHeader>

          <form
            onSubmit={(e) => {
              e.preventDefault();
              if (!predTaskId || !succTaskId) {
                toast.error("Pilih tugas pendahulu dan tugas penerus.");
                return;
              }
              createDepMutation.mutate();
            }}
            className="space-y-4 py-2"
          >
            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                Tugas Pendahulu (Predecessor — Harus dikerjakan lebih dulu) *
              </label>
              <select
                value={predTaskId}
                onChange={(e) => setPredTaskId(e.target.value)}
                required
                className="w-full rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 p-2.5 text-xs"
              >
                <option value="">-- Pilih Tugas Pendahulu --</option>
                {(ganttData?.tasks || []).map((t) => (
                  <option key={t.id} value={String(t.id)}>
                    #{t.id} [{t.projectName}] {t.title} ({t.status})
                  </option>
                ))}
              </select>
            </div>

            <div className="flex justify-center text-gray-400">
              <ArrowRight className="h-4 w-4 rotate-90" />
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                Tugas Penerus (Successor — Bergantung pada tugas di atas) *
              </label>
              <select
                value={succTaskId}
                onChange={(e) => setSuccTaskId(e.target.value)}
                required
                className="w-full rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 p-2.5 text-xs"
              >
                <option value="">-- Pilih Tugas Penerus --</option>
                {(ganttData?.tasks || []).map((t) => (
                  <option key={t.id} value={String(t.id)}>
                    #{t.id} [{t.projectName}] {t.title} ({t.status})
                  </option>
                ))}
              </select>
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Tipe Ketergantungan
                </label>
                <select
                  value={depType}
                  onChange={(e) => setDepType(e.target.value)}
                  className="w-full rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 p-2.5 text-xs"
                >
                  <option value="FinishToStart">Finish-to-Start (FS)</option>
                  <option value="Blocker">Hard Blocker</option>
                  <option value="StartToStart">Start-to-Start (SS)</option>
                  <option value="FinishToFinish">Finish-to-Finish (FF)</option>
                </select>
              </div>

              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Jeda Hari (Lag Days)
                </label>
                <Input
                  type="number"
                  value={lagDays}
                  onChange={(e) => setLagDays(Number(e.target.value))}
                  className="text-xs"
                />
              </div>
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                Catatan Ketergantungan (Opsional)
              </label>
              <Input
                value={depNotes}
                onChange={(e) => setDepNotes(e.target.value)}
                placeholder="contoh: Menunggu API endpoint pembayaran siap"
                className="text-xs"
              />
            </div>

            <DialogFooter className="pt-2">
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() => setIsDepModalOpen(false)}
                className="text-xs"
              >
                Batal
              </Button>
              <Button
                type="submit"
                size="sm"
                disabled={createDepMutation.isPending}
                className="bg-violet-600 hover:bg-violet-700 text-white text-xs font-semibold"
              >
                {createDepMutation.isPending ? "Menyimpan..." : "Simpan Dependency"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      {/* MODAL EDIT JADWAL & ALOKASI TUGAS DARI GANTT */}
      <Dialog isOpen={!!editingTask} onOpenChange={(open) => !open && setEditingTask(null)}>
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="text-base font-bold flex items-center gap-2">
              <Sliders className="h-4 w-4 text-violet-600" />
              <span>Atur Jadwal Gantt & Alokasi Tugas</span>
            </DialogTitle>
          </DialogHeader>

          {editingTask && (
            <form
              onSubmit={(e) => {
                e.preventDefault();
                updateScheduleMutation.mutate({
                  taskId: editingTask.id,
                  startDate: editStartDate,
                  dueDate: editDueDate,
                  progress: editProgress,
                  assignedToUserId: editAssigneeId,
                });
              }}
              className="space-y-4 py-2"
            >
              <div className="rounded-xl bg-gray-50 dark:bg-gray-800/60 p-3 text-xs space-y-1">
                <span className="font-mono text-[10px] text-gray-400">
                  #{editingTask.id} • {editingTask.projectName}
                </span>
                <p className="font-bold text-gray-900 dark:text-white">{editingTask.title}</p>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div className="space-y-1">
                  <label className="text-xs font-semibold">Tanggal Mulai</label>
                  <Input
                    type="date"
                    value={editStartDate}
                    onChange={(e) => setEditStartDate(e.target.value)}
                    required
                    className="text-xs"
                  />
                </div>
                <div className="space-y-1">
                  <label className="text-xs font-semibold">Tanggal Selesai</label>
                  <Input
                    type="date"
                    value={editDueDate}
                    onChange={(e) => setEditDueDate(e.target.value)}
                    required
                    className="text-xs"
                  />
                </div>
              </div>

              <div className="space-y-1">
                <label className="text-xs font-semibold flex justify-between">
                  <span>Progress Pengerjaan</span>
                  <span className="font-mono font-bold text-violet-600">{editProgress}%</span>
                </label>
                <input
                  type="range"
                  min={0}
                  max={100}
                  step={5}
                  value={editProgress}
                  onChange={(e) => setEditProgress(Number(e.target.value))}
                  className="w-full accent-violet-600"
                />
              </div>

              <div className="space-y-1">
                <label className="text-xs font-semibold">Penanggung Jawab (Assignee)</label>
                <select
                  value={editAssigneeId}
                  onChange={(e) => setEditAssigneeId(e.target.value)}
                  className="w-full rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 p-2.5 text-xs"
                >
                  <option value="">-- Belum Ditugaskan --</option>
                  {(capacityData?.members || []).map((m) => (
                    <option key={m.userId} value={m.userId}>
                      {m.fullName} ({m.utilizationPercent}% beban kerja)
                    </option>
                  ))}
                </select>
              </div>

              <DialogFooter className="pt-2">
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => setEditingTask(null)}
                  className="text-xs"
                >
                  Batal
                </Button>
                <Button
                  type="submit"
                  size="sm"
                  disabled={updateScheduleMutation.isPending}
                  className="bg-violet-600 hover:bg-violet-700 text-white text-xs font-semibold"
                >
                  {updateScheduleMutation.isPending ? "Menyimpan..." : "Simpan Jadwal"}
                </Button>
              </DialogFooter>
            </form>
          )}
        </DialogContent>
      </Dialog>
    </div>
  );
}
