"use client";

import React, { useMemo, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import {
  ArrowLeft,
  Award,
  BarChart3,
  Briefcase,
  Building,
  Calendar,
  CheckCircle2,
  Clock,
  FolderGit2,
  LayoutDashboard,
  LogIn,
  Mail,
  MessageSquare,
  Phone,
  PieChart as PieChartIcon,
  Search,
  Share2,
  ShieldCheck,
  Sparkles,
  Timer,
  TrendingUp,
  User,
  AlertTriangle,
} from "lucide-react";
import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Legend,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip as RechartsTooltip,
  XAxis,
  YAxis,
} from "recharts";
import { Breadcrumbs } from "@/components/tailgrids/core/breadcrumbs";
import { Button } from "@/components/tailgrids/core/button";
import { Input } from "@/components/tailgrids/core/input";
import { toast } from "sonner";
import {
  getCoverBackgroundStyle,
  getCoverGradientClass,
  getInitials,
  type UserCareerItem,
  type UserSkillItem,
} from "@/app/(with-layouts)/profile/profile-constants";
import {
  CareerTimeline,
  PersonalInfoSummaryGrid,
  SkillsProgressList,
} from "@/components/profile/career-skill-showcase";
import { parseTaskStatus, TASK_STATUS_LABELS } from "@/utils/task-status";

export interface PublicProfileTask {
  id: number;
  title: string;
  description?: string | null;
  status: string | number;
  priority: string | number;
  progress: number;
  projectId?: number | null;
  projectName?: string | null;
  projectColor?: string | null;
  dueDate?: string | null;
  createdAt: string;
}

export interface PublicProfileProject {
  id: number;
  name: string;
  description?: string | null;
  color: string;
  status: string;
  clientName?: string | null;
  totalTasks: number;
  completedTasks: number;
  inProgressTasks?: number;
  reviewTasks?: number;
  todoTasks?: number;
  overdueTasks?: number;
  progressPercent?: number;
  totalHours: number;
  deadline?: string | null;
}

export interface PublicProfileSession {
  id: number;
  taskId: number;
  taskTitle: string;
  projectName?: string | null;
  projectColor?: string | null;
  startTime: string;
  endTime?: string | null;
  duration: number;
  durationHours: number;
  notes?: string | null;
}

export interface PublicProfileCharts {
  statusDistribution: {
    status: string;
    label: string;
    count: number;
    color: string;
  }[];
  priorityDistribution: {
    priority: string;
    label: string;
    count: number;
    color: string;
  }[];
  projectDistribution: {
    projectId: number;
    projectName: string;
    projectColor: string;
    totalTasks: number;
    doneTasks: number;
    inProgressTasks: number;
    reviewTasks: number;
    todoTasks: number;
    overdueTasks: number;
    totalHours: number;
  }[];
}

export interface PublicProfileData {
  id: string;
  fullName: string;
  email: string;
  jobTitle: string;
  avatarColor?: string | null;
  profilePictureUrl?: string | null;
  coverPictureUrl?: string | null;
  companyId?: number | null;
  companyName?: string | null;
  companyCode?: string | null;
  isApproved: boolean;
  roles: string[];
  phoneNumber?: string | null;
  gender?: string | null;
  religion?: string | null;
  hobby?: string | null;
  careers?: UserCareerItem[];
  skills?: UserSkillItem[];
  isActive?: boolean;
  resignedAt?: string | null;
  resignationReason?: string | null;
  relationshipType?: string | null;
  canManage?: boolean;
  createdAt: string;
  lastLoginAt?: string | null;
  kpi: {
    totalTasks: number;
    completedTasks: number;
    inProgressTasks: number;
    reviewTasks?: number;
    todoTasks: number;
    overdueTasks?: number;
    totalHours: number;
    completionRate: number;
  };
  charts?: PublicProfileCharts;
  tasks: PublicProfileTask[];
  projects: PublicProfileProject[];
  recentSessions: PublicProfileSession[];
}

