"use client";

import React, { useMemo, useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import {
  AlertTriangle,
  Building2,
  CheckCircle2,
  DollarSign,
  Layers,
  Package,
  Pencil,
  Plus,
  Receipt,
  RefreshCw,
  Search,
  Tag,
  Trash2,
  XCircle,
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

export interface MasterInvoiceItemRecord {
  id: number;
  companyId: number;
  companyName?: string | null;
  code: string;
  name: string;
  description?: string | null;
  category: string;
  unit: string;
  unitPrice: number;
  isActive: boolean;
  createdAt?: string;
  updatedAt?: string;
}

const DEFAULT_CATEGORIES = [
  "Jasa Pengembangan",
  "Desain & Kreatif",
  "Quality Assurance",
  "Pemeliharaan & SLA",
  "Produk & Lisensi",
  "Konsultasi IT",
  "Cloud & Infrastruktur",
  "Lainnya",
];

const DEFAULT_UNITS = [
  "Fitur",
  "Jam",
  "Hari",
  "Bulan",
  "Paket",
  "Lisensi",
  "User / Bulan",
  "Project",
  "Sesi",
];

export function MasterInvoiceItemsManager() {
  const queryClient = useQueryClient();
  const { user, isAdmin } = useCurrentUser();

  const [search, setSearch] = useState("");
  const [companyFilter, setCompanyFilter] = useState("all");
  const [categoryFilter, setCategoryFilter] = useState("all");
  const [statusFilter, setStatusFilter] = useState<"all" | "active" | "inactive">("all");

  // Modal state
  const [modalOpen, setModalOpen] = useState(false);
  const [editingItem, setEditingItem] = useState<MasterInvoiceItemRecord | null>(null);
  const [formCompanyId, setFormCompanyId] = useState("");
  const [formCode, setFormCode] = useState("");
  const [formName, setFormName] = useState("");
  const [formCategory, setFormCategory] = useState("Jasa Pengembangan");
  const [formUnit, setFormUnit] = useState("Fitur");
  const [formUnitPrice, setFormUnitPrice] = useState<number>(0);
  const [formDescription, setFormDescription] = useState("");
  const [formIsActive, setFormIsActive] = useState(true);

  // Delete confirmation
  const [deleteOpen, setDeleteOpen] = useState(false);
  const [itemToDelete, setItemToDelete] = useState<MasterInvoiceItemRecord | null>(null);

  const { data: companies = [] } = useQuery<any[]>({
    queryKey: ["masterCompanies"],
    queryFn: async () => {
      const res = await apiClient.get("/companies");
      return res.data?.data || [];
    },
    enabled: isAdmin,
  });

  const { data: masterCategories = [] } = useQuery<any[]>({
    queryKey: ["masterItemCategories"],
    queryFn: async () => {
      const res = await apiClient.get("/master/item-categories?onlyActive=true");
      return res.data?.data || [];
    },
  });

  const {
    data: items = [],
    isLoading,
    isRefetching,
    refetch,
  } = useQuery<MasterInvoiceItemRecord[]>({
    queryKey: ["masterInvoiceItems", companyFilter, categoryFilter],
    queryFn: async () => {
      const params = new URLSearchParams();
      if (companyFilter !== "all") params.append("companyId", companyFilter);
      if (categoryFilter !== "all") params.append("category", categoryFilter);
      const qs = params.toString();
      const res = await apiClient.get(`/invoices/items${qs ? `?${qs}` : ""}`);
      return res.data?.data || [];
    },
  });

  const availableCategories = useMemo(() => {
    const set = new Set<string>();
    masterCategories.forEach((c: any) => {
      if (c?.name?.trim()) set.add(c.name.trim());
    });
    if (set.size === 0) {
      DEFAULT_CATEGORIES.forEach((c) => set.add(c));
    }
    items.forEach((it) => {
      if (it.category?.trim()) set.add(it.category.trim());
    });
    return Array.from(set);
  }, [masterCategories, items]);

  const availableUnits = useMemo(() => {
    const set = new Set<string>(DEFAULT_UNITS);
    items.forEach((it) => {
      if (it.unit?.trim()) set.add(it.unit.trim());
    });
    if (formUnit.trim()) set.add(formUnit.trim());
    return Array.from(set);
  }, [items, formUnit]);

  const filteredItems = useMemo(() => {
    const q = search.trim().toLowerCase();
    return items.filter((it) => {
      if (statusFilter === "active" && !it.isActive) return false;
      if (statusFilter === "inactive" && it.isActive) return false;
      if (!q) return true;
      return (
        it.name.toLowerCase().includes(q) ||
        it.code.toLowerCase().includes(q) ||
        it.category.toLowerCase().includes(q) ||
        (it.description?.toLowerCase().includes(q) ?? false) ||
        (it.companyName?.toLowerCase().includes(q) ?? false)
      );
    });
  }, [items, search, statusFilter]);

  const metrics = useMemo(() => {
    const total = items.length;
    const active = items.filter((i) => i.isActive).length;
    const categories = new Set(items.map((i) => i.category)).size;
    const avgPrice =
      total > 0
        ? Math.round(items.reduce((acc, i) => acc + (i.unitPrice || 0), 0) / total)
        : 0;
    return { total, active, categories, avgPrice };
  }, [items]);

  const invalidateAll = async () => {
    await queryClient.invalidateQueries({ queryKey: ["masterInvoiceItems"] });
    await queryClient.invalidateQueries({ queryKey: ["invoiceItemOptions"] });
    await queryClient.refetchQueries({ queryKey: ["masterInvoiceItems"] });
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      const payload = {
        companyId: formCompanyId ? Number(formCompanyId) : undefined,
        code: formCode.trim().toUpperCase(),
        name: formName.trim(),
        category: formCategory.trim() || "Jasa Pengembangan",
        unit: formUnit.trim() || "Fitur",
        unitPrice: Number(formUnitPrice) || 0,
        description: formDescription.trim() || null,
        isActive: formIsActive,
      };
      if (editingItem) {
        const res = await apiClient.put(`/invoices/items/${editingItem.id}`, payload);
        return res.data;
      }
      const res = await apiClient.post("/invoices/items", payload);
      return res.data;
    },
    onSuccess: async () => {
      toast.success(
        editingItem
          ? "Rincian item invoice berhasil diperbarui!"
          : "Rincian item invoice berhasil ditambahkan!"
      );
      setModalOpen(false);
      await invalidateAll();
    },
    onError: (err: any) => {
      toast.error(
        err?.response?.data?.message || "Gagal menyimpan rincian item invoice."
      );
    },
  });

  const toggleActiveMutation = useMutation({
    mutationFn: async (item: MasterInvoiceItemRecord) => {
      const res = await apiClient.put(`/invoices/items/${item.id}`, {
        code: item.code,
        name: item.name,
        category: item.category,
        unit: item.unit,
        unitPrice: item.unitPrice,
        description: item.description || null,
        isActive: !item.isActive,
      });
      return res.data;
    },
    onSuccess: async () => {
      toast.success("Status aktif item berhasil diperbarui.");
      await invalidateAll();
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal mengubah status item.");
    },
  });

  const deleteMutation = useMutation({
    mutationFn: async (id: number) => {
      const res = await apiClient.delete(`/invoices/items/${id}`);
      return res.data;
    },
    onSuccess: async () => {
      toast.success("Rincian item invoice berhasil dihapus!");
      setDeleteOpen(false);
      setItemToDelete(null);
      await invalidateAll();
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal menghapus item invoice.");
    },
  });

  const handleOpenCreate = () => {
    setEditingItem(null);
    const defaultComp = user?.companyId
      ? String(user.companyId)
      : companies[0]?.id
      ? String(companies[0].id)
      : "";
    setFormCompanyId(defaultComp);
    setFormCode("");
    setFormName("");
    setFormCategory(availableCategories[0] || "Jasa Pengembangan");
    setFormUnit("Fitur");
    setFormUnitPrice(0);
    setFormDescription("");
    setFormIsActive(true);
    setModalOpen(true);
  };

  const handleOpenEdit = (item: MasterInvoiceItemRecord) => {
    setEditingItem(item);
    setFormCompanyId(String(item.companyId));
    setFormCode(item.code);
    setFormName(item.name);
    setFormCategory(item.category || availableCategories[0] || "Jasa Pengembangan");
    setFormUnit(item.unit || "Fitur");
    setFormUnitPrice(item.unitPrice || 0);
    setFormDescription(item.description || "");
    setFormIsActive(item.isActive);
    setModalOpen(true);
  };

  const handleSaveSubmit = (e?: React.FormEvent) => {
    if (e) e.preventDefault();
    if (saveMutation.isPending) return;
    if (!formName.trim()) {
      toast.error("Nama rincian item invoice wajib diisi.");
      return;
    }
    if (formUnitPrice < 0) {
      toast.error("Harga satuan tidak boleh negatif.");
      return;
    }
    saveMutation.mutate();
  };

  return (
    <div className="space-y-6">
      {/* KPI Overview */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="flex items-center gap-4 rounded-2xl border border-gray-100 bg-white p-5 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-indigo-50 text-indigo-600 dark:bg-indigo-950/40 dark:text-indigo-400">
            <Package className="h-5 w-5" />
          </div>
          <div>
            <p className="text-[11px] font-semibold uppercase text-gray-500">Total Rincian Item</p>
            <h3 className="text-xl font-bold text-gray-900 dark:text-white">{metrics.total} Item</h3>
          </div>
        </div>

        <div className="flex items-center gap-4 rounded-2xl border border-gray-100 bg-white p-5 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-emerald-50 text-emerald-600 dark:bg-emerald-950/40 dark:text-emerald-400">
            <CheckCircle2 className="h-5 w-5" />
          </div>
          <div>
            <p className="text-[11px] font-semibold uppercase text-gray-500">Item Aktif</p>
            <h3 className="text-xl font-bold text-gray-900 dark:text-white">{metrics.active} Aktif</h3>
          </div>
        </div>

        <div className="flex items-center gap-4 rounded-2xl border border-gray-100 bg-white p-5 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-blue-50 text-blue-600 dark:bg-blue-950/40 dark:text-blue-400">
            <Layers className="h-5 w-5" />
          </div>
          <div>
            <p className="text-[11px] font-semibold uppercase text-gray-500">Kategori Terpakai</p>
            <h3 className="text-xl font-bold text-gray-900 dark:text-white">{metrics.categories} Kategori</h3>
          </div>
        </div>

        <div className="flex items-center gap-4 rounded-2xl border border-gray-100 bg-white p-5 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <div className="flex h-11 w-11 items-center justify-center rounded-xl bg-amber-50 text-amber-600 dark:bg-amber-950/40 dark:text-amber-400">
            <DollarSign className="h-5 w-5" />
          </div>
          <div>
            <p className="text-[11px] font-semibold uppercase text-gray-500">Rata-rata Tarif</p>
            <h3 className="text-lg font-bold text-gray-900 dark:text-white">
              Rp {metrics.avgPrice.toLocaleString("id-ID")}
            </h3>
          </div>
        </div>
      </div>

      {/* Main Table Card */}
      <div className="rounded-2xl border border-gray-100 bg-white p-6 shadow-xs dark:border-gray-800 dark:bg-gray-900">
        <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h2 className="text-base font-bold text-gray-900 dark:text-white flex items-center gap-2">
              <Receipt className="h-4 w-4 text-indigo-600" />
              Master Data Rincian Item Invoice
            </h2>
            <p className="text-xs text-gray-500">
              Kelola katalog layanan, produk, satuan, dan tarif standar agar langsung dapat dipilih saat menyusun rincian item pada Invoice.
            </p>
          </div>

          <div className="flex flex-wrap items-center gap-2">
            <Button
              type="button"
              variant="outline"
              size="sm"
              onClick={() => refetch()}
              disabled={isLoading || isRefetching}
              className="gap-1.5"
            >
              <RefreshCw className={`h-3.5 w-3.5 ${isRefetching ? "animate-spin" : ""}`} />
              Segarkan
            </Button>
            <Button
              type="button"
              size="sm"
              onClick={handleOpenCreate}
              className="gap-1.5 bg-indigo-600 text-white hover:bg-indigo-700"
            >
              <Plus className="h-4 w-4" />
              Tambah Rincian Item
            </Button>
          </div>
        </div>

        {/* Filters */}
        <div className="mt-5 grid grid-cols-1 gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <div className="relative">
            <Search className="absolute top-2.5 left-3 h-4 w-4 text-gray-400" />
            <Input
              type="text"
              placeholder="Cari kode, nama, atau deskripsi..."
              value={search}
              onChange={(e) => setSearch(e.target.value)}
              className="pl-9 text-xs"
            />
          </div>

          <select
            value={categoryFilter}
            onChange={(e) => setCategoryFilter(e.target.value)}
            className="w-full rounded-xl border border-gray-200 bg-white px-3 py-2 text-xs text-gray-800 shadow-2xs focus:border-indigo-500 focus:outline-hidden dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
          >
            <option value="all">Semua Kategori</option>
            {availableCategories.map((cat) => (
              <option key={cat} value={cat}>
                {cat}
              </option>
            ))}
          </select>

          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value as any)}
            className="w-full rounded-xl border border-gray-200 bg-white px-3 py-2 text-xs text-gray-800 shadow-2xs focus:border-indigo-500 focus:outline-hidden dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
          >
            <option value="all">Semua Status</option>
            <option value="active">Hanya Aktif</option>
            <option value="inactive">Nonaktif</option>
          </select>

          {isAdmin && (
            <select
              value={companyFilter}
              onChange={(e) => setCompanyFilter(e.target.value)}
              className="w-full rounded-xl border border-gray-200 bg-white px-3 py-2 text-xs text-gray-800 shadow-2xs focus:border-indigo-500 focus:outline-hidden dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
            >
              <option value="all">Semua Perusahaan</option>
              {companies.map((c: any) => (
                <option key={c.id} value={c.id}>
                  {c.name} ({c.code})
                </option>
              ))}
            </select>
          )}
        </div>

        {/* Table */}
        <div className="mt-5 overflow-x-auto rounded-xl border border-gray-100 dark:border-gray-800">
          <table className="w-full text-left text-xs">
            <thead className="bg-gray-50/75 text-gray-600 dark:bg-gray-800/60 dark:text-gray-300">
              <tr>
                <th className="px-4 py-3 font-semibold">Kode</th>
                <th className="px-4 py-3 font-semibold">Nama &amp; Rincian Item</th>
                <th className="px-4 py-3 font-semibold">Kategori</th>
                <th className="px-4 py-3 font-semibold">Satuan</th>
                <th className="px-4 py-3 text-right font-semibold">Tarif Standar</th>
                <th className="px-4 py-3 text-center font-semibold">Status</th>
                <th className="px-4 py-3 text-right font-semibold">Aksi</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 dark:divide-gray-800">
              {isLoading ? (
                <tr>
                  <td colSpan={7} className="py-8 text-center text-gray-400">
                    Memuat katalog rincian item invoice...
                  </td>
                </tr>
              ) : filteredItems.length === 0 ? (
                <tr>
                  <td colSpan={7} className="py-10 text-center">
                    <div className="mx-auto flex max-w-xs flex-col items-center">
                      <Package className="mb-2 h-9 w-9 text-gray-300 dark:text-gray-600" />
                      <p className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                        Belum ada master rincian item invoice
                      </p>
                      <p className="mt-1 text-[11px] text-gray-400">
                        Klik tombol &quot;Tambah Rincian Item&quot; untuk menambahkan layanan atau produk tagihan.
                      </p>
                    </div>
                  </td>
                </tr>
              ) : (
                filteredItems.map((item) => (
                  <tr key={item.id} className="hover:bg-gray-50/50 dark:hover:bg-gray-800/40">
                    <td className="px-4 py-3 font-mono font-bold text-indigo-600 dark:text-indigo-400">
                      {item.code}
                    </td>
                    <td className="px-4 py-3">
                      <div className="font-semibold text-gray-900 dark:text-white">{item.name}</div>
                      {item.description && (
                        <p className="mt-0.5 max-w-md truncate text-[11px] text-gray-500 dark:text-gray-400">
                          {item.description}
                        </p>
                      )}
                      {isAdmin && item.companyName && (
                        <span className="mt-1 inline-flex items-center gap-1 text-[10px] text-gray-400">
                          <Building2 className="h-2.5 w-2.5" />
                          {item.companyName}
                        </span>
                      )}
                    </td>
                    <td className="px-4 py-3">
                      <span className="inline-flex items-center gap-1 rounded-full bg-indigo-50 px-2.5 py-0.5 text-[11px] font-semibold text-indigo-700 dark:bg-indigo-950/40 dark:text-indigo-300">
                        <Tag className="h-3 w-3" />
                        {item.category}
                      </span>
                    </td>
                    <td className="px-4 py-3 text-gray-700 dark:text-gray-300">{item.unit}</td>
                    <td className="px-4 py-3 text-right font-mono font-bold text-gray-900 dark:text-white">
                      Rp {Number(item.unitPrice || 0).toLocaleString("id-ID")}
                    </td>
                    <td className="px-4 py-3 text-center">
                      <button
                        type="button"
                        onClick={() => toggleActiveMutation.mutate(item)}
                        disabled={toggleActiveMutation.isPending}
                        className={`inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-[11px] font-semibold transition ${
                          item.isActive
                            ? "bg-emerald-50 text-emerald-700 hover:bg-emerald-100 dark:bg-emerald-950/40 dark:text-emerald-400"
                            : "bg-gray-100 text-gray-500 hover:bg-gray-200 dark:bg-gray-800 dark:text-gray-400"
                        }`}
                        title="Klik untuk ubah status aktif/nonaktif"
                      >
                        {item.isActive ? (
                          <>
                            <CheckCircle2 className="h-3 w-3" /> Aktif
                          </>
                        ) : (
                          <>
                            <XCircle className="h-3 w-3" /> Nonaktif
                          </>
                        )}
                      </button>
                    </td>
                    <td className="px-4 py-3 text-right">
                      <div className="flex items-center justify-end gap-1.5">
                        <Button
                          type="button"
                          variant="outline"
                          size="sm"
                          onClick={() => handleOpenEdit(item)}
                          className="h-7 w-7 p-0"
                          title="Edit Rincian Item"
                        >
                          <Pencil className="h-3.5 w-3.5 text-gray-600 dark:text-gray-300" />
                        </Button>
                        <Button
                          type="button"
                          variant="outline"
                          size="sm"
                          onClick={() => {
                            setItemToDelete(item);
                            setDeleteOpen(true);
                          }}
                          className="h-7 w-7 border-red-200 p-0 hover:bg-red-50 dark:border-red-900 dark:hover:bg-red-950/30"
                          title="Hapus Rincian Item"
                        >
                          <Trash2 className="h-3.5 w-3.5 text-red-500" />
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* Create / Edit Modal */}
      <Dialog isOpen={modalOpen} onOpenChange={setModalOpen}>
        <DialogContent className="max-w-lg p-6">
          <DialogHeader>
            <DialogTitle className="text-base font-bold text-gray-900 dark:text-white">
              {editingItem ? "Edit Master Rincian Item Invoice" : "Tambah Master Rincian Item Invoice"}
            </DialogTitle>
          </DialogHeader>

          <form onSubmit={handleSaveSubmit} className="mt-4 space-y-4">
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div>
                <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Kode Item (Opsional)
                </label>
                <Input
                  placeholder="Otomatis (mis. ITM-001)"
                  value={formCode}
                  onChange={(e) => setFormCode(e.target.value)}
                  className="font-mono text-xs uppercase"
                />
              </div>

              {isAdmin && (
                <div>
                  <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                    Perusahaan
                  </label>
                  <select
                    value={formCompanyId}
                    onChange={(e) => setFormCompanyId(e.target.value)}
                    disabled={!!editingItem}
                    className="w-full rounded-xl border border-gray-200 bg-white px-3 py-2 text-xs text-gray-800 shadow-2xs focus:border-indigo-500 focus:outline-hidden dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                  >
                    {companies.map((c: any) => (
                      <option key={c.id} value={c.id}>
                        {c.name} ({c.code})
                      </option>
                    ))}
                  </select>
                </div>
              )}
            </div>

            <div>
              <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Nama Layanan / Produk Tagihan <span className="text-rose-500">*</span>
              </label>
              <Input
                placeholder="Misal: Jasa Pengembangan Modul API & Integrasi"
                value={formName}
                onChange={(e) => setFormName(e.target.value)}
                className="text-xs"
                required
              />
            </div>

            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div>
                <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Kategori
                </label>
                <select
                  value={formCategory}
                  onChange={(e) => setFormCategory(e.target.value)}
                  className="w-full rounded-xl border border-gray-200 bg-white px-3 py-2 text-xs text-gray-800 shadow-2xs focus:border-indigo-500 focus:outline-hidden dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                >
                  {availableCategories.map((cat) => (
                    <option key={cat} value={cat}>
                      {cat}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Satuan
                </label>
                <select
                  value={formUnit}
                  onChange={(e) => setFormUnit(e.target.value)}
                  className="w-full rounded-xl border border-gray-200 bg-white px-3 py-2 text-xs text-gray-800 shadow-2xs focus:border-indigo-500 focus:outline-hidden dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                >
                  {availableUnits.map((u) => (
                    <option key={u} value={u}>
                      {u}
                    </option>
                  ))}
                </select>
              </div>
            </div>

            <div>
              <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Harga Satuan Standar (IDR) <span className="text-rose-500">*</span>
              </label>
              <div className="relative">
                <span className="absolute top-1/2 left-3.5 -translate-y-1/2 font-mono text-xs font-bold text-gray-500">
                  Rp
                </span>
                <input
                  type="number"
                  min={0}
                  step={1000}
                  value={formUnitPrice}
                  onChange={(e) => setFormUnitPrice(Number(e.target.value))}
                  className="w-full rounded-xl border border-gray-200 bg-white py-2 pr-4 pl-11 font-mono text-xs font-bold text-gray-900 focus:border-indigo-500 focus:outline-hidden dark:border-gray-700 dark:bg-gray-800 dark:text-white"
                />
              </div>
              <span className="mt-1 block text-[11px] text-gray-400">
                Terbaca: Rp {Number(formUnitPrice || 0).toLocaleString("id-ID")} per {formUnit}
              </span>
            </div>

            <div>
              <label className="mb-1 block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Deskripsi Deliverable / Rincian Pekerjaan Standar
              </label>
              <textarea
                rows={3}
                placeholder="Rincian pekerjaan yang akan otomatis terisi saat item dipilih pada form Invoice..."
                value={formDescription}
                onChange={(e) => setFormDescription(e.target.value)}
                className="w-full rounded-xl border border-gray-200 bg-white p-3 text-xs text-gray-800 focus:border-indigo-500 focus:outline-hidden dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
              />
            </div>

            <label className="flex cursor-pointer items-center gap-2.5 text-xs font-semibold text-gray-700 dark:text-gray-300">
              <input
                type="checkbox"
                checked={formIsActive}
                onChange={(e) => setFormIsActive(e.target.checked)}
                className="h-4 w-4 rounded-sm border-gray-300 text-indigo-600 focus:ring-indigo-500"
              />
              <span>Item Aktif (dapat dipilih pada form pembuatan Invoice)</span>
            </label>

            <div className="flex items-center justify-end gap-2 border-t border-gray-100 pt-3 dark:border-gray-800">
              <Button type="button" variant="outline" size="sm" onClick={() => setModalOpen(false)}>
                Batal
              </Button>
              <Button
                type="button"
                size="sm"
                disabled={saveMutation.isPending}
                onClick={() => handleSaveSubmit()}
                className="bg-indigo-600 text-white hover:bg-indigo-700"
              >
                {saveMutation.isPending
                  ? "Menyimpan..."
                  : editingItem
                  ? "Simpan Perubahan"
                  : "Simpan Item"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>

      {/* Delete Confirmation Modal */}
      <Dialog isOpen={deleteOpen} onOpenChange={setDeleteOpen}>
        <DialogContent className="max-w-sm p-6">
          <DialogHeader>
            <DialogTitle className="flex items-center gap-2 text-base font-bold text-rose-600">
              <AlertTriangle className="h-5 w-5" />
              Konfirmasi Hapus Rincian Item
            </DialogTitle>
          </DialogHeader>
          <p className="mt-2 text-xs text-gray-600 dark:text-gray-300">
            Apakah Anda yakin ingin menghapus item{" "}
            <span className="font-bold text-gray-900 dark:text-white">
              &quot;{itemToDelete?.name}&quot; ({itemToDelete?.code})
            </span>
            ? Invoice yang sudah terbit sebelumnya tidak akan terpengaruh.
          </p>
          <div className="mt-5 flex items-center justify-end gap-2">
            <Button type="button" variant="outline" size="sm" onClick={() => setDeleteOpen(false)}>
              Batal
            </Button>
            <Button
              type="button"
              size="sm"
              disabled={deleteMutation.isPending}
              onClick={() => itemToDelete && deleteMutation.mutate(itemToDelete.id)}
              className="bg-rose-600 text-white hover:bg-rose-700"
            >
              {deleteMutation.isPending ? "Menghapus..." : "Hapus Item"}
            </Button>
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}
