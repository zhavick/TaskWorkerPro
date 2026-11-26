"use client";

import React, { useState, useEffect, useMemo } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import { cn } from "@/utils/cn";
import {
  Trophy,
  Coins,
  Award,
  DollarSign,
  Wallet,
  TrendingUp,
  AlertCircle,
  CheckCircle2,
  RefreshCw,
  Save,
  Sparkles,
  ArrowRight,
  ShieldCheck,
  HelpCircle,
  BarChart3,
  Users,
  Settings2,
  Calendar,
  Gift,
  Flame,
  Check,
} from "lucide-react";
import { Button } from "@/components/tailgrids/core/button";
import { Input } from "@/components/tailgrids/core/input";
import { toast } from "sonner";
import Link from "next/link";

export interface GamificationConfigData {
  pointRupiahValue: number;
  pointReferenceBase: number;
  pointReferenceRupiah: number;
  monthlyClaimBudget: number;
  minClaimPoints: number;
  maxClaimPointsPerTx: number;
  dailyCheckInPoints: number;
  monthlyMilestonePoints: number;
  enableRewardClaims: boolean;
  totalClaimsCount: number;
  totalPointsClaimed: number;
  totalApprovedAmount: number;
  totalPendingAmount: number;
  totalSpentMonth: number;
  remainingMonthlyBudget: number;
  budgetUtilizationPercent: number;
  requireMonthlyLoginForBadgeUnlock?: boolean;
  monthlyBadgeUnlockDaysThreshold?: number;
  badgeDirectPointsEnabled?: boolean;
}

export interface RecentClaimLog {
  id: number;
  userId: string;
  userName: string;
  rewardItemId: number;
  rewardName: string;
  pointsSpent: number;
  rupiahEquivalent: number;
  status: "Pending" | "Approved" | "Rejected";
  userNotes?: string;
  adminNotes?: string;
  claimedAt: string;
  processedAt?: string;
  processedByName?: string;
}

const POINT_RATE_PRESETS = [
  { label: "10 Poin = Rp 100 (Acuan Default: Rp 10/poin)", base: 10, rupiah: 100 },
  { label: "10 Poin = Rp 250 (Rp 25/poin)", base: 10, rupiah: 250 },
  { label: "10 Poin = Rp 500 (Rp 50/poin)", base: 10, rupiah: 500 },
  { label: "10 Poin = Rp 1.000 (Rp 100/poin)", base: 10, rupiah: 1000 },
  { label: "1 Poin = Rp 100 (Rp 100/poin)", base: 1, rupiah: 100 },
];

const BUDGET_PRESETS = [
  { label: "Rp 1 Juta", value: 1000000 },
  { label: "Rp 2,5 Juta", value: 2500000 },
  { label: "Rp 5 Juta", value: 5000000 },
  { label: "Rp 10 Juta", value: 10000000 },
  { label: "Rp 25 Juta", value: 25000000 },
];