function formatLastLogin(dateStr?: string | null): string {
  if (!dateStr) return "Belum pernah login";
  const d = new Date(dateStr);
  if (Number.isNaN(d.getTime())) return "Belum pernah login";
  return d.toLocaleString("id-ID", {
    day: "numeric",
    month: "short",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export function PublicProfileView({
  profileData,
  currentUserId,
  backHref = "/members",
  backLabel = "Direktori Tim",
  headerTitle = "Profil Pengguna",
  breadcrumbItems,
  extraActions,
}: {
  profileData: PublicProfileData;
  currentUserId?: string | null;
  backHref?: string;
  backLabel?: string;
  headerTitle?: string;
  breadcrumbItems: { href: string; label: string }[];
  extraActions?: React.ReactNode;
}) {
  const router = useRouter();
  const [activeTab, setActiveTab] = useState<
    "overview" | "tasks" | "projects" | "timesheet" | "career" | "corporate"
  >("overview");
  const [taskFilterStatus, setTaskFilterStatus] = useState<
    "all" | "Done" | "InProgress" | "Review" | "Todo" | "Overdue"
  >("all");
  const [taskSearch, setTaskSearch] = useState("");

  const isOwnProfile = Boolean(currentUserId && currentUserId === profileData.id);
  const coverGradient = getCoverGradientClass(profileData.coverPictureUrl);
  const coverBgStyle = getCoverBackgroundStyle(profileData.coverPictureUrl);
  const initials = getInitials(profileData.fullName);

  const reviewTasksCount =
    profileData.kpi.reviewTasks ??
    profileData.tasks.filter((t) => parseTaskStatus(t.status) === 4).length;
  const overdueTasksCount =
    profileData.kpi.overdueTasks ??
    profileData.tasks.filter((t) => parseTaskStatus(t.status) === 3).length;

  const statusChartData = useMemo(() => {
    if (profileData.charts?.statusDistribution) {
      return profileData.charts.statusDistribution;
    }
    return [
      {
        status: "Done",
        label: "Selesai",
        count: profileData.kpi.completedTasks,
        color: "#10B981",
      },
      {
        status: "InProgress",
        label: "Dikerjakan",
        count: profileData.kpi.inProgressTasks,
        color: "#3B82F6",
      },
      {
        status: "Review",
        label: "Review",
        count: reviewTasksCount,
        color: "#8B5CF6",
      },
      {
        status: "Todo",
        label: "Antrean (Todo)",
        count: profileData.kpi.todoTasks,
        color: "#6366F1",
      },
      {
        status: "Overdue",
        label: "Terlambat",
        count: overdueTasksCount,
        color: "#EF4444",
      },
    ].filter((x) => x.count > 0);
  }, [profileData.charts, profileData.kpi, reviewTasksCount, overdueTasksCount]);

  const priorityChartData = useMemo(() => {
    if (profileData.charts?.priorityDistribution) {
      return profileData.charts.priorityDistribution;
    }
    const counts = { Critical: 0, High: 0, Medium: 0, Low: 0 };
    profileData.tasks.forEach((t) => {
      const p = String(t.priority);
      if (p === "Critical" || p === "3") counts.Critical++;
      else if (p === "High" || p === "2") counts.High++;
      else if (p === "Medium" || p === "1") counts.Medium++;
      else counts.Low++;
    });
    return [
      { priority: "Critical", label: "Kritis", count: counts.Critical, color: "#EF4444" },
      { priority: "High", label: "Tinggi", count: counts.High, color: "#F59E0B" },
      { priority: "Medium", label: "Sedang", count: counts.Medium, color: "#3B82F6" },
      { priority: "Low", label: "Rendah", count: counts.Low, color: "#10B981" },
    ];
  }, [profileData.charts, profileData.tasks]);

  const projectChartData = useMemo(() => {
    if (profileData.charts?.projectDistribution) {
      return profileData.charts.projectDistribution;
    }
    return profileData.projects.map((p) => ({
      projectId: p.id,
      projectName: p.name,
      projectColor: p.color,
      totalTasks: p.totalTasks,
      doneTasks: p.completedTasks,
      inProgressTasks: p.inProgressTasks ?? 0,
      reviewTasks: p.reviewTasks ?? 0,
      todoTasks: p.todoTasks ?? Math.max(0, p.totalTasks - p.completedTasks),
      overdueTasks: p.overdueTasks ?? 0,
      totalHours: p.totalHours,
    }));
  }, [profileData.charts, profileData.projects]);

  const filteredTasks = useMemo(() => {
    return (profileData.tasks || []).filter((t) => {
      const matchesSearch =
        t.title.toLowerCase().includes(taskSearch.toLowerCase()) ||
        (t.projectName && t.projectName.toLowerCase().includes(taskSearch.toLowerCase()));
      const stNum = parseTaskStatus(t.status);
      const matchesStatus =
        taskFilterStatus === "all" ||
        (taskFilterStatus === "Done" && stNum === 2) ||
        (taskFilterStatus === "InProgress" && stNum === 1) ||
        (taskFilterStatus === "Review" && stNum === 4) ||
        (taskFilterStatus === "Todo" && stNum === 0) ||
        (taskFilterStatus === "Overdue" && stNum === 3);
      return matchesSearch && matchesStatus;
    });
  }, [profileData.tasks, taskSearch, taskFilterStatus]);

  const handleCopyProfileLink = async () => {
    const publicPath = `/profile/${profileData.id}`;
    const fullUrl =
      typeof window !== "undefined" ? `${window.location.origin}${publicPath}` : publicPath;
    try {
      await navigator.clipboard.writeText(fullUrl);
      toast.success("Link profil berhasil disalin!");
    } catch {
      toast.info(`Link profil: ${fullUrl}`);
    }
  };

  return (
    <div className="mt-2 space-y-6 px-2 lg:px-6 pb-12">
      {/* Top Header & Breadcrumbs */}
      <div className="flex flex-col-reverse sm:flex-row items-start sm:items-center justify-between gap-3">
        <div className="flex items-center gap-2">
          <Button
            variant="outline"
            size="sm"
            onClick={() => router.push(backHref)}
            className="h-8 gap-1.5 text-xs text-gray-600 hover:text-indigo-600 dark:text-gray-300"
          >
            <ArrowLeft className="h-3.5 w-3.5" />
            <span>{backLabel}</span>
          </Button>
          <span className="text-gray-300 dark:text-gray-700">|</span>
          <span className="text-xs font-semibold text-gray-500 dark:text-gray-400">
            {headerTitle}
          </span>
        </div>

        <Breadcrumbs dividerType="chevron" items={breadcrumbItems} />
      </div>

      {/* Hero Panoramic Banner Card (Cover Diperbesar) */}
      <div className="rounded-2xl border border-card-border bg-card-surface-area overflow-hidden shadow-sm">
        {/* Large Cover Banner */}
        <div
          style={coverBgStyle}
          className={`w-full h-64 sm:h-72 md:h-80 lg:h-96 relative bg-gradient-to-r ${coverGradient} transition-all duration-500 flex items-end p-4 sm:p-6 overflow-hidden`}
        >
          <div className="absolute inset-0 bg-gradient-to-t from-black/65 via-black/20 to-transparent" />

          {/* Top Right Badges */}
          <div className="absolute top-4 right-4 z-10 flex flex-wrap items-center gap-2">
            <span className="inline-flex items-center gap-1.5 rounded-full bg-black/45 backdrop-blur-md px-3 py-1 text-xs font-semibold text-white/95 border border-white/20 shadow-xs">
              <LogIn className="h-3.5 w-3.5 text-emerald-400" />
              Login Terakhir: {formatLastLogin(profileData.lastLoginAt)}
            </span>
            <span className="inline-flex items-center gap-1.5 rounded-full bg-black/45 backdrop-blur-md px-3 py-1 text-xs font-semibold text-white/95 border border-white/20 shadow-xs">
              <Sparkles className="h-3.5 w-3.5 text-amber-400" />
              {profileData.companyName || "Holding Company"}
            </span>
          </div>
        </div>

        {/* Profile Identity & Quick Action Row */}
        <div className="px-5 pb-6 sm:px-8">
          <div className="flex flex-col lg:flex-row lg:items-end justify-between gap-4 -mt-14 sm:-mt-16 lg:-mt-20 mb-2">
            {/* Avatar & Main Info */}
            <div className="flex flex-col sm:flex-row items-center sm:items-end gap-4 text-center sm:text-left">
              {profileData.profilePictureUrl ? (
                <img
                  src={profileData.profilePictureUrl}
                  alt={profileData.fullName}
                  className="size-24 sm:size-32 rounded-2xl ring-4 ring-white dark:ring-gray-900 shadow-xl object-cover shrink-0 bg-white dark:bg-gray-900 relative z-10"
                />
              ) : (
                <div
                  style={{ backgroundColor: profileData.avatarColor || "#6366F1" }}
                  className="size-24 sm:size-32 rounded-2xl ring-4 ring-white dark:ring-gray-900 shadow-xl flex items-center justify-center text-white font-black text-3xl sm:text-4xl shrink-0 select-none relative z-10"
                >
                  {initials}
                </div>
              )}

              <div className="space-y-1.5 pt-1 sm:pb-1">
                <div className="flex flex-wrap items-center justify-center sm:justify-start gap-2">
                  <h1 className="text-xl sm:text-2xl font-black text-gray-900 dark:text-white">
                    {profileData.fullName}
                  </h1>
                  {profileData.isApproved && (
                    <span title="Akun Terverifikasi">
                      <CheckCircle2 className="h-5 w-5 text-emerald-500 shrink-0" />
                    </span>
                  )}
                  {profileData.isActive === false && (
                    <span className="rounded-full bg-slate-200 border border-slate-400 px-2.5 py-0.5 text-[10px] font-black text-slate-700 dark:bg-slate-800 dark:text-slate-300">
                      Resign
                    </span>
                  )}
                  {profileData.roles?.includes("Administrator") && (
                    <span className="rounded-full bg-primary-50 border border-primary-500/30 px-2 py-0.5 text-[10px] font-bold text-primary-700 dark:bg-primary-950/60 dark:border-primary-500/30 dark:text-primary-300">
                      Administrator
                    </span>
                  )}
                  {profileData.roles?.includes("Project Manager") &&
                    !profileData.roles?.includes("Administrator") && (
                      <span className="rounded-full bg-indigo-50 border border-indigo-500/30 px-2 py-0.5 text-[10px] font-bold text-indigo-700 dark:bg-indigo-950/60 dark:text-indigo-300">
                        Project Manager
                      </span>
                    )}
                </div>

                <p className="text-sm font-semibold text-gray-600 dark:text-gray-300">
                  {profileData.jobTitle}
                </p>

                <div className="flex flex-wrap items-center justify-center sm:justify-start gap-3 text-xs text-gray-500 dark:text-gray-400 pt-0.5">
                  <span className="flex items-center gap-1.5">
                    <Mail className="h-3.5 w-3.5 text-gray-400" />
                    {profileData.email}
                  </span>
                  {profileData.phoneNumber && (
                    <span className="flex items-center gap-1.5">
                      <Phone className="h-3.5 w-3.5 text-gray-400" />
                      {profileData.phoneNumber}
                    </span>
                  )}
                  <span className="flex items-center gap-1.5">
                    <Building className="h-3.5 w-3.5 text-primary-500" />
                    [{profileData.companyCode || "WCH"}] {profileData.companyName}
                  </span>
                  <span className="flex items-center gap-1.5 text-sky-600 dark:text-sky-400 font-medium">
                    <Clock className="h-3.5 w-3.5" />
                    Login terakhir: {formatLastLogin(profileData.lastLoginAt)}
                  </span>
                  {profileData.relationshipType &&
                    profileData.relationshipType !== "Internal" && (
                      <span className="rounded-full bg-indigo-50 px-2 py-0.5 text-[10px] font-bold text-indigo-700 dark:bg-indigo-950/60 dark:text-indigo-300">
                        {profileData.relationshipType}
                      </span>
                    )}
                </div>
              </div>
            </div>

            {/* Quick Actions */}
            <div className="flex items-center justify-center lg:justify-end gap-2 shrink-0 flex-wrap">
              {!isOwnProfile &&
                profileData.isApproved &&
                profileData.isActive !== false && (
                  <Button
                    size="sm"
                    onClick={() => router.push(`/messages?contactId=${profileData.id}`)}
                    className="gap-1.5 text-xs bg-indigo-600 text-white hover:bg-indigo-700"
                  >
                    <MessageSquare className="h-3.5 w-3.5" />
                    <span>Kirim Pesan</span>
                  </Button>
                )}

              {isOwnProfile && (
                <Link
                  href="/profile/account"
                  className="inline-flex items-center gap-1.5 rounded-xl border border-indigo-200 bg-indigo-50 px-3 py-1.5 text-xs font-semibold text-indigo-700 hover:bg-indigo-100 dark:border-indigo-800 dark:bg-indigo-950/50 dark:text-indigo-300 transition"
                >
                  <User className="h-3.5 w-3.5" />
                  <span>Kelola Profil Saya</span>
                </Link>
              )}

              <Button
                size="sm"
                variant="outline"
                onClick={handleCopyProfileLink}
                className="gap-1.5 text-xs"
              >
                <Share2 className="h-3.5 w-3.5" />
                <span>Salin Link Profil</span>
              </Button>

              {extraActions}
            </div>
          </div>
        </div>
      </div>

      {/* Summary Task KPI Cards Grid */}
      <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
        <div className="rounded-2xl border border-card-border bg-card-background p-4.5 shadow-2xs text-text-primary">
          <div className="flex items-center justify-between text-xs text-gray-400 mb-2">
            <span className="font-semibold uppercase tracking-wider text-[10px]">
              Summary Tugas
            </span>
            <CheckCircle2 className="h-4 w-4 text-emerald-500" />
          </div>
          <div className="flex items-baseline gap-2">
            <span className="text-2xl font-black text-text-primary">
              {profileData.kpi.completedTasks}
            </span>
            <span className="text-xs text-gray-400 font-semibold">
              / {profileData.kpi.totalTasks} selesai
            </span>
          </div>
          <div className="mt-2.5 space-y-1">
            <div className="flex items-center justify-between text-[10px] text-gray-500 font-semibold">
              <span>Tingkat Penyelesaian</span>
              <span>{profileData.kpi.completionRate}%</span>
            </div>
            <div className="h-1.5 w-full rounded-full bg-gray-100 overflow-hidden dark:bg-gray-800">
              <div
                className="h-full rounded-full bg-emerald-500 transition-all duration-500"
                style={{ width: `${profileData.kpi.completionRate}%` }}
              />
            </div>
          </div>
        </div>

        <div className="rounded-2xl border border-card-border bg-card-background p-4.5 shadow-2xs text-text-primary">
          <div className="flex items-center justify-between text-xs text-gray-400 mb-2">
            <span className="font-semibold uppercase tracking-wider text-[10px]">
              Proses & Antrean
            </span>
            <TrendingUp className="h-4 w-4 text-sky-500" />
          </div>
          <div className="flex items-baseline gap-2">
            <span className="text-2xl font-black text-sky-600 dark:text-sky-400">
              {profileData.kpi.inProgressTasks}
            </span>
            <span className="text-xs text-gray-400 font-semibold">dikerjakan</span>
          </div>
          <p className="mt-2.5 text-[11px] text-gray-400">
            {reviewTasksCount} review • {profileData.kpi.todoTasks} antrean (Todo)
          </p>
        </div>

        <div className="rounded-2xl border border-card-border bg-card-background p-4.5 shadow-2xs text-text-primary">
          <div className="flex items-center justify-between text-xs text-gray-400 mb-2">
            <span className="font-semibold uppercase tracking-wider text-[10px]">
              Overdue & Waktu
            </span>
            <AlertTriangle
              className={`h-4 w-4 ${
                overdueTasksCount > 0 ? "text-rose-500" : "text-emerald-500"
              }`}
            />
          </div>
          <div className="flex items-baseline gap-2">
            <span
              className={`text-2xl font-black ${
                overdueTasksCount > 0
                  ? "text-rose-600 dark:text-rose-400"
                  : "text-emerald-600 dark:text-emerald-400"
              }`}
            >
              {overdueTasksCount}
            </span>
            <span className="text-xs text-gray-400 font-semibold">terlambat</span>
          </div>
          <p className="mt-2.5 text-[11px] text-gray-400 flex items-center gap-1">
            <Timer className="h-3 w-3 text-indigo-500" />
            {profileData.kpi.totalHours.toFixed(1)} jam kerja tercatat
          </p>
        </div>

        <div className="rounded-2xl border border-card-border bg-card-background p-4.5 shadow-2xs text-text-primary">
          <div className="flex items-center justify-between text-xs text-gray-400 mb-2">
            <span className="font-semibold uppercase tracking-wider text-[10px]">
              Proyek & Login
            </span>
            <FolderGit2 className="h-4 w-4 text-purple-500" />
          </div>
          <div className="flex items-baseline gap-2">
            <span className="text-2xl font-black text-purple-600 dark:text-purple-400">
              {profileData.projects.length}
            </span>
            <span className="text-xs text-gray-400 font-semibold">proyek terlibat</span>
          </div>
          <p className="mt-2.5 text-[11px] text-gray-500 dark:text-gray-400 truncate">
            Login: {formatLastLogin(profileData.lastLoginAt)}
          </p>
        </div>
      </div>

      {/* Tabs Navigation */}
      <div className="border-b border-gray-200 dark:border-gray-800">
        <nav className="flex space-x-6 overflow-x-auto no-scrollbar">
          <button
            type="button"
            onClick={() => setActiveTab("overview")}
            className={`pb-3 text-xs sm:text-sm font-bold border-b-2 transition-all flex items-center gap-2 whitespace-nowrap ${
              activeTab === "overview"
                ? "border-primary-500 text-primary-500 dark:border-primary-400 dark:text-primary-400"
                : "border-transparent text-gray-500 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
            }`}
          >
            <LayoutDashboard className="h-4 w-4" />
            <span>Ringkasan & Grafik</span>
          </button>

          <button
            type="button"
            onClick={() => setActiveTab("tasks")}
            className={`pb-3 text-xs sm:text-sm font-bold border-b-2 transition-all flex items-center gap-2 whitespace-nowrap ${
              activeTab === "tasks"
                ? "border-primary-500 text-primary-500 dark:border-primary-400 dark:text-primary-400"
                : "border-transparent text-gray-500 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
            }`}
          >
            <Briefcase className="h-4 w-4" />
            <span>Kontribusi Tugas ({profileData.tasks.length})</span>
          </button>

          <button
            type="button"
            onClick={() => setActiveTab("projects")}
            className={`pb-3 text-xs sm:text-sm font-bold border-b-2 transition-all flex items-center gap-2 whitespace-nowrap ${
              activeTab === "projects"
                ? "border-primary-500 text-primary-500 dark:border-primary-400 dark:text-primary-400"
                : "border-transparent text-gray-500 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
            }`}
          >
            <FolderGit2 className="h-4 w-4" />
            <span>Portofolio Proyek ({profileData.projects.length})</span>
          </button>

          <button
            type="button"
            onClick={() => setActiveTab("timesheet")}
            className={`pb-3 text-xs sm:text-sm font-bold border-b-2 transition-all flex items-center gap-2 whitespace-nowrap ${
              activeTab === "timesheet"
                ? "border-primary-500 text-primary-500 dark:border-primary-400 dark:text-primary-400"
                : "border-transparent text-gray-500 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
            }`}
          >
            <Timer className="h-4 w-4" />
            <span>Sesi Kerja ({profileData.recentSessions.length})</span>
          </button>

          <button
            type="button"
            onClick={() => setActiveTab("career")}
            className={`pb-3 text-xs sm:text-sm font-bold border-b-2 transition-all flex items-center gap-2 whitespace-nowrap ${
              activeTab === "career"
                ? "border-primary-500 text-primary-500 dark:border-primary-400 dark:text-primary-400"
                : "border-transparent text-gray-500 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
            }`}
          >
            <Award className="h-4 w-4" />
            <span>Karir & Skill</span>
          </button>

          <button
            type="button"
            onClick={() => setActiveTab("corporate")}
            className={`pb-3 text-xs sm:text-sm font-bold border-b-2 transition-all flex items-center gap-2 whitespace-nowrap ${
              activeTab === "corporate"
                ? "border-primary-500 text-primary-500 dark:border-primary-400 dark:text-primary-400"
                : "border-transparent text-gray-500 hover:text-gray-700 dark:text-gray-400 dark:hover:text-gray-200"
            }`}
          >
            <Building className="h-4 w-4" />
            <span>Identitas Korporat</span>
          </button>
        </nav>
      </div>

      {/* Tab 0: Ringkasan Task, Proyek & Charts */}
      {activeTab === "overview" && (
        <div className="space-y-6">
          {/* Charts Grid */}
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-5">
            {/* Chart 1: Distribusi Status Task (Pie / Donut) */}
            <div className="lg:col-span-5 rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs space-y-4">
              <div className="flex items-center justify-between border-b border-gray-100 dark:border-gray-800 pb-3">
                <div className="flex items-center gap-2">
                  <div className="flex size-8 items-center justify-center rounded-lg bg-indigo-50 text-indigo-600 dark:bg-indigo-950/60 dark:text-indigo-400">
                    <PieChartIcon className="h-4 w-4" />
                  </div>
                  <div>
                    <h3 className="text-sm font-bold text-gray-900 dark:text-white">
                      Grafik Status Tugas
                    </h3>
                    <p className="text-[11px] text-gray-500">
                      Proporsi penyelesaian dari {profileData.kpi.totalTasks} tugas
                    </p>
                  </div>
                </div>
                <span className="rounded-full bg-emerald-50 dark:bg-emerald-950/50 px-2.5 py-0.5 text-xs font-bold text-emerald-700 dark:text-emerald-300">
                  {profileData.kpi.completionRate}% Selesai
                </span>
              </div>

              {statusChartData.length === 0 ? (
                <div className="h-56 flex items-center justify-center text-xs text-gray-400">
                  Belum ada data tugas untuk ditampilkan.
                </div>
              ) : (
                <div className="grid grid-cols-1 sm:grid-cols-2 items-center gap-3">
                  <div className="h-56 w-full">
                    <ResponsiveContainer width="100%" height="100%">
                      <PieChart>
                        <Pie
                          data={statusChartData}
                          dataKey="count"
                          nameKey="label"
                          cx="50%"
                          cy="50%"
                          innerRadius={48}
                          outerRadius={78}
                          paddingAngle={3}
                        >
                          {statusChartData.map((entry) => (
                            <Cell key={entry.status} fill={entry.color} />
                          ))}
                        </Pie>
                        <RechartsTooltip
                          formatter={(val: any, name: any) => [`${val} tugas`, String(name)]}
                        />
                      </PieChart>
                    </ResponsiveContainer>
                  </div>

                  <div className="space-y-2">
                    {statusChartData.map((item) => {
                      const pct =
                        profileData.kpi.totalTasks > 0
                          ? Math.round((item.count / profileData.kpi.totalTasks) * 100)
                          : 0;
                      return (
                        <div
                          key={item.status}
                          className="flex items-center justify-between text-xs p-2 rounded-lg bg-gray-50 dark:bg-gray-800/50"
                        >
                          <div className="flex items-center gap-2 min-w-0">
                            <span
                              className="size-2.5 rounded-full shrink-0"
                              style={{ backgroundColor: item.color }}
                            />
                            <span className="font-semibold text-gray-700 dark:text-gray-200 truncate">
                              {item.label}
                            </span>
                          </div>
                          <span className="font-mono font-bold text-gray-900 dark:text-white shrink-0">
                            {item.count} ({pct}%)
                          </span>
                        </div>
                      );
                    })}
                  </div>
                </div>
              )}
            </div>

            {/* Chart 2: Distribusi Tugas per Proyek (Stacked Bar Chart) */}
            <div className="lg:col-span-7 rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs space-y-4">
              <div className="flex items-center justify-between border-b border-gray-100 dark:border-gray-800 pb-3">
                <div className="flex items-center gap-2">
                  <div className="flex size-8 items-center justify-center rounded-lg bg-purple-50 text-purple-600 dark:bg-purple-950/60 dark:text-purple-400">
                    <BarChart3 className="h-4 w-4" />
                  </div>
                  <div>
                    <h3 className="text-sm font-bold text-gray-900 dark:text-white">
                      Grafik Tugas per Proyek
                    </h3>
                    <p className="text-[11px] text-gray-500">
                      Distribusi status tugas di setiap proyek yang diikuti
                    </p>
                  </div>
                </div>
                <span className="text-xs font-semibold text-gray-500">
                  {projectChartData.length} Proyek
                </span>
              </div>

              {projectChartData.length === 0 ? (
                <div className="h-56 flex items-center justify-center text-xs text-gray-400">
                  Belum ada kontribusi proyek untuk ditampilkan.
                </div>
              ) : (
                <div className="h-60 w-full">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart
                      data={projectChartData}
                      margin={{ top: 8, right: 16, left: 0, bottom: 20 }}
                    >
                      <CartesianGrid
                        strokeDasharray="3 3"
                        vertical={false}
                        stroke="#E5E7EB"
                        opacity={0.6}
                      />
                      <XAxis
                        dataKey="projectName"
                        tick={{ fontSize: 11, fill: "#6B7280" }}
                        interval={0}
                        tickLine={false}
                        angle={-12}
                        textAnchor="end"
                        height={40}
                      />
                      <YAxis
                        allowDecimals={false}
                        tick={{ fontSize: 11, fill: "#6B7280" }}
                        tickLine={false}
                        axisLine={false}
                      />
                      <RechartsTooltip />
                      <Legend wrapperStyle={{ fontSize: "11px", paddingTop: "6px" }} />
                      <Bar name="Selesai" dataKey="doneTasks" stackId="a" fill="#10B981" />
                      <Bar
                        name="Dikerjakan"
                        dataKey="inProgressTasks"
                        stackId="a"
                        fill="#3B82F6"
                      />
                      <Bar name="Review" dataKey="reviewTasks" stackId="a" fill="#8B5CF6" />
                      <Bar
                        name="Todo"
                        dataKey="todoTasks"
                        stackId="a"
                        fill="#6366F1"
                        radius={[6, 6, 0, 0]}
                      />
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              )}
            </div>
          </div>

          {/* Priority Chart + Active Projects Summary */}
          <div className="grid grid-cols-1 lg:grid-cols-12 gap-5">
            {/* Priority Breakdown Chart */}
            <div className="lg:col-span-5 rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs space-y-4">
              <div className="flex items-center gap-2 border-b border-gray-100 dark:border-gray-800 pb-3">
                <BarChart3 className="h-4 w-4 text-amber-500" />
                <div>
                  <h3 className="text-sm font-bold text-gray-900 dark:text-white">
                    Grafik Prioritas Tugas
                  </h3>
                  <p className="text-[11px] text-gray-500">
                    Beban tugas berdasarkan tingkat urgensi
                  </p>
                </div>
              </div>

              {profileData.kpi.totalTasks === 0 ? (
                <div className="h-44 flex items-center justify-center text-xs text-gray-400">
                  Belum ada tugas.
                </div>
              ) : (
                <div className="h-48 w-full">
                  <ResponsiveContainer width="100%" height="100%">
                    <BarChart
                      data={priorityChartData}
                      margin={{ top: 8, right: 12, left: -12, bottom: 4 }}
                    >
                      <CartesianGrid
                        strokeDasharray="3 3"
                        vertical={false}
                        stroke="#E5E7EB"
                        opacity={0.5}
                      />
                      <XAxis
                        dataKey="label"
                        tick={{ fontSize: 11, fill: "#6B7280" }}
                        tickLine={false}
                      />
                      <YAxis
                        allowDecimals={false}
                        tick={{ fontSize: 11, fill: "#6B7280" }}
                        tickLine={false}
                        axisLine={false}
                      />
                      <RechartsTooltip
                        formatter={(val: any) => [`${val} tugas`, "Jumlah"]}
                      />
                      <Bar dataKey="count" radius={[6, 6, 0, 0]}>
                        {priorityChartData.map((entry) => (
                          <Cell key={entry.priority} fill={entry.color} />
                        ))}
                      </Bar>
                    </BarChart>
                  </ResponsiveContainer>
                </div>
              )}
            </div>

            {/* Ringkasan Proyek */}
            <div className="lg:col-span-7 rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs space-y-4">
              <div className="flex items-center justify-between border-b border-gray-100 dark:border-gray-800 pb-3">
                <div className="flex items-center gap-2">
                  <FolderGit2 className="h-4 w-4 text-purple-500" />
                  <div>
                    <h3 className="text-sm font-bold text-gray-900 dark:text-white">
                      Proyek yang Dikerjakan
                    </h3>
                    <p className="text-[11px] text-gray-500">
                      Ringkasan progres tugas dan jam log per proyek
                    </p>
                  </div>
                </div>
                {profileData.projects.length > 0 && (
                  <button
                    type="button"
                    onClick={() => setActiveTab("projects")}
                    className="text-xs font-semibold text-indigo-600 hover:underline dark:text-indigo-400"
                  >
                    Lihat Semua
                  </button>
                )}
              </div>

              {profileData.projects.length === 0 ? (
                <div className="py-12 text-center text-xs text-gray-400">
                  Belum ada proyek yang dikerjakan.
                </div>
              ) : (
                <div className="space-y-3 max-h-60 overflow-y-auto pr-1">
                  {profileData.projects.map((proj) => {
                    const pct =
                      proj.progressPercent ??
                      (proj.totalTasks > 0
                        ? Math.round((proj.completedTasks / proj.totalTasks) * 100)
                        : 0);
                    return (
                      <div
                        key={proj.id}
                        className="rounded-xl border border-gray-100 dark:border-gray-800 bg-gray-50/70 dark:bg-gray-800/40 p-3 space-y-2"
                      >
                        <div className="flex items-center justify-between gap-2">
                          <div className="flex items-center gap-2 min-w-0">
                            <span
                              className="size-3 rounded-full shrink-0"
                              style={{ backgroundColor: proj.color || "#6366F1" }}
                            />
                            <span className="font-bold text-xs text-gray-900 dark:text-white truncate">
                              {proj.name}
                            </span>
                            {proj.clientName && (
                              <span className="text-[10px] text-gray-400 truncate">
                                • {proj.clientName}
                              </span>
                            )}
                          </div>
                          <div className="flex items-center gap-2 shrink-0 text-[11px]">
                            <span className="font-semibold text-gray-700 dark:text-gray-300">
                              {proj.completedTasks}/{proj.totalTasks} tugas
                            </span>
                            <span className="font-bold text-sky-600 dark:text-sky-400">
                              {proj.totalHours.toFixed(1)}j
                            </span>
                          </div>
                        </div>
                        <div className="h-1.5 w-full rounded-full bg-gray-200 dark:bg-gray-700 overflow-hidden">
                          <div
                            className="h-full rounded-full transition-all duration-500"
                            style={{
                              width: `${pct}%`,
                              backgroundColor: proj.color || "#6366F1",
                            }}
                          />
                        </div>
                      </div>
                    );
                  })}
                </div>
              )}
            </div>
          </div>
        </div>
      )}

      {/* Tab 1: Kontribusi Tugas */}
      {activeTab === "tasks" && (
        <div className="space-y-4">
          <div className="flex flex-col sm:flex-row items-center justify-between gap-3">
            <div className="flex items-center gap-1.5 flex-wrap w-full sm:w-auto">
              {(["all", "InProgress", "Review", "Done", "Todo", "Overdue"] as const).map(
                (st) => (
                  <button
                    key={st}
                    type="button"
                    onClick={() => setTaskFilterStatus(st)}
                    className={`rounded-full px-3 py-1 text-xs font-semibold transition ${
                      taskFilterStatus === st
                        ? "bg-primary-500 text-white shadow-2xs"
                        : "bg-gray-100 text-gray-600 hover:bg-gray-200 dark:bg-gray-800 dark:text-gray-300"
                    }`}
                  >
                    {st === "all"
                      ? "Semua Tugas"
                      : st === "Done"
                      ? "Selesai"
                      : st === "InProgress"
                      ? "Sedang Dikerjakan"
                      : st === "Review"
                      ? "Review"
                      : st === "Overdue"
                      ? "Terlambat"
                      : "Antrean (Todo)"}
                  </button>
                )
              )}
            </div>

            <div className="relative w-full sm:w-64">
              <Search className="pointer-events-none absolute left-3 top-1/2 h-3.5 w-3.5 -translate-y-1/2 text-gray-400" />
              <Input
                placeholder="Cari judul tugas / proyek..."
                value={taskSearch}
                onChange={(e) => setTaskSearch(e.target.value)}
                className="pl-8 text-xs w-full"
              />
            </div>
          </div>

          <div className="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-4">
            {filteredTasks.map((t) => (
              <div
                key={t.id}
                className="group rounded-2xl border border-card-border bg-card-background p-4.5 shadow-2xs hover:shadow-md transition text-text-primary flex flex-col justify-between"
              >
                <div>
                  <div className="flex items-center justify-between gap-2 mb-2">
                    {t.projectName ? (
                      <span
                        className="inline-flex items-center gap-1 rounded-md px-2 py-0.5 text-[10px] font-bold text-white shadow-2xs"
                        style={{ backgroundColor: t.projectColor || "#6366F1" }}
                      >
                        {t.projectName}
                      </span>
                    ) : (
                      <span className="text-[10px] text-gray-400 font-semibold">Umum</span>
                    )}

                    {(() => {
                      const stNum = parseTaskStatus(t.status);
                      const stInfo = TASK_STATUS_LABELS[stNum] || TASK_STATUS_LABELS[0];
                      return (
                        <span
                          className={`rounded-full px-2 py-0.5 text-[10px] font-bold ${
                            stNum === 2
                              ? "bg-emerald-100 text-emerald-800 dark:bg-emerald-950 dark:text-emerald-300"
                              : stNum === 1
                              ? "bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-300"
                              : stNum === 3
                              ? "bg-rose-100 text-rose-800 dark:bg-rose-950 dark:text-rose-300"
                              : stNum === 4
                              ? "bg-purple-100 text-purple-800 dark:bg-purple-950 dark:text-purple-300"
                              : "bg-gray-100 text-gray-700 dark:bg-gray-800 dark:text-gray-300"
                          }`}
                        >
                          {stInfo.label}
                        </span>
                      );
                    })()}
                  </div>

                  <h3 className="font-bold text-sm text-gray-900 dark:text-white line-clamp-2 leading-snug">
                    {t.title}
                  </h3>

                  {t.description && (
                    <p className="mt-1.5 text-xs text-gray-500 dark:text-gray-400 line-clamp-2 leading-relaxed">
                      {t.description}
                    </p>
                  )}
                </div>

                <div className="mt-4 pt-3 border-t border-gray-100 dark:border-gray-800 space-y-2">
                  <div className="flex items-center justify-between text-[11px] text-gray-400">
                    <span className="flex items-center gap-1">
                      <Calendar className="h-3 w-3" />
                      {t.dueDate
                        ? new Date(t.dueDate).toLocaleDateString("id-ID")
                        : "Tanpa batas"}
                    </span>
                    <span className="font-semibold text-gray-700 dark:text-gray-300">
                      Progress: {t.progress}%
                    </span>
                  </div>

                  <div className="h-1.5 w-full rounded-full bg-gray-100 overflow-hidden dark:bg-gray-800">
                    <div
                      className={`h-full rounded-full transition-all duration-300 ${
                        parseTaskStatus(t.status) === 2 ? "bg-emerald-500" : "bg-indigo-600"
                      }`}
                      style={{ width: `${t.progress}%` }}
                    />
                  </div>
                </div>
              </div>
            ))}

            {filteredTasks.length === 0 && (
              <div className="col-span-full py-16 text-center text-xs text-gray-400 border border-dashed border-gray-200 rounded-2xl dark:border-gray-800">
                Tidak ada tugas yang sesuai dengan filter pencarian saat ini.
              </div>
            )}
          </div>
        </div>
      )}

      {/* Tab 2: Portofolio Proyek */}
      {activeTab === "projects" && (
        <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-3 gap-4">
          {profileData.projects.map((proj) => {
            const pct =
              proj.progressPercent ??
              (proj.totalTasks > 0
                ? Math.round((proj.completedTasks / proj.totalTasks) * 100)
                : 0);
            return (
              <div
                key={proj.id}
                className="rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs hover:shadow-md transition text-text-primary flex flex-col justify-between"
              >
                <div>
                  <div className="flex items-center justify-between gap-2 mb-2">
                    <div className="flex items-center gap-2">
                      <span
                        className="size-3 rounded-full"
                        style={{ backgroundColor: proj.color || "#6366F1" }}
                      />
                      <span className="text-xs font-bold text-gray-400 uppercase tracking-wider">
                        {proj.clientName || "Internal"}
                      </span>
                    </div>
                    <span className="rounded-full bg-gray-100 px-2 py-0.5 text-[10px] font-bold text-gray-700 dark:bg-gray-800 dark:text-gray-300">
                      {proj.status}
                    </span>
                  </div>

                  <h3 className="font-bold text-base text-gray-900 dark:text-white leading-snug">
                    {proj.name}
                  </h3>

                  {proj.description && (
                    <p className="mt-1.5 text-xs text-gray-500 dark:text-gray-400 line-clamp-2">
                      {proj.description}
                    </p>
                  )}
                </div>

                <div className="mt-5 pt-3.5 border-t border-gray-100 dark:border-gray-800 space-y-2.5">
                  <div className="space-y-1">
                    <div className="flex justify-between text-[10px] font-semibold text-gray-500">
                      <span>Progres Tugas</span>
                      <span>{pct}%</span>
                    </div>
                    <div className="h-1.5 w-full rounded-full bg-gray-100 dark:bg-gray-800 overflow-hidden">
                      <div
                        className="h-full rounded-full"
                        style={{
                          width: `${pct}%`,
                          backgroundColor: proj.color || "#6366F1",
                        }}
                      />
                    </div>
                  </div>

                  <div className="grid grid-cols-2 gap-2 text-center text-xs">
                    <div className="rounded-xl bg-gray-50 p-2 dark:bg-gray-800/60">
                      <span className="text-[10px] text-gray-400 block">Tugas Pengguna</span>
                      <span className="font-bold text-gray-900 dark:text-white">
                        {proj.completedTasks} / {proj.totalTasks}
                      </span>
                    </div>
                    <div className="rounded-xl bg-gray-50 p-2 dark:bg-gray-800/60">
                      <span className="text-[10px] text-gray-400 block">Jam Log Anggota</span>
                      <span className="font-bold text-sky-600 dark:text-sky-400">
                        {proj.totalHours.toFixed(1)}j
                      </span>
                    </div>
                  </div>

                  {proj.deadline && (
                    <p className="text-[10px] text-gray-400 text-center pt-1">
                      Target Selesai: {new Date(proj.deadline).toLocaleDateString("id-ID")}
                    </p>
                  )}
                </div>
              </div>
            );
          })}

          {profileData.projects.length === 0 && (
            <div className="col-span-full py-16 text-center text-xs text-gray-400 border border-dashed border-gray-200 rounded-2xl dark:border-gray-800">
              Belum ada proyek yang dikerjakan oleh pengguna ini.
            </div>
          )}
        </div>
      )}

      {/* Tab 3: Sesi Kerja Timesheet */}
      {activeTab === "timesheet" && (
        <div className="rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs text-text-primary">
          <div className="flex items-center justify-between pb-3 border-b border-gray-100 dark:border-gray-800 mb-4">
            <div>
              <h3 className="font-bold text-sm text-gray-900 dark:text-white">
                Riwayat Sesi Kerja Terbaru
              </h3>
              <p className="text-xs text-gray-500">
                20 sesi log pengerjaan tugas terakhir yang tercatat di sistem.
              </p>
            </div>
            <span className="text-xs font-bold text-sky-600 dark:text-sky-400 bg-sky-50 dark:bg-sky-950/60 px-3 py-1 rounded-full">
              Total: {profileData.kpi.totalHours.toFixed(1)} Jam
            </span>
          </div>

          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="bg-gray-50 dark:bg-gray-800/50 text-[10px] uppercase font-bold text-gray-400">
                <tr>
                  <th className="py-2.5 px-3 rounded-l-lg">Tugas & Proyek</th>
                  <th className="py-2.5 px-3">Mulai</th>
                  <th className="py-2.5 px-3">Selesai</th>
                  <th className="py-2.5 px-3">Durasi</th>
                  <th className="py-2.5 px-3 rounded-r-lg">Catatan</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100 dark:divide-gray-800">
                {profileData.recentSessions.map((s) => (
                  <tr
                    key={s.id}
                    className="hover:bg-gray-50/50 dark:hover:bg-gray-800/40 transition"
                  >
                    <td className="py-3 px-3">
                      <div className="font-semibold text-gray-900 dark:text-white">
                        {s.taskTitle}
                      </div>
                      {s.projectName && (
                        <span
                          className="inline-block mt-0.5 rounded px-1.5 py-0.2 text-[9px] font-bold text-white shadow-2xs"
                          style={{ backgroundColor: s.projectColor || "#6366F1" }}
                        >
                          {s.projectName}
                        </span>
                      )}
                    </td>
                    <td className="py-3 px-3 text-gray-500 font-mono text-[11px]">
                      {new Date(s.startTime).toLocaleString("id-ID", {
                        day: "numeric",
                        month: "short",
                        hour: "2-digit",
                        minute: "2-digit",
                      })}
                    </td>
                    <td className="py-3 px-3 text-gray-500 font-mono text-[11px]">
                      {s.endTime
                        ? new Date(s.endTime).toLocaleString("id-ID", {
                            day: "numeric",
                            month: "short",
                            hour: "2-digit",
                            minute: "2-digit",
                          })
                        : "Aktif"}
                    </td>
                    <td className="py-3 px-3 font-bold text-indigo-600 dark:text-indigo-400">
                      {s.durationHours.toFixed(2)} jam
                    </td>
                    <td className="py-3 px-3 text-gray-400 italic max-w-xs truncate">
                      {s.notes || "-"}
                    </td>
                  </tr>
                ))}

                {profileData.recentSessions.length === 0 && (
                  <tr>
                    <td colSpan={5} className="py-8 text-center text-xs text-gray-400">
                      Belum ada sesi kerja yang tercatat.
                    </td>
                  </tr>
                )}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {/* Tab 4: Data Pribadi, Karir Timeline & Skill */}
      {activeTab === "career" && (
        <div className="space-y-6">
          <div className="rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs text-text-primary space-y-4">
            <h3 className="font-bold text-sm text-text-primary flex items-center gap-2">
              <User className="h-4 w-4 text-primary-500" />
              Data Pribadi
            </h3>
            <PersonalInfoSummaryGrid
              gender={profileData.gender}
              religion={profileData.religion}
              hobby={profileData.hobby}
            />
          </div>

          <div className="rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs text-text-primary space-y-4">
            <div className="flex items-center justify-between border-b border-gray-100 dark:border-gray-800 pb-3">
              <h3 className="font-bold text-sm text-text-primary flex items-center gap-2">
                <Briefcase className="h-4 w-4 text-primary-500" />
                Timeline Karir Pekerjaan ({profileData.careers?.length || 0})
              </h3>
            </div>
            <CareerTimeline
              careers={profileData.careers || []}
              emptyMessage="Pengguna ini belum menambahkan riwayat karir pekerjaan."
            />
          </div>

          <div className="rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs text-text-primary space-y-4">
            <div className="flex items-center justify-between border-b border-gray-100 dark:border-gray-800 pb-3">
              <h3 className="font-bold text-sm text-text-primary flex items-center gap-2">
                <Award className="h-4 w-4 text-primary-500" />
                Skill & Keahlian ({profileData.skills?.length || 0} / 10)
              </h3>
            </div>
            <SkillsProgressList
              skills={profileData.skills || []}
              emptyMessage="Pengguna ini belum menambahkan daftar skill."
            />
          </div>
        </div>
      )}

      {/* Tab 5: Identitas Korporat & Aktivitas Login */}
      {activeTab === "corporate" && (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          <div className="rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs text-text-primary space-y-4">
            <h3 className="font-bold text-sm text-text-primary flex items-center gap-2">
              <Building className="h-4 w-4 text-primary-500" />
              Afiliasi Perusahaan & Tenant
            </h3>

            <div className="space-y-3 text-xs">
              <div className="p-3 rounded-xl bg-gray-50 dark:bg-gray-800/50 border border-gray-100 dark:border-gray-800">
                <span className="text-[10px] text-gray-400 block mb-0.5">Entitas Usaha</span>
                <p className="font-bold text-gray-900 dark:text-white">
                  {profileData.companyName || "Holding Company"}
                </p>
                <p className="text-[11px] text-primary-500 font-semibold">
                  Kode Tenant: [{profileData.companyCode || "WCH"}]
                </p>
              </div>

              <div className="p-3 rounded-xl bg-gray-50 dark:bg-gray-800/50 border border-gray-100 dark:border-gray-800">
                <span className="text-[10px] text-gray-400 block mb-0.5">
                  Spesialisasi & Jabatan
                </span>
                <p className="font-bold text-gray-900 dark:text-white">
                  {profileData.jobTitle}
                </p>
              </div>

              <div className="p-3 rounded-xl bg-gray-50 dark:bg-gray-800/50 border border-gray-100 dark:border-gray-800">
                <span className="text-[10px] text-gray-400 block mb-0.5">
                  Login Terakhir
                </span>
                <p className="font-bold text-sky-600 dark:text-sky-400">
                  {formatLastLogin(profileData.lastLoginAt)}
                </p>
              </div>

              <div className="p-3 rounded-xl bg-gray-50 dark:bg-gray-800/50 border border-gray-100 dark:border-gray-800">
                <span className="text-[10px] text-gray-400 block mb-0.5">
                  Tanggal Terdaftar
                </span>
                <p className="font-bold text-gray-900 dark:text-white">
                  {new Date(profileData.createdAt).toLocaleDateString("id-ID", {
                    day: "numeric",
                    month: "long",
                    year: "numeric",
                  })}
                </p>
              </div>
            </div>
          </div>

          <div className="rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs text-text-primary space-y-4">
            <h3 className="font-bold text-sm text-text-primary flex items-center gap-2">
              <ShieldCheck className="h-4 w-4 text-primary-500" />
              Hak Akses & Status Keamanan
            </h3>

            <div className="space-y-3 text-xs">
              <div className="p-3 rounded-xl bg-gray-50 dark:bg-gray-800/50 border border-gray-100 dark:border-gray-800">
                <span className="text-[10px] text-gray-400 block mb-0.5">
                  Status Persetujuan
                </span>
                <span
                  className={`inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-xs font-bold ${
                    profileData.isApproved
                      ? "bg-emerald-100 text-emerald-800 dark:bg-emerald-950 dark:text-emerald-300"
                      : "bg-amber-100 text-amber-800 dark:bg-amber-950 dark:text-amber-300"
                  }`}
                >
                  {profileData.isApproved
                    ? "Disetujui & Aktif"
                    : "Menunggu Persetujuan Admin"}
                </span>
              </div>

              <div className="p-3 rounded-xl bg-gray-50 dark:bg-gray-800/50 border border-gray-100 dark:border-gray-800">
                <span className="text-[10px] text-gray-400 block mb-0.5">Peran Otorisasi</span>
                <div className="flex flex-wrap gap-1.5 mt-1">
                  {profileData.roles?.map((r) => (
                    <span
                      key={r}
                      className="rounded-md bg-primary-50 border border-primary-500/30 px-2 py-0.5 text-xs font-semibold text-primary-700 dark:bg-primary-950/60 dark:border-primary-500/30 dark:text-primary-300"
                    >
                      {r}
                    </span>
                  ))}
                </div>
              </div>

              <div className="p-3 rounded-xl bg-gray-50 dark:bg-gray-800/50 border border-gray-100 dark:border-gray-800">
                <span className="text-[10px] text-gray-400 block mb-0.5">
                  Identifikasi Unik Sistem
                </span>
                <p className="font-mono text-[11px] text-gray-600 dark:text-gray-400">
                  {profileData.id}
                </p>
              </div>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
