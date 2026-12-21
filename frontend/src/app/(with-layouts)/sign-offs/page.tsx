"use client";

import React, { useRef, useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import { useCurrentUser } from "@/hooks/use-current-user";
import {
  FileCheck2,
  Plus,
  Search,
  Download,
  Upload,
  FileSpreadsheet,
  CheckCircle2,
  Clock,
  AlertCircle,
  XCircle,
  Send,
  ShieldCheck,
  ShieldAlert,
  Building,
  Printer,
  Edit3,
  Trash2,
  Eye,
  Loader2,
  RotateCcw,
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

interface DeliverableChecklistItem {
  item: string;
  passed: boolean;
}

interface SignOffHistoryItem {
  id: number;
  actorUserId?: string | null;
  actorName: string;
  action: string;
  notes?: string | null;
  createdAt: string;
}

interface SignOffItem {
  id: number;
  documentNumber: string;
  title: string;
  signOffType: string;
  milestoneName?: string | null;
  description?: string | null;
  deliverableItemsJson?: string | null;
  attachmentUrl?: string | null;
  status:
    | "Draft"
    | "PendingClientApproval"
    | "RevisionRequested"
    | "Approved"
    | "Rejected";
  companyId: number;
  companyName: string;
  companyCode?: string | null;
  projectId?: number | null;
  projectName?: string | null;
  projectColor: string;
  clientCompanyId?: number | null;
  clientCompanyName?: string | null;
  clientName: string;
  clientRepresentativeName?: string | null;
  clientRepresentativeTitle?: string | null;
  submittedByName?: string | null;
  submittedAt?: string | null;
  reviewedByName?: string | null;
  reviewedAt?: string | null;
  decisionNotes?: string | null;
  digitalSignatureHash?: string | null;
  revisionCount: number;
  createdAt: string;
  updatedAt: string;
  canEdit: boolean;
  canSubmit: boolean;
  canDecide: boolean;
  canDelete: boolean;
  histories: SignOffHistoryItem[];
}

interface SignOffListResponse {
  data: SignOffItem[];
  projects: {
    id: number;
    name: string;
    color: string;
    clientCompanyId?: number | null;
    clientName?: string | null;
  }[];
  partnerCompanies: { id: number; name: string; code: string }[];
  summary: {
    total: number;
    draft: number;
    pendingApproval: number;
    revisionRequested: number;
    approved: number;
    rejected: number;
  };
}

const STATUS_META: Record<
  string,
  { label: string; badgeClass: string }
> = {
  Draft: {
    label: "Draf",
    badgeClass:
      "bg-gray-100 text-gray-700 border-gray-200 dark:bg-gray-800 dark:text-gray-300 dark:border-gray-700",
  },
  PendingClientApproval: {
    label: "Menunggu Persetujuan Klien",
    badgeClass:
      "bg-amber-50 text-amber-700 border-amber-200 dark:bg-amber-950/60 dark:text-amber-300 dark:border-amber-800",
  },
  RevisionRequested: {
    label: "Perlu Revisi",
    badgeClass:
      "bg-orange-50 text-orange-700 border-orange-200 dark:bg-orange-950/60 dark:text-orange-300 dark:border-orange-800",
  },
  Approved: {
    label: "Disetujui (BAST Tersegel)",
    badgeClass:
      "bg-emerald-50 text-emerald-700 border-emerald-200 dark:bg-emerald-950/60 dark:text-emerald-300 dark:border-emerald-800",
  },
  Rejected: {
    label: "Ditolak",
    badgeClass:
      "bg-rose-50 text-rose-700 border-rose-200 dark:bg-rose-950/60 dark:text-rose-300 dark:border-rose-800",
  },
};

function parseChecklist(raw?: string | null): DeliverableChecklistItem[] {
  if (!raw) return [];
  try {
    const parsed = JSON.parse(raw);
    if (Array.isArray(parsed)) {
      return parsed.map((x: any) => ({
        item: String(x.item || x.title || x),
        passed: x.passed !== false,
      }));
    }
  } catch {
    return raw
      .split("\n")
      .map((s) => s.trim())
      .filter(Boolean)
      .map((item) => ({ item, passed: true }));
  }
  return [];
}

export default function SignOffsPage() {
  const queryClient = useQueryClient();
  const { isAdmin, enableSignOff, fullName } = useCurrentUser();
  const fileInputRef = useRef<HTMLInputElement>(null);

  // Filters
  const [projectFilter, setProjectFilter] = useState("ALL");
  const [statusFilter, setStatusFilter] = useState("ALL");
  const [search, setSearch] = useState("");

  // Form Modal State
  const [isFormOpen, setIsFormOpen] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [title, setTitle] = useState("");
  const [signOffType, setSignOffType] = useState("UAT & BAST");
  const [projectId, setProjectId] = useState<string>("");
  const [clientCompanyId, setClientCompanyId] = useState<string>("");
  const [clientName, setClientName] = useState("");
  const [milestoneName, setMilestoneName] = useState("");
  const [clientRepName, setClientRepName] = useState("");
  const [clientRepTitle, setClientRepTitle] = useState("");
  const [attachmentUrl, setAttachmentUrl] = useState("");
  const [description, setDescription] = useState("");
  const [checklist, setChecklist] = useState<DeliverableChecklistItem[]>([]);
  const [newCheckItem, setNewCheckItem] = useState("");
  const [submitImmediately, setSubmitImmediately] = useState(true);

  // Detail & Decision Modal
  const [selectedItem, setSelectedItem] = useState<SignOffItem | null>(null);
  const [decisionNotes, setDecisionNotes] = useState("");
  const [decisionRepName, setDecisionRepName] = useState("");
  const [decisionRepTitle, setDecisionRepTitle] = useState("");

  const [isExporting, setIsExporting] = useState(false);
  const [isImporting, setIsImporting] = useState(false);

  const { data: signOffRes, isLoading } = useQuery<SignOffListResponse>({
    queryKey: ["deliverableSignOffs", projectFilter, statusFilter, search],
    queryFn: async () => {
      const params: Record<string, any> = {};
      if (projectFilter !== "ALL") params.projectId = Number(projectFilter);
      if (statusFilter !== "ALL") params.status = statusFilter;
      if (search.trim()) params.search = search.trim();
      const res = await apiClient.get("/sign-offs", { params });
      return res.data;
    },
    enabled: isAdmin || enableSignOff,
  });

  const resetForm = () => {
    setEditingId(null);
    setTitle("");
    setSignOffType("UAT & BAST");
    setProjectId("");
    setClientCompanyId("");
    setClientName("");
    setMilestoneName("");
    setClientRepName("");
    setClientRepTitle("");
    setAttachmentUrl("");
    setDescription("");
    setChecklist([]);
    setNewCheckItem("");
    setSubmitImmediately(true);
  };

  const openCreateModal = () => {
    resetForm();
    setIsFormOpen(true);
  };

  const openEditModal = (item: SignOffItem) => {
    setEditingId(item.id);
    setTitle(item.title);
    setSignOffType(item.signOffType);
    setProjectId(item.projectId ? String(item.projectId) : "");
    setClientCompanyId(item.clientCompanyId ? String(item.clientCompanyId) : "");
    setClientName(item.clientName);
    setMilestoneName(item.milestoneName || "");
    setClientRepName(item.clientRepresentativeName || "");
    setClientRepTitle(item.clientRepresentativeTitle || "");
    setAttachmentUrl(item.attachmentUrl || "");
    setDescription(item.description || "");
    setChecklist(parseChecklist(item.deliverableItemsJson));
    setSubmitImmediately(false);
    setIsFormOpen(true);
  };

  const saveMutation = useMutation({
    mutationFn: async () => {
      const payload = {
        title: title.trim(),
        signOffType,
        projectId: projectId ? Number(projectId) : null,
        clientCompanyId: clientCompanyId ? Number(clientCompanyId) : null,
        clientName: clientName.trim(),
        milestoneName: milestoneName.trim() || null,
        description: description.trim() || null,
        deliverableItemsJson: checklist.length > 0 ? JSON.stringify(checklist) : null,
        attachmentUrl: attachmentUrl.trim() || null,
        clientRepresentativeName: clientRepName.trim() || null,
        clientRepresentativeTitle: clientRepTitle.trim() || null,
        submitImmediately,
      };
      if (editingId) {
        const res = await apiClient.put(`/sign-offs/${editingId}`, payload);
        return res.data;
      }
      const res = await apiClient.post("/sign-offs", payload);
      return res.data;
    },
    onSuccess: (res) => {
      toast.success(res.message || "Dokumen UAT & BAST berhasil disimpan!");
      setIsFormOpen(false);
      resetForm();
      queryClient.invalidateQueries({ queryKey: ["deliverableSignOffs"] });
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal menyimpan dokumen.");
    },
  });

  const submitMutation = useMutation({
    mutationFn: async (id: number) => {
      const res = await apiClient.post(`/sign-offs/${id}/submit`);
      return res.data;
    },
    onSuccess: (res) => {
      toast.success(res.message || "Dokumen diajukan ke Klien!");
      setSelectedItem(null);
      queryClient.invalidateQueries({ queryKey: ["deliverableSignOffs"] });
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal mengajukan dokumen.");
    },
  });

  const decisionMutation = useMutation({
    mutationFn: async (decision: "Approve" | "RequestRevision" | "Reject") => {
      if (!selectedItem) return;
      const res = await apiClient.post(`/sign-offs/${selectedItem.id}/decision`, {
        decision,
        notes: decisionNotes.trim() || null,
        clientRepresentativeName: decisionRepName.trim() || null,
        clientRepresentativeTitle: decisionRepTitle.trim() || null,
      });
      return res.data;
    },
    onSuccess: (res) => {
      toast.success(res?.message || "Keputusan berhasil dicatat!");
      setSelectedItem(null);
      setDecisionNotes("");
      queryClient.invalidateQueries({ queryKey: ["deliverableSignOffs"] });
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal memproses keputusan.");
    },
  });

  const deleteMutation = useMutation({
    mutationFn: async (id: number) => {
      const res = await apiClient.delete(`/sign-offs/${id}`);
      return res.data;
    },
    onSuccess: (res) => {
      toast.success(res.message || "Dokumen dihapus.");
      if (selectedItem) setSelectedItem(null);
      queryClient.invalidateQueries({ queryKey: ["deliverableSignOffs"] });
    },
    onError: (err: any) => {
      toast.error(err?.response?.data?.message || "Gagal menghapus dokumen.");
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
    } catch {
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
      const res = await apiClient.post("/sign-offs/import-excel", formData, {
        headers: { "Content-Type": "multipart/form-data" },
      });
      toast.success(res.data?.message || "Impor dokumen UAT & BAST berhasil!");
      queryClient.invalidateQueries({ queryKey: ["deliverableSignOffs"] });
    } catch (err: any) {
      toast.error(err?.response?.data?.message || "Gagal mengimpor Excel.");
    } finally {
      setIsImporting(false);
      if (fileInputRef.current) fileInputRef.current.value = "";
    }
  };

  if (!isAdmin && !enableSignOff) {
    return (
      <div className="mx-auto max-w-xl py-20 px-4 text-center space-y-4">
        <div className="mx-auto flex size-14 items-center justify-center rounded-2xl bg-amber-50 text-amber-600 dark:bg-amber-950/50 dark:text-amber-400">
          <ShieldAlert className="h-7 w-7" />
        </div>
        <h1 className="text-lg font-bold text-gray-900 dark:text-white">
          Modul Sign-Off Deliverable / UAT & BAST Digital Nonaktif
        </h1>
        <p className="text-xs text-gray-500 dark:text-gray-400 leading-relaxed">
          Modul ini saat ini dinonaktifkan pada Matriks Modul Perusahaan Anda. Hubungi Administrator Sistem untuk mengaktifkannya di menu Konfigurasi Sistem.
        </p>
      </div>
    );
  }

  const items = signOffRes?.data || [];
  const summary = signOffRes?.summary;
  const projects = signOffRes?.projects || [];
  const partnerCompanies = signOffRes?.partnerCompanies || [];

  return (
    <div className="space-y-6 px-2 lg:px-6 pb-12 mt-2">
      {/* Header */}
      <div className="flex flex-col lg:flex-row lg:items-center justify-between gap-4">
        <div className="flex items-center gap-2.5">
          <div className="flex size-10 items-center justify-center rounded-xl bg-emerald-600 text-white shadow-md shadow-emerald-600/25">
            <FileCheck2 className="h-5 w-5" />
          </div>
          <div>
            <h1 className="text-xl font-bold text-gray-900 dark:text-white">
              Sign-Off Deliverable / UAT & BAST Digital
            </h1>
            <p className="text-xs text-gray-500 dark:text-gray-400">
              Persetujuan hasil kerja proyek bersama Klien, checklist UAT, riwayat revisi, dan segel Berita Acara Serah Terima (BAST) Digital
            </p>
          </div>
        </div>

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
                "/sign-offs/import-template",
                "Template_Import_UAT_BAST_Digital.xlsx"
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
                `/sign-offs/export-excel${q}`,
                `Rekap_UAT_BAST_Digital_${new Date().toISOString().slice(0, 10)}.xlsx`
              );
            }}
            className="gap-1.5 text-xs"
          >
            <Download className="h-3.5 w-3.5 text-sky-600" />
            <span>Export Excel</span>
          </Button>

          <Button
            size="sm"
            onClick={openCreateModal}
            className="gap-1.5 bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold"
          >
            <Plus className="h-3.5 w-3.5" />
            <span>Buat Dokumen UAT / BAST</span>
          </Button>
        </div>
      </div>

      {/* KPI Summary Cards */}
      <div className="grid grid-cols-2 sm:grid-cols-4 gap-3.5">
        <div className="rounded-2xl border border-card-border bg-card-background p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-gray-400">
            <span className="font-semibold uppercase text-[10px]">Total Dokumen</span>
            <FileCheck2 className="h-4 w-4 text-indigo-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-gray-900 dark:text-white">
              {summary?.total ?? 0}
            </span>
            <span className="text-xs text-gray-400">{summary?.draft ?? 0} draf</span>
          </div>
        </div>

        <div className="rounded-2xl border border-card-border bg-card-background p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-gray-400">
            <span className="font-semibold uppercase text-[10px]">Menunggu Klien</span>
            <Clock className="h-4 w-4 text-amber-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-amber-600 dark:text-amber-400">
              {summary?.pendingApproval ?? 0}
            </span>
            <span className="text-xs text-gray-400">menunggu sign-off</span>
          </div>
        </div>

        <div className="rounded-2xl border border-card-border bg-card-background p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-gray-400">
            <span className="font-semibold uppercase text-[10px]">Disetujui (BAST Sah)</span>
            <ShieldCheck className="h-4 w-4 text-emerald-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-emerald-600 dark:text-emerald-400">
              {summary?.approved ?? 0}
            </span>
            <span className="text-xs text-emerald-600 font-semibold">tersegel SHA-256</span>
          </div>
        </div>

        <div className="rounded-2xl border border-card-border bg-card-background p-4 shadow-2xs">
          <div className="flex items-center justify-between text-xs text-gray-400">
            <span className="font-semibold uppercase text-[10px]">Permintaan Revisi</span>
            <RotateCcw className="h-4 w-4 text-orange-500" />
          </div>
          <div className="mt-2 flex items-baseline gap-2">
            <span className="text-2xl font-black text-orange-600 dark:text-orange-400">
              {summary?.revisionRequested ?? 0}
            </span>
            <span className="text-xs text-rose-500">{summary?.rejected ?? 0} ditolak</span>
          </div>
        </div>
      </div>

      {/* Filters Toolbar */}
      <div className="rounded-2xl border border-card-border bg-card-background p-4 shadow-2xs flex flex-col sm:flex-row items-center justify-between gap-3">
        <div className="flex flex-wrap items-center gap-2 w-full sm:w-auto">
          <select
            value={projectFilter}
            onChange={(e) => setProjectFilter(e.target.value)}
            className="rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 px-3 py-2 text-xs font-medium"
          >
            <option value="ALL">Semua Proyek</option>
            {projects.map((p) => (
              <option key={p.id} value={String(p.id)}>
                {p.name}
              </option>
            ))}
          </select>

          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 px-3 py-2 text-xs font-medium"
          >
            <option value="ALL">Semua Status</option>
            <option value="Draft">Draf</option>
            <option value="PendingClientApproval">Menunggu Persetujuan Klien</option>
            <option value="RevisionRequested">Perlu Revisi</option>
            <option value="Approved">Disetujui (BAST Digital)</option>
            <option value="Rejected">Ditolak</option>
          </select>
        </div>

        <div className="relative w-full sm:w-72">
          <Search className="absolute left-3 top-1/2 -translate-y-1/2 h-3.5 w-3.5 text-gray-400" />
          <Input
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            placeholder="Cari no BAST, judul, klien..."
            className="pl-8 text-xs w-full"
          />
        </div>
      </div>

      {/* Deliverable Sign-Off Cards / Table */}
      {isLoading ? (
        <div className="py-20 text-center rounded-2xl border border-card-border bg-card-background">
          <Loader2 className="mx-auto h-7 w-7 animate-spin text-emerald-600" />
          <p className="mt-2 text-xs text-gray-500">Memuat dokumen UAT & BAST Digital...</p>
        </div>
      ) : items.length === 0 ? (
        <div className="py-20 text-center rounded-2xl border border-dashed border-gray-200 dark:border-gray-800 text-xs text-gray-400 space-y-3">
          <FileCheck2 className="mx-auto h-10 w-10 text-gray-300 dark:text-gray-700" />
          <p>Belum ada dokumen Sign-Off Deliverable / UAT & BAST Digital.</p>
        </div>
      ) : (
        <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
          {items.map((item) => {
            const st = STATUS_META[item.status] || STATUS_META.Draft;
            const parsedChecks = parseChecklist(item.deliverableItemsJson);

            return (
              <div
                key={item.id}
                className="rounded-2xl border border-card-border bg-card-background p-5 shadow-2xs hover:shadow-md transition flex flex-col justify-between space-y-4"
              >
                <div className="space-y-2.5">
                  <div className="flex items-center justify-between gap-2 flex-wrap">
                    <div className="flex items-center gap-2">
                      <span className="rounded-md bg-gray-100 dark:bg-gray-800 px-2 py-0.5 font-mono text-[11px] font-bold text-gray-700 dark:text-gray-200">
                        {item.documentNumber}
                      </span>
                      <span className="rounded-md bg-indigo-50 dark:bg-indigo-950/60 px-2 py-0.5 text-[10px] font-bold text-indigo-700 dark:text-indigo-300">
                        {item.signOffType}
                      </span>
                    </div>

                    <span
                      className={`rounded-full border px-2.5 py-0.5 text-[10px] font-bold ${st.badgeClass}`}
                    >
                      {st.label}
                    </span>
                  </div>

                  <h3 className="text-base font-bold text-gray-900 dark:text-white leading-snug">
                    {item.title}
                  </h3>

                  <div className="flex flex-wrap items-center gap-2 text-xs text-gray-500">
                    {item.projectName && (
                      <span
                        className="rounded px-2 py-0.5 text-[10px] font-bold text-white"
                        style={{ backgroundColor: item.projectColor }}
                      >
                        {item.projectName}
                      </span>
                    )}
                    {item.milestoneName && (
                      <span className="text-[11px] font-semibold text-gray-600 dark:text-gray-300">
                        • {item.milestoneName}
                      </span>
                    )}
                  </div>

                  <div className="rounded-xl bg-gray-50 dark:bg-gray-800/50 p-3 text-xs space-y-1">
                    <div className="flex items-center justify-between">
                      <span className="text-gray-400">Pihak Klien:</span>
                      <span className="font-bold text-gray-800 dark:text-gray-200 flex items-center gap-1">
                        <Building className="h-3 w-3 text-emerald-500" />
                        {item.clientName}
                      </span>
                    </div>
                    {item.clientRepresentativeName && (
                      <div className="flex items-center justify-between">
                        <span className="text-gray-400">PIC Penandatangan:</span>
                        <span className="font-medium text-gray-700 dark:text-gray-300">
                          {item.clientRepresentativeName}
                          {item.clientRepresentativeTitle
                            ? ` (${item.clientRepresentativeTitle})`
                            : ""}
                        </span>
                      </div>
                    )}
                    {parsedChecks.length > 0 && (
                      <div className="flex items-center justify-between">
                        <span className="text-gray-400">Checklist UAT:</span>
                        <span className="font-semibold text-emerald-600">
                          {parsedChecks.filter((c) => c.passed).length} /{" "}
                          {parsedChecks.length} Terpenuhi
                        </span>
                      </div>
                    )}
                  </div>

                  {item.digitalSignatureHash && (
                    <div className="rounded-xl border border-emerald-200 bg-emerald-50/70 dark:border-emerald-900/60 dark:bg-emerald-950/30 p-2.5 flex items-center gap-2 text-[11px] text-emerald-800 dark:text-emerald-300">
                      <ShieldCheck className="h-4 w-4 shrink-0 text-emerald-600" />
                      <div className="min-w-0">
                        <div className="font-bold">BAST Digital Tersegel (SHA-256)</div>
                        <div className="font-mono text-[10px] truncate opacity-80">
                          {item.digitalSignatureHash}
                        </div>
                      </div>
                    </div>
                  )}
                </div>

                {/* Card Footer Actions */}
                <div className="pt-3 border-t border-gray-100 dark:border-gray-800 flex items-center justify-between gap-2">
                  <span className="text-[11px] text-gray-400">
                    Update: {new Date(item.updatedAt).toLocaleDateString("id-ID")}
                    {item.revisionCount > 0 && ` • Revisi #${item.revisionCount}`}
                  </span>

                  <div className="flex items-center gap-1.5">
                    <Button
                      size="sm"
                      variant="outline"
                      onClick={() => {
                        setSelectedItem(item);
                        setDecisionRepName(item.clientRepresentativeName || fullName || "");
                        setDecisionRepTitle(item.clientRepresentativeTitle || "");
                        setDecisionNotes("");
                      }}
                      className="h-8 px-2.5 text-xs gap-1"
                    >
                      <Eye className="h-3.5 w-3.5" />
                      <span>{item.canDecide ? "Review & Sign-Off" : "Buka BAST"}</span>
                    </Button>

                    {item.canSubmit && (
                      <Button
                        size="sm"
                        onClick={() => submitMutation.mutate(item.id)}
                        disabled={submitMutation.isPending}
                        className="h-8 px-2.5 text-xs gap-1 bg-indigo-600 hover:bg-indigo-700 text-white"
                      >
                        <Send className="h-3 w-3" />
                        <span>Ajukan</span>
                      </Button>
                    )}

                    {item.canEdit && (
                      <button
                        type="button"
                        onClick={() => openEditModal(item)}
                        className="p-1.5 rounded-lg text-gray-400 hover:text-indigo-600 hover:bg-indigo-50 dark:hover:bg-indigo-950/50"
                        title="Edit dokumen"
                      >
                        <Edit3 className="h-4 w-4" />
                      </button>
                    )}

                    {item.canDelete && (
                      <button
                        type="button"
                        onClick={() => deleteMutation.mutate(item.id)}
                        className="p-1.5 rounded-lg text-gray-400 hover:text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-950/50"
                        title="Hapus dokumen"
                      >
                        <Trash2 className="h-4 w-4" />
                      </button>
                    )}
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      )}

      {/* MODAL BUAT / EDIT DOKUMEN SIGN-OFF */}
      <Dialog isOpen={isFormOpen} onOpenChange={setIsFormOpen}>
        <DialogContent className="max-w-2xl max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle className="text-base font-bold flex items-center gap-2">
              <FileCheck2 className="h-5 w-5 text-emerald-600" />
              <span>
                {editingId
                  ? "Edit Dokumen Sign-Off / UAT & BAST"
                  : "Buat Dokumen Sign-Off Deliverable / UAT & BAST Baru"}
              </span>
            </DialogTitle>
          </DialogHeader>

          <form
            onSubmit={(e) => {
              e.preventDefault();
              if (!title.trim()) {
                toast.error("Judul dokumen wajib diisi.");
                return;
              }
              saveMutation.mutate();
            }}
            className="space-y-4 py-2"
          >
            <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
              <div className="sm:col-span-2 space-y-1">
                <label className="text-xs font-semibold">Judul Deliverable / BAST *</label>
                <Input
                  value={title}
                  onChange={(e) => setTitle(e.target.value)}
                  placeholder="contoh: Serah Terima UAT Fase 1 - Portal Pelanggan"
                  required
                  className="text-xs"
                />
              </div>

              <div className="space-y-1">
                <label className="text-xs font-semibold">Tipe Dokumen</label>
                <select
                  value={signOffType}
                  onChange={(e) => setSignOffType(e.target.value)}
                  className="w-full rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 p-2.5 text-xs"
                >
                  <option value="UAT & BAST">UAT & BAST</option>
                  <option value="UAT">Dokumen UAT</option>
                  <option value="BAST">BAST Resmi</option>
                  <option value="Milestone">Sign-Off Milestone</option>
                </select>
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div className="space-y-1">
                <label className="text-xs font-semibold">Proyek Terkait</label>
                <select
                  value={projectId}
                  onChange={(e) => {
                    const pid = e.target.value;
                    setProjectId(pid);
                    const found = projects.find((p) => String(p.id) === pid);
                    if (found) {
                      if (found.clientCompanyId) {
                        setClientCompanyId(String(found.clientCompanyId));
                      }
                      if (found.clientName && !clientName) {
                        setClientName(found.clientName);
                      }
                    }
                  }}
                  className="w-full rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 p-2.5 text-xs"
                >
                  <option value="">-- Pilih Proyek --</option>
                  {projects.map((p) => (
                    <option key={p.id} value={String(p.id)}>
                      {p.name}
                    </option>
                  ))}
                </select>
              </div>

              <div className="space-y-1">
                <label className="text-xs font-semibold">Milestone / Fase Rilis</label>
                <Input
                  value={milestoneName}
                  onChange={(e) => setMilestoneName(e.target.value)}
                  placeholder="contoh: Milestone 2 - Go Live"
                  className="text-xs"
                />
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div className="space-y-1">
                <label className="text-xs font-semibold">
                  Perusahaan Klien Terhubung (Agar User Klien Bisa Approve)
                </label>
                <select
                  value={clientCompanyId}
                  onChange={(e) => {
                    const cid = e.target.value;
                    setClientCompanyId(cid);
                    const comp = partnerCompanies.find((c) => String(c.id) === cid);
                    if (comp) setClientName(comp.name);
                  }}
                  className="w-full rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 p-2.5 text-xs"
                >
                  <option value="">-- Pilih Perusahaan Mitra/Klien (Opsional) --</option>
                  {partnerCompanies.map((c) => (
                    <option key={c.id} value={String(c.id)}>
                      [{c.code}] {c.name}
                    </option>
                  ))}
                </select>
              </div>

              <div className="space-y-1">
                <label className="text-xs font-semibold">Nama Instansi Klien *</label>
                <Input
                  value={clientName}
                  onChange={(e) => setClientName(e.target.value)}
                  placeholder="contoh: PT Mitra Klien Sejahtera"
                  required
                  className="text-xs"
                />
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div className="space-y-1">
                <label className="text-xs font-semibold">Nama PIC Klien</label>
                <Input
                  value={clientRepName}
                  onChange={(e) => setClientRepName(e.target.value)}
                  placeholder="contoh: Hendra Wijaya"
                  className="text-xs"
                />
              </div>

              <div className="space-y-1">
                <label className="text-xs font-semibold">Jabatan PIC Klien</label>
                <Input
                  value={clientRepTitle}
                  onChange={(e) => setClientRepTitle(e.target.value)}
                  placeholder="contoh: Head of IT Operations"
                  className="text-xs"
                />
              </div>
            </div>

            <div className="space-y-1">
              <label className="text-xs font-semibold">
                Ringkasan Ruang Lingkup Deliverable
              </label>
              <textarea
                rows={3}
                value={description}
                onChange={(e) => setDescription(e.target.value)}
                placeholder="Uraikan hasil pekerjaan yang diserahterimakan pada tahap ini..."
                className="w-full rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-800 p-2.5 text-xs"
              />
            </div>

            {/* Checklist UAT Builder */}
            <div className="rounded-xl border border-card-border bg-gray-50/70 dark:bg-gray-800/40 p-3.5 space-y-2.5">
              <label className="text-xs font-bold text-gray-800 dark:text-gray-200 block">
                Checklist Kriteria Penerimaan / Skenario UAT
              </label>
              <div className="flex gap-2">
                <Input
                  value={newCheckItem}
                  onChange={(e) => setNewCheckItem(e.target.value)}
                  onKeyDown={(e) => {
                    if (e.key === "Enter") {
                      e.preventDefault();
                      if (newCheckItem.trim()) {
                        setChecklist((prev) => [
                          ...prev,
                          { item: newCheckItem.trim(), passed: true },
                        ]);
                        setNewCheckItem("");
                      }
                    }
                  }}
                  placeholder="Tambah butir pengujian UAT / deliverable..."
                  className="text-xs"
                />
                <Button
                  type="button"
                  size="sm"
                  variant="outline"
                  onClick={() => {
                    if (newCheckItem.trim()) {
                      setChecklist((prev) => [
                        ...prev,
                        { item: newCheckItem.trim(), passed: true },
                      ]);
                      setNewCheckItem("");
                    }
                  }}
                  className="text-xs shrink-0"
                >
                  + Tambah
                </Button>
              </div>

              {checklist.length > 0 && (
                <div className="space-y-1.5 pt-1">
                  {checklist.map((c, idx) => (
                    <div
                      key={idx}
                      className="flex items-center justify-between gap-2 rounded-lg bg-white dark:bg-gray-900 px-3 py-1.5 text-xs border border-gray-200 dark:border-gray-700"
                    >
                      <label className="flex items-center gap-2 cursor-pointer min-w-0">
                        <input
                          type="checkbox"
                          checked={c.passed}
                          onChange={(e) =>
                            setChecklist((prev) =>
                              prev.map((it, i) =>
                                i === idx ? { ...it, passed: e.target.checked } : it
                              )
                            )
                          }
                          className="accent-emerald-600"
                        />
                        <span className="truncate">{c.item}</span>
                      </label>
                      <button
                        type="button"
                        onClick={() =>
                          setChecklist((prev) => prev.filter((_, i) => i !== idx))
                        }
                        className="text-gray-400 hover:text-rose-500"
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                      </button>
                    </div>
                  ))}
                </div>
              )}
            </div>

            <div className="space-y-1">
              <label className="text-xs font-semibold">
                Tautan Dokumen Lampiran / Bukti UAT (Opsional)
              </label>
              <Input
                value={attachmentUrl}
                onChange={(e) => setAttachmentUrl(e.target.value)}
                placeholder="https://... atau path dokumen repositori"
                className="text-xs"
              />
            </div>

            {!editingId && (
              <label className="flex items-center gap-2.5 rounded-xl border border-emerald-200 bg-emerald-50/50 dark:border-emerald-900/50 dark:bg-emerald-950/30 p-3 cursor-pointer text-xs font-semibold text-emerald-800 dark:text-emerald-300">
                <input
                  type="checkbox"
                  checked={submitImmediately}
                  onChange={(e) => setSubmitImmediately(e.target.checked)}
                  className="size-4 accent-emerald-600"
                />
                <span>Langsung ajukan ke Klien untuk review & tanda tangan BAST Digital</span>
              </label>
            )}

            <DialogFooter className="pt-2">
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() => setIsFormOpen(false)}
                className="text-xs"
              >
                Batal
              </Button>
              <Button
                type="submit"
                size="sm"
                disabled={saveMutation.isPending}
                className="bg-emerald-600 hover:bg-emerald-700 text-white text-xs font-semibold"
              >
                {saveMutation.isPending ? "Menyimpan..." : "Simpan Dokumen"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      {/* MODAL PREVIEW SERTIFIKAT BAST DIGITAL & KEPUTUSAN KLIEN */}
      <Dialog
        isOpen={!!selectedItem}
        onOpenChange={(open) => !open && setSelectedItem(null)}
      >
        <DialogContent className="max-w-3xl max-h-[92vh] overflow-y-auto">
          {selectedItem && (
            <div className="space-y-5">
              <DialogHeader>
                <div className="flex items-center justify-between gap-2 pr-6">
                  <DialogTitle className="text-base font-bold flex items-center gap-2">
                    <FileCheck2 className="h-5 w-5 text-emerald-600" />
                    <span>Dokumen Resmi {selectedItem.documentNumber}</span>
                  </DialogTitle>
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
                    onClick={() => window.print()}
                    className="gap-1.5 text-xs print:hidden"
                  >
                    <Printer className="h-3.5 w-3.5" />
                    <span>Cetak / PDF</span>
                  </Button>
                </div>
              </DialogHeader>

              {/* Formal BAST Document Sheet */}
              <div className="rounded-2xl border-2 border-gray-200 dark:border-gray-700 bg-white dark:bg-gray-900 p-6 space-y-5">
                <div className="text-center border-b border-gray-200 dark:border-gray-800 pb-4 space-y-1">
                  <p className="text-[11px] font-bold uppercase tracking-widest text-emerald-600">
                    BERITA ACARA SERAH TERIMA PEKERJAAN & USER ACCEPTANCE TEST
                  </p>
                  <h2 className="text-lg font-black text-gray-900 dark:text-white">
                    {selectedItem.title}
                  </h2>
                  <p className="font-mono text-xs text-gray-500">
                    Nomor: <strong>{selectedItem.documentNumber}</strong> • Tipe:{" "}
                    {selectedItem.signOffType}
                  </p>
                </div>

                {/* Parties Grid */}
                <div className="grid grid-cols-1 sm:grid-cols-2 gap-4 text-xs">
                  <div className="rounded-xl bg-gray-50 dark:bg-gray-800/60 p-3.5 space-y-1">
                    <span className="text-[10px] font-bold uppercase text-gray-400">
                      PIHAK PERTAMA (PELAKSANA)
                    </span>
                    <p className="font-bold text-gray-900 dark:text-white">
                      {selectedItem.companyName}
                    </p>
                    <p className="text-gray-500">
                      Diajukan oleh: {selectedItem.submittedByName || "Tim Proyek"}
                    </p>
                    {selectedItem.projectName && (
                      <p className="text-indigo-600 dark:text-indigo-400 font-semibold">
                        Proyek: {selectedItem.projectName}
                      </p>
                    )}
                  </div>

                  <div className="rounded-xl bg-gray-50 dark:bg-gray-800/60 p-3.5 space-y-1">
                    <span className="text-[10px] font-bold uppercase text-gray-400">
                      PIHAK KEDUA (PENERIMA / KLIEN)
                    </span>
                    <p className="font-bold text-gray-900 dark:text-white">
                      {selectedItem.clientName}
                    </p>
                    <p className="text-gray-500">
                      Perwakilan:{" "}
                      {selectedItem.clientRepresentativeName || "Belum ditentukan"}
                      {selectedItem.clientRepresentativeTitle
                        ? ` (${selectedItem.clientRepresentativeTitle})`
                        : ""}
                    </p>
                    {selectedItem.milestoneName && (
                      <p className="text-emerald-600 font-semibold">
                        Tahap: {selectedItem.milestoneName}
                      </p>
                    )}
                  </div>
                </div>

                {selectedItem.description && (
                  <div className="space-y-1 text-xs">
                    <h4 className="font-bold text-gray-800 dark:text-gray-200">
                      Deskripsi Ruang Lingkup Pekerjaan:
                    </h4>
                    <p className="text-gray-600 dark:text-gray-300 leading-relaxed whitespace-pre-line">
                      {selectedItem.description}
                    </p>
                  </div>
                )}

                {/* Checklist UAT */}
                {parseChecklist(selectedItem.deliverableItemsJson).length > 0 && (
                  <div className="space-y-2 text-xs">
                    <h4 className="font-bold text-gray-800 dark:text-gray-200">
                      Rincian Kriteria Pengujian & Deliverable:
                    </h4>
                    <div className="divide-y divide-gray-100 dark:divide-gray-800 rounded-xl border border-gray-200 dark:border-gray-800">
                      {parseChecklist(selectedItem.deliverableItemsJson).map((c, idx) => (
                        <div
                          key={idx}
                          className="flex items-center justify-between px-3.5 py-2"
                        >
                          <span className="font-medium text-gray-800 dark:text-gray-200">
                            {idx + 1}. {c.item}
                          </span>
                          <span
                            className={`inline-flex items-center gap-1 font-bold text-[11px] ${
                              c.passed ? "text-emerald-600" : "text-amber-600"
                            }`}
                          >
                            {c.passed ? (
                              <>
                                <CheckCircle2 className="h-3.5 w-3.5" /> Passed
                              </>
                            ) : (
                              <>
                                <AlertCircle className="h-3.5 w-3.5" /> Catatan
                              </>
                            )}
                          </span>
                        </div>
                      ))}
                    </div>
                  </div>
                )}

                {/* Digital Seal Box */}
                {selectedItem.status === "Approved" &&
                  selectedItem.digitalSignatureHash && (
                    <div className="rounded-xl border-2 border-emerald-500/40 bg-emerald-50/70 dark:bg-emerald-950/30 p-4 space-y-1.5">
                      <div className="flex items-center gap-2 text-emerald-700 dark:text-emerald-300 font-bold text-xs">
                        <ShieldCheck className="h-5 w-5 text-emerald-600" />
                        <span>
                          DISAHKAN & DITANDATANGANI SECARA DIGITAL — BAST VALID
                        </span>
                      </div>
                      <p className="text-xs text-gray-700 dark:text-gray-300">
                        Disetujui oleh{" "}
                        <strong>
                          {selectedItem.clientRepresentativeName ||
                            selectedItem.reviewedByName}
                        </strong>{" "}
                        pada{" "}
                        {selectedItem.reviewedAt
                          ? new Date(selectedItem.reviewedAt).toLocaleString("id-ID")
                          : "-"}
                      </p>
                      <p className="font-mono text-[10px] text-emerald-800 dark:text-emerald-400 break-all">
                        SHA-256 Digital Seal: {selectedItem.digitalSignatureHash}
                      </p>
                    </div>
                  )}

                {selectedItem.decisionNotes && (
                  <div className="rounded-xl bg-amber-50/70 dark:bg-amber-950/30 border border-amber-200 dark:border-amber-800 p-3 text-xs">
                    <span className="font-bold text-amber-800 dark:text-amber-300 block">
                      Catatan Reviewer / Klien:
                    </span>
                    <p className="text-gray-700 dark:text-gray-300 mt-0.5">
                      {selectedItem.decisionNotes}
                    </p>
                  </div>
                )}
              </div>

              {/* Client Acceptance Decision Panel */}
              {selectedItem.canDecide && (
                <div className="rounded-2xl border-2 border-indigo-200 dark:border-indigo-800 bg-indigo-50/50 dark:bg-indigo-950/20 p-4 space-y-3 print:hidden">
                  <h4 className="text-sm font-bold text-gray-900 dark:text-white flex items-center gap-2">
                    <ShieldCheck className="h-4 w-4 text-indigo-600" />
                    <span>Panel Keputusan & Pengesahan Klien (Client Acceptance)</span>
                  </h4>

                  <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
                    <div className="space-y-1">
                      <label className="text-xs font-semibold">
                        Nama Penandatangan (PIC Klien)
                      </label>
                      <Input
                        value={decisionRepName}
                        onChange={(e) => setDecisionRepName(e.target.value)}
                        placeholder="Nama lengkap penandatangan"
                        className="text-xs bg-white dark:bg-gray-900"
                      />
                    </div>
                    <div className="space-y-1">
                      <label className="text-xs font-semibold">Jabatan Penandatangan</label>
                      <Input
                        value={decisionRepTitle}
                        onChange={(e) => setDecisionRepTitle(e.target.value)}
                        placeholder="Jabatan resmi"
                        className="text-xs bg-white dark:bg-gray-900"
                      />
                    </div>
                  </div>

                  <div className="space-y-1">
                    <label className="text-xs font-semibold">
                      Catatan Keputusan / Permintaan Revisi (Wajib diisi bila meminta revisi atau menolak)
                    </label>
                    <textarea
                      rows={2}
                      value={decisionNotes}
                      onChange={(e) => setDecisionNotes(e.target.value)}
                      placeholder="Tuliskan catatan hasil pemeriksaan UAT..."
                      className="w-full rounded-xl border border-gray-300 dark:border-gray-700 bg-white dark:bg-gray-900 p-2.5 text-xs"
                    />
                  </div>

                  <div className="flex flex-wrap items-center justify-end gap-2 pt-1">
                    <Button
                      type="button"
                      size="sm"
                      variant="outline"
                      disabled={decisionMutation.isPending}
                      onClick={() => decisionMutation.mutate("Reject")}
                      className="text-xs text-rose-600 border-rose-200 hover:bg-rose-50 gap-1"
                    >
                      <XCircle className="h-3.5 w-3.5" />
                      <span>Tolak</span>
                    </Button>
                    <Button
                      type="button"
                      size="sm"
                      variant="outline"
                      disabled={decisionMutation.isPending}
                      onClick={() => decisionMutation.mutate("RequestRevision")}
                      className="text-xs text-amber-700 border-amber-300 hover:bg-amber-50 gap-1"
                    >
                      <RotateCcw className="h-3.5 w-3.5" />
                      <span>Minta Revisi</span>
                    </Button>
                    <Button
                      type="button"
                      size="sm"
                      disabled={decisionMutation.isPending}
                      onClick={() => decisionMutation.mutate("Approve")}
                      className="text-xs bg-emerald-600 hover:bg-emerald-700 text-white font-bold gap-1.5"
                    >
                      <ShieldCheck className="h-4 w-4" />
                      <span>Setujui & Segel BAST Digital</span>
                    </Button>
                  </div>
                </div>
              )}

              {/* Approval Timeline History */}
              {selectedItem.histories.length > 0 && (
                <div className="space-y-2 text-xs print:hidden">
                  <h4 className="font-bold text-gray-700 dark:text-gray-300">
                    Jejak Riwayat Persetujuan (Approval History):
                  </h4>
                  <div className="space-y-2">
                    {selectedItem.histories.map((h) => (
                      <div
                        key={h.id}
                        className="flex items-start justify-between gap-3 rounded-xl bg-gray-50 dark:bg-gray-800/50 p-2.5"
                      >
                        <div>
                          <span className="font-bold text-gray-900 dark:text-white">
                            {h.actorName}
                          </span>{" "}
                          <span className="rounded bg-indigo-50 dark:bg-indigo-950 px-1.5 py-0.5 text-[10px] font-bold text-indigo-700 dark:text-indigo-300">
                            {h.action}
                          </span>
                          {h.notes && (
                            <p className="text-gray-500 mt-0.5">{h.notes}</p>
                          )}
                        </div>
                        <span className="text-[10px] font-mono text-gray-400 shrink-0">
                          {new Date(h.createdAt).toLocaleString("id-ID")}
                        </span>
                      </div>
                    ))}
                  </div>
                </div>
              )}
            </div>
          )}
        </DialogContent>
      </Dialog>
    </div>
  );
}
