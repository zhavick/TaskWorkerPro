"use client";

import React, { useState, useMemo, useEffect } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import {
  Building2,
  FileText,
  LifeBuoy,
  Receipt,
  GitBranch,
  FileCheck2,
  Search,
  RefreshCw,
  Save,
  Info,
  Users,
  Briefcase,
  SlidersHorizontal,
} from "lucide-react";
import { Button } from "@/components/tailgrids/core/button";
import { Input } from "@/components/tailgrids/core/input";
import { toast } from "sonner";

export interface CompanyModuleMatrixItem {
  companyId: number;
  companyName: string;
  companyCode: string;
  enableDms: boolean;
  enableTicketing: boolean;
  enableInvoicing: boolean;
  enableWorkload: boolean;
  enableSignOff: boolean;
  userCount?: number;
  projectCount?: number;
  totalMembers?: number;
  totalProjects?: number;
}

type ModuleKey =
  | "enableDms"
  | "enableTicketing"
  | "enableInvoicing"
  | "enableWorkload"
  | "enableSignOff";

export function CompanyModuleMatrixManager() {
  const queryClient = useQueryClient();
  const [search, setSearch] = useState("");
  const [localMatrix, setLocalMatrix] = useState<CompanyModuleMatrixItem[] | null>(null);
  const [hasUnsavedChanges, setHasUnsavedChanges] = useState(false);

  const {
    data: remoteMatrix = [],
    isLoading,
    isFetching,
    refetch,
  } = useQuery<CompanyModuleMatrixItem[]>({
    queryKey: ["companyModuleMatrix"],
    queryFn: async () => {
      const res = await apiClient.get("/companies/module-matrix");
      const raw = res.data?.data || [];
      return raw.map((item: any) => ({
        ...item,
        enableDms: item.enableDms ?? true,
        enableTicketing: item.enableTicketing ?? true,
        enableInvoicing: item.enableInvoicing ?? true,
        enableWorkload: item.enableWorkload ?? true,
        enableSignOff: item.enableSignOff ?? true,
      }));
    },
  });

  useEffect(() => {
    if (remoteMatrix.length > 0 && !hasUnsavedChanges) {
      setLocalMatrix(remoteMatrix);
    }
  }, [remoteMatrix, hasUnsavedChanges]);

  const matrix = localMatrix || remoteMatrix;

  const bulkUpdateMutation = useMutation({
    mutationFn: async (items: CompanyModuleMatrixItem[]) => {
      const payload = {
        items: items.map((m) => ({
          companyId: m.companyId,
          enableDms: m.enableDms,
          enableTicketing: m.enableTicketing,
          enableInvoicing: m.enableInvoicing,
          enableWorkload: m.enableWorkload,
          enableSignOff: m.enableSignOff,
        })),
      };
      const res = await apiClient.put("/companies/module-matrix", payload);
      return res.data;
    },
    onSuccess: (data) => {
      toast.success(data?.message || "Matriks modul perusahaan berhasil disimpan!");
      setHasUnsavedChanges(false);
      queryClient.invalidateQueries({ queryKey: ["companyModuleMatrix"] });
      queryClient.invalidateQueries({ queryKey: ["currentUserProfile"] });
    },
    onError: (err: any) => {
      toast.error(
        err.response?.data?.message || "Gagal menyimpan perubahan matriks modul."
      );
    },
  });

  const singleUpdateMutation = useMutation({
    mutationFn: async ({
      companyId,
      enableDms,
      enableTicketing,
      enableInvoicing,
      enableWorkload,
      enableSignOff,
    }: {
      companyId: number;
      enableDms: boolean;
      enableTicketing: boolean;
      enableInvoicing: boolean;
      enableWorkload: boolean;
      enableSignOff: boolean;
    }) => {
      const res = await apiClient.put(`/companies/${companyId}/modules`, {
        enableDms,
        enableTicketing,
        enableInvoicing,
        enableWorkload,
        enableSignOff,
      });
      return res.data;
    },
    onSuccess: (data, variables) => {
      toast.success(data?.message || "Modul perusahaan berhasil diperbarui!");
      setLocalMatrix((prev) => {
        if (!prev) return null;
        const updated = prev.map((item) =>
          item.companyId === variables.companyId ? { ...item, ...variables } : item
        );
        const anyDiff = updated.some((item) => {
          if (item.companyId === variables.companyId) return false;
          const remote = remoteMatrix.find((r) => r.companyId === item.companyId);
          if (!remote) return false;
          return (
            item.enableDms !== remote.enableDms ||
            item.enableTicketing !== remote.enableTicketing ||
            item.enableInvoicing !== remote.enableInvoicing ||
            item.enableWorkload !== remote.enableWorkload ||
            item.enableSignOff !== remote.enableSignOff
          );
        });
        if (!anyDiff) {
          setHasUnsavedChanges(false);
        }
        return updated;
      });
      queryClient.invalidateQueries({ queryKey: ["companyModuleMatrix"] });
      queryClient.invalidateQueries({ queryKey: ["currentUserProfile"] });
    },
    onError: (err: any) => {
      toast.error(
        err.response?.data?.message || "Gagal memperbarui modul perusahaan."
      );
    },
  });

  const handleToggle = (companyId: number, moduleKey: ModuleKey) => {
    setLocalMatrix((prev) =>
      (prev || remoteMatrix).map((item) =>
        item.companyId === companyId
          ? { ...item, [moduleKey]: !item[moduleKey] }
          : item
      )
    );
    setHasUnsavedChanges(true);
  };

  const handleToggleAllForCompany = (companyId: number, enable: boolean) => {
    setLocalMatrix((prev) =>
      (prev || remoteMatrix).map((item) =>
        item.companyId === companyId
          ? {
              ...item,
              enableDms: enable,
              enableTicketing: enable,
              enableInvoicing: enable,
              enableWorkload: enable,
              enableSignOff: enable,
            }
          : item
      )
    );
    setHasUnsavedChanges(true);
  };

  const handleBulkToggleModule = (moduleKey: ModuleKey, enable: boolean) => {
    setLocalMatrix((prev) =>
      (prev || remoteMatrix).map((item) => ({
        ...item,
        [moduleKey]: enable,
      }))
    );
    setHasUnsavedChanges(true);
  };

  const filteredMatrix = useMemo(() => {
    if (!search.trim()) return matrix;
    const s = search.toLowerCase().trim();
    return matrix.filter(
      (m) =>
        m.companyName.toLowerCase().includes(s) ||
        m.companyCode.toLowerCase().includes(s)
    );
  }, [matrix, search]);

  const stats = useMemo(() => {
    const total = matrix.length;
    const dmsActive = matrix.filter((m) => m.enableDms).length;
    const ticketingActive = matrix.filter((m) => m.enableTicketing).length;
    const invoicingActive = matrix.filter((m) => m.enableInvoicing).length;
    const workloadActive = matrix.filter((m) => m.enableWorkload).length;
    const signOffActive = matrix.filter((m) => m.enableSignOff).length;
    return {
      total,
      dmsActive,
      ticketingActive,
      invoicingActive,
      workloadActive,
      signOffActive,
    };
  }, [matrix]);

  return (
    <div className="space-y-6">
      {/* Top Banner */}
      <div className="rounded-2xl border border-indigo-100 bg-gradient-to-r from-indigo-50/80 via-white to-indigo-50/40 p-5 shadow-xs dark:border-indigo-900/40 dark:from-indigo-950/30 dark:via-gray-900 dark:to-indigo-950/10">
        <div className="flex flex-col md:flex-row md:items-center justify-between gap-4">
          <div className="flex items-start gap-3.5">
            <div className="flex h-11 w-11 shrink-0 items-center justify-center rounded-xl bg-indigo-600 text-white shadow-md shadow-indigo-600/20">
              <SlidersHorizontal className="h-5 w-5" />
            </div>
            <div>
              <h2 className="text-base font-bold text-gray-900 dark:text-white">
                Matriks Pengaturan Modul Perusahaan
              </h2>
              <p className="mt-1 text-xs text-gray-600 dark:text-gray-400 leading-relaxed max-w-3xl">
                Tentukan akses modul enterprise per entitas perusahaan (DMS, Ticketing, Invoicing, Gantt & Workload Planner, serta UAT & BAST Digital). Modul yang dinonaktifkan otomatis menyembunyikan menu terkait dari sidebar perusahaan tersebut dan membatasi akses endpoint secara aman.
              </p>
            </div>
          </div>

          <div className="flex items-center gap-2 shrink-0">
            {hasUnsavedChanges && (
              <Button
                onClick={() => localMatrix && bulkUpdateMutation.mutate(localMatrix)}
                disabled={bulkUpdateMutation.isPending}
                className="gap-2 bg-emerald-600 text-white hover:bg-emerald-700 shadow-md shadow-emerald-600/20"
              >
                {bulkUpdateMutation.isPending ? (
                  <RefreshCw className="h-4 w-4 animate-spin" />
                ) : (
                  <Save className="h-4 w-4" />
                )}
                Simpan Matriks
              </Button>
            )}
            <Button
              variant="outline"
              onClick={() => {
                setHasUnsavedChanges(false);
                refetch();
              }}
              disabled={isFetching}
              className="gap-2 border-gray-200 text-gray-700 hover:bg-gray-100 dark:border-gray-800 dark:text-gray-300 dark:hover:bg-gray-800"
            >
              <RefreshCw className={`h-3.5 w-3.5 ${isFetching ? "animate-spin" : ""}`} />
              Muat Ulang
            </Button>
          </div>
        </div>

        {hasUnsavedChanges && (
          <div className="mt-3 flex items-center gap-2 rounded-xl bg-amber-50 px-3.5 py-2 text-xs font-medium text-amber-800 dark:bg-amber-950/50 dark:text-amber-300 border border-amber-200 dark:border-amber-900/60">
            <Info className="h-4 w-4 shrink-0 text-amber-600 dark:text-amber-400" />
            <span>
              Terdapat perubahan yang belum disimpan. Klik tombol <strong>Simpan Matriks</strong> untuk menerapkan ke seluruh sistem.
            </span>
          </div>
        )}
      </div>

      {/* Summary Cards (6 Cards) */}
      <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-6">
        <div className="rounded-2xl border border-gray-100 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-semibold text-gray-500 dark:text-gray-400">
              Perusahaan
            </span>
            <Building2 className="h-4 w-4 text-gray-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-1.5">
            <span className="text-2xl font-bold text-gray-900 dark:text-white">
              {stats.total}
            </span>
            <span className="text-[11px] text-gray-400">Entitas</span>
          </div>
        </div>

        <div className="rounded-2xl border border-gray-100 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-semibold text-gray-500 dark:text-gray-400">
              Dokumen (DMS)
            </span>
            <FileText className="h-4 w-4 text-amber-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-1">
            <span className="text-2xl font-bold text-amber-600 dark:text-amber-400">
              {stats.dmsActive}
            </span>
            <span className="text-[11px] text-gray-400">/ {stats.total} Aktif</span>
          </div>
          <div className="mt-2 h-1.5 w-full rounded-full bg-gray-100 dark:bg-gray-800 overflow-hidden">
            <div
              className="h-full rounded-full bg-amber-500 transition-all duration-300"
              style={{ width: `${stats.total ? (stats.dmsActive / stats.total) * 100 : 0}%` }}
            />
          </div>
        </div>

        <div className="rounded-2xl border border-gray-100 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-semibold text-gray-500 dark:text-gray-400">
              Ticketing
            </span>
            <LifeBuoy className="h-4 w-4 text-rose-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-1">
            <span className="text-2xl font-bold text-rose-600 dark:text-rose-400">
              {stats.ticketingActive}
            </span>
            <span className="text-[11px] text-gray-400">/ {stats.total} Aktif</span>
          </div>
          <div className="mt-2 h-1.5 w-full rounded-full bg-gray-100 dark:bg-gray-800 overflow-hidden">
            <div
              className="h-full rounded-full bg-rose-500 transition-all duration-300"
              style={{ width: `${stats.total ? (stats.ticketingActive / stats.total) * 100 : 0}%` }}
            />
          </div>
        </div>

        <div className="rounded-2xl border border-gray-100 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-semibold text-gray-500 dark:text-gray-400">
              Invoicing
            </span>
            <Receipt className="h-4 w-4 text-emerald-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-1">
            <span className="text-2xl font-bold text-emerald-600 dark:text-emerald-400">
              {stats.invoicingActive}
            </span>
            <span className="text-[11px] text-gray-400">/ {stats.total} Aktif</span>
          </div>
          <div className="mt-2 h-1.5 w-full rounded-full bg-gray-100 dark:bg-gray-800 overflow-hidden">
            <div
              className="h-full rounded-full bg-emerald-500 transition-all duration-300"
              style={{ width: `${stats.total ? (stats.invoicingActive / stats.total) * 100 : 0}%` }}
            />
          </div>
        </div>

        <div className="rounded-2xl border border-gray-100 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-semibold text-gray-500 dark:text-gray-400">
              Gantt & Workload
            </span>
            <GitBranch className="h-4 w-4 text-violet-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-1">
            <span className="text-2xl font-bold text-violet-600 dark:text-violet-400">
              {stats.workloadActive}
            </span>
            <span className="text-[11px] text-gray-400">/ {stats.total} Aktif</span>
          </div>
          <div className="mt-2 h-1.5 w-full rounded-full bg-gray-100 dark:bg-gray-800 overflow-hidden">
            <div
              className="h-full rounded-full bg-violet-500 transition-all duration-300"
              style={{ width: `${stats.total ? (stats.workloadActive / stats.total) * 100 : 0}%` }}
            />
          </div>
        </div>

        <div className="rounded-2xl border border-gray-100 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <div className="flex items-center justify-between">
            <span className="text-[11px] font-semibold text-gray-500 dark:text-gray-400">
              UAT & BAST
            </span>
            <FileCheck2 className="h-4 w-4 text-sky-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-1">
            <span className="text-2xl font-bold text-sky-600 dark:text-sky-400">
              {stats.signOffActive}
            </span>
            <span className="text-[11px] text-gray-400">/ {stats.total} Aktif</span>
          </div>
          <div className="mt-2 h-1.5 w-full rounded-full bg-gray-100 dark:bg-gray-800 overflow-hidden">
            <div
              className="h-full rounded-full bg-sky-500 transition-all duration-300"
              style={{ width: `${stats.total ? (stats.signOffActive / stats.total) * 100 : 0}%` }}
            />
          </div>
        </div>
      </div>

      {/* Main Table Card */}
      <div className="rounded-2xl border border-gray-100 bg-white shadow-xs dark:border-gray-800 dark:bg-gray-900 overflow-hidden">
        <div className="flex flex-col lg:flex-row items-center justify-between gap-3 p-4 border-b border-gray-100 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/30">
          <div className="relative w-full lg:w-80">
            <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-4 w-4 text-gray-400" />
            <Input
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              placeholder="Cari perusahaan atau kode..."
              className="pl-9 text-xs"
            />
          </div>

          <div className="flex flex-wrap items-center gap-1.5 w-full lg:w-auto justify-end">
            <span className="text-xs text-gray-500 mr-1">Aksi Massal:</span>
            <button
              type="button"
              onClick={() => handleBulkToggleModule("enableDms", true)}
              className="rounded-lg bg-amber-50 px-2.5 py-1.5 text-[11px] font-semibold text-amber-700 hover:bg-amber-100 dark:bg-amber-950/40 dark:text-amber-300 transition"
            >
              + Semua DMS
            </button>
            <button
              type="button"
              onClick={() => handleBulkToggleModule("enableTicketing", true)}
              className="rounded-lg bg-rose-50 px-2.5 py-1.5 text-[11px] font-semibold text-rose-700 hover:bg-rose-100 dark:bg-rose-950/40 dark:text-rose-300 transition"
            >
              + Semua Tiket
            </button>
            <button
              type="button"
              onClick={() => handleBulkToggleModule("enableInvoicing", true)}
              className="rounded-lg bg-emerald-50 px-2.5 py-1.5 text-[11px] font-semibold text-emerald-700 hover:bg-emerald-100 dark:bg-emerald-950/40 dark:text-emerald-300 transition"
            >
              + Semua Invoice
            </button>
            <button
              type="button"
              onClick={() => handleBulkToggleModule("enableWorkload", true)}
              className="rounded-lg bg-violet-50 px-2.5 py-1.5 text-[11px] font-semibold text-violet-700 hover:bg-violet-100 dark:bg-violet-950/40 dark:text-violet-300 transition"
            >
              + Semua Gantt & Workload
            </button>
            <button
              type="button"
              onClick={() => handleBulkToggleModule("enableSignOff", true)}
              className="rounded-lg bg-sky-50 px-2.5 py-1.5 text-[11px] font-semibold text-sky-700 hover:bg-sky-100 dark:bg-sky-950/40 dark:text-sky-300 transition"
            >
              + Semua UAT & BAST
            </button>
          </div>
        </div>

        {isLoading ? (
          <div className="py-20 text-center">
            <div className="inline-block h-8 w-8 animate-spin rounded-full border-4 border-indigo-600 border-r-transparent"></div>
            <p className="mt-3 text-xs text-gray-500">Memuat matriks konfigurasi modul...</p>
          </div>
        ) : filteredMatrix.length === 0 ? (
          <div className="py-16 text-center">
            <Building2 className="mx-auto h-10 w-10 text-gray-300 dark:text-gray-700" />
            <h3 className="mt-3 text-sm font-semibold text-gray-900 dark:text-white">
              Tidak ada data perusahaan
            </h3>
            <p className="mt-1 text-xs text-gray-500">
              Tidak ada data yang sesuai dengan kriteria pencarian.
            </p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left text-xs">
              <thead className="border-b border-gray-100 bg-gray-50/80 text-[11px] font-semibold uppercase tracking-wider text-gray-500 dark:border-gray-800 dark:bg-gray-800/60 dark:text-gray-400">
                <tr>
                  <th className="py-3.5 pl-6 pr-4">Entitas Perusahaan</th>
                  <th className="px-3 py-3.5 text-center">
                    <div className="inline-flex items-center gap-1.5 whitespace-nowrap">
                      <FileText className="h-3.5 w-3.5 text-amber-500" />
                      <span>DMS</span>
                    </div>
                  </th>
                  <th className="px-3 py-3.5 text-center">
                    <div className="inline-flex items-center gap-1.5 whitespace-nowrap">
                      <LifeBuoy className="h-3.5 w-3.5 text-rose-500" />
                      <span>Ticketing</span>
                    </div>
                  </th>
                  <th className="px-3 py-3.5 text-center">
                    <div className="inline-flex items-center gap-1.5 whitespace-nowrap">
                      <Receipt className="h-3.5 w-3.5 text-emerald-500" />
                      <span>Invoice</span>
                    </div>
                  </th>
                  <th className="px-3 py-3.5 text-center">
                    <div className="inline-flex items-center gap-1.5 whitespace-nowrap">
                      <GitBranch className="h-3.5 w-3.5 text-violet-500" />
                      <span>Gantt & Workload</span>
                    </div>
                  </th>
                  <th className="px-3 py-3.5 text-center">
                    <div className="inline-flex items-center gap-1.5 whitespace-nowrap">
                      <FileCheck2 className="h-3.5 w-3.5 text-sky-500" />
                      <span>UAT & BAST</span>
                    </div>
                  </th>
                  <th className="py-3.5 pl-4 pr-6 text-right">Aksi Cepat</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100 dark:divide-gray-800">
                {filteredMatrix.map((item) => {
                  const allActive =
                    item.enableDms &&
                    item.enableTicketing &&
                    item.enableInvoicing &&
                    item.enableWorkload &&
                    item.enableSignOff;
                  const allDisabled =
                    !item.enableDms &&
                    !item.enableTicketing &&
                    !item.enableInvoicing &&
                    !item.enableWorkload &&
                    !item.enableSignOff;
                  const memberCount = item.totalMembers ?? item.userCount ?? 0;
                  const projCount = item.totalProjects ?? item.projectCount ?? 0;

                  return (
                    <tr
                      key={item.companyId}
                      className="transition hover:bg-gray-50/50 dark:hover:bg-gray-800/30"
                    >
                      <td className="py-4 pl-6 pr-4">
                        <div className="flex items-center gap-3">
                          <div className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-indigo-50 text-indigo-600 dark:bg-indigo-950/40 dark:text-indigo-400 font-bold text-xs uppercase">
                            {item.companyCode?.slice(0, 3) || "CO"}
                          </div>
                          <div>
                            <div className="flex items-center gap-2">
                              <span className="font-bold text-gray-900 dark:text-white">
                                {item.companyName}
                              </span>
                              <span className="rounded bg-gray-100 px-1.5 py-0.5 font-mono text-[10px] font-semibold text-gray-600 dark:bg-gray-800 dark:text-gray-300">
                                {item.companyCode}
                              </span>
                            </div>
                            <div className="mt-1 flex items-center gap-3 text-[11px] text-gray-400">
                              <span className="inline-flex items-center gap-1">
                                <Users className="h-3 w-3" />
                                {memberCount} Member
                              </span>
                              <span>•</span>
                              <span className="inline-flex items-center gap-1">
                                <Briefcase className="h-3 w-3" />
                                {projCount} Proyek
                              </span>
                            </div>
                          </div>
                        </div>
                      </td>

                      {/* DMS */}
                      <td className="px-3 py-4 text-center">
                        <div className="inline-flex flex-col items-center gap-1.5">
                          <button
                            type="button"
                            onClick={() => handleToggle(item.companyId, "enableDms")}
                            className={`relative inline-flex h-6 w-11 shrink-0 cursor-pointer rounded-full border-2 border-transparent transition-colors duration-200 ease-in-out focus:outline-hidden ${
                              item.enableDms ? "bg-amber-500" : "bg-gray-200 dark:bg-gray-700"
                            }`}
                          >
                            <span
                              className={`pointer-events-none inline-block h-5 w-5 transform rounded-full bg-white shadow-sm ring-0 transition duration-200 ease-in-out ${
                                item.enableDms ? "translate-x-5" : "translate-x-0"
                              }`}
                            />
                          </button>
                          <span
                            className={`text-[10px] font-semibold ${
                              item.enableDms
                                ? "text-amber-600 dark:text-amber-400"
                                : "text-gray-400 dark:text-gray-500"
                            }`}
                          >
                            {item.enableDms ? "Aktif" : "Nonaktif"}
                          </span>
                        </div>
                      </td>

                      {/* Ticketing */}
                      <td className="px-3 py-4 text-center">
                        <div className="inline-flex flex-col items-center gap-1.5">
                          <button
                            type="button"
                            onClick={() => handleToggle(item.companyId, "enableTicketing")}
                            className={`relative inline-flex h-6 w-11 shrink-0 cursor-pointer rounded-full border-2 border-transparent transition-colors duration-200 ease-in-out focus:outline-hidden ${
                              item.enableTicketing ? "bg-rose-500" : "bg-gray-200 dark:bg-gray-700"
                            }`}
                          >
                            <span
                              className={`pointer-events-none inline-block h-5 w-5 transform rounded-full bg-white shadow-sm ring-0 transition duration-200 ease-in-out ${
                                item.enableTicketing ? "translate-x-5" : "translate-x-0"
                              }`}
                            />
                          </button>
                          <span
                            className={`text-[10px] font-semibold ${
                              item.enableTicketing
                                ? "text-rose-600 dark:text-rose-400"
                                : "text-gray-400 dark:text-gray-500"
                            }`}
                          >
                            {item.enableTicketing ? "Aktif" : "Nonaktif"}
                          </span>
                        </div>
                      </td>

                      {/* Invoicing */}
                      <td className="px-3 py-4 text-center">
                        <div className="inline-flex flex-col items-center gap-1.5">
                          <button
                            type="button"
                            onClick={() => handleToggle(item.companyId, "enableInvoicing")}
                            className={`relative inline-flex h-6 w-11 shrink-0 cursor-pointer rounded-full border-2 border-transparent transition-colors duration-200 ease-in-out focus:outline-hidden ${
                              item.enableInvoicing
                                ? "bg-emerald-500"
                                : "bg-gray-200 dark:bg-gray-700"
                            }`}
                          >
                            <span
                              className={`pointer-events-none inline-block h-5 w-5 transform rounded-full bg-white shadow-sm ring-0 transition duration-200 ease-in-out ${
                                item.enableInvoicing ? "translate-x-5" : "translate-x-0"
                              }`}
                            />
                          </button>
                          <span
                            className={`text-[10px] font-semibold ${
                              item.enableInvoicing
                                ? "text-emerald-600 dark:text-emerald-400"
                                : "text-gray-400 dark:text-gray-500"
                            }`}
                          >
                            {item.enableInvoicing ? "Aktif" : "Nonaktif"}
                          </span>
                        </div>
                      </td>

                      {/* Gantt & Workload */}
                      <td className="px-3 py-4 text-center">
                        <div className="inline-flex flex-col items-center gap-1.5">
                          <button
                            type="button"
                            onClick={() => handleToggle(item.companyId, "enableWorkload")}
                            className={`relative inline-flex h-6 w-11 shrink-0 cursor-pointer rounded-full border-2 border-transparent transition-colors duration-200 ease-in-out focus:outline-hidden ${
                              item.enableWorkload
                                ? "bg-violet-500"
                                : "bg-gray-200 dark:bg-gray-700"
                            }`}
                          >
                            <span
                              className={`pointer-events-none inline-block h-5 w-5 transform rounded-full bg-white shadow-sm ring-0 transition duration-200 ease-in-out ${
                                item.enableWorkload ? "translate-x-5" : "translate-x-0"
                              }`}
                            />
                          </button>
                          <span
                            className={`text-[10px] font-semibold ${
                              item.enableWorkload
                                ? "text-violet-600 dark:text-violet-400"
                                : "text-gray-400 dark:text-gray-500"
                            }`}
                          >
                            {item.enableWorkload ? "Aktif" : "Nonaktif"}
                          </span>
                        </div>
                      </td>

                      {/* UAT & BAST Digital */}
                      <td className="px-3 py-4 text-center">
                        <div className="inline-flex flex-col items-center gap-1.5">
                          <button
                            type="button"
                            onClick={() => handleToggle(item.companyId, "enableSignOff")}
                            className={`relative inline-flex h-6 w-11 shrink-0 cursor-pointer rounded-full border-2 border-transparent transition-colors duration-200 ease-in-out focus:outline-hidden ${
                              item.enableSignOff ? "bg-sky-500" : "bg-gray-200 dark:bg-gray-700"
                            }`}
                          >
                            <span
                              className={`pointer-events-none inline-block h-5 w-5 transform rounded-full bg-white shadow-sm ring-0 transition duration-200 ease-in-out ${
                                item.enableSignOff ? "translate-x-5" : "translate-x-0"
                              }`}
                            />
                          </button>
                          <span
                            className={`text-[10px] font-semibold ${
                              item.enableSignOff
                                ? "text-sky-600 dark:text-sky-400"
                                : "text-gray-400 dark:text-gray-500"
                            }`}
                          >
                            {item.enableSignOff ? "Aktif" : "Nonaktif"}
                          </span>
                        </div>
                      </td>

                      {/* Quick Actions */}
                      <td className="py-4 pl-4 pr-6 text-right">
                        <div className="inline-flex items-center gap-1.5">
                          {!allActive && (
                            <button
                              type="button"
                              onClick={() => handleToggleAllForCompany(item.companyId, true)}
                              className="rounded-md border border-gray-200 px-2 py-1 text-[10px] font-medium text-gray-600 hover:bg-gray-100 dark:border-gray-800 dark:text-gray-400 dark:hover:bg-gray-800 transition whitespace-nowrap"
                              title="Aktifkan semua 5 modul untuk perusahaan ini"
                            >
                              Aktifkan Semua
                            </button>
                          )}
                          {!allDisabled && (
                            <button
                              type="button"
                              onClick={() => handleToggleAllForCompany(item.companyId, false)}
                              className="rounded-md border border-gray-200 px-2 py-1 text-[10px] font-medium text-gray-600 hover:bg-gray-100 dark:border-gray-800 dark:text-gray-400 dark:hover:bg-gray-800 transition whitespace-nowrap"
                              title="Nonaktifkan semua modul untuk perusahaan ini"
                            >
                              Matikan Semua
                            </button>
                          )}
                          <Button
                            size="sm"
                            variant="outline"
                            onClick={() =>
                              singleUpdateMutation.mutate({
                                companyId: item.companyId,
                                enableDms: item.enableDms,
                                enableTicketing: item.enableTicketing,
                                enableInvoicing: item.enableInvoicing,
                                enableWorkload: item.enableWorkload,
                                enableSignOff: item.enableSignOff,
                              })
                            }
                            disabled={singleUpdateMutation.isPending}
                            className="h-7 px-2 text-[11px] border-indigo-200 text-indigo-600 hover:bg-indigo-50 dark:border-indigo-900/50 dark:text-indigo-400"
                          >
                            {singleUpdateMutation.isPending ? "Menyimpan..." : "Simpan"}
                          </Button>
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}

        {hasUnsavedChanges && (
          <div className="m-4 flex flex-col sm:flex-row items-center justify-between gap-3 rounded-xl border border-amber-200 bg-amber-50/70 p-4 dark:border-amber-900/60 dark:bg-amber-950/40">
            <div className="flex items-center gap-2.5 text-xs font-medium text-amber-800 dark:text-amber-300">
              <Info className="h-4 w-4 shrink-0 text-amber-600 dark:text-amber-400" />
              <span>
                Terdapat perubahan matriks modul yang belum disimpan. Anda dapat menyimpannya langsung di sini.
              </span>
            </div>
            <div className="flex items-center gap-2 w-full sm:w-auto justify-end">
              <Button
                variant="outline"
                size="sm"
                onClick={() => {
                  setHasUnsavedChanges(false);
                  setLocalMatrix(null);
                  refetch();
                }}
                disabled={isFetching}
                className="text-xs text-gray-700 dark:text-gray-300"
              >
                Batalkan
              </Button>
              <Button
                size="sm"
                onClick={() => localMatrix && bulkUpdateMutation.mutate(localMatrix)}
                disabled={bulkUpdateMutation.isPending}
                className="gap-2 bg-emerald-600 text-white hover:bg-emerald-700 shadow-md shadow-emerald-600/20 text-xs font-bold"
              >
                {bulkUpdateMutation.isPending ? (
                  <RefreshCw className="h-3.5 w-3.5 animate-spin" />
                ) : (
                  <Save className="h-3.5 w-3.5" />
                )}
                Simpan Seluruh Matriks
              </Button>
            </div>
          </div>
        )}
      </div>

      {hasUnsavedChanges && (
        <div className="fixed bottom-6 inset-x-0 mx-auto w-full max-w-xl px-4 z-40 animate-in fade-in slide-in-from-bottom-5 duration-200">
          <div className="flex items-center justify-between gap-4 rounded-2xl border border-emerald-200 bg-white/95 px-5 py-3 shadow-xl backdrop-blur-md dark:border-emerald-900/60 dark:bg-gray-900/95">
            <div className="flex items-center gap-2.5 text-xs font-semibold text-gray-800 dark:text-gray-200">
              <span className="relative flex h-2.5 w-2.5">
                <span className="animate-ping absolute inline-flex h-full w-full rounded-full bg-emerald-400 opacity-75"></span>
                <span className="relative inline-flex rounded-full h-2.5 w-2.5 bg-emerald-500"></span>
              </span>
              <span>Perubahan matriks modul belum disimpan</span>
            </div>
            <div className="flex items-center gap-2">
              <Button
                size="sm"
                variant="outline"
                onClick={() => {
                  setHasUnsavedChanges(false);
                  setLocalMatrix(null);
                  refetch();
                }}
                className="text-xs text-gray-600 hover:bg-gray-100 dark:text-gray-300 dark:hover:bg-gray-800"
              >
                Batalkan
              </Button>
              <Button
                size="sm"
                onClick={() => localMatrix && bulkUpdateMutation.mutate(localMatrix)}
                disabled={bulkUpdateMutation.isPending}
                className="gap-1.5 bg-emerald-600 text-xs font-bold text-white shadow-md shadow-emerald-500/30 hover:bg-emerald-700"
              >
                {bulkUpdateMutation.isPending ? (
                  <RefreshCw className="h-3.5 w-3.5 animate-spin" />
                ) : (
                  <Save className="h-3.5 w-3.5" />
                )}
                Simpan Matriks
              </Button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
