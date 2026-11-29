"use client";

import React, { useState, useMemo } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import {
  Tag,
  Layers,
  Plus,
  Pencil,
  Trash2,
  RefreshCw,
  Search,
  Building2,
  Sparkles,
  CheckCircle2,
  XCircle,
  AlertCircle,
  Box,
  Code2,
  Palette,
  Wrench,
  Lightbulb,
  Cloud,
  ShoppingBag,
  Briefcase,
  HelpCircle,
  Globe,
} from "lucide-react";
import { Button } from "@/components/tailgrids/core/button";
import { Input } from "@/components/tailgrids/core/input";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
} from "@/components/tailgrids/core/dialog";
import { toast } from "sonner";
import { useCurrentUser } from "@/hooks/use-current-user";

export interface MasterItemCategory {
  id: number;
  name: string;
  code: string;
  description?: string | null;
  color: string;
  icon: string;
  orderIndex: number;
  isActive: boolean;
  companyId?: number | null;
  companyName?: string | null;
  createdAt?: string;
  updatedAt?: string;
}

interface CompanyItem {
  id: number;
  name: string;
  code: string;
}

const PRESET_COLORS = [
  "#3B82F6", // Blue
  "#10B981", // Emerald
  "#6366F1", // Indigo
  "#8B5CF6", // Purple
  "#EC4899", // Pink
  "#F59E0B", // Amber
  "#EF4444", // Red
  "#06B6D4", // Cyan
  "#14B8A6", // Teal
  "#64748B", // Slate
];

const PRESET_ICONS = [
  { name: "code", label: "Kode & Dev", icon: Code2 },
  { name: "palette", label: "Desain", icon: Palette },
  { name: "check-circle", label: "QA & Audit", icon: CheckCircle2 },
  { name: "wrench", label: "Maintenance", icon: Wrench },
  { name: "box", label: "Produk", icon: Box },
  { name: "lightbulb", label: "Konsultasi", icon: Lightbulb },
  { name: "cloud", label: "Cloud VPS", icon: Cloud },
  { name: "tag", label: "Label Umum", icon: Tag },
  { name: "shopping-bag", label: "Katalog", icon: ShoppingBag },
  { name: "briefcase", label: "Bisnis", icon: Briefcase },
  { name: "layers", label: "Modul", icon: Layers },
];

export function getCategoryIconComponent(iconName?: string) {
  switch (iconName?.toLowerCase()) {
    case "code":
    case "code2":
      return Code2;
    case "palette":
      return Palette;
    case "check-circle":
    case "check":
      return CheckCircle2;
    case "wrench":
    case "tool":
      return Wrench;
    case "box":
    case "package":
      return Box;
    case "lightbulb":
    case "idea":
      return Lightbulb;
    case "cloud":
      return Cloud;
    case "shopping-bag":
    case "shop":
      return ShoppingBag;
    case "briefcase":
      return Briefcase;
    case "layers":
      return Layers;
    default:
      return Tag;
  }
}

