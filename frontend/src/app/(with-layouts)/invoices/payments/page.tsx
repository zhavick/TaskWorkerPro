"use client";

import React, { useState, useMemo, useEffect, Suspense } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import {
  CreditCard,
  Plus,
  Search,
  Filter,
  Receipt,
  Building2,
  Calendar,
  DollarSign,
  FileText,
  Trash2,
  CheckCircle2,
  AlertTriangle,
  ArrowLeft,
  Eye,
  Printer,
  UploadCloud,
  X,
  Wallet,
  Landmark,
  Banknote,
  Coins,
  ExternalLink,
  Package,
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
import Link from "next/link";
import { useCurrentUser } from "@/hooks/use-current-user";
import { useSearchParams } from "next/navigation";

export interface PaymentRecord {
  id: number;
  invoiceId?: number | null;
  invoiceNumber?: string | null;
  clientId?: number | null;
  clientName: string;
  companyId: number;
  companyName?: string | null;
  paymentDate: string;
  paymentMethod: "CASH" | "BANK TRANSFER" | "CREDIT" | "OTHERS";
  amount: number;
  notes?: string | null;
  paymentProofUrl?: string | null;
  createdByUserId?: string | null;
  createdByUserName?: string | null;
  createdAt: string;
}

export interface PaymentSummary {
  totalAmount: number;
  totalTransactions: number;
  totalCash: number;
  totalBankTransfer: number;
  totalCredit: number;
  totalOthers: number;
}

const HARDCODED_PAYMENT_METHODS = [
  { value: "CASH", label: "CASH (Tunai)", icon: Banknote, color: "text-emerald-700 bg-emerald-50 dark:bg-emerald-950/50 border-emerald-200 dark:border-emerald-800" },
  { value: "BANK TRANSFER", label: "BANK TRANSFER (Transfer Bank)", icon: Landmark, color: "text-indigo-700 bg-indigo-50 dark:bg-indigo-950/50 border-indigo-200 dark:border-indigo-800" },
  { value: "CREDIT", label: "CREDIT (Kartu Kredit / Debit)", icon: CreditCard, color: "text-purple-700 bg-purple-50 dark:bg-purple-950/50 border-purple-200 dark:border-purple-800" },
  { value: "OTHERS", label: "OTHERS (QRIS / Dompet Digital)", icon: Coins, color: "text-amber-700 bg-amber-50 dark:bg-amber-950/50 border-amber-200 dark:border-amber-800" },
] as const;

function PaymentsPageContent() {
  const searchParams = useSearchParams();
  const queryClient = useQueryClient();
  const { user, isAdmin, canManageCompany, enableInvoicing, isLoading: isUserLoading } = useCurrentUser();

  // Search & Filter States
  const [search, setSearch] = useState("");
  const [methodFilter, setMethodFilter] = useState("all");
  const [companyFilter, setCompanyFilter] = useState("all");

  // Modal State for New Payment
  const [createModalOpen, setCreateModalOpen] = useState(false);
  const [detailModalPayment, setDetailModalPayment] = useState<PaymentRecord | null>(null);
  const [deleteConfirmPayment, setDeleteConfirmPayment] = useState<PaymentRecord | null>(null);

  // Form Fields (Exact 5 + helpers)
  const [formPaymentDate, setFormPaymentDate] = useState<string>(
    new Date().toISOString().split("T")[0]
  );
  const [formClientId, setFormClientId] = useState<string>("");
  const [formClientName, setFormClientName] = useState<string>("");
  const [formInvoiceId, setFormInvoiceId] = useState<string>("");
  const [formPaymentMethod, setFormPaymentMethod] = useState<
    "CASH" | "BANK TRANSFER" | "CREDIT" | "OTHERS"
  >("BANK TRANSFER");
  const [formAmount, setFormAmount] = useState<string>("");
  const [formNotes, setFormNotes] = useState<string>("");
  const [formProofFile, setFormProofFile] = useState<File | null>(null);
  const [formProofPreview, setFormProofPreview] = useState<string | null>(null);

  // 1. Fetch Payments List
  const { data: paymentsData, isLoading } = useQuery<{
    data: PaymentRecord[];
    summary: PaymentSummary;
  }>({
    queryKey: ["invoicePaymentsList", companyFilter, methodFilter, search],
    queryFn: async () => {
      const params = new URLSearchParams();
      if (companyFilter !== "all") params.append("companyId", companyFilter);
      if (methodFilter !== "all") params.append("paymentMethod", methodFilter);
      if (search) params.append("search", search);

      const res = await apiClient.get(`/invoices/payments?${params.toString()}`);
      return res.data;
    },
    enabled: canManageCompany && (isAdmin || enableInvoicing),
  });

  const payments = paymentsData?.data || [];
  const summary = paymentsData?.summary;

  // 2. Fetch Client Options
  const { data: clientOptions = [] } = useQuery<any[]>({
    queryKey: ["invoiceClientOptions", companyFilter],
    queryFn: async () => {
      const params = companyFilter !== "all" ? `?companyId=${companyFilter}` : "";
      const res = await apiClient.get(`/invoices/client-options${params}`);
      return res.data.data || [];
    },
    enabled: canManageCompany && (isAdmin || enableInvoicing),
  });

  // 3. Fetch Invoices for Auto-Linking
  const { data: invoices = [] } = useQuery<any[]>({
    queryKey: ["invoicesOptionsList", companyFilter],
    queryFn: async () => {
      const params = companyFilter !== "all" ? `?companyId=${companyFilter}` : "";
      const res = await apiClient.get(`/invoices${params}`);
      return res.data.data || [];
    },
    enabled: canManageCompany && (isAdmin || enableInvoicing),
  });

  // 4. Fetch Companies for SuperAdmin filter
  const { data: companies = [] } = useQuery<any[]>({
    queryKey: ["companiesList"],
    queryFn: async () => {
      const res = await apiClient.get("/companies");
      return res.data.data || [];
    },
    enabled: isAdmin,
  });

  // Filter invoices for selected client
  const clientInvoices = useMemo(() => {
    if (!formClientId && !formClientName) return [];
    return invoices.filter((inv) => {
      if (formClientId && inv.clientId === parseInt(formClientId)) return true;
      if (formClientName && inv.clientName.toLowerCase() === formClientName.toLowerCase()) return true;
      return false;
    });
  }, [invoices, formClientId, formClientName]);

  // Check query params on mount to auto open modal if triggered from invoice view
  useEffect(() => {
    const qClientId = searchParams?.get("clientId");
    const qInvoiceId = searchParams?.get("invoiceId");
    const qAmount = searchParams?.get("amount");
    const qClientName = searchParams?.get("clientName");

    if (qClientId || qInvoiceId || qAmount) {
      if (qClientId) setFormClientId(qClientId);
      if (qInvoiceId) setFormInvoiceId(qInvoiceId);
      if (qClientName) setFormClientName(qClientName);
      if (qAmount) setFormAmount(qAmount);
      setCreateModalOpen(true);
    }
  }, [searchParams]);

  // Handle client selection change
  const handleClientChange = (selectedKey: string) => {
    if (!selectedKey) {
      setFormClientId("");
      setFormClientName("");
      setFormInvoiceId("");
      return;
    }

    const opt = clientOptions.find((c) => c.key === selectedKey || `${c.clientId}` === selectedKey);
    if (opt) {
      setFormClientId(opt.clientId ? `${opt.clientId}` : "");
      setFormClientName(opt.name || "");
      setFormInvoiceId("");

      // Find first unpaid invoice for this client to suggest
      const matchingInvoice = invoices.find(
        (inv) =>
          ((opt.clientId && inv.clientId === opt.clientId) ||
            inv.clientName.toLowerCase() === opt.name.toLowerCase()) &&
          inv.status !== 2 && // Not Paid
          inv.status !== 4 // Not Cancelled
      );

      if (matchingInvoice) {
        const remaining = Math.max(0, Number(matchingInvoice.totalAmount || 0) - Number(matchingInvoice.paidAmount || 0));
        setFormInvoiceId(`${matchingInvoice.id}`);
        setFormAmount(`${remaining > 0 ? remaining : matchingInvoice.totalAmount}`);
      }
    }
  };

  // Handle invoice selection change
  const handleInvoiceChange = (selectedInvId: string) => {
    setFormInvoiceId(selectedInvId);
    if (!selectedInvId) return;

    const inv = invoices.find((i) => `${i.id}` === selectedInvId);
    if (inv) {
      if (!formClientName) {
        setFormClientName(inv.clientName);
        if (inv.clientId) setFormClientId(`${inv.clientId}`);
      }
      const remaining = Math.max(0, Number(inv.totalAmount || 0) - Number(inv.paidAmount || 0));
      setFormAmount(`${remaining > 0 ? remaining : inv.totalAmount}`);
    }
  };

  // Create Payment Mutation
  const createPaymentMutation = useMutation({
    mutationFn: async (formData: FormData) => {
      const res = await apiClient.post("/invoices/payments", formData, {
        headers: { "Content-Type": "multipart/form-data" },
      });
      return res.data;
    },
    onSuccess: (resData) => {
      toast.success(resData.message || "Pembayaran berhasil dicatat!");
      queryClient.invalidateQueries({ queryKey: ["invoicePaymentsList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesSummary"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesOptionsList"] });
      setCreateModalOpen(false);
      resetForm();
    },
    onError: (err: any) => {
      const msg = err.response?.data?.message || err.message || "Gagal mencatat pembayaran.";
      toast.error(msg);
    },
  });

  // Delete Payment Mutation
  const deletePaymentMutation = useMutation({
    mutationFn: async (id: number) => {
      const res = await apiClient.delete(`/invoices/payments/${id}`);
      return res.data;
    },
    onSuccess: (resData) => {
      toast.success(resData.message || "Data pembayaran berhasil dihapus.");
      queryClient.invalidateQueries({ queryKey: ["invoicePaymentsList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesSummary"] });
      setDeleteConfirmPayment(null);
    },
    onError: (err: any) => {
      const msg = err.response?.data?.message || err.message || "Gagal menghapus data pembayaran.";
      toast.error(msg);
    },
  });

  const resetForm = () => {
    setFormPaymentDate(new Date().toISOString().split("T")[0]);
    setFormClientId("");
    setFormClientName("");
    setFormInvoiceId("");
    setFormPaymentMethod("BANK TRANSFER");
    setFormAmount("");
    setFormNotes("");
    setFormProofFile(null);
    setFormProofPreview(null);
  };

  const handleOpenCreateModal = () => {
    resetForm();
    setCreateModalOpen(true);
  };

  const handleSubmit = (e: React.FormEvent) => {
    e.preventDefault();

    if (!formPaymentDate) {
      toast.error("Tanggal Pembayaran wajib dipilih.");
      return;
    }

    if (!formClientName.trim()) {
      toast.error("Nama Client wajib dipilih atau diisi.");
      return;
    }

    const amountNum = parseFloat(formAmount);
    if (isNaN(amountNum) || amountNum <= 0) {
      toast.error("Nominal pembayaran harus berupa angka desimal positif lebih besar dari 0.");
      return;
    }

    if (formNotes.length > 1500) {
      toast.error("Catatan melebihi batas maksimal 1500 karakter.");
      return;
    }

    const formData = new FormData();
    formData.append("paymentDate", new Date(formPaymentDate).toISOString());
    formData.append("clientName", formClientName.trim());
    if (formClientId) formData.append("clientId", formClientId);
    if (formInvoiceId) formData.append("invoiceId", formInvoiceId);
    formData.append("paymentMethod", formPaymentMethod);
    formData.append("amount", amountNum.toString());
    if (formNotes.trim()) formData.append("notes", formNotes.trim());
    if (formProofFile) formData.append("paymentProof", formProofFile);

    createPaymentMutation.mutate(formData);
  };

  const formatRupiah = (val: number | null | undefined) => {
    if (val === null || val === undefined) return "Rp 0";
    return new Intl.NumberFormat("id-ID", {
      style: "currency",
      currency: "IDR",
      maximumFractionDigits: 0,
    }).format(val);
  };

  const formatDate = (dateStr: string) => {
    try {
      return new Date(dateStr).toLocaleDateString("id-ID", {
        day: "numeric",
        month: "short",
        year: "numeric",
      });
    } catch {
      return dateStr;
    }
  };

  const getMethodBadge = (method: string) => {
    const found = HARDCODED_PAYMENT_METHODS.find((m) => m.value === method);
    const Icon = found?.icon || CreditCard;
    const colorClass = found?.color || "text-gray-600 bg-gray-50 border-gray-200";

    return (
      <span
        className={`inline-flex items-center gap-1.5 px-2.5 py-1 rounded-full text-[11px] font-semibold border ${colorClass}`}
      >
        <Icon className="h-3 w-3" />
        {method}
      </span>
    );
  };

  if (!isUserLoading && !canManageCompany) {
    return (
      <div className="flex h-[60vh] flex-col items-center justify-center p-6 text-center">
        <div className="mb-4 rounded-full bg-rose-50 p-4 text-rose-500 dark:bg-rose-950/40">
          <AlertTriangle className="h-10 w-10" />
        </div>
        <h2 className="text-xl font-bold text-gray-900 dark:text-white">Akses Ditolak</h2>
        <p className="mt-2 max-w-md text-sm text-gray-600 dark:text-gray-400">
          Halaman <strong>Pembayaran / Payment</strong> hanya dapat diakses oleh pengguna dengan role <strong>Project Manager ke atas</strong>.
        </p>
      </div>
    );
  }

  if (!enableInvoicing && !isAdmin) {
    return (
      <div className="flex h-[60vh] flex-col items-center justify-center p-6 text-center">
        <div className="mb-4 rounded-full bg-rose-50 p-4 text-rose-500 dark:bg-rose-950/40">
          <AlertTriangle className="h-10 w-10" />
        </div>
        <h2 className="text-xl font-bold text-gray-900 dark:text-white">Akses Modul Dinonaktifkan</h2>
        <p className="mt-2 max-w-md text-sm text-gray-600 dark:text-gray-400">
          Modul Invoice &amp; Tagihan saat ini tidak aktif untuk perusahaan Anda. Hubungi Administrator sistem.
        </p>
      </div>
    );
  }

  return (
    <div className="space-y-6 px-2 py-4 lg:px-6">
      {/* 1. Standard Header (Seragam dengan Modul Lainnya) */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 mb-1.5">
            <Link
              href="/invoices"
              className="inline-flex items-center gap-1 text-xs font-semibold text-indigo-600 hover:text-indigo-700 dark:text-indigo-400 transition-colors"
            >
              <ArrowLeft className="h-3.5 w-3.5" />
              Kembali ke Tagihan
            </Link>
            <span className="text-gray-300 dark:text-gray-700">•</span>
            <span className="text-xs font-medium text-gray-400">Modul Pembayaran & Kas Masuk</span>
          </div>
          <h1 className="text-2xl font-extrabold tracking-tight text-gray-900 dark:text-white flex items-center gap-2.5">
            <Wallet className="h-7 w-7 text-indigo-600" />
            Pembayaran Tagihan & Kas Masuk
          </h1>
          <p className="text-xs text-gray-500 dark:text-gray-400 mt-1">
            Pencatatan pembayaran invoice oleh klien atau user, rekonsiliasi kas masuk, dan bukti transaksi keuangan resmi.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          <Link href="/invoices">
            <Button
              variant="outline"
              size="sm"
              className="gap-2 font-semibold text-gray-700 hover:text-indigo-600 dark:border-gray-700 dark:text-gray-200"
            >
              <Receipt className="h-4 w-4 text-indigo-600" />
              Daftar Tagihan
            </Button>
          </Link>
          <Link href="/invoices/items">
            <Button
              variant="outline"
              size="sm"
              className="gap-2 font-semibold text-gray-700 hover:text-indigo-600 dark:border-gray-700 dark:text-gray-200"
            >
              <Package className="h-4 w-4 text-indigo-600" />
              Katalog Item Jasa
            </Button>
          </Link>
          <Button
            onClick={handleOpenCreateModal}
            size="sm"
            className="gap-2 bg-indigo-600 font-semibold text-white shadow-md shadow-indigo-500/20 hover:bg-indigo-700"
          >
            <Plus className="h-4 w-4" />
            Catat Pembayaran Baru
          </Button>
        </div>
      </div>

      {/* 2. KPI Summary Cards (Seragam 4 Grid Cards dengan Modul Invoice & Proyek) */}
      <div className="grid grid-cols-2 gap-3 sm:grid-cols-4">
        {/* Card 1: Total Kas Diterima */}
        <div className="rounded-2xl border border-gray-200/80 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900 transition hover:border-emerald-300">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold text-gray-500 dark:text-gray-400">Total Kas Diterima</span>
            <div className="rounded-xl bg-emerald-50 p-2 text-emerald-600 dark:bg-emerald-950/50 dark:text-emerald-400">
              <DollarSign className="h-4 w-4" />
            </div>
          </div>
          <p className="mt-2 text-xl font-mono font-extrabold text-emerald-600 dark:text-emerald-400">
            {formatRupiah(summary?.totalAmount ?? 0)}
          </p>
          <span className="text-[11px] text-gray-400">
            {summary?.totalTransactions ?? 0} Transaksi Pembayaran
          </span>
        </div>

        {/* Card 2: Transfer Bank */}
        <div className="rounded-2xl border border-gray-200/80 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900 transition hover:border-indigo-300">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold text-gray-500 dark:text-gray-400">Transfer Bank</span>
            <div className="rounded-xl bg-indigo-50 p-2 text-indigo-600 dark:bg-indigo-950/50 dark:text-indigo-400">
              <Landmark className="h-4 w-4" />
            </div>
          </div>
          <p className="mt-2 text-xl font-mono font-extrabold text-indigo-600 dark:text-indigo-400">
            {formatRupiah(summary?.totalBankTransfer ?? 0)}
          </p>
          <span className="text-[11px] text-indigo-600/80 dark:text-indigo-400/80">
            Metode Utama Rekening
          </span>
        </div>

        {/* Card 3: Tunai (CASH) */}
        <div className="rounded-2xl border border-gray-200/80 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900 transition hover:border-blue-300">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold text-gray-500 dark:text-gray-400">Tunai (CASH)</span>
            <div className="rounded-xl bg-blue-50 p-2 text-blue-600 dark:bg-blue-950/50 dark:text-blue-400">
              <Banknote className="h-4 w-4" />
            </div>
          </div>
          <p className="mt-2 text-xl font-mono font-extrabold text-gray-900 dark:text-white">
            {formatRupiah(summary?.totalCash ?? 0)}
          </p>
          <span className="text-[11px] text-gray-400">Penerimaan Langsung</span>
        </div>

        {/* Card 4: Kredit & Lainnya */}
        <div className="rounded-2xl border border-gray-200/80 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900 transition hover:border-purple-300">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold text-gray-500 dark:text-gray-400">Kredit & Lainnya</span>
            <div className="rounded-xl bg-purple-50 p-2 text-purple-600 dark:bg-purple-950/50 dark:text-purple-400">
              <CreditCard className="h-4 w-4" />
            </div>
          </div>
          <p className="mt-2 text-xl font-mono font-extrabold text-purple-600 dark:text-purple-400">
            {formatRupiah((summary?.totalCredit ?? 0) + (summary?.totalOthers ?? 0))}
          </p>
          <span className="text-[11px] text-purple-600/80 dark:text-purple-400/80">
            Kartu & Dompet Digital
          </span>
        </div>
      </div>

      {/* 3. Search & Filter Bar (Seragam dengan Filter Bar Modern) */}
      <div className="flex flex-col gap-3 rounded-2xl border border-gray-200/80 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900 md:flex-row md:items-center md:justify-between">
        <div className="relative flex-1 max-w-md">
          <Search className="absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-gray-400" />
          <input
            type="text"
            placeholder="Cari transaksi klien, nomor invoice, catatan..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            className="w-full rounded-xl border border-gray-200 bg-transparent py-2 pl-9 pr-4 text-xs text-gray-900 outline-hidden transition focus:border-indigo-600 dark:border-gray-800 dark:bg-gray-900 dark:text-white"
          />
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          {/* Method Filter */}
          <div className="flex items-center gap-1.5">
            <span className="text-xs font-semibold text-gray-500 dark:text-gray-400">Metode:</span>
            <select
              value={methodFilter}
              onChange={(e) => setMethodFilter(e.target.value)}
              className="rounded-xl border border-gray-200 bg-transparent py-2 px-3 text-xs text-gray-800 outline-hidden transition focus:border-indigo-600 dark:border-gray-800 dark:bg-gray-900 dark:text-gray-200"
            >
              <option value="all">Semua Metode</option>
              <option value="CASH">CASH (Tunai)</option>
              <option value="BANK TRANSFER">BANK TRANSFER</option>
              <option value="CREDIT">CREDIT (Kartu)</option>
              <option value="OTHERS">OTHERS (Lainnya)</option>
            </select>
          </div>

          {/* Company Filter (Admin Only) */}
          {isAdmin && companies.length > 0 && (
            <div className="flex items-center gap-1.5">
              <span className="text-xs font-semibold text-gray-500 dark:text-gray-400">Perusahaan:</span>
              <select
                value={companyFilter}
                onChange={(e) => setCompanyFilter(e.target.value)}
                className="rounded-xl border border-gray-200 bg-transparent py-2 px-3 text-xs text-gray-800 outline-hidden transition focus:border-indigo-600 dark:border-gray-800 dark:bg-gray-900 dark:text-gray-200"
              >
                <option value="all">Semua Entitas</option>
                {companies.map((c: any) => (
                  <option key={c.id} value={c.id}>
                    {c.name}
                  </option>
                ))}
              </select>
            </div>
          )}

          {(search || methodFilter !== "all" || companyFilter !== "all") && (
            <Button
              variant="outline"
              size="sm"
              onClick={() => {
                setSearch("");
                setMethodFilter("all");
                setCompanyFilter("all");
              }}
              className="h-9 rounded-xl text-xs text-rose-500 hover:text-rose-600 border-rose-200 hover:bg-rose-50 dark:border-rose-900/50 dark:hover:bg-rose-950/30 font-semibold"
            >
              Reset
            </Button>
          )}
        </div>
      </div>

      {/* 4. Table of Recorded Payments (Seragam Rounded-2xl & Border-gray-200/80) */}
      <div className="overflow-hidden rounded-2xl border border-gray-200/80 bg-white shadow-xs dark:border-gray-800 dark:bg-gray-900">
        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-gray-200/80 bg-gray-50/75 text-[11px] font-bold uppercase tracking-wider text-gray-500 dark:border-gray-800 dark:bg-gray-800/50 dark:text-gray-400">
              <tr>
                <th className="py-3.5 px-4">Tgl Pembayaran</th>
                <th className="py-3.5 px-4">Klien / Pembayar</th>
                <th className="py-3.5 px-4">Invoice Terkait</th>
                <th className="py-3.5 px-4">Metode Bayar</th>
                <th className="py-3.5 px-4 text-right">Nominal</th>
                <th className="py-3.5 px-4">Catatan</th>
                <th className="py-3.5 px-4 text-center">Bukti</th>
                <th className="py-3.5 px-4 text-center">Aksi</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 dark:divide-gray-800 text-gray-700 dark:text-gray-300">
              {isLoading ? (
                <tr>
                  <td colSpan={8} className="py-12 text-center text-gray-400">
                    <div className="flex flex-col items-center justify-center gap-2">
                      <div className="h-6 w-6 animate-spin rounded-full border-2 border-indigo-600 border-t-transparent" />
                      <p className="text-xs">Memuat riwayat pembayaran...</p>
                    </div>
                  </td>
                </tr>
              ) : payments.length === 0 ? (
                <tr>
                  <td colSpan={8} className="py-14 text-center text-gray-400">
                    <div className="flex flex-col items-center justify-center gap-2.5">
                      <div className="rounded-2xl bg-indigo-50 p-4 text-indigo-600 dark:bg-indigo-950/50 dark:text-indigo-400">
                        <Wallet className="h-8 w-8" />
                      </div>
                      <p className="text-sm font-semibold text-gray-700 dark:text-gray-300">
                        Belum ada riwayat pembayaran yang tercatat
                      </p>
                      <p className="text-xs text-gray-400 max-w-sm">
                        Catat penerimaan kas masuk dari klien atau pembayaran atas invoice yang telah diterbitkan.
                      </p>
                      <Button
                        size="sm"
                        onClick={handleOpenCreateModal}
                        className="mt-2 text-xs bg-indigo-600 hover:bg-indigo-700 text-white font-semibold shadow-md shadow-indigo-500/20 gap-1.5"
                      >
                        <Plus className="h-4 w-4" />
                        Catat Pembayaran Pertama
                      </Button>
                    </div>
                  </td>
                </tr>
              ) : (
                payments.map((p) => (
                  <tr
                    key={p.id}
                    className="hover:bg-indigo-50/30 dark:hover:bg-gray-800/60 transition-colors"
                  >
                    <td className="py-3.5 px-4 font-semibold text-gray-900 dark:text-gray-100 whitespace-nowrap">
                      {formatDate(p.paymentDate)}
                    </td>
                    <td className="py-3.5 px-4">
                      <div className="font-bold text-gray-900 dark:text-white">
                        {p.clientName}
                      </div>
                      {p.companyName && (
                        <div className="text-[10px] text-gray-400 flex items-center gap-1 mt-0.5">
                          <Building2 className="h-2.5 w-2.5 text-indigo-500" />
                          {p.companyName}
                        </div>
                      )}
                    </td>
                    <td className="py-3.5 px-4 whitespace-nowrap">
                      {p.invoiceNumber ? (
                        <div className="flex items-center gap-1.5">
                          <Link
                            href="/invoices"
                            className="font-mono font-semibold text-indigo-600 dark:text-indigo-400 hover:underline flex items-center gap-1"
                          >
                            <span>{p.invoiceNumber}</span>
                            <ExternalLink className="h-2.5 w-2.5" />
                          </Link>
                          <span className="text-[10px] bg-emerald-100 text-emerald-800 dark:bg-emerald-950 dark:text-emerald-300 px-1.5 py-0.5 rounded-full font-bold">
                            Lunas
                          </span>
                        </div>
                      ) : (
                        <span className="text-gray-400 text-[11px] italic">
                          Umum / Tanpa Invoice
                        </span>
                      )}
                    </td>
                    <td className="py-3.5 px-4 whitespace-nowrap">
                      {getMethodBadge(p.paymentMethod)}
                    </td>
                    <td className="py-3.5 px-4 text-right font-mono font-extrabold text-gray-900 dark:text-white whitespace-nowrap">
                      {formatRupiah(p.amount)}
                    </td>
                    <td className="py-3.5 px-4 max-w-xs truncate text-[11px] text-gray-600 dark:text-gray-400">
                      {p.notes || <span className="italic text-gray-300 dark:text-gray-600">-</span>}
                    </td>
                    <td className="py-3.5 px-4 text-center whitespace-nowrap">
                      {p.paymentProofUrl ? (
                        <a
                          href={p.paymentProofUrl}
                          target="_blank"
                          rel="noreferrer"
                          className="inline-flex items-center gap-1 px-2.5 py-1 rounded-lg bg-gray-100 dark:bg-gray-800 text-gray-700 dark:text-gray-300 hover:text-indigo-600 dark:hover:text-indigo-400 text-[11px] font-semibold transition"
                        >
                          <Eye className="h-3 w-3" />
                          Lihat
                        </a>
                      ) : (
                        <span className="text-gray-300 dark:text-gray-700">-</span>
                      )}
                    </td>
                    <td className="py-3.5 px-4 text-center whitespace-nowrap">
                      <div className="flex items-center justify-center gap-1.5">
                        <button
                          onClick={() => setDetailModalPayment(p)}
                          title="Cetak Kuitansi / Rincian"
                          className="p-1.5 rounded-lg hover:bg-indigo-50 dark:hover:bg-indigo-950/40 text-gray-500 hover:text-indigo-600 dark:text-gray-400 dark:hover:text-indigo-400 transition-colors"
                        >
                          <Printer className="h-4 w-4" />
                        </button>
                        <button
                          onClick={() => setDeleteConfirmPayment(p)}
                          title="Hapus Pembayaran"
                          className="p-1.5 rounded-lg hover:bg-rose-50 dark:hover:bg-rose-950/30 text-gray-400 hover:text-rose-600 transition-colors"
                        >
                          <Trash2 className="h-4 w-4" />
                        </button>
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* 5. Modal Form: Catat Pembayaran Baru (Exact 5 Fields) */}
      <Dialog open={createModalOpen} onOpenChange={setCreateModalOpen}>
        <DialogContent className="max-w-xl max-h-[90vh] overflow-y-auto bg-white p-6 shadow-2xl dark:bg-gray-900 rounded-2xl">
          <DialogHeader className="border-b border-gray-100 pb-4 dark:border-gray-800">
            <div className="flex items-center gap-3">
              <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-indigo-100 text-indigo-600 dark:bg-indigo-950/60 dark:text-indigo-400">
                <Wallet className="h-5 w-5" />
              </div>
              <div>
                <DialogTitle className="text-base font-bold text-gray-900 dark:text-white">
                  Catat Pembayaran Invoice & Kas Masuk
                </DialogTitle>
                <p className="text-xs text-gray-500 dark:text-gray-400">
                  Formulir resmi pencatatan pelunasan tagihan klien atau penerimaan kas.
                </p>
              </div>
            </div>
          </DialogHeader>

          <form onSubmit={handleSubmit} className="space-y-4 mt-3">
            {/* Field 1: Tanggal Pembayaran (Datepicker) */}
            <div>
              <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300 mb-1">
                1. Tanggal Pembayaran <span className="text-rose-500">*</span>
              </label>
              <input
                type="date"
                value={formPaymentDate}
                onChange={(e) => setFormPaymentDate(e.target.value)}
                required
                className="w-full rounded-xl border border-gray-200 bg-transparent px-3 py-2 text-xs font-semibold text-gray-800 focus:border-indigo-600 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              />
              <p className="text-[11px] text-gray-400 mt-1">
                Tanggal diterimanya dana transaksi pembayaran.
              </p>
            </div>

            {/* Field 2: Nama Client (Dropdown) */}
            <div>
              <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300 mb-1">
                2. Nama Client <span className="text-rose-500">*</span>
              </label>
              <select
                value={formClientId ? `client:${formClientId}` : formClientName ? formClientName : ""}
                onChange={(e) => {
                  const val = e.target.value;
                  if (val.startsWith("client:") || val.startsWith("company:")) {
                    handleClientChange(val);
                  } else {
                    setFormClientName(val);
                    setFormClientId("");
                  }
                }}
                required
                className="w-full rounded-xl border border-gray-200 bg-transparent px-3 py-2 text-xs font-semibold text-gray-800 focus:border-indigo-600 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              >
                <option value="">-- Pilih Klien Terdaftar --</option>
                {clientOptions.map((opt) => (
                  <option key={opt.key} value={opt.key}>
                    {opt.name} {opt.code ? `(${opt.code})` : ""} {opt.ownerCompanyName ? `• ${opt.ownerCompanyName}` : ""}
                  </option>
                ))}
              </select>
              <p className="text-[11px] text-gray-400 mt-1">
                Pilih entitas klien yang melakukan pembayaran.
              </p>
            </div>

            {/* Linked Invoice Selector (Integrasi Otomatis) */}
            {clientInvoices.length > 0 && (
              <div className="p-3 bg-indigo-50/50 dark:bg-indigo-950/30 rounded-xl border border-indigo-200/80 dark:border-indigo-900/60">
                <label className="block text-xs font-bold text-indigo-900 dark:text-indigo-300 mb-1">
                  Pilih Invoice Terkait (Opsional / Otomatis LUNAS)
                </label>
                <select
                  value={formInvoiceId}
                  onChange={(e) => handleInvoiceChange(e.target.value)}
                  className="w-full rounded-lg border border-indigo-300 dark:border-indigo-800 bg-white dark:bg-gray-900 px-2.5 py-1.5 text-xs text-gray-900 dark:text-white focus:outline-none focus:ring-1 focus:ring-indigo-500"
                >
                  <option value="">-- Pembayaran Umum / Tanpa Invoice Spesifik --</option>
                  {clientInvoices.map((inv) => {
                    const remaining = Math.max(0, Number(inv.totalAmount || 0) - Number(inv.paidAmount || 0));
                    return (
                      <option key={inv.id} value={inv.id}>
                        {inv.invoiceNumber} - Total: {formatRupiah(inv.totalAmount)}
                        {Number(inv.paidAmount || 0) > 0 ? ` (Sisa: ${formatRupiah(remaining)})` : ""}{" "}
                        {inv.status === 2 ? "(Sudah Lunas)" : Number(inv.shortfallAmount || 0) > 0 ? "(Kurang Bayar)" : "(Belum Lunas)"}
                      </option>
                    );
                  })}
                </select>
                <p className="text-[10px] text-indigo-700 dark:text-indigo-400 mt-1">
                  Memilih invoice akan otomatis mengisi Nominal dengan sisa tagihan invoice. Jika nominal kurang, pembayaran tetap dicatat dengan status selisih di halaman Invoice.
                </p>
              </div>
            )}

            {/* Field 3: Metode Pembayaran (Hardcoded Dropdown) */}
            <div>
              <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300 mb-1">
                3. Metode Pembayaran <span className="text-rose-500">*</span>
              </label>
              <select
                value={formPaymentMethod}
                onChange={(e) => setFormPaymentMethod(e.target.value as any)}
                required
                className="w-full rounded-xl border border-gray-200 bg-transparent px-3 py-2 text-xs font-semibold text-gray-800 focus:border-indigo-600 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              >
                {HARDCODED_PAYMENT_METHODS.map((method) => (
                  <option key={method.value} value={method.value}>
                    {method.label}
                  </option>
                ))}
              </select>
              <p className="text-[11px] text-gray-400 mt-1">
                Pilihan hardcoded: CASH, BANK TRANSFER, CREDIT, atau OTHERS.
              </p>
            </div>

            {/* Field 4: Nominal (Decimal) */}
            <div>
              <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300 mb-1">
                4. Nominal Pembayaran (Decimal) <span className="text-rose-500">*</span>
              </label>
              <div className="relative">
                <span className="absolute left-3 top-2.5 text-xs font-bold text-gray-400">
                  Rp
                </span>
                <input
                  type="number"
                  step="0.01"
                  min="0.01"
                  required
                  placeholder="0.00"
                  value={formAmount}
                  onChange={(e) => setFormAmount(e.target.value)}
                  className="w-full rounded-xl border border-gray-200 bg-transparent py-2 pl-10 pr-3 text-xs font-mono font-bold text-gray-900 focus:border-indigo-600 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-white"
                />
              </div>
              <div className="flex items-center justify-between text-[11px] mt-1 text-gray-400">
                <span>Dapat berupa bilangan bulat maupun angka desimal.</span>
                {formAmount && !isNaN(parseFloat(formAmount)) && (
                  <span className="font-semibold text-emerald-600 dark:text-emerald-400">
                    Format: {formatRupiah(parseFloat(formAmount))}
                  </span>
                )}
              </div>
              {(() => {
                if (!formInvoiceId || !formAmount) return null;
                const linked = invoices.find((i) => `${i.id}` === formInvoiceId);
                if (!linked) return null;
                const remaining = Math.max(0, Number(linked.totalAmount || 0) - Number(linked.paidAmount || 0));
                const nominal = parseFloat(formAmount);
                if (!isNaN(nominal) && nominal > 0 && nominal < remaining) {
                  return (
                    <div className="mt-1.5 rounded-lg border border-amber-200 bg-amber-50 p-2 text-[11px] text-amber-800 dark:border-amber-900/50 dark:bg-amber-950/40 dark:text-amber-200">
                      Nominal kurang dari sisa tagihan ({formatRupiah(remaining)}). Pembayaran tetap dicatat dengan selisih kurang bayar sebesar <strong>{formatRupiah(remaining - nominal)}</strong> di card Selisih halaman Invoice.
                    </div>
                  );
                }
                return null;
              })()}
            </div>

            {/* Field 5: Catatan (Textarea, 1500 max) */}
            <div>
              <div className="flex items-center justify-between mb-1">
                <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  5. Catatan Pembayaran
                </label>
                <span
                  className={`text-[11px] font-mono ${
                    formNotes.length > 1400
                      ? "text-rose-500 font-bold"
                      : "text-gray-400"
                  }`}
                >
                  {formNotes.length} / 1500 karakter
                </span>
              </div>
              <textarea
                rows={3}
                maxLength={1500}
                value={formNotes}
                onChange={(e) => setFormNotes(e.target.value)}
                placeholder="Tuliskan catatan transaksi (contoh: No. Referensi Transfer Mandiri 88291, rekening pengirim PT Klien, pelunasan termin 1, dsb)..."
                className="w-full rounded-xl border border-gray-200 bg-transparent p-3 text-xs text-gray-900 focus:border-indigo-600 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              />
            </div>

            {/* Upload Bukti Pembayaran (Opsional) */}
            <div>
              <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300 mb-1">
                Unggah Bukti Pembayaran (Opsional)
              </label>
              <div className="flex items-center gap-3">
                <input
                  type="file"
                  id="paymentProofUpload"
                  accept="image/jpeg,image/png,image/webp,application/pdf"
                  className="hidden"
                  onChange={(e) => {
                    const file = e.target.files?.[0];
                    if (file) {
                      setFormProofFile(file);
                      if (file.type.startsWith("image/")) {
                        setFormProofPreview(URL.createObjectURL(file));
                      } else {
                        setFormProofPreview(null);
                      }
                    }
                  }}
                />
                <label
                  htmlFor="paymentProofUpload"
                  className="cursor-pointer inline-flex items-center gap-2 px-3 py-2 border border-gray-200 dark:border-gray-700 rounded-xl text-xs hover:bg-gray-50 dark:hover:bg-gray-800 text-gray-700 dark:text-gray-300 font-medium transition"
                >
                  <UploadCloud className="h-4 w-4 text-indigo-600" />
                  {formProofFile ? formProofFile.name : "Pilih Berkas Bukti (JPG, PNG, PDF)"}
                </label>
                {formProofFile && (
                  <button
                    type="button"
                    onClick={() => {
                      setFormProofFile(null);
                      setFormProofPreview(null);
                    }}
                    className="text-rose-500 hover:text-rose-600 text-xs flex items-center gap-1 font-semibold"
                  >
                    <X className="h-3 w-3" />
                    Hapus
                  </button>
                )}
              </div>
              {formProofPreview && (
                <div className="mt-2 border border-gray-200 dark:border-gray-700 rounded-xl p-1.5 w-32 h-24 overflow-hidden bg-gray-50 dark:bg-gray-800 flex items-center justify-center shadow-xs">
                  <img
                    src={formProofPreview}
                    alt="Preview Bukti"
                    className="max-h-full max-w-full object-contain"
                  />
                </div>
              )}
            </div>

            {/* Action Buttons */}
            <div className="flex items-center justify-end gap-2 pt-4 border-t border-gray-100 dark:border-gray-800">
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() => setCreateModalOpen(false)}
                className="text-xs rounded-xl"
              >
                Batal
              </Button>
              <Button
                type="submit"
                size="sm"
                disabled={createPaymentMutation.isPending}
                className="text-xs rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white font-semibold shadow-md shadow-indigo-500/20"
              >
                {createPaymentMutation.isPending ? "Menyimpan..." : "Simpan Pembayaran"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>

      {/* 6. Detail / Print Receipt Modal */}
      {detailModalPayment && (
        <Dialog open={!!detailModalPayment} onOpenChange={() => setDetailModalPayment(null)}>
          <DialogContent className="max-w-md p-6 bg-white dark:bg-gray-900 rounded-2xl shadow-2xl">
            <DialogHeader className="border-b border-gray-100 pb-3 dark:border-gray-800">
              <div className="flex items-center gap-2.5">
                <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-indigo-100 text-indigo-600 dark:bg-indigo-950/60 dark:text-indigo-400">
                  <Receipt className="h-5 w-5" />
                </div>
                <DialogTitle className="text-base font-bold text-gray-900 dark:text-white">
                  Bukti Pembayaran / Kuitansi
                </DialogTitle>
              </div>
            </DialogHeader>

            <div className="mt-3 p-5 rounded-2xl border border-dashed border-gray-300 dark:border-gray-700 bg-gray-50/60 dark:bg-gray-800/40 space-y-3 font-sans text-xs">
              <div className="text-center pb-3 border-b border-gray-200 dark:border-gray-700">
                <p className="font-extrabold text-base text-gray-900 dark:text-white uppercase tracking-wider">
                  {detailModalPayment.companyName || "TrackerKerja Enterprise"}
                </p>
                <p className="text-[11px] text-gray-500">Tanda Terima Pembayaran Resmi</p>
                <p className="font-mono text-[11px] text-gray-400 mt-0.5">
                  No: RCT-{String(detailModalPayment.id).padStart(6, "0")}
                </p>
              </div>

              <div className="space-y-2">
                <div className="flex justify-between">
                  <span className="text-gray-500">Tanggal Transaksi:</span>
                  <span className="font-semibold text-gray-800 dark:text-gray-200">
                    {formatDate(detailModalPayment.paymentDate)}
                  </span>
                </div>
                <div className="flex justify-between">
                  <span className="text-gray-500">Diterima Dari (Klien):</span>
                  <span className="font-bold text-gray-900 dark:text-white">
                    {detailModalPayment.clientName}
                  </span>
                </div>
                {detailModalPayment.invoiceNumber && (
                  <div className="flex justify-between">
                    <span className="text-gray-500">Nomor Invoice:</span>
                    <span className="font-mono font-semibold text-indigo-600 dark:text-indigo-400">
                      {detailModalPayment.invoiceNumber} (LUNAS)
                    </span>
                  </div>
                )}
                <div className="flex justify-between">
                  <span className="text-gray-500">Metode Pembayaran:</span>
                  <span className="font-semibold">
                    {getMethodBadge(detailModalPayment.paymentMethod)}
                  </span>
                </div>
                <div className="flex justify-between items-center pt-2 border-t border-gray-200 dark:border-gray-700">
                  <span className="text-xs font-bold text-gray-700 dark:text-gray-300">
                    Jumlah Diterima:
                  </span>
                  <span className="text-base font-mono font-black text-emerald-600 dark:text-emerald-400">
                    {formatRupiah(detailModalPayment.amount)}
                  </span>
                </div>
              </div>

              {detailModalPayment.notes && (
                <div className="pt-2 border-t border-gray-200 dark:border-gray-700">
                  <span className="text-gray-500 block mb-0.5 font-medium">Catatan:</span>
                  <p className="text-gray-700 dark:text-gray-300 bg-white dark:bg-gray-900 p-2.5 rounded-xl border border-gray-200 dark:border-gray-800 whitespace-pre-wrap">
                    {detailModalPayment.notes}
                  </p>
                </div>
              )}

              {detailModalPayment.paymentProofUrl && (
                <div className="pt-2 border-t border-gray-200 dark:border-gray-700 text-center">
                  <a
                    href={detailModalPayment.paymentProofUrl}
                    target="_blank"
                    rel="noreferrer"
                    className="inline-flex items-center gap-1.5 text-xs text-indigo-600 dark:text-indigo-400 hover:underline font-semibold"
                  >
                    <Eye className="h-3.5 w-3.5" />
                    Buka Berkas Bukti Transfer / Nota
                  </a>
                </div>
              )}
            </div>

            <div className="flex items-center justify-end gap-2 mt-4">
              <Button
                variant="outline"
                size="sm"
                onClick={() => setDetailModalPayment(null)}
                className="text-xs rounded-xl"
              >
                Tutup
              </Button>
              <Button
                size="sm"
                onClick={() => window.print()}
                className="text-xs rounded-xl bg-indigo-600 hover:bg-indigo-700 text-white gap-1.5 font-semibold shadow-md shadow-indigo-500/20"
              >
                <Printer className="h-3.5 w-3.5" />
                Cetak Kuitansi
              </Button>
            </div>
          </DialogContent>
        </Dialog>
      )}

      {/* 7. Delete Confirmation Modal */}
      {deleteConfirmPayment && (
        <Dialog open={!!deleteConfirmPayment} onOpenChange={() => setDeleteConfirmPayment(null)}>
          <DialogContent className="max-w-sm p-5 bg-white dark:bg-gray-900 rounded-2xl shadow-2xl">
            <DialogHeader>
              <DialogTitle className="flex items-center gap-2 text-rose-600 font-bold text-base">
                <AlertTriangle className="h-5 w-5" />
                Hapus Catatan Pembayaran?
              </DialogTitle>
            </DialogHeader>
            <p className="text-xs text-gray-600 dark:text-gray-400 mt-2">
              Apakah Anda yakin ingin menghapus catatan pembayaran sebesar{" "}
              <strong className="text-gray-900 dark:text-white">
                {formatRupiah(deleteConfirmPayment.amount)}
              </strong>{" "}
              dari klien{" "}
              <strong className="text-gray-900 dark:text-white">
                {deleteConfirmPayment.clientName}
              </strong>
              ?
            </p>
            {deleteConfirmPayment.invoiceNumber && (
              <p className="text-[11px] text-amber-600 dark:text-amber-400 mt-2 bg-amber-50 dark:bg-amber-950/30 p-2.5 rounded-xl border border-amber-200 dark:border-amber-900/60">
                Jika tidak ada pembayaran lain, status invoice{" "}
                <strong>{deleteConfirmPayment.invoiceNumber}</strong> akan dikembalikan ke Belum Lunas.
              </p>
            )}

            <div className="flex items-center justify-end gap-2 mt-5">
              <Button
                variant="outline"
                size="sm"
                onClick={() => setDeleteConfirmPayment(null)}
                className="text-xs rounded-xl"
              >
                Batal
              </Button>
              <Button
                size="sm"
                disabled={deletePaymentMutation.isPending}
                onClick={() => deletePaymentMutation.mutate(deleteConfirmPayment.id)}
                className="text-xs rounded-xl bg-rose-600 hover:bg-rose-700 text-white font-semibold shadow-md shadow-rose-500/20"
              >
                {deletePaymentMutation.isPending ? "Menghapus..." : "Ya, Hapus"}
              </Button>
            </div>
          </DialogContent>
        </Dialog>
      )}
    </div>
  );
}

export default function PaymentsPage() {
  return (
    <Suspense fallback={<div className="p-8 text-center text-xs text-gray-500">Memuat modul pembayaran...</div>}>
      <PaymentsPageContent />
    </Suspense>
  );
}