export function GamificationSettingsManager() {
  const queryClient = useQueryClient();

  // Form states
  const [pointReferenceBase, setPointReferenceBase] = useState<number>(10);
  const [pointReferenceRupiah, setPointReferenceRupiah] = useState<number>(100);
  const [monthlyClaimBudget, setMonthlyClaimBudget] = useState<number>(5000000);
  const [minClaimPoints, setMinClaimPoints] = useState<number>(10);
  const [maxClaimPointsPerTx, setMaxClaimPointsPerTx] = useState<number>(1000);
  const [dailyCheckInPoints, setDailyCheckInPoints] = useState<number>(10);
  const [monthlyMilestonePoints, setMonthlyMilestonePoints] = useState<number>(500);
  const [enableRewardClaims, setEnableRewardClaims] = useState<boolean>(true);
  const [requireMonthlyLoginForBadgeUnlock, setRequireMonthlyLoginForBadgeUnlock] = useState<boolean>(true);
  const [monthlyBadgeUnlockDaysThreshold, setMonthlyBadgeUnlockDaysThreshold] = useState<number>(22);
  const [badgeDirectPointsEnabled, setBadgeDirectPointsEnabled] = useState<boolean>(false);

  // Live simulator state
  const [simulatorPoints, setSimulatorPoints] = useState<number>(100);

  // Fetch gamification config
  const {
    data: configData,
    isLoading: isLoadingConfig,
    isFetching: isFetchingConfig,
    refetch: refetchConfig,
  } = useQuery<GamificationConfigData>({
    queryKey: ["gamificationConfig"],
    queryFn: async () => {
      const res = await apiClient.get("/gamification/config");
      return res.data?.data;
    },
  });

  // Fetch recent claims
  const {
    data: adminClaims = [],
    isLoading: isLoadingClaims,
    refetch: refetchClaims,
  } = useQuery<RecentClaimLog[]>({
    queryKey: ["gamificationAdminClaimsList"],
    queryFn: async () => {
      const res = await apiClient.get("/gamification/admin/claims");
      return res.data?.data || [];
    },
  });

  // Sync state when data is loaded
  useEffect(() => {
    if (configData) {
      setPointReferenceBase(configData.pointReferenceBase || 10);
      setPointReferenceRupiah(configData.pointReferenceRupiah || 100);
      setMonthlyClaimBudget(configData.monthlyClaimBudget || 5000000);
      setMinClaimPoints(configData.minClaimPoints ?? 10);
      setMaxClaimPointsPerTx(configData.maxClaimPointsPerTx ?? 1000);
      setDailyCheckInPoints(configData.dailyCheckInPoints ?? 10);
      setMonthlyMilestonePoints(configData.monthlyMilestonePoints ?? 500);
      setEnableRewardClaims(configData.enableRewardClaims ?? true);
      setRequireMonthlyLoginForBadgeUnlock(configData.requireMonthlyLoginForBadgeUnlock ?? true);
      setMonthlyBadgeUnlockDaysThreshold(configData.monthlyBadgeUnlockDaysThreshold ?? 22);
      setBadgeDirectPointsEnabled(configData.badgeDirectPointsEnabled ?? false);
    }
  }, [configData]);

  // Calculated rate
  const currentRatePerPoint =
    pointReferenceBase > 0 ? pointReferenceRupiah / pointReferenceBase : 10;
  const simulatedRupiah = Math.round(simulatorPoints * currentRatePerPoint);

  // Compute dirty state
  const isDirty = useMemo(() => {
    if (!configData) return false;
    return (
      pointReferenceBase !== (configData.pointReferenceBase || 10) ||
      pointReferenceRupiah !== (configData.pointReferenceRupiah || 100) ||
      monthlyClaimBudget !== (configData.monthlyClaimBudget || 5000000) ||
      minClaimPoints !== (configData.minClaimPoints ?? 10) ||
      maxClaimPointsPerTx !== (configData.maxClaimPointsPerTx ?? 1000) ||
      dailyCheckInPoints !== (configData.dailyCheckInPoints ?? 10) ||
      monthlyMilestonePoints !== (configData.monthlyMilestonePoints ?? 500) ||
      enableRewardClaims !== (configData.enableRewardClaims ?? true) ||
      requireMonthlyLoginForBadgeUnlock !== (configData.requireMonthlyLoginForBadgeUnlock ?? true) ||
      monthlyBadgeUnlockDaysThreshold !== (configData.monthlyBadgeUnlockDaysThreshold ?? 22) ||
      badgeDirectPointsEnabled !== (configData.badgeDirectPointsEnabled ?? false)
    );
  }, [
    configData,
    pointReferenceBase,
    pointReferenceRupiah,
    monthlyClaimBudget,
    minClaimPoints,
    maxClaimPointsPerTx,
    dailyCheckInPoints,
    monthlyMilestonePoints,
    enableRewardClaims,
    requireMonthlyLoginForBadgeUnlock,
    monthlyBadgeUnlockDaysThreshold,
    badgeDirectPointsEnabled,
  ]);

  const handleResetGamification = () => {
    if (configData) {
      setPointReferenceBase(configData.pointReferenceBase || 10);
      setPointReferenceRupiah(configData.pointReferenceRupiah || 100);
      setMonthlyClaimBudget(configData.monthlyClaimBudget || 5000000);
      setMinClaimPoints(configData.minClaimPoints ?? 10);
      setMaxClaimPointsPerTx(configData.maxClaimPointsPerTx ?? 1000);
      setDailyCheckInPoints(configData.dailyCheckInPoints ?? 10);
      setMonthlyMilestonePoints(configData.monthlyMilestonePoints ?? 500);
      setEnableRewardClaims(configData.enableRewardClaims ?? true);
      setRequireMonthlyLoginForBadgeUnlock(configData.requireMonthlyLoginForBadgeUnlock ?? true);
      setMonthlyBadgeUnlockDaysThreshold(configData.monthlyBadgeUnlockDaysThreshold ?? 22);
      setBadgeDirectPointsEnabled(configData.badgeDirectPointsEnabled ?? false);
      toast.info("Pengaturan gamifikasi dikembalikan ke nilai semula.");
    }
  };

  // Save mutation
  const saveMutation = useMutation({
    mutationFn: async () => {
      const payload = {
        pointReferenceBase,
        pointReferenceRupiah,
        pointRupiahValue: currentRatePerPoint,
        monthlyClaimBudget,
        minClaimPoints,
        maxClaimPointsPerTx,
        dailyCheckInPoints,
        monthlyMilestonePoints,
        enableRewardClaims,
        requireMonthlyLoginForBadgeUnlock,
        monthlyBadgeUnlockDaysThreshold,
        badgeDirectPointsEnabled,
      };
      const res = await apiClient.put("/gamification/config", payload);
      return res.data;
    },
    onSuccess: (data) => {
      toast.success(
        data?.message || "Konfigurasi gamifikasi dan nilai tukar poin berhasil disimpan!"
      );
      queryClient.invalidateQueries({ queryKey: ["gamificationConfig"] });
      queryClient.invalidateQueries({ queryKey: ["gamificationRewards"] });
      queryClient.invalidateQueries({ queryKey: ["gamificationAdminClaims"] });
      queryClient.invalidateQueries({ queryKey: ["gamificationStatus"] });
      queryClient.invalidateQueries({ queryKey: ["gamificationBadges"] });
      refetchConfig();
      refetchClaims();
    },
    onError: (err: any) => {
      const errMsg =
        err?.response?.data?.message || err?.message || "Gagal menyimpan konfigurasi gamifikasi.";
      toast.error(errMsg);
    },
  });

  const formatRp = (num: number) => {
    return new Intl.NumberFormat("id-ID", {
      style: "currency",
      currency: "IDR",
      maximumFractionDigits: 0,
    }).format(num || 0);
  };

  const utilizationPercent = configData?.budgetUtilizationPercent || 0;
  const isBudgetCritical = utilizationPercent >= 90;
  const isBudgetWarning = utilizationPercent >= 75 && utilizationPercent < 90;

  return (
    <div className="space-y-6">
      {/* Top Banner / Hero */}
      <div className="relative overflow-hidden rounded-2xl border border-indigo-200/60 bg-linear-to-br from-indigo-50/70 via-purple-50/40 to-white p-6 shadow-2xs dark:border-indigo-900/40 dark:from-indigo-950/30 dark:via-purple-950/20 dark:to-gray-900">
        <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div className="flex items-start gap-4">
            <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-indigo-600 text-white shadow-md shadow-indigo-500/25">
              <Trophy className="h-6 w-6" />
            </div>
            <div className="space-y-1">
              <div className="flex items-center gap-2">
                <h2 className="text-xl font-bold tracking-tight text-gray-900 dark:text-white">
                  Konfigurasi Gamifikasi, Nilai Poin & Pengeluaran Klaim
                </h2>
                <span className="inline-flex items-center gap-1 rounded-full bg-indigo-100 px-2.5 py-0.5 text-xs font-semibold text-indigo-700 dark:bg-indigo-950/80 dark:text-indigo-300">
                  <Coins className="h-3.5 w-3.5" />
                  Poin Reward
                </span>
              </div>
              <p className="text-xs text-gray-500 dark:text-gray-400">
                Atur nilai tukar poin ke Rupiah secara dinamis, batas anggaran klaim bulanan, kuota
                transaksi, serta pantau realisasi total pengeluaran klaim secara transparan.
              </p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={() => {
                refetchConfig();
                refetchClaims();
                toast.info("Memperbarui data konfigurasi gamifikasi...");
              }}
              disabled={isFetchingConfig}
              className="gap-1.5 text-xs text-gray-700 dark:text-gray-200"
            >
              <RefreshCw className={`h-3.5 w-3.5 ${isFetchingConfig ? "animate-spin" : ""}`} />
              Segarkan
            </Button>

            <Link href="/gamification">
              <Button
                variant="outline"
                size="sm"
                className="gap-1.5 text-xs text-indigo-600 border-indigo-200 hover:bg-indigo-50 dark:border-indigo-800 dark:text-indigo-400 dark:hover:bg-indigo-950/50"
              >
                <Gift className="h-3.5 w-3.5" />
                Buka Modul Gamifikasi
                <ArrowRight className="h-3 w-3" />
              </Button>
            </Link>

            {!isDirty ? (
              <div className="flex items-center gap-1.5 rounded-xl border border-emerald-200 bg-emerald-50/80 px-3 py-1.5 text-xs font-semibold text-emerald-700 dark:border-emerald-800 dark:bg-emerald-950/40 dark:text-emerald-300">
                <Check className="h-3.5 w-3.5 text-emerald-600 dark:text-emerald-400" />
                <span>Pengaturan Gamifikasi Tersimpan</span>
              </div>
            ) : (
              <div className="flex items-center gap-1.5">
                <Button
                  variant="outline"
                  size="sm"
                  onClick={handleResetGamification}
                  className="text-xs text-gray-600 dark:text-gray-300"
                >
                  Batal
                </Button>
                <Button
                  onClick={() => saveMutation.mutate()}
                  disabled={saveMutation.isPending || isLoadingConfig}
                  size="sm"
                  className="gap-1.5 bg-indigo-600 text-xs font-semibold text-white shadow-md shadow-indigo-500/20 hover:bg-indigo-700"
                >
                  {saveMutation.isPending ? (
                    <RefreshCw className="h-3.5 w-3.5 animate-spin" />
                  ) : (
                    <Save className="h-3.5 w-3.5" />
                  )}
                  Simpan Pengaturan Gamifikasi
                </Button>
              </div>
            )}
          </div>
        </div>
      </div>

      {/* Grid: Point Rate Configuration & Claim Budget Monitoring */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-2">
        {/* Card 1: Point Monetary Conversion Rate */}
        <div className="flex flex-col justify-between rounded-2xl border border-gray-200/80 bg-white p-6 shadow-2xs dark:border-gray-800 dark:bg-gray-900">
          <div className="space-y-5">
            <div className="flex items-center justify-between border-b border-gray-100 pb-3 dark:border-gray-800">
              <div className="flex items-center gap-2.5">
                <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-amber-100 text-amber-700 dark:bg-amber-950/60 dark:text-amber-400">
                  <Coins className="h-5 w-5" />
                </div>
                <div>
                  <h3 className="text-sm font-bold text-gray-900 dark:text-white">
                    Rasio Nilai Tukar Poin (Point Conversion Rate)
                  </h3>
                  <p className="text-[11px] text-gray-500 dark:text-gray-400">
                    Tentukan perbandingan poin acuan terhadap nominal Rupiah (contoh: 10 Poin = Rp 100)
                  </p>
                </div>
              </div>
              <span className="rounded-lg bg-emerald-50 px-2 py-0.5 text-[11px] font-bold text-emerald-700 dark:bg-emerald-950/60 dark:text-emerald-300">
                1 Poin = {formatRp(currentRatePerPoint)}
              </span>
            </div>

            {/* Inputs: Point Reference Base & Rupiah Equivalent */}
            <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
              <div>
                <label className="mb-1.5 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Poin Acuan (Base Points)
                </label>
                <div className="relative">
                  <Input
                    type="number"
                    min={1}
                    step={1}
                    value={pointReferenceBase}
                    onChange={(e) => setPointReferenceBase(Math.max(1, parseInt(e.target.value) || 1))}
                    className="pr-14 text-sm font-semibold"
                  />
                  <span className="pointer-events-none absolute inset-y-0 right-3 flex items-center text-xs font-medium text-gray-400">
                    Poin
                  </span>
                </div>
                <p className="mt-1 text-[11px] text-gray-500">Jumlah poin pembanding (contoh: 10)</p>
              </div>

              <div>
                <label className="mb-1.5 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Nilai Rupiah Acuan (Equivalent IDR)
                </label>
                <div className="relative">
                  <span className="pointer-events-none absolute inset-y-0 left-3 flex items-center text-xs font-semibold text-gray-500">
                    Rp
                  </span>
                  <Input
                    type="number"
                    min={0}
                    step={10}
                    value={pointReferenceRupiah}
                    onChange={(e) =>
                      setPointReferenceRupiah(Math.max(0, parseFloat(e.target.value) || 0))
                    }
                    className="pl-9 text-sm font-semibold"
                  />
                </div>
                <p className="mt-1 text-[11px] text-gray-500">
                  Setara dengan {formatRp(pointReferenceRupiah)}
                </p>
              </div>
            </div>

            {/* Presets */}
            <div>
              <label className="mb-2 block text-xs font-semibold text-gray-600 dark:text-gray-400">
                Pilihan Preset Nilai Poin Cepat:
              </label>
              <div className="flex flex-wrap gap-1.5">
                {POINT_RATE_PRESETS.map((preset, idx) => (
                  <button
                    key={idx}
                    type="button"
                    onClick={() => {
                      setPointReferenceBase(preset.base);
                      setPointReferenceRupiah(preset.rupiah);
                      toast.success(`Preset "${preset.label}" dipilih.`);
                    }}
                    className={`rounded-lg border px-2.5 py-1 text-[11px] font-medium transition ${
                      pointReferenceBase === preset.base && pointReferenceRupiah === preset.rupiah
                        ? "border-amber-400 bg-amber-50 text-amber-900 font-bold dark:border-amber-600 dark:bg-amber-950/50 dark:text-amber-200"
                        : "border-gray-200 bg-gray-50 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300"
                    }`}
                  >
                    {preset.label}
                  </button>
                ))}
              </div>
            </div>

            {/* Interactive Simulator */}
            <div className="rounded-xl border border-amber-200/70 bg-amber-50/50 p-4 dark:border-amber-900/40 dark:bg-amber-950/20">
              <div className="flex items-center gap-2 mb-2 text-xs font-bold text-amber-900 dark:text-amber-200">
                <Sparkles className="h-4 w-4 text-amber-600 dark:text-amber-400" />
                Simulator Konversi Nilai Poin Langsung
              </div>
              <div className="flex flex-col sm:flex-row items-center gap-3">
                <div className="relative w-full sm:w-1/2">
                  <Input
                    type="number"
                    min={1}
                    value={simulatorPoints}
                    onChange={(e) => setSimulatorPoints(Math.max(1, parseInt(e.target.value) || 0))}
                    className="pr-12 text-xs font-medium"
                    placeholder="Masukkan jumlah poin..."
                  />
                  <span className="pointer-events-none absolute inset-y-0 right-3 flex items-center text-xs text-gray-400">
                    Poin
                  </span>
                </div>
                <div className="flex items-center justify-between w-full sm:w-1/2 rounded-lg bg-white p-2.5 border border-amber-200/80 dark:bg-gray-800 dark:border-amber-900/50">
                  <span className="text-xs text-gray-600 dark:text-gray-300">Estimasi Rupiah:</span>
                  <span className="text-sm font-extrabold text-emerald-600 dark:text-emerald-400">
                    {formatRp(simulatedRupiah)}
                  </span>
                </div>
              </div>
              <p className="mt-2 text-[10px] text-amber-800/80 dark:text-amber-400/80">
                * Perubahan nilai poin langsung diterapkan pada harga Rupiah seluruh katalog hadiah dan perhitungan nominal pencairan klaim baru.
              </p>
            </div>
          </div>
        </div>

        {/* Card 2: Claim Expense Management & Monthly Budget */}
        <div className="flex flex-col justify-between rounded-2xl border border-gray-200/80 bg-white p-6 shadow-2xs dark:border-gray-800 dark:bg-gray-900">
          <div className="space-y-5">
            <div className="flex items-center justify-between border-b border-gray-100 pb-3 dark:border-gray-800">
              <div className="flex items-center gap-2.5">
                <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-indigo-100 text-indigo-700 dark:bg-indigo-950/60 dark:text-indigo-400">
                  <Wallet className="h-5 w-5" />
                </div>
                <div>
                  <h3 className="text-sm font-bold text-gray-900 dark:text-white">
                    Anggaran & Monitoring Pengeluaran Klaim
                  </h3>
                  <p className="text-[11px] text-gray-500 dark:text-gray-400">
                    Kendalikan plafon anggaran hadiah dan pantau pengeluaran klaim secara berkala
                  </p>
                </div>
              </div>
              <span
                className={`rounded-lg px-2 py-0.5 text-[11px] font-bold ${
                  isBudgetCritical
                    ? "bg-rose-100 text-rose-700 dark:bg-rose-950/60 dark:text-rose-300"
                    : isBudgetWarning
                    ? "bg-amber-100 text-amber-700 dark:bg-amber-950/60 dark:text-amber-300"
                    : "bg-indigo-50 text-indigo-700 dark:bg-indigo-950/60 dark:text-indigo-300"
                }`}
              >
                {utilizationPercent.toFixed(1)}% Terpakai
              </span>
            </div>

            {/* Input: Monthly Claim Budget */}
            <div>
              <label className="mb-1.5 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Plafon Anggaran Pengeluaran Klaim Bulanan (Monthly Budget Limit)
              </label>
              <div className="relative">
                <span className="pointer-events-none absolute inset-y-0 left-3 flex items-center text-xs font-semibold text-gray-500">
                  Rp
                </span>
                <Input
                  type="number"
                  min={0}
                  step={100000}
                  value={monthlyClaimBudget}
                  onChange={(e) =>
                    setMonthlyClaimBudget(Math.max(0, parseFloat(e.target.value) || 0))
                  }
                  className="pl-9 text-sm font-semibold"
                />
              </div>
              {/* Budget Presets */}
              <div className="mt-2 flex flex-wrap gap-1.5">
                {BUDGET_PRESETS.map((b, idx) => (
                  <button
                    key={idx}
                    type="button"
                    onClick={() => setMonthlyClaimBudget(b.value)}
                    className={`rounded-lg border px-2 py-0.5 text-[11px] font-medium transition ${
                      monthlyClaimBudget === b.value
                        ? "border-indigo-400 bg-indigo-50 text-indigo-900 font-bold dark:border-indigo-600 dark:bg-indigo-950/50 dark:text-indigo-200"
                        : "border-gray-200 bg-gray-50 text-gray-700 hover:bg-gray-100 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300"
                    }`}
                  >
                    {b.label}
                  </button>
                ))}
              </div>
            </div>

            {/* Expense Progress Bar */}
            <div className="space-y-1.5 rounded-xl border border-gray-100 bg-gray-50/60 p-3 dark:border-gray-800 dark:bg-gray-800/40">
              <div className="flex items-center justify-between text-xs">
                <span className="font-semibold text-gray-600 dark:text-gray-300">
                  Realisasi Klaim Bulan Ini:
                </span>
                <span className="font-bold text-gray-900 dark:text-white">
                  {formatRp(configData?.totalSpentMonth || 0)} / {formatRp(monthlyClaimBudget)}
                </span>
              </div>
              <div className="h-2 w-full overflow-hidden rounded-full bg-gray-200 dark:bg-gray-700">
                <div
                  className={`h-full transition-all duration-500 ${
                    isBudgetCritical
                      ? "bg-rose-500"
                      : isBudgetWarning
                      ? "bg-amber-500"
                      : "bg-indigo-600"
                  }`}
                  style={{ width: `${Math.min(100, Math.max(0, utilizationPercent))}%` }}
                />
              </div>
              <div className="flex items-center justify-between text-[11px] text-gray-500 dark:text-gray-400">
                <span>Sisa Kuota Anggaran:</span>
                <span className="font-bold text-emerald-600 dark:text-emerald-400">
                  {formatRp(configData?.remainingMonthlyBudget || 0)}
                </span>
              </div>
            </div>

            {/* Quick Metrics Grid */}
            <div className="grid grid-cols-2 gap-3 sm:grid-cols-3">
              <div className="rounded-xl border border-emerald-100 bg-emerald-50/50 p-2.5 dark:border-emerald-950/40 dark:bg-emerald-950/20">
                <span className="block text-[10px] font-semibold text-emerald-700 dark:text-emerald-300">
                  Total Disetujui (All-Time)
                </span>
                <span className="mt-1 block text-xs font-extrabold text-emerald-800 dark:text-emerald-200 truncate">
                  {formatRp(configData?.totalApprovedAmount || 0)}
                </span>
              </div>

              <div className="rounded-xl border border-amber-100 bg-amber-50/50 p-2.5 dark:border-amber-950/40 dark:bg-amber-950/20">
                <span className="block text-[10px] font-semibold text-amber-700 dark:text-amber-300">
                  Pending Review
                </span>
                <span className="mt-1 block text-xs font-extrabold text-amber-800 dark:text-amber-200 truncate">
                  {formatRp(configData?.totalPendingAmount || 0)}
                </span>
              </div>

              <div className="col-span-2 sm:col-span-1 rounded-xl border border-indigo-100 bg-indigo-50/50 p-2.5 dark:border-indigo-950/40 dark:bg-indigo-950/20">
                <span className="block text-[10px] font-semibold text-indigo-700 dark:text-indigo-300">
                  Total Poin Dicairkan
                </span>
                <span className="mt-1 block text-xs font-extrabold text-indigo-800 dark:text-indigo-200">
                  {(configData?.totalPointsClaimed || 0).toLocaleString("id-ID")} Pts
                </span>
              </div>
            </div>
          </div>
        </div>
      </div>

      {/* Card 3: Gamification & Claim Policies */}
      <div className="rounded-2xl border border-gray-200/80 bg-white p-6 shadow-2xs dark:border-gray-800 dark:bg-gray-900">
        <div className="space-y-5">
          <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between border-b border-gray-100 pb-3 dark:border-gray-800">
            <div className="flex items-center gap-2.5">
              <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-purple-100 text-purple-700 dark:bg-purple-950/60 dark:text-purple-400">
                <Settings2 className="h-5 w-5" />
              </div>
              <div>
                <h3 className="text-sm font-bold text-gray-900 dark:text-white">
                  Kebijakan Poin, Check-in & Batasan Transaksi Klaim
                </h3>
                <p className="text-[11px] text-gray-500 dark:text-gray-400">
                  Aturan limit per transaksi klaim dan perolehan poin dari aktivitas pengguna
                </p>
              </div>
            </div>

            {/* Toggle Enable Claims */}
            <div className="flex items-center gap-3 rounded-xl border border-gray-200/90 bg-gray-50/80 px-3 py-1.5 dark:border-gray-700 dark:bg-gray-800">
              <span className="text-xs font-medium text-gray-700 dark:text-gray-300">
                Status Modul Klaim:
              </span>
              <button
                type="button"
                onClick={() => setEnableRewardClaims(!enableRewardClaims)}
                className={`relative inline-flex h-5 w-9 shrink-0 cursor-pointer rounded-full border-2 border-transparent transition-colors duration-200 ease-in-out focus:outline-hidden ${
                  enableRewardClaims ? "bg-emerald-600" : "bg-gray-300 dark:bg-gray-600"
                }`}
              >
                <span
                  className={`pointer-events-none inline-block h-4 w-4 transform rounded-full bg-white shadow-sm ring-0 transition duration-200 ease-in-out ${
                    enableRewardClaims ? "translate-x-4" : "translate-x-0"
                  }`}
                />
              </button>
              <span
                className={`text-xs font-bold ${
                  enableRewardClaims
                    ? "text-emerald-600 dark:text-emerald-400"
                    : "text-rose-600 dark:text-rose-400"
                }`}
              >
                {enableRewardClaims ? "Aktif" : "Nonaktif"}
              </span>
            </div>
          </div>

          <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
            {/* Min Claim Points */}
            <div className="rounded-xl border border-gray-200/80 p-3.5 dark:border-gray-800">
              <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Min. Poin per Klaim
              </label>
              <div className="relative">
                <Input
                  type="number"
                  min={1}
                  value={minClaimPoints}
                  onChange={(e) => setMinClaimPoints(Math.max(1, parseInt(e.target.value) || 1))}
                  className="pr-12 text-xs font-bold"
                />
                <span className="pointer-events-none absolute inset-y-0 right-3 flex items-center text-xs text-gray-400">
                  Pts
                </span>
              </div>
              <p className="mt-1 text-[10px] text-gray-500">Ambang batas terendah penukaran hadiah.</p>
            </div>

            {/* Max Claim Points */}
            <div className="rounded-xl border border-gray-200/80 p-3.5 dark:border-gray-800">
              <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Maks. Poin per Transaksi
              </label>
              <div className="relative">
                <Input
                  type="number"
                  min={10}
                  value={maxClaimPointsPerTx}
                  onChange={(e) =>
                    setMaxClaimPointsPerTx(Math.max(10, parseInt(e.target.value) || 10))
                  }
                  className="pr-12 text-xs font-bold"
                />
                <span className="pointer-events-none absolute inset-y-0 right-3 flex items-center text-xs text-gray-400">
                  Pts
                </span>
              </div>
              <p className="mt-1 text-[10px] text-gray-500">
                Batas atas keamanan per pengajuan klaim.
              </p>
            </div>

            {/* Daily Check-in Points */}
            <div className="rounded-xl border border-gray-200/80 p-3.5 dark:border-gray-800">
              <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Poin Check-in Harian
              </label>
              <div className="relative">
                <Input
                  type="number"
                  min={1}
                  value={dailyCheckInPoints}
                  onChange={(e) =>
                    setDailyCheckInPoints(Math.max(1, parseInt(e.target.value) || 1))
                  }
                  className="pr-12 text-xs font-bold"
                />
                <span className="pointer-events-none absolute inset-y-0 right-3 flex items-center text-xs text-gray-400">
                  Pts
                </span>
              </div>
              <p className="mt-1 text-[10px] text-gray-500">Perolehan poin saat check-in harian.</p>
            </div>

            {/* Monthly Milestone Bonus Points */}
            <div className="rounded-xl border border-gray-200/80 p-3.5 dark:border-gray-800">
              <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Bonus Streak 30 Hari
              </label>
              <div className="relative">
                <Input
                  type="number"
                  min={10}
                  value={monthlyMilestonePoints}
                  onChange={(e) =>
                    setMonthlyMilestonePoints(Math.max(10, parseInt(e.target.value) || 10))
                  }
                  className="pr-12 text-xs font-bold"
                />
                <span className="pointer-events-none absolute inset-y-0 right-3 flex items-center text-xs text-gray-400">
                  Pts
                </span>
              </div>
              <p className="mt-1 text-[10px] text-gray-500">
                Bonus tambahan saat mencapai streak sebulan.
              </p>
            </div>
          </div>

          {/* Section: Aturan Pembukaan Lencana & Poin Hadiah (Badge Points & Monthly Login Rule) */}
          <div className="rounded-2xl border border-indigo-200/80 bg-indigo-50/30 p-4.5 dark:border-indigo-900/50 dark:bg-indigo-950/20">
            <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between border-b border-indigo-100 pb-3 dark:border-indigo-900/50">
              <div className="flex items-center gap-2.5">
                <div className="flex h-8 w-8 items-center justify-center rounded-xl bg-indigo-600 text-white shadow-xs">
                  <Award className="h-4 w-4" />
                </div>
                <div>
                  <h4 className="text-xs font-bold text-gray-900 dark:text-white">
                    Aturan Pembukaan Lencana &amp; Poin Hadiah (Syarat Login Bulanan)
                  </h4>
                  <p className="text-[11px] text-gray-500 dark:text-gray-400">
                    Kebijakan perolehan poin badge melalui login berkala dan klaim poin bulanan
                  </p>
                </div>
              </div>

              {/* Toggle Require Monthly Login */}
              <div className="flex items-center gap-2.5 rounded-xl border border-indigo-200 bg-white px-3 py-1.5 dark:border-indigo-800 dark:bg-gray-800">
                <span className="text-xs font-medium text-gray-700 dark:text-gray-300">
                  Syarat Login Bulanan:
                </span>
                <button
                  type="button"
                  onClick={() => setRequireMonthlyLoginForBadgeUnlock(!requireMonthlyLoginForBadgeUnlock)}
                  className={`relative inline-flex h-5 w-9 shrink-0 cursor-pointer rounded-full border-2 border-transparent transition-colors duration-200 ease-in-out focus:outline-hidden ${
                    requireMonthlyLoginForBadgeUnlock ? "bg-indigo-600" : "bg-gray-300 dark:bg-gray-600"
                  }`}
                >
                  <span
                    className={`pointer-events-none inline-block h-4 w-4 transform rounded-full bg-white shadow-sm ring-0 transition duration-200 ease-in-out ${
                      requireMonthlyLoginForBadgeUnlock ? "translate-x-4" : "translate-x-0"
                    }`}
                  />
                </button>
                <span
                  className={`text-xs font-bold ${
                    requireMonthlyLoginForBadgeUnlock
                      ? "text-indigo-600 dark:text-indigo-400"
                      : "text-gray-500 dark:text-gray-400"
                  }`}
                >
                  {requireMonthlyLoginForBadgeUnlock ? "Diwajibkan" : "Bebas (Langsung)"}
                </span>
              </div>
            </div>

            {/* Explanatory Alert */}
            <div className="mt-3 flex items-start gap-2.5 rounded-xl bg-white/80 p-3 text-xs text-gray-700 border border-indigo-100 dark:bg-gray-900/80 dark:border-indigo-900/40 dark:text-gray-300">
              <Sparkles className="h-4 w-4 text-indigo-600 shrink-0 mt-0.5" />
              <div className="space-y-1 text-[11px]">
                <p className="font-semibold text-gray-900 dark:text-white">
                  Mekanisme Rule Gamifikasi:
                </p>
                <p className="text-gray-600 dark:text-gray-400 leading-relaxed">
                  Poin lencana (badge) <strong>tidak otomatis langsung menambahkan ke saldo poin</strong>. Poin diperoleh dengan cara login berkala dan klaim poin harian. Jika user melakukan login &amp; klaim poin selama minimal <strong>{monthlyBadgeUnlockDaysThreshold} hari dalam sebulan</strong>, maka seluruh lencana beserta poin dari badge akan terbuka dan dikreditkan ke saldo user. Jika target hari tidak tercapai, lencana akan tetap terkunci.
                </p>
              </div>
            </div>

            {/* Threshold & Options Grid */}
            <div className="mt-4 grid grid-cols-1 gap-4 sm:grid-cols-2">
              {/* Threshold Days Input */}
              <div className={cn(
                "rounded-xl border bg-white p-3.5 transition dark:bg-gray-900",
                requireMonthlyLoginForBadgeUnlock
                  ? "border-indigo-200 dark:border-indigo-900"
                  : "border-gray-200 opacity-60 dark:border-gray-800"
              )}>
                <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Target Hari Login &amp; Klaim per Bulan
                </label>
                <div className="relative">
                  <Input
                    type="number"
                    min={1}
                    max={31}
                    disabled={!requireMonthlyLoginForBadgeUnlock}
                    value={monthlyBadgeUnlockDaysThreshold}
                    onChange={(e) =>
                      setMonthlyBadgeUnlockDaysThreshold(Math.min(31, Math.max(1, parseInt(e.target.value) || 1)))
                    }
                    className="pr-14 text-xs font-bold"
                  />
                  <span className="pointer-events-none absolute inset-y-0 right-3 flex items-center text-xs text-gray-400">
                    Hari
                  </span>
                </div>
                {/* Presets */}
                <div className="mt-2 flex flex-wrap gap-1">
                  {[15, 20, 22, 25, 28].map((days) => (
                    <button
                      key={days}
                      type="button"
                      disabled={!requireMonthlyLoginForBadgeUnlock}
                      onClick={() => setMonthlyBadgeUnlockDaysThreshold(days)}
                      className={`rounded-md border px-2 py-0.5 text-[10px] font-medium transition ${
                        monthlyBadgeUnlockDaysThreshold === days
                          ? "border-indigo-500 bg-indigo-50 text-indigo-700 font-bold dark:border-indigo-600 dark:bg-indigo-950/60 dark:text-indigo-300"
                          : "border-gray-200 bg-gray-50 text-gray-600 hover:bg-gray-100 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-400"
                      }`}
                    >
                      {days} Hari {days === 22 && "(Default)"}
                    </button>
                  ))}
                </div>
                <p className="mt-1.5 text-[10px] text-gray-500">
                  Jumlah hari check-in yang harus dicapai karyawan dalam 1 bulan kalender untuk membuka badge.
                </p>
              </div>

              {/* Direct Points Toggle (Legacy Mode) */}
              <div className="rounded-xl border border-gray-200 bg-white p-3.5 dark:border-gray-800 dark:bg-gray-900 flex flex-col justify-between">
                <div>
                  <div className="flex items-center justify-between">
                    <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                      Rule Lama: Poin Badge Langsung Masuk
                    </label>
                    <button
                      type="button"
                      onClick={() => setBadgeDirectPointsEnabled(!badgeDirectPointsEnabled)}
                      className={`relative inline-flex h-5 w-9 shrink-0 cursor-pointer rounded-full border-2 border-transparent transition-colors duration-200 ease-in-out focus:outline-hidden ${
                        badgeDirectPointsEnabled ? "bg-amber-600" : "bg-gray-300 dark:bg-gray-600"
                      }`}
                    >
                      <span
                        className={`pointer-events-none inline-block h-4 w-4 transform rounded-full bg-white shadow-sm ring-0 transition duration-200 ease-in-out ${
                          badgeDirectPointsEnabled ? "translate-x-4" : "translate-x-0"
                        }`}
                      />
                    </button>
                  </div>
                  <p className="mt-2 text-[11px] text-gray-500 leading-relaxed">
                    Jika diaktifkan, poin lencana akan langsung ditambahkan ke saldo pengguna saat lencana diraih, mengabaikan syarat 22 hari login bulanan.
                  </p>
                </div>
                <div className="mt-2 text-[10px] font-semibold text-amber-600 dark:text-amber-400">
                  {badgeDirectPointsEnabled ? "⚠️ Mode Rule Lama aktif (tanpa syarat login bulanan)" : "✓ Mode Default aktif (wajib login & klaim 22 hari)"}
                </div>
              </div>
            </div>
          </div>

          {/* Card Action Footer */}
          <div className="mt-6 flex flex-col sm:flex-row items-center justify-between gap-3 border-t border-gray-100 pt-4 dark:border-gray-800">
            <div className="text-xs text-gray-500 dark:text-gray-400 flex items-center gap-2">
              {isDirty ? (
                <span className="flex items-center gap-1.5 text-amber-600 dark:text-amber-400 font-semibold">
                  <span className="h-2 w-2 rounded-full bg-amber-500 animate-pulse" />
                  Terdapat perubahan parameter gamifikasi yang belum disimpan
                </span>
              ) : (
                <span className="flex items-center gap-1.5 text-emerald-600 dark:text-emerald-400 font-medium">
                  <Check className="h-3.5 w-3.5" />
                  Semua kebijakan & rasio poin telah tersimpan
                </span>
              )}
            </div>
            <div className="flex items-center gap-2 w-full sm:w-auto justify-end">
              {isDirty && (
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={handleResetGamification}
                  className="text-xs text-gray-600 dark:text-gray-300"
                >
                  Batalkan
                </Button>
              )}
              <Button
                type="button"
                onClick={() => saveMutation.mutate()}
                disabled={saveMutation.isPending || isLoadingConfig || !isDirty}
                className={cn(
                  "gap-1.5 text-xs font-semibold text-white transition shadow-xs",
                  isDirty
                    ? "bg-indigo-600 hover:bg-indigo-700 shadow-indigo-500/20"
                    : "bg-gray-400 dark:bg-gray-700 cursor-not-allowed opacity-60"
                )}
              >
                {saveMutation.isPending ? (
                  <RefreshCw className="h-3.5 w-3.5 animate-spin" />
                ) : (
                  <Save className="h-3.5 w-3.5" />
                )}
                Simpan Pengaturan Gamifikasi
              </Button>
            </div>
          </div>
        </div>
      </div>

      {/* Card 4: Recent Claims Log Table & Quick Action */}
      <div className="rounded-2xl border border-gray-200/80 bg-white p-6 shadow-2xs dark:border-gray-800 dark:bg-gray-900">
        <div className="space-y-4">
          <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
            <div>
              <h3 className="text-sm font-bold text-gray-900 dark:text-white">
                Log Realisasi & Aktivitas Pengeluaran Klaim Terkini
              </h3>
              <p className="text-[11px] text-gray-500 dark:text-gray-400">
                Daftar pengajuan klaim hadiah oleh anggota tim beserta nominal ekuivalen Rupiah
              </p>
            </div>

            <Link href="/gamification">
              <Button
                variant="outline"
                size="sm"
                className="gap-1.5 text-xs text-indigo-600 border-indigo-200 hover:bg-indigo-50 dark:border-indigo-800 dark:text-indigo-400 dark:hover:bg-indigo-950/50"
              >
                Kelola Seluruh Klaim di Gamifikasi
                <ArrowRight className="h-3.5 w-3.5" />
              </Button>
            </Link>
          </div>

          {isLoadingClaims ? (
            <div className="flex items-center justify-center py-8 text-xs text-gray-500">
              <RefreshCw className="mr-2 h-4 w-4 animate-spin text-indigo-600" />
              Memuat data aktivitas klaim...
            </div>
          ) : adminClaims.length === 0 ? (
            <div className="flex flex-col items-center justify-center rounded-xl border border-dashed border-gray-200 py-8 text-center text-gray-400 dark:border-gray-800">
              <Gift className="mb-2 h-8 w-8 text-gray-300 dark:text-gray-600" />
              <p className="text-xs font-medium">Belum ada riwayat pengajuan klaim hadiah tercatat.</p>
            </div>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-left text-xs">
                <thead>
                  <tr className="border-b border-gray-100 bg-gray-50/70 text-gray-600 dark:border-gray-800 dark:bg-gray-800/40 dark:text-gray-300">
                    <th className="py-2.5 px-3 font-semibold">Pengguna</th>
                    <th className="py-2.5 px-3 font-semibold">Hadiah</th>
                    <th className="py-2.5 px-3 font-semibold text-center">Poin Terpakai</th>
                    <th className="py-2.5 px-3 font-semibold text-right">Ekuivalen Rupiah</th>
                    <th className="py-2.5 px-3 font-semibold text-center">Status</th>
                    <th className="py-2.5 px-3 font-semibold text-right">Waktu Pengajuan</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-gray-100 dark:divide-gray-800">
                  {adminClaims.slice(0, 8).map((claim) => (
                    <tr
                      key={claim.id}
                      className="hover:bg-gray-50/50 transition dark:hover:bg-gray-800/50"
                    >
                      <td className="py-2.5 px-3 font-medium text-gray-900 dark:text-white">
                        {claim.userName || claim.userId}
                      </td>
                      <td className="py-2.5 px-3 text-gray-700 dark:text-gray-300">
                        {claim.rewardName}
                      </td>
                      <td className="py-2.5 px-3 text-center font-bold text-amber-600 dark:text-amber-400">
                        {claim.pointsSpent} Pts
                      </td>
                      <td className="py-2.5 px-3 text-right font-extrabold text-emerald-600 dark:text-emerald-400">
                        {formatRp(claim.rupiahEquivalent)}
                      </td>
                      <td className="py-2.5 px-3 text-center">
                        <span
                          className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[10px] font-bold ${
                            claim.status === "Approved"
                              ? "bg-emerald-100 text-emerald-700 dark:bg-emerald-950/60 dark:text-emerald-300"
                              : claim.status === "Pending"
                              ? "bg-amber-100 text-amber-700 dark:bg-amber-950/60 dark:text-amber-300"
                              : "bg-rose-100 text-rose-700 dark:bg-rose-950/60 dark:text-rose-300"
                          }`}
                        >
                          {claim.status === "Approved"
                            ? "Disetujui"
                            : claim.status === "Pending"
                            ? "Menunggu Review"
                            : "Ditolak"}
                        </span>
                      </td>
                      <td className="py-2.5 px-3 text-right text-gray-500">
                        {new Date(claim.claimedAt).toLocaleString("id-ID", {
                          dateStyle: "medium",
                          timeStyle: "short",
                        })}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </div>
      </div>

      {/* Floating Save Action Bar for Gamification Settings */}
      {isDirty && (
        <div className="fixed bottom-6 inset-x-0 mx-auto w-full max-w-xl px-4 z-40 animate-in fade-in slide-in-from-bottom-5 duration-200">
          <div className="flex items-center justify-between gap-4 rounded-2xl border border-indigo-200 bg-white/95 px-5 py-3 shadow-xl backdrop-blur-md dark:border-indigo-900/60 dark:bg-gray-900/95">
            <div className="flex items-center gap-2.5 text-xs font-semibold text-gray-800 dark:text-gray-200">
              <span className="relative flex h-2.5 w-2.5">
                <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-amber-400 opacity-75"></span>
                <span className="relative inline-flex rounded-full h-2.5 w-2.5 bg-amber-500"></span>
              </span>
              <span>Parameter gamifikasi telah diubah</span>
            </div>
            <div className="flex items-center gap-2">
              <Button
                size="sm"
                variant="outline"
                onClick={handleResetGamification}
                className="text-xs text-gray-600 hover:bg-gray-100 dark:text-gray-300 dark:hover:bg-gray-800"
              >
                Batalkan
              </Button>
              <Button
                size="sm"
                onClick={() => saveMutation.mutate()}
                disabled={saveMutation.isPending}
                className="gap-1.5 bg-indigo-600 text-xs font-bold text-white shadow-md shadow-indigo-500/30 hover:bg-indigo-700"
              >
                {saveMutation.isPending ? (
                  <RefreshCw className="h-3.5 w-3.5 animate-spin" />
                ) : (
                  <Save className="h-3.5 w-3.5" />
                )}
                Simpan Gamifikasi
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