export function MasterItemCategoriesManager() {
  const queryClient = useQueryClient();
  const { isAdmin } = useCurrentUser();

  const [selectedCompanyId, setSelectedCompanyId] = useState<string>("all");
  const [statusFilter, setStatusFilter] = useState<string>("all");
  const [searchQuery, setSearchQuery] = useState("");

  // Modal State (Create / Edit)
  const [modalOpen, setModalOpen] = useState(false);
  const [modalMode, setModalMode] = useState<"create" | "edit">("create");
  const [editingId, setEditingId] = useState<number | null>(null);

  // Form State
  const [formName, setFormName] = useState("");
  const [formCode, setFormCode] = useState("");
  const [formDescription, setFormDescription] = useState("");
  const [formColor, setFormColor] = useState("#6366F1");
  const [formIcon, setFormIcon] = useState("tag");
  const [formOrderIndex, setFormOrderIndex] = useState(0);
  const [formIsActive, setFormIsActive] = useState(true);
  const [formCompanyId, setFormCompanyId] = useState<string>("");

  // Delete Confirmation State
  const [deleteModalOpen, setDeleteModalOpen] = useState(false);
  const [itemToDelete, setItemToDelete] = useState<MasterItemCategory | null>(null);

  // Fetch Companies (for Admin)
  const { data: companies = [] } = useQuery<CompanyItem[]>({
    queryKey: ["companiesList"],
    queryFn: async () => {
      const res = await apiClient.get("/companies");
      return res.data?.data || [];
    },
    enabled: isAdmin,
  });

  // Fetch Categories
  const {
    data: categories = [],
    isLoading,
    refetch,
    isFetching,
  } = useQuery<MasterItemCategory[]>({
    queryKey: ["masterItemCategories", selectedCompanyId],
    queryFn: async () => {
      const params = new URLSearchParams();
      if (selectedCompanyId !== "all") {
        params.append("companyId", selectedCompanyId);
      }
      const url = `/master/item-categories${params.toString() ? `?${params.toString()}` : ""}`;
      const res = await apiClient.get(url);
      return res.data?.data || [];
    },
  });

  // Client-Side Filter
  const filteredCategories = useMemo(() => {
    return categories.filter((c) => {
      if (statusFilter === "active" && !c.isActive) return false;
      if (statusFilter === "inactive" && c.isActive) return false;

      if (searchQuery.trim()) {
        const q = searchQuery.toLowerCase().trim();
        const matchName = c.name.toLowerCase().includes(q);
        const matchCode = c.code.toLowerCase().includes(q);
        const matchDesc = (c.description || "").toLowerCase().includes(q);
        if (!matchName && !matchCode && !matchDesc) return false;
      }
      return true;
    });
  }, [categories, statusFilter, searchQuery]);

  // Aggregate Metrics
  const metrics = useMemo(() => {
    const total = categories.length;
    const active = categories.filter((c) => c.isActive).length;
    const globalCount = categories.filter((c) => !c.companyId).length;
    const companySpecific = categories.filter((c) => !!c.companyId).length;
    return { total, active, globalCount, companySpecific };
  }, [categories]);

  // Reset Form
  const resetForm = () => {
    setFormName("");
    setFormCode("");
    setFormDescription("");
    setFormColor("#6366F1");
    setFormIcon("tag");
    setFormOrderIndex(categories.length + 1);
    setFormIsActive(true);
    setFormCompanyId("");
    setEditingId(null);
  };

  // Open Create Modal
  const handleOpenCreate = () => {
    resetForm();
    setModalMode("create");
    setModalOpen(true);
  };

  // Open Edit Modal
  const handleOpenEdit = (item: MasterItemCategory) => {
    setEditingId(item.id);
    setFormName(item.name);
    setFormCode(item.code || "");
    setFormDescription(item.description || "");
    setFormColor(item.color || "#6366F1");
    setFormIcon(item.icon || "tag");
    setFormOrderIndex(item.orderIndex || 0);
    setFormIsActive(item.isActive);
    setFormCompanyId(item.companyId ? String(item.companyId) : "");
    setModalMode("edit");
    setModalOpen(true);
  };

  // Create Mutation
  const createMutation = useMutation({
    mutationFn: async (payload: any) => {
      const res = await apiClient.post("/master/item-categories", payload);
      return res.data;
    },
    onSuccess: (data) => {
      toast.success(data?.message || "Kategori item jasa berhasil ditambahkan.");
      queryClient.invalidateQueries({ queryKey: ["masterItemCategories"] });
      queryClient.invalidateQueries({ queryKey: ["masterItemCategoriesList"] });
      setModalOpen(false);
      resetForm();
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal menambahkan kategori item jasa.");
    },
  });

  // Update Mutation
  const updateMutation = useMutation({
    mutationFn: async ({ id, payload }: { id: number; payload: any }) => {
      const res = await apiClient.put(`/master/item-categories/${id}`, payload);
      return res.data;
    },
    onSuccess: (data) => {
      toast.success(data?.message || "Kategori item jasa berhasil diperbarui.");
      queryClient.invalidateQueries({ queryKey: ["masterItemCategories"] });
      queryClient.invalidateQueries({ queryKey: ["masterItemCategoriesList"] });
      setModalOpen(false);
      resetForm();
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal memperbarui kategori item jasa.");
    },
  });

  // Delete Mutation
  const deleteMutation = useMutation({
    mutationFn: async (id: number) => {
      const res = await apiClient.delete(`/master/item-categories/${id}`);
      return res.data;
    },
    onSuccess: (data) => {
      toast.success(data?.message || "Kategori item jasa berhasil dihapus.");
      queryClient.invalidateQueries({ queryKey: ["masterItemCategories"] });
      queryClient.invalidateQueries({ queryKey: ["masterItemCategoriesList"] });
      setDeleteModalOpen(false);
      setItemToDelete(null);
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal menghapus kategori item jasa.");
    },
  });

  // Handle Form Submit
  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!formName.trim()) {
      toast.error("Nama kategori wajib diisi.");
      return;
    }

    const payload = {
      name: formName.trim(),
      code: formCode.trim() ? formCode.trim().toUpperCase() : null,
      description: formDescription.trim() || null,
      color: formColor,
      icon: formIcon,
      orderIndex: Number(formOrderIndex) || 0,
      isActive: formIsActive,
      companyId: formCompanyId ? Number(formCompanyId) : null,
    };

    if (modalMode === "create") {
      createMutation.mutate(payload);
    } else if (editingId) {
      updateMutation.mutate({ id: editingId, payload });
    }
  };

  return (
    <div className="space-y-6">
      {/* Header Banner */}
      <div className="relative overflow-hidden rounded-3xl border border-gray-200 bg-white p-6 shadow-xs dark:border-gray-800 dark:bg-gray-900">
        <div className="flex flex-col gap-4 md:flex-row md:items-center md:justify-between">
          <div className="space-y-1">
            <div className="flex items-center gap-2.5">
              <span className="flex h-10 w-10 items-center justify-center rounded-2xl bg-indigo-50 text-indigo-600 dark:bg-indigo-950/50 dark:text-indigo-400">
                <Box className="h-5 w-5" />
              </span>
              <div>
                <h2 className="text-lg font-bold text-gray-900 dark:text-white">
                  Master Data Kategori Item Jasa & Produk
                </h2>
                <p className="text-xs text-gray-500 dark:text-gray-400">
                  Konfigurasikan kelompok kategori untuk katalog jasa, lisensi produk, dan penagihan invoice sistem.
                </p>
              </div>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={() => refetch()}
              disabled={isFetching}
              className="rounded-xl border-gray-200 text-xs font-semibold text-gray-700 dark:border-gray-700 dark:text-gray-300"
            >
              <RefreshCw className={`mr-1.5 h-3.5 w-3.5 ${isFetching ? "animate-spin" : ""}`} />
              Segarkan
            </Button>
            <Button
              size="sm"
              onClick={handleOpenCreate}
              className="rounded-xl bg-indigo-600 text-xs font-semibold text-white shadow-xs hover:bg-indigo-700"
            >
              <Plus className="mr-1.5 h-3.5 w-3.5" />
              Tambah Kategori Baru
            </Button>
          </div>
        </div>

        {/* Metrics Grid */}
        <div className="mt-6 grid grid-cols-2 gap-3 sm:grid-cols-4">
          <div className="rounded-2xl border border-gray-100 bg-gray-50/50 p-3.5 dark:border-gray-800 dark:bg-gray-800/40">
            <p className="text-[11px] font-medium text-gray-500">Total Kategori</p>
            <p className="mt-1 text-xl font-bold text-gray-900 dark:text-white">{metrics.total}</p>
          </div>
          <div className="rounded-2xl border border-emerald-100 bg-emerald-50/40 p-3.5 dark:border-emerald-950/40 dark:bg-emerald-950/20">
            <p className="text-[11px] font-medium text-emerald-600 dark:text-emerald-400">Kategori Aktif</p>
            <p className="mt-1 text-xl font-bold text-emerald-700 dark:text-emerald-300">{metrics.active}</p>
          </div>
          <div className="rounded-2xl border border-indigo-100 bg-indigo-50/40 p-3.5 dark:border-indigo-950/40 dark:bg-indigo-950/20">
            <p className="text-[11px] font-medium text-indigo-600 dark:text-indigo-400">Cakupan Global</p>
            <p className="mt-1 text-xl font-bold text-indigo-700 dark:text-indigo-300">{metrics.globalCount}</p>
          </div>
          <div className="rounded-2xl border border-amber-100 bg-amber-50/40 p-3.5 dark:border-amber-950/40 dark:bg-amber-950/20">
            <p className="text-[11px] font-medium text-amber-600 dark:text-amber-400">Khusus Perusahaan</p>
            <p className="mt-1 text-xl font-bold text-amber-700 dark:text-amber-300">{metrics.companySpecific}</p>
          </div>
        </div>
      </div>

      {/* Filter & Search Bar */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div className="relative flex-1">
          <Search className="absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-gray-400" />
          <input
            type="text"
            placeholder="Cari kategori berdasarkan nama, kode, atau deskripsi..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className="w-full rounded-2xl border border-gray-200 bg-white py-2 pl-10 pr-4 text-xs text-gray-800 transition focus:border-indigo-500 focus:outline-hidden dark:border-gray-800 dark:bg-gray-900 dark:text-gray-200"
          />
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {/* Company Filter (Admin Only) */}
          {isAdmin && companies.length > 0 && (
            <select
              value={selectedCompanyId}
              onChange={(e) => setSelectedCompanyId(e.target.value)}
              className="rounded-2xl border border-gray-200 bg-white px-3 py-2 text-xs font-medium text-gray-700 transition focus:border-indigo-500 focus:outline-hidden dark:border-gray-800 dark:bg-gray-900 dark:text-gray-200"
            >
              <option value="all">Semua Cakupan Perusahaan</option>
              {companies.map((c) => (
                <option key={c.id} value={c.id}>
                  {c.name}
                </option>
              ))}
            </select>
          )}

          {/* Status Filter */}
          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="rounded-2xl border border-gray-200 bg-white px-3 py-2 text-xs font-medium text-gray-700 transition focus:border-indigo-500 focus:outline-hidden dark:border-gray-800 dark:bg-gray-900 dark:text-gray-200"
          >
            <option value="all">Semua Status</option>
            <option value="active">Hanya Aktif</option>
            <option value="inactive">Hanya Nonaktif</option>
          </select>
        </div>
      </div>

      {/* Main Categories Cards / Grid */}
      {isLoading ? (
        <div className="flex flex-col items-center justify-center rounded-3xl border border-dashed border-gray-200 bg-white py-16 dark:border-gray-800 dark:bg-gray-900">
          <RefreshCw className="h-8 w-8 animate-spin text-indigo-500" />
          <p className="mt-3 text-xs font-semibold text-gray-500">Memuat data kategori item jasa...</p>
        </div>
      ) : filteredCategories.length === 0 ? (
        <div className="flex flex-col items-center justify-center rounded-3xl border border-dashed border-gray-200 bg-white py-16 text-center dark:border-gray-800 dark:bg-gray-900">
          <Box className="h-10 w-10 text-gray-300 dark:text-gray-600" />
          <p className="mt-3 text-sm font-semibold text-gray-800 dark:text-gray-200">
            Tidak ada kategori yang ditemukan
          </p>
          <p className="mt-1 text-xs text-gray-400">
            Silakan ubah filter pencarian Anda atau tambahkan kategori baru.
          </p>
          <Button
            size="sm"
            onClick={handleOpenCreate}
            className="mt-4 rounded-xl bg-indigo-600 text-xs font-semibold text-white"
          >
            <Plus className="mr-1.5 h-3.5 w-3.5" />
            Tambah Kategori Pertama
          </Button>
        </div>
      ) : (
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
          {filteredCategories.map((item) => {
            const IconComp = getCategoryIconComponent(item.icon);
            return (
              <div
                key={item.id}
                className="group relative flex flex-col justify-between rounded-3xl border border-gray-200 bg-white p-5 shadow-xs transition hover:border-indigo-300 hover:shadow-md dark:border-gray-800 dark:bg-gray-900 dark:hover:border-indigo-900"
              >
                <div>
                  {/* Top Bar: Icon + Scope + Actions */}
                  <div className="flex items-start justify-between gap-2">
                    <div
                      className="flex h-11 w-11 items-center justify-center rounded-2xl shadow-xs"
                      style={{ backgroundColor: `${item.color}15`, color: item.color }}
                    >
                      <IconComp className="h-5 w-5" />
                    </div>

                    <div className="flex items-center gap-1 opacity-90 transition group-hover:opacity-100">
                      <button
                        onClick={() => handleOpenEdit(item)}
                        className="rounded-lg p-1.5 text-gray-400 hover:bg-gray-100 hover:text-indigo-600 dark:hover:bg-gray-800"
                        title="Edit Kategori"
                      >
                        <Pencil className="h-3.5 w-3.5" />
                      </button>
                      <button
                        onClick={() => {
                          setItemToDelete(item);
                          setDeleteModalOpen(true);
                        }}
                        className="rounded-lg p-1.5 text-gray-400 hover:bg-rose-50 hover:text-rose-600 dark:hover:bg-rose-950/40"
                        title="Hapus Kategori"
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                      </button>
                    </div>
                  </div>

                  {/* Title & Code */}
                  <div className="mt-3.5">
                    <div className="flex items-center gap-2">
                      <h3 className="text-sm font-bold text-gray-900 dark:text-white">
                        {item.name}
                      </h3>
                      {item.code && (
                        <span className="rounded-md bg-gray-100 px-1.5 py-0.5 font-mono text-[10px] font-semibold text-gray-600 dark:bg-gray-800 dark:text-gray-400">
                          {item.code}
                        </span>
                      )}
                    </div>
                    <p className="mt-1 line-clamp-2 text-xs text-gray-500 dark:text-gray-400">
                      {item.description || "Tidak ada deskripsi rincian."}
                    </p>
                  </div>
                </div>

                {/* Bottom Badges */}
                <div className="mt-4 border-t border-gray-100 pt-3 dark:border-gray-800">
                  <div className="flex flex-wrap items-center justify-between gap-2 text-[11px]">
                    {/* Scope Badge */}
                    <div className="flex items-center gap-1 text-gray-500 dark:text-gray-400">
                      {item.companyId ? (
                        <span className="inline-flex items-center gap-1 rounded-lg bg-amber-50 px-2 py-0.5 font-medium text-amber-700 dark:bg-amber-950/40 dark:text-amber-400">
                          <Building2 className="h-3 w-3" />
                          {item.companyName || `Company #${item.companyId}`}
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1 rounded-lg bg-indigo-50 px-2 py-0.5 font-medium text-indigo-700 dark:bg-indigo-950/40 dark:text-indigo-400">
                          <Globe className="h-3 w-3" />
                          Global
                        </span>
                      )}
                    </div>

                    {/* Status Badge */}
                    {item.isActive ? (
                      <span className="inline-flex items-center gap-1 font-semibold text-emerald-600 dark:text-emerald-400">
                        <span className="h-1.5 w-1.5 rounded-full bg-emerald-500"></span>
                        Aktif
                      </span>
                    ) : (
                      <span className="inline-flex items-center gap-1 font-semibold text-gray-400">
                        <span className="h-1.5 w-1.5 rounded-full bg-gray-400"></span>
                        Nonaktif
                      </span>
                    )}
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      )}

      {/* Modal: Tambah / Edit Kategori */}
      <Dialog open={modalOpen} onOpenChange={setModalOpen}>
        <DialogContent className="max-w-md rounded-3xl bg-white p-6 shadow-2xl dark:border-gray-800 dark:bg-gray-900">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2 text-base font-bold text-gray-900 dark:text-white">
              <span className="flex h-8 w-8 items-center justify-center rounded-xl bg-indigo-50 text-indigo-600 dark:bg-indigo-950/50 dark:text-indigo-400">
                <Box className="h-4 w-4" />
              </span>
              {modalMode === "create" ? "Tambah Kategori Item Jasa" : "Ubah Kategori Item Jasa"}
            </DialogTitle>
          </DialogHeader>

          <form onSubmit={handleSubmit} className="mt-4 space-y-4">
            {/* Nama Kategori */}
            <div>
              <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Nama Kategori <span className="text-rose-500">*</span>
              </label>
              <Input
                placeholder="Misal: Jasa Pengembangan & API"
                value={formName}
                onChange={(e) => setFormName(e.target.value)}
                required
                className="text-xs"
              />
            </div>

            {/* Kode & Urutan */}
            <div className="grid grid-cols-2 gap-3">
              <div>
                <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Kode Kategori
                </label>
                <Input
                  placeholder="DEV"
                  value={formCode}
                  onChange={(e) => setFormCode(e.target.value.toUpperCase())}
                  className="font-mono text-xs uppercase"
                />
              </div>
              <div>
                <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Urutan Tampil
                </label>
                <Input
                  type="number"
                  min="0"
                  value={formOrderIndex}
                  onChange={(e) => setFormOrderIndex(Number(e.target.value))}
                  className="text-xs"
                />
              </div>
            </div>

            {/* Pilihan Warna */}
            <div>
              <label className="mb-1.5 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Warna Identitas
              </label>
              <div className="flex flex-wrap items-center gap-2">
                {PRESET_COLORS.map((clr) => (
                  <button
                    key={clr}
                    type="button"
                    onClick={() => setFormColor(clr)}
                    className={`h-7 w-7 rounded-xl transition ${
                      formColor.toLowerCase() === clr.toLowerCase()
                        ? "scale-110 ring-2 ring-indigo-500 ring-offset-2"
                        : "opacity-80 hover:opacity-100"
                    }`}
                    style={{ backgroundColor: clr }}
                  />
                ))}
                <input
                  type="text"
                  value={formColor}
                  onChange={(e) => setFormColor(e.target.value)}
                  className="w-20 rounded-xl border border-gray-200 px-2 py-1 font-mono text-[11px] text-gray-700 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                  placeholder="#6366F1"
                />
              </div>
            </div>

            {/* Pilihan Ikon */}
            <div>
              <label className="mb-1.5 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Pilih Ikon Representatif
              </label>
              <div className="grid grid-cols-4 gap-2">
                {PRESET_ICONS.map((ic) => {
                  const Icon = ic.icon;
                  const isSelected = formIcon === ic.name;
                  return (
                    <button
                      key={ic.name}
                      type="button"
                      onClick={() => setFormIcon(ic.name)}
                      className={`flex flex-col items-center gap-1 rounded-xl border p-2 text-center transition ${
                        isSelected
                          ? "border-indigo-600 bg-indigo-50/70 text-indigo-600 dark:border-indigo-500 dark:bg-indigo-950/40 dark:text-indigo-400"
                          : "border-gray-200 bg-white text-gray-500 hover:border-gray-300 dark:border-gray-800 dark:bg-gray-800"
                      }`}
                    >
                      <Icon className="h-4 w-4" />
                      <span className="text-[10px] font-medium leading-tight">{ic.label}</span>
                    </button>
                  );
                })}
              </div>
            </div>

            {/* Deskripsi */}
            <div>
              <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Deskripsi
              </label>
              <textarea
                rows={2}
                placeholder="Rincian jenis deliverable yang dinaungi dalam kategori ini..."
                value={formDescription}
                onChange={(e) => setFormDescription(e.target.value)}
                className="w-full rounded-xl border border-gray-200 bg-white p-2.5 text-xs text-gray-900 transition focus:border-indigo-500 focus:outline-hidden dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              />
            </div>

            {/* Scope Perusahaan (Admin Only) */}
            {isAdmin && (
              <div>
                <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Cakupan Kepemilikan Kategori
                </label>
                <select
                  value={formCompanyId}
                  onChange={(e) => setFormCompanyId(e.target.value)}
                  className="w-full rounded-xl border border-gray-200 bg-white px-3 py-2 text-xs font-medium text-gray-700 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                >
                  <option value="">Global (Berlaku untuk Semua Perusahaan)</option>
                  {companies.map((c) => (
                    <option key={c.id} value={c.id}>
                      Khusus Perusahaan: {c.name}
                    </option>
                  ))}
                </select>
              </div>
            )}

            {/* Status Aktif */}
            <div className="flex items-center gap-2.5 pt-1">
              <input
                type="checkbox"
                id="catIsActive"
                checked={formIsActive}
                onChange={(e) => setFormIsActive(e.target.checked)}
                className="h-4 w-4 rounded-md border-gray-300 text-indigo-600 focus:ring-indigo-500"
              />
              <label
                htmlFor="catIsActive"
                className="cursor-pointer text-xs font-semibold text-gray-700 dark:text-gray-300"
              >
                Status Aktif (dapat dipilih pada katalog invoice item)
              </label>
            </div>

            {/* Action Buttons */}
            <div className="flex items-center justify-end gap-2 pt-3">
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() => setModalOpen(false)}
                className="rounded-xl text-xs font-semibold"
              >
                Batal
              </Button>
              <Button
                type="submit"
                size="sm"
                disabled={createMutation.isPending || updateMutation.isPending}
                className="rounded-xl bg-indigo-600 text-xs font-semibold text-white shadow-xs hover:bg-indigo-700"
              >
                {createMutation.isPending || updateMutation.isPending
                  ? "Menyimpan..."
                  : modalMode === "create"
                  ? "Simpan Kategori"
                  : "Perbarui Kategori"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>

      {/* Modal: Konfirmasi Hapus */}
      <Dialog open={deleteModalOpen} onOpenChange={setDeleteModalOpen}>
        <DialogContent className="max-w-sm rounded-3xl bg-white p-6 shadow-2xl dark:border-gray-800 dark:bg-gray-900">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2 text-base font-bold text-rose-600 dark:text-rose-400">
              <AlertCircle className="h-5 w-5" />
              Hapus Kategori Item Jasa
            </DialogTitle>
          </DialogHeader>

          <div className="mt-3 text-xs text-gray-600 dark:text-gray-300">
            <p>
              Apakah Anda yakin ingin menghapus kategori{" "}
              <strong>&ldquo;{itemToDelete?.name}&rdquo;</strong>?
            </p>
            <p className="mt-2 text-[11px] text-gray-400">
              * Kategori yang sedang digunakan oleh item jasa aktif tidak dapat dihapus. Anda dapat
              menonaktifkan kategori tersebut bila tidak ingin ditampilkan lagi.
            </p>
          </div>

          <div className="mt-5 flex items-center justify-end gap-2">
            <Button
              variant="outline"
              size="sm"
              onClick={() => setDeleteModalOpen(false)}
              className="rounded-xl text-xs font-semibold"
            >
              Batal
            </Button>
            <Button
              size="sm"
              disabled={deleteMutation.isPending}
              onClick={() => itemToDelete && deleteMutation.mutate(itemToDelete.id)}
              className="rounded-xl bg-rose-600 text-xs font-semibold text-white hover:bg-rose-700"
            >
              {deleteMutation.isPending ? "Menghapus..." : "Hapus Permanen"}
            </Button>
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}
