"use client";

import React, { useState, useMemo, useEffect } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import {
  Receipt,
  Plus,
  Search,
  Filter,
  DollarSign,
  Printer,
  CheckCircle2,
  Clock,
  AlertTriangle,
  Building2,
  Briefcase,
  Trash2,
  Eye,
  Pencil,
  Send,
  FileSpreadsheet,
  Download,
  Calendar,
  Package,
  FileText,
  UserPlus,
  Users,
  CreditCard,
  Upload,
  Image as ImageIcon,
  ExternalLink,
  X,
  FolderKanban,
  Wallet,
} from "lucide-react";
import Link from "next/link";
import { Button } from "@/components/tailgrids/core/button";
import { Input } from "@/components/tailgrids/core/input";
import { Dialog, DialogContent, DialogHeader, DialogTitle } from "@/components/tailgrids/core/dialog";
import { toast } from "sonner";
import { useCurrentUser } from "@/hooks/use-current-user";

export const parseInvoiceStatus = (status: any): number => {
  if (typeof status === "number") return status;
  if (typeof status === "string") {
    const s = status.trim().toLowerCase();
    if (s === "paid" || s === "lunas" || s === "2") return 2;
    if (s === "sent" || s === "terkirim" || s === "1") return 1;
    if (s === "overdue" || s === "jatuh tempo" || s === "3") return 3;
    if (s === "cancelled" || s === "dibatalkan" || s === "canceled" || s === "4") return 4;
    if (s === "draft" || s === "0") return 0;
  }
  return 0;
};

export function angkaKeTerbilang(nilai: number): string {
  const bilangan = [
    "", "Satu", "Dua", "Tiga", "Empat", "Lima",
    "Enam", "Tujuh", "Delapan", "Sembilan", "Sepuluh", "Sebelas"
  ];
  nilai = Math.floor(Math.abs(nilai));
  if (nilai === 0) return "Nol";
  if (nilai < 12) return bilangan[nilai];
  if (nilai < 20) return (angkaKeTerbilang(nilai - 10) + " Belas").trim();
  if (nilai < 100) return (angkaKeTerbilang(Math.floor(nilai / 10)) + " Puluh " + angkaKeTerbilang(nilai % 10)).trim();
  if (nilai < 200) return ("Seratus " + angkaKeTerbilang(nilai - 100)).trim();
  if (nilai < 1000) return (angkaKeTerbilang(Math.floor(nilai / 100)) + " Ratus " + angkaKeTerbilang(nilai % 100)).trim();
  if (nilai < 2000) return ("Seribu " + angkaKeTerbilang(nilai - 1000)).trim();
  if (nilai < 1000000) return (angkaKeTerbilang(Math.floor(nilai / 1000)) + " Ribu " + angkaKeTerbilang(nilai % 1000)).trim();
  if (nilai < 1000000000) return (angkaKeTerbilang(Math.floor(nilai / 1000000)) + " Juta " + angkaKeTerbilang(nilai % 1000000)).trim();
  if (nilai < 1000000000000) return (angkaKeTerbilang(Math.floor(nilai / 1000000000)) + " Miliar " + angkaKeTerbilang(nilai % 1000000000)).trim();
  return (angkaKeTerbilang(Math.floor(nilai / 1000000000000)) + " Triliun " + angkaKeTerbilang(nilai % 1000000000000)).trim();
}

export function escapeHtml(str: string): string {
  if (!str) return "";
  return String(str)
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#039;");
}

interface InvoiceItemRow {
  description: string;
  quantity: number;
  unitPrice: number;
}

export default function InvoicesPage() {
  const queryClient = useQueryClient();
  const { user, isAdmin, isProjectManager, canManageCompany, enableInvoicing, isLoading: isUserLoading } = useCurrentUser();

  const [search, setSearch] = useState("");
  const [statusFilter, setStatusFilter] = useState<string>("all");
  const [companyFilter, setCompanyFilter] = useState<string>("all");
  const [projectFilter, setProjectFilter] = useState<string>("all");

  // Create/Edit Invoice Modal State
  const [modalOpen, setModalOpen] = useState(false);
  const [editingInvoiceId, setEditingInvoiceId] = useState<number | null>(null);
  const [editingInvoiceStatus, setEditingInvoiceStatus] = useState<number>(0);
  const [invoiceNumber, setInvoiceNumber] = useState("");
  const [clientSourceFilter, setClientSourceFilter] = useState<"all" | "client" | "company">("all");
  const [selectedClientOptionKey, setSelectedClientOptionKey] = useState<string>("");
  const [selectedClientId, setSelectedClientId] = useState<number | null>(null);
  const [selectedSourceCompanyClientId, setSelectedSourceCompanyClientId] = useState<number | null>(null);
  const [saveAsNewMasterClient, setSaveAsNewMasterClient] = useState<boolean>(false);
  const [clientName, setClientName] = useState("");
  const [clientEmail, setClientEmail] = useState("");
  const [clientAddress, setClientAddress] = useState("");
  const [issueDate, setIssueDate] = useState("");
  const [dueDate, setDueDate] = useState("");
  const [taxRatePercent, setTaxRatePercent] = useState<number>(11);
  const [discountAmount, setDiscountAmount] = useState<number>(0);
  const [notes, setNotes] = useState("");
  const [companyId, setCompanyId] = useState<string>("");
  const [projectId, setProjectId] = useState<string>("");
  const [items, setItems] = useState<InvoiceItemRow[]>([
    { description: "Jasa Konsultasi & Pengembangan Sistem", quantity: 1, unitPrice: 15000000 },
  ]);

  // Create New Target Company Modal State
  const [newCompanyModalOpen, setNewCompanyModalOpen] = useState(false);
  const [newCompName, setNewCompName] = useState("");
  const [newCompCode, setNewCompCode] = useState("");
  const [newCompEmail, setNewCompEmail] = useState("");
  const [newCompAddress, setNewCompAddress] = useState("");
  const [newCompDescription, setNewCompDescription] = useState("");
  const [newCompEnableDms, setNewCompEnableDms] = useState(true);
  const [newCompEnableTicketing, setNewCompEnableTicketing] = useState(true);
  const [newCompEnableInvoicing, setNewCompEnableInvoicing] = useState(true);

  // Initial Team Member / PIC fields (optional)
  const [withInitialMember, setWithInitialMember] = useState(false);
  const [initialMemberName, setInitialMemberName] = useState("");
  const [initialMemberEmail, setInitialMemberEmail] = useState("");
  const [initialMemberJobTitle, setInitialMemberJobTitle] = useState("Finance & Procurement PIC");
  const [initialMemberPassword, setInitialMemberPassword] = useState("Tracker2026!");

  // Associated Project in New Company Modal
  const [newCompProjectMode, setNewCompProjectMode] = useState<"new" | "existing" | "none">("new");
  const [newCompExistingProjectId, setNewCompExistingProjectId] = useState<string>("");
  const [newCompProjectName, setNewCompProjectName] = useState<string>("");
  const [newCompProjectDescription, setNewCompProjectDescription] = useState<string>("");
  const [newCompProjectBudget, setNewCompProjectBudget] = useState<string>("");
  const [newCompProjectDeadline, setNewCompProjectDeadline] = useState<string>("");

  // Standalone Quick Create Project Modal State
  const [quickProjectModalOpen, setQuickProjectModalOpen] = useState(false);
  const [quickProjectName, setQuickProjectName] = useState("");
  const [quickProjectDescription, setQuickProjectDescription] = useState("");
  const [quickProjectBudget, setQuickProjectBudget] = useState("");
  const [quickProjectDeadline, setQuickProjectDeadline] = useState("");

  const resetNewCompanyForm = () => {
    setNewCompName("");
    setNewCompCode("");
    setNewCompEmail("");
    setNewCompAddress("");
    setNewCompDescription("");
    setNewCompEnableDms(true);
    setNewCompEnableTicketing(true);
    setNewCompEnableInvoicing(true);
    setWithInitialMember(true);
    setInitialMemberName("");
    setInitialMemberEmail("");
    setInitialMemberJobTitle("Finance & Procurement PIC");
    setInitialMemberPassword("Tracker2026!");
    setNewCompProjectMode("new");
    setNewCompExistingProjectId("");
    setNewCompProjectName("");
    setNewCompProjectDescription("");
    setNewCompProjectBudget("");
    setNewCompProjectDeadline("");
  };

  // Preview Print Modal State
  const [previewInvoice, setPreviewInvoice] = useState<any | null>(null);
  const [viewInvoiceIdParam, setViewInvoiceIdParam] = useState<number | null>(null);
  const [directViewLoading, setDirectViewLoading] = useState(false);

  // Auto-open invoice preview when navigating from notification link (/invoices?viewInvoiceId=...)
  useEffect(() => {
    if (typeof window === "undefined") return;
    const rawId = new URLSearchParams(window.location.search).get("viewInvoiceId");
    const parsedId = rawId ? Number(rawId) : NaN;
    if (!Number.isFinite(parsedId) || parsedId <= 0) return;

    setViewInvoiceIdParam(parsedId);
    setDirectViewLoading(true);
    apiClient
      .get(`/invoices/${parsedId}`)
      .then((res) => {
        if (res.data?.data) {
          setPreviewInvoice(res.data.data);
        }
      })
      .catch((err) => {
        toast.error(
          err?.response?.data?.message ||
            "Invoice tidak ditemukan atau Anda tidak memiliki akses."
        );
      })
      .finally(() => setDirectViewLoading(false));
  }, []);

  // Payment Modal State
  const [paymentModalOpen, setPaymentModalOpen] = useState(false);
  const [paymentTargetInvoice, setPaymentTargetInvoice] = useState<any | null>(null);
  const [paymentDate, setPaymentDate] = useState<string>(new Date().toISOString().split("T")[0]);
  const [paymentAmount, setPaymentAmount] = useState<string>("");
  const [paymentMethod, setPaymentMethod] = useState<"CASH" | "BANK TRANSFER" | "CREDIT" | "OTHERS">("BANK TRANSFER");
  const [paymentProofFile, setPaymentProofFile] = useState<File | null>(null);
  const [paymentProofPreview, setPaymentProofPreview] = useState<string | null>(null);
  const [paymentNotes, setPaymentNotes] = useState<string>("");
  const [fullProofModalUrl, setFullProofModalUrl] = useState<string | null>(null);

  // 1. Fetch Invoices
  const { data: invoices = [], isLoading } = useQuery<any[]>({
    queryKey: ["invoicesList", search, statusFilter, companyFilter, projectFilter],
    queryFn: async () => {
      const params = new URLSearchParams();
      if (search) params.append("search", search);
      if (statusFilter !== "all") params.append("status", statusFilter);
      if (companyFilter !== "all") params.append("companyId", companyFilter);
      if (projectFilter !== "all") params.append("projectId", projectFilter);

      const res = await apiClient.get(`/invoices?${params.toString()}`);
      return res.data.data;
    },
    enabled: canManageCompany && (isAdmin || enableInvoicing),
  });

  // 2. Fetch Summary
  const { data: summary } = useQuery<any>({
    queryKey: ["invoicesSummary", companyFilter],
    queryFn: async () => {
      const url = companyFilter !== "all" ? `/invoices/summary?companyId=${companyFilter}` : "/invoices/summary";
      const res = await apiClient.get(url);
      return res.data.data;
    },
    enabled: canManageCompany && (isAdmin || enableInvoicing),
  });

  // 3. Fetch Companies
  const { data: companies = [] } = useQuery<any[]>({
    queryKey: ["companiesList"],
    queryFn: async () => {
      const res = await apiClient.get("/companies");
      return res.data.data;
    },
    enabled: canManageCompany && (isAdmin || enableInvoicing),
  });

  // 4. Fetch Projects
  const { data: projects = [] } = useQuery<any[]>({
    queryKey: ["projectsList"],
    queryFn: async () => {
      const res = await apiClient.get("/projects");
      return res.data.data;
    },
    enabled: canManageCompany && (isAdmin || enableInvoicing),
  });

  // 4b. Fetch Unified Client Options (from `clients` and `companies` tables)
  const { data: clientOptions = [] } = useQuery<any[]>({
    queryKey: ["invoiceClientOptions", companyId],
    queryFn: async () => {
      try {
        const url = companyId
          ? `/invoices/client-options?companyId=${companyId}`
          : "/invoices/client-options";
        const res = await apiClient.get(url);
        return res.data?.data || [];
      } catch {
        // Fallback to companies if endpoint not yet initialized
        return companies.map((comp: any) => ({
          key: `company:${comp.id}`,
          source: "company",
          clientId: null,
          sourceCompanyId: comp.id,
          name: comp.name,
          code: comp.code,
          email: comp.contactEmail,
          address: comp.address,
        }));
      }
    },
    enabled: canManageCompany && (isAdmin || enableInvoicing),
  });

  // 4c. Fetch Master Item Options (for quick filling Invoice Line Items)
  const { data: catalogItemOptions = [] } = useQuery<any[]>({
    queryKey: ["invoiceCatalogItemOptions", companyId],
    queryFn: async () => {
      try {
        const url = companyId
          ? `/invoices/item-options?companyId=${companyId}`
          : "/invoices/item-options";
        const res = await apiClient.get(url);
        return res.data?.data || [];
      } catch {
        return [];
      }
    },
    enabled: modalOpen && canManageCompany && (isAdmin || enableInvoicing),
  });

  const masterClientList = useMemo(
    () => clientOptions.filter((opt: any) => opt.source === "client"),
    [clientOptions]
  );

  const companyClientList = useMemo(
    () => clientOptions.filter((opt: any) => opt.source === "company"),
    [clientOptions]
  );

  const handleSelectClientOption = (key: string) => {
    setSelectedClientOptionKey(key);
    if (!key) {
      setSelectedClientId(null);
      setSelectedSourceCompanyClientId(null);
      return;
    }

    const found = clientOptions.find((opt: any) => opt.key === key);
    if (found) {
      setClientName(found.name || "");
      setClientEmail(found.email || "");
      setClientAddress(found.address || "");
      setSelectedClientId(found.clientId ?? null);
      setSelectedSourceCompanyClientId(
        found.source === "company" ? (found.sourceCompanyId ?? null) : null
      );
      setSaveAsNewMasterClient(false);
    }
  };

  // Filtered Projects for Create Modal
  const availableProjectsForModal = useMemo(() => {
    if (!companyId) return [];
    return projects.filter((p) => String(p.companyId) === String(companyId));
  }, [projects, companyId]);

  // Dynamic Item Calculations
  const calculatedSubTotal = useMemo(() => {
    return items.reduce((sum, item) => sum + (Number(item.quantity) || 0) * (Number(item.unitPrice) || 0), 0);
  }, [items]);

  const calculatedTaxAmount = useMemo(() => {
    return Math.round(calculatedSubTotal * ((Number(taxRatePercent) || 0) / 100));
  }, [calculatedSubTotal, taxRatePercent]);

  const calculatedTotalAmount = useMemo(() => {
    return Math.max(0, calculatedSubTotal + calculatedTaxAmount - (Number(discountAmount) || 0));
  }, [calculatedSubTotal, calculatedTaxAmount, discountAmount]);

  const handleOpenCreateModal = () => {
    setEditingInvoiceId(null);
    setInvoiceNumber("");
    setClientSourceFilter("all");
    setSelectedClientOptionKey("");
    setSelectedClientId(null);
    setSelectedSourceCompanyClientId(null);
    setSaveAsNewMasterClient(false);
    setClientName("");
    setClientEmail("");
    setClientAddress("");
    const today = new Date().toISOString().split("T")[0];
    const in30Days = new Date(Date.now() + 30 * 24 * 60 * 60 * 1000).toISOString().split("T")[0];
    setIssueDate(today);
    setDueDate(in30Days);
    setTaxRatePercent(11);
    setDiscountAmount(0);
    setNotes("Pembayaran dilakukan transfer ke rekening korporat dalam 30 hari.");
    const defaultComp = user?.companyId ? String(user.companyId) : companies.length > 0 ? String(companies[0].id) : "";
    setCompanyId(defaultComp);
    setProjectId("");
    setItems([{ description: "Paket Implementasi Solusi", quantity: 1, unitPrice: 20000000 }]);
    setModalOpen(true);
  };

  const handleOpenEditModal = (inv: any) => {
    setEditingInvoiceId(inv.id);
    setEditingInvoiceStatus(parseInvoiceStatus(inv.status));
    setInvoiceNumber(inv.invoiceNumber || "");
    setClientSourceFilter("all");
    if (inv.clientId) {
      setSelectedClientOptionKey(`client:${inv.clientId}`);
      setSelectedClientId(inv.clientId);
    } else {
      const matchedOpt = clientOptions.find(
        (opt: any) => opt.name?.toLowerCase() === (inv.clientName || "").toLowerCase()
      );
      setSelectedClientOptionKey(matchedOpt ? matchedOpt.key : "");
      setSelectedClientId(matchedOpt?.clientId ?? null);
    }
    setSelectedSourceCompanyClientId(null);
    setSaveAsNewMasterClient(false);
    setClientName(inv.clientName || "");
    setClientEmail(inv.clientEmail || "");
    setClientAddress(inv.clientAddress || "");
    setIssueDate(inv.issueDate ? inv.issueDate.split("T")[0] : "");
    setDueDate(inv.dueDate ? inv.dueDate.split("T")[0] : "");
    setTaxRatePercent(inv.taxRatePercent ?? 11);
    setDiscountAmount(inv.discountAmount ?? 0);
    setNotes(inv.notes || "");
    setCompanyId(String(inv.companyId || ""));
    setProjectId(inv.projectId ? String(inv.projectId) : "");
    if (inv.items && inv.items.length > 0) {
      setItems(inv.items.map((it: any) => ({
        description: it.description,
        quantity: it.quantity,
        unitPrice: it.unitPrice,
      })));
    } else {
      setItems([{ description: "Jasa", quantity: 1, unitPrice: 0 }]);
    }
    setModalOpen(true);
  };

  const addItemRow = () => {
    setItems((prev) => [...prev, { description: "", quantity: 1, unitPrice: 0 }]);
  };

  const removeItemRow = (index: number) => {
    if (items.length <= 1) return;
    setItems((prev) => prev.filter((_, i) => i !== index));
  };

  const updateItemRow = (index: number, field: keyof InvoiceItemRow, value: any) => {
    setItems((prev) => {
      const copy = [...prev];
      copy[index] = { ...copy[index], [field]: value };
      return copy;
    });
  };

  // 5. Save Invoice Mutation (Create or Update)
  const saveInvoiceMutation = useMutation({
    mutationFn: async () => {
      if (!clientName.trim()) throw new Error("Nama Klien wajib diisi.");
      if (!companyId) throw new Error("Perusahaan wajib dipilih.");
      if (items.length === 0 || items.some((it) => !it.description.trim())) {
        throw new Error("Deskripsi item tagihan wajib diisi.");
      }

      let finalClientId = selectedClientId;

      if (saveAsNewMasterClient && !finalClientId && clientName.trim()) {
        try {
          const createClientRes = await apiClient.post("/master/clients", {
            name: clientName.trim(),
            email: clientEmail.trim() || null,
            address: clientAddress.trim() || null,
            companyId: Number(companyId),
            sourceCompanyId: selectedSourceCompanyClientId,
            isActive: true,
          });
          if (createClientRes.data?.data?.id) {
            finalClientId = createClientRes.data.data.id;
          }
          queryClient.invalidateQueries({ queryKey: ["masterClients"] });
          queryClient.invalidateQueries({ queryKey: ["invoiceClientOptions"] });
        } catch {
          // Lanjutkan pembuatan invoice walaupun penyimpanan master client opsional gagal
        }
      }

      const payload = {
        invoiceNumber: invoiceNumber.trim() || null,
        companyId: Number(companyId),
        projectId: projectId ? Number(projectId) : null,
        clientId: finalClientId,
        sourceCompanyClientId: selectedSourceCompanyClientId,
        clientName: clientName.trim(),
        clientEmail: clientEmail.trim() || null,
        clientAddress: clientAddress.trim() || null,
        issueDate: issueDate ? new Date(issueDate).toISOString() : new Date().toISOString(),
        dueDate: dueDate ? new Date(dueDate).toISOString() : new Date().toISOString(),
        taxRatePercent: Number(taxRatePercent) || 0,
        discountAmount: Number(discountAmount) || 0,
        notes: notes.trim() || null,
        items: items.map((it) => ({
          description: it.description.trim(),
          quantity: Number(it.quantity) || 1,
          unitPrice: Number(it.unitPrice) || 0,
        })),
      };

      if (editingInvoiceId) {
        const res = await apiClient.put(`/invoices/${editingInvoiceId}`, {
          ...payload,
          status: editingInvoiceStatus,
        });
        return res.data;
      } else {
        const res = await apiClient.post("/invoices", payload);
        return res.data;
      }
    },
    onSuccess: () => {
      toast.success(editingInvoiceId ? "Invoice berhasil diperbarui!" : "Invoice berhasil dibuat!");
      setModalOpen(false);
      queryClient.invalidateQueries({ queryKey: ["invoicesList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesSummary"] });
      queryClient.invalidateQueries({ queryKey: ["invoicePaymentsList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesOptionsList"] });
    },
    onError: (err: any) => toast.error(err.response?.data?.message || err.message || "Gagal menyimpan invoice"),
  });

  // 6. Update Invoice Status Mutation with Optimistic Updates
  const updateStatusMutation = useMutation({
    mutationFn: async ({ id, newStatus }: { id: number; newStatus: number }) => {
      const res = await apiClient.patch(`/invoices/${id}/status`, {
        status: newStatus,
      });
      return { id, newStatus, data: res.data };
    },
    onMutate: async ({ id, newStatus }) => {
      await queryClient.cancelQueries({ queryKey: ["invoicesList"] });
      queryClient.setQueriesData<any[]>({ queryKey: ["invoicesList"] }, (old) => {
        if (!old || !Array.isArray(old)) return old;
        return old.map((inv) => (inv.id === id ? { ...inv, status: newStatus } : inv));
      });
    },
    onSuccess: ({ id, newStatus, data }) => {
      toast.success(data?.message || "Status invoice berhasil diperbarui!");
      queryClient.setQueriesData<any[]>({ queryKey: ["invoicesList"] }, (old) => {
        if (!old || !Array.isArray(old)) return old;
        return old.map((inv) => (inv.id === id ? { ...inv, status: newStatus } : inv));
      });
      queryClient.invalidateQueries({ queryKey: ["invoicesList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesSummary"] });
      queryClient.invalidateQueries({ queryKey: ["invoicePaymentsList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesOptionsList"] });
    },
    onError: (err: any) => {
      toast.error(err.response?.data?.message || "Gagal memperbarui status invoice");
      queryClient.invalidateQueries({ queryKey: ["invoicesList"] });
    },
  });

  // 7. Delete Invoice Mutation
  const deleteInvoiceMutation = useMutation({
    mutationFn: async (id: number) => {
      const res = await apiClient.delete(`/invoices/${id}`);
      return res.data;
    },
    onSuccess: () => {
      toast.success("Invoice berhasil dihapus.");
      queryClient.invalidateQueries({ queryKey: ["invoicesList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesSummary"] });
      queryClient.invalidateQueries({ queryKey: ["invoicePaymentsList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesOptionsList"] });
    },
    onError: (err: any) => toast.error(err.response?.data?.message || "Gagal menghapus invoice"),
  });

  // 8. Create Company Mutation (Dari Modal Invoice)
  const createCompanyMutation = useMutation({
    mutationFn: async () => {
      if (!newCompName.trim()) throw new Error("Nama Perusahaan wajib diisi.");
      const payload: any = {
        name: newCompName.trim(),
        code: newCompCode.trim() || undefined,
        description: newCompDescription.trim() || undefined,
        address: newCompAddress.trim() || undefined,
        contactEmail: newCompEmail.trim() || undefined,
        enableDms: newCompEnableDms,
        enableTicketing: newCompEnableTicketing,
        enableInvoicing: newCompEnableInvoicing,
      };

      if (withInitialMember && initialMemberName.trim() && initialMemberEmail.trim()) {
        payload.initialMemberFullName = initialMemberName.trim();
        payload.initialMemberEmail = initialMemberEmail.trim();
        payload.initialMemberJobTitle = initialMemberJobTitle.trim() || "PIC / Anggota Tim";
        payload.initialMemberPassword = initialMemberPassword.trim() || "Tracker2026!";
      }

      // Asosiasi ke Proyek (Jika belum ada, buat proyek baru langsung)
      if (newCompProjectMode === "new") {
        payload.newProjectName = newCompProjectName.trim() || `Proyek ${newCompName.trim()}`;
        if (newCompProjectDescription.trim()) payload.newProjectDescription = newCompProjectDescription.trim();
        if (newCompProjectBudget) payload.newProjectBudget = parseFloat(newCompProjectBudget);
        if (newCompProjectDeadline) payload.newProjectDeadline = new Date(newCompProjectDeadline).toISOString();
      } else if (newCompProjectMode === "existing" && newCompExistingProjectId) {
        payload.associateProjectId = Number(newCompExistingProjectId);
      }

      const res = await apiClient.post("/companies", payload);
      return res.data;
    },
    onSuccess: (resData) => {
      const createdCompany = resData.data;
      const associatedProjName = createdCompany.associatedProjectName;
      toast.success(
        associatedProjName
          ? `Perusahaan '${createdCompany.name}' berhasil dibentuk dan dimasukkan ke dalam proyek '${associatedProjName}'!`
          : `Perusahaan '${createdCompany.name}' berhasil dibentuk dan dipilih untuk tagihan ini!`
      );
      setNewCompanyModalOpen(false);
      resetNewCompanyForm();

      queryClient.invalidateQueries({ queryKey: ["companiesList"] });
      queryClient.invalidateQueries({ queryKey: ["invoiceClientOptions"] });
      queryClient.invalidateQueries({ queryKey: ["membersList"] });
      queryClient.invalidateQueries({ queryKey: ["projectsList"] });
      queryClient.invalidateQueries({ queryKey: ["calendarEvents"] });

      // Otomatis pilih perusahaan baru ini di form invoice
      setSelectedClientOptionKey(`company:${createdCompany.id}`);
      setSelectedClientId(null);
      setSelectedSourceCompanyClientId(createdCompany.id);
      setClientName(createdCompany.name || "");
      setClientEmail(createdCompany.contactEmail || "");
      setClientAddress(createdCompany.address || "");
      setSaveAsNewMasterClient(false);

      if (createdCompany.associatedProjectId) {
        setProjectId(String(createdCompany.associatedProjectId));
      }
    },
    onError: (err: any) => {
      toast.error(err.response?.data?.message || err.message || "Gagal mendaftarkan perusahaan baru.");
    },
  });

  // 8b. Create Project Standalone Mutation (Dari Form Utama Invoice)
  const createQuickProjectMutation = useMutation({
    mutationFn: async () => {
      if (!quickProjectName.trim()) throw new Error("Nama Proyek wajib diisi.");
      if (!companyId) throw new Error("Harap pilih perusahaan penerbit invoice terlebih dahulu.");

      const payload = {
        name: quickProjectName.trim(),
        description: quickProjectDescription.trim() || undefined,
        color: "#6366F1",
        status: 0, // Active
        clientName: clientName.trim() || undefined,
        projectManagerId: null,
        budget: parseFloat(quickProjectBudget) || 0,
        actualCost: 0,
        deadline: quickProjectDeadline ? new Date(quickProjectDeadline).toISOString() : null,
        companyId: Number(companyId),
      };

      const res = await apiClient.post("/projects", payload);
      return res.data;
    },
    onSuccess: (resData) => {
      const created = resData.data;
      toast.success(`Proyek '${created.name}' berhasil dibuat dan langsung dipilih!`);
      setQuickProjectModalOpen(false);
      setQuickProjectName("");
      setQuickProjectDescription("");
      setQuickProjectBudget("");
      setQuickProjectDeadline("");

      queryClient.invalidateQueries({ queryKey: ["projectsList"] });
      queryClient.invalidateQueries({ queryKey: ["calendarEvents"] });
      setProjectId(String(created.id));
    },
    onError: (err: any) => {
      toast.error(err.response?.data?.message || err.message || "Gagal membuat proyek baru.");
    },
  });

  // 9. Record Invoice Payment Mutation
  const recordPaymentMutation = useMutation({
    mutationFn: async ({ id, formData }: { id: number; formData: FormData }) => {
      const res = await apiClient.post(`/invoices/${id}/payment`, formData, {
        headers: { "Content-Type": "multipart/form-data" },
      });
      return res.data;
    },
    onSuccess: (resData) => {
      toast.success(resData.message || "Pembayaran berhasil dicatat dan status invoice kini LUNAS!");
      queryClient.invalidateQueries({ queryKey: ["invoicesList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesSummary"] });
      queryClient.invalidateQueries({ queryKey: ["invoicePaymentsList"] });
      queryClient.invalidateQueries({ queryKey: ["invoicesOptionsList"] });
      if (previewInvoice && previewInvoice.id === paymentTargetInvoice?.id) {
        setPreviewInvoice(resData.data);
      }
      setPaymentModalOpen(false);
    },
    onError: (err: any) => {
      const msg = err.response?.data?.message || err.message || "Gagal mencatat pembayaran invoice.";
      toast.error(msg);
    },
  });

  const handleOpenPaymentModal = (inv: any) => {
    if (!inv) return;
    setPaymentTargetInvoice(inv);
    setPaymentDate(inv.paidAt ? new Date(inv.paidAt).toISOString().split("T")[0] : new Date().toISOString().split("T")[0]);
    const remaining = Math.max(0, Number(inv.totalAmount || 0) - Number(inv.paidAmount || 0));
    setPaymentAmount(String(remaining > 0 ? remaining : Number(inv.totalAmount || 0)));
    setPaymentMethod((inv.paymentMethod as any) || "BANK TRANSFER");
    setPaymentNotes(inv.paymentNotes || "");
    setPaymentProofFile(null);
    setPaymentProofPreview(inv.paymentProofUrl || null);
    setPaymentModalOpen(true);
  };

  const handleSubmitPayment = (e: React.FormEvent) => {
    e.preventDefault();
    if (!paymentTargetInvoice) return;

    const amountNum = parseFloat(paymentAmount);
    if (isNaN(amountNum) || amountNum <= 0) {
      toast.error("Nominal pembayaran harus lebih besar dari 0.");
      return;
    }

    const formData = new FormData();
    if (paymentDate) {
      formData.append("paymentDate", new Date(paymentDate).toISOString());
    }
    formData.append("amount", amountNum.toString());
    formData.append("paymentMethod", paymentMethod);
    if (paymentNotes) {
      formData.append("paymentNotes", paymentNotes);
    }
    if (paymentProofFile) {
      formData.append("paymentProof", paymentProofFile);
    }

    recordPaymentMutation.mutate({ id: paymentTargetInvoice.id, formData });
  };

  // PDF Preview & Printable Sheet Generator
  const handleOpenInvoicePdf = (inv: any) => {
    if (!inv) return;
    const printWindow = window.open("", "_blank");
    if (!printWindow) {
      toast.error("Popup browser diblokir. Harap izinkan pop-up untuk melihat dokumen PDF.");
      return;
    }

    const subTotal = Number(inv.subTotal || 0);
    const taxRate = Number(inv.taxRatePercent ?? 11);
    const taxAmount = Number(inv.taxAmount || 0);
    const discount = Number(inv.discountAmount || 0);
    const grandTotal = Number(inv.totalAmount || 0);
    const statusNum = parseInvoiceStatus(inv.status);

    let statusStampHtml = "";
    if (statusNum === 2) {
      statusStampHtml = `
        <div style="border: 2px solid #059669; color: #059669; padding: 6px 16px; font-weight: 900; font-size: 13px; border-radius: 8px; text-transform: uppercase; letter-spacing: 1.5px; display: inline-block; background: #ecfdf5;">
          ✓ LUNAS / PAID
        </div>
      `;
    } else if (statusNum === 1) {
      statusStampHtml = `
        <div style="border: 2px solid #2563eb; color: #2563eb; padding: 5px 14px; font-weight: 800; font-size: 12px; border-radius: 6px; text-transform: uppercase; display: inline-block; background: #eff6ff;">
          TERKIRIM (MENUNGGU PEMBAYARAN)
        </div>
      `;
    } else if (statusNum === 3) {
      statusStampHtml = `
        <div style="border: 2px solid #dc2626; color: #dc2626; padding: 6px 14px; font-weight: 900; font-size: 12px; border-radius: 8px; text-transform: uppercase; letter-spacing: 1px; display: inline-block; background: #fef2f2;">
          ⚠ JATUH TEMPO / OVERDUE
        </div>
      `;
    } else if (statusNum === 4) {
      statusStampHtml = `
        <div style="border: 2px solid #6b7280; color: #6b7280; padding: 5px 14px; font-weight: 800; font-size: 12px; border-radius: 6px; text-transform: uppercase; display: inline-block; background: #f3f4f6;">
          DIBATALKAN / CANCELLED
        </div>
      `;
    } else {
      statusStampHtml = `
        <div style="border: 2px dashed #9ca3af; color: #4b5563; padding: 5px 14px; font-weight: 800; font-size: 12px; border-radius: 6px; text-transform: uppercase; display: inline-block; background: #f9fafb;">
          DRAFT / RANCANGAN
        </div>
      `;
    }

    const itemsRowsHtml = (inv.items || [])
      .map(
        (it: any, idx: number) => `
        <tr style="border-bottom: 1px solid #e5e7eb;">
          <td style="padding: 10px 12px; text-align: center; color: #6b7280;">${idx + 1}</td>
          <td style="padding: 10px 12px; font-weight: 600; color: #111827;">${escapeHtml(it.description || "-")}</td>
          <td style="padding: 10px 12px; text-align: center; font-weight: 600;">${it.quantity}</td>
          <td style="padding: 10px 12px; text-align: right; font-family: monospace;">Rp ${Number(it.unitPrice || 0).toLocaleString("id-ID")}</td>
          <td style="padding: 10px 12px; text-align: right; font-family: monospace; font-weight: 700; color: #111827;">Rp ${Number(it.amount || 0).toLocaleString("id-ID")}</td>
        </tr>
      `
      )
      .join("");

    const issueDateStr = inv.issueDate ? new Date(inv.issueDate).toLocaleDateString("id-ID", { day: "numeric", month: "long", year: "numeric" }) : "-";
    const dueDateStr = inv.dueDate ? new Date(inv.dueDate).toLocaleDateString("id-ID", { day: "numeric", month: "long", year: "numeric" }) : "-";
    const terbilangStr = grandTotal > 0 ? `${angkaKeTerbilang(grandTotal)} Rupiah` : "Nol Rupiah";

    const html = `<!DOCTYPE html>
<html lang="id">
<head>
  <meta charset="utf-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0" />
  <title>Invoice ${escapeHtml(inv.invoiceNumber || "")} - ${escapeHtml(inv.clientName || "")}</title>
  <style>
    @page {
      size: A4 portrait;
      margin: 12mm 15mm;
    }
    * {
      box-sizing: border-box;
      -webkit-print-color-adjust: exact !important;
      print-color-adjust: exact !important;
    }
    body {
      font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, Helvetica, Arial, sans-serif;
      color: #1f2937;
      background: #f8fafc;
      margin: 0;
      padding: 0;
      font-size: 12px;
      line-height: 1.5;
    }
    .toolbar {
      position: sticky;
      top: 0;
      z-index: 1000;
      background: #312e81;
      color: #fff;
      padding: 12px 24px;
      display: flex;
      align-items: center;
      justify-content: space-between;
      box-shadow: 0 4px 12px rgba(0,0,0,0.15);
    }
    .toolbar h1 {
      margin: 0;
      font-size: 14px;
      font-weight: 700;
      display: flex;
      align-items: center;
      gap: 8px;
    }
    .toolbar .actions {
      display: flex;
      align-items: center;
      gap: 10px;
    }
    .btn {
      border: none;
      padding: 8px 16px;
      font-size: 12px;
      font-weight: 700;
      border-radius: 6px;
      cursor: pointer;
      display: inline-flex;
      align-items: center;
      gap: 6px;
      text-decoration: none;
      transition: all 0.15s ease;
    }
    .btn-primary {
      background: #4f46e5;
      color: #fff;
    }
    .btn-primary:hover {
      background: #4338ca;
    }
    .btn-white {
      background: #fff;
      color: #1e1b4b;
    }
    .btn-white:hover {
      background: #f1f5f9;
    }
    .sheet-wrapper {
      max-width: 840px;
      margin: 24px auto;
      padding: 0 12px;
    }
    .invoice-card {
      background: #fff;
      padding: 40px;
      border-radius: 12px;
      box-shadow: 0 10px 25px -5px rgba(0,0,0,0.08), 0 8px 10px -6px rgba(0,0,0,0.04);
      border: 1px solid #e2e8f0;
    }
    @media print {
      body {
        background: #fff !important;
      }
      .toolbar {
        display: none !important;
      }
      .sheet-wrapper {
        max-width: 100% !important;
        margin: 0 !important;
        padding: 0 !important;
      }
      .invoice-card {
        padding: 0 !important;
        border: none !important;
        box-shadow: none !important;
        border-radius: 0 !important;
      }
    }
    .table-items {
      width: 100%;
      border-collapse: collapse;
      margin-top: 20px;
      font-size: 12px;
    }
    .table-items th {
      background: #f8fafc;
      color: #475569;
      padding: 10px 12px;
      font-weight: 700;
      border-top: 1px solid #e2e8f0;
      border-bottom: 2px solid #cbd5e1;
    }
  </style>
</head>
<body>
  <div class="toolbar">
    <h1>
      <span>📄</span>
      <span>Pratinjau Dokumen PDF Invoice: ${escapeHtml(inv.invoiceNumber || "")}</span>
    </h1>
    <div class="actions">
      <button onclick="window.print()" class="btn btn-white">
        🖨️ Cetak / Simpan sebagai PDF
      </button>
      <button onclick="window.close()" class="btn btn-primary">
        ✕ Tutup
      </button>
    </div>
  </div>

  <div class="sheet-wrapper">
    <div class="invoice-card">
      <!-- Header Perusahaan -->
      <div style="display: flex; justify-content: space-between; align-items: flex-start; border-bottom: 2px solid #e2e8f0; padding-bottom: 24px;">
        <div style="display: flex; gap: 14px; align-items: center;">
          <div style="width: 48px; height: 48px; background: #4f46e5; border-radius: 10px; display: flex; align-items: center; justify-content: center; color: #fff; font-weight: 900; font-size: 20px;">
            TK
          </div>
          <div>
            <h2 style="margin: 0; font-size: 20px; font-weight: 900; color: #0f172a;">${escapeHtml(inv.companyName || "TrackerKerja Korporat")}</h2>
            <p style="margin: 2px 0 0 0; color: #64748b; font-size: 11px;">Sistem Manajemen Operasional & Penagihan Resmi Proyek</p>
          </div>
        </div>
        <div style="text-align: right;">
          <div style="font-size: 11px; font-weight: 800; color: #6366f1; letter-spacing: 1px; text-transform: uppercase;">FAKTUR PENAGIHAN RESMI</div>
          <div style="font-family: monospace; font-size: 18px; font-weight: 900; color: #1e1b4b; margin-top: 2px;">${escapeHtml(inv.invoiceNumber || "")}</div>
          <div style="margin-top: 8px;">${statusStampHtml}</div>
        </div>
      </div>

      <!-- Informasi Klien & Tanggal -->
      <div style="display: flex; justify-content: space-between; margin-top: 24px; gap: 24px;">
        <div style="flex: 1.2;">
          <div style="font-size: 10px; font-weight: 800; text-transform: uppercase; color: #94a3b8; letter-spacing: 0.5px;">DITAGIHKAN KEPADA:</div>
          <div style="font-size: 15px; font-weight: 800; color: #0f172a; margin-top: 4px;">${escapeHtml(inv.clientName || "-")}</div>
          ${inv.clientEmail ? `<div style="color: #475569; font-size: 12px; margin-top: 2px;">📧 ${escapeHtml(inv.clientEmail)}</div>` : ""}
          ${inv.clientAddress ? `<div style="color: #64748b; font-size: 11px; margin-top: 4px; white-space: pre-line;">📍 ${escapeHtml(inv.clientAddress)}</div>` : ""}
        </div>
        <div style="flex: 0.8; text-align: right;">
          <table style="margin-left: auto; border-collapse: collapse; font-size: 12px;">
            <tr>
              <td style="color: #64748b; padding: 3px 8px; text-align: right;">Tanggal Terbit:</td>
              <td style="font-weight: 700; color: #1e293b; padding: 3px 0 3px 8px; text-align: right;">${issueDateStr}</td>
            </tr>
            <tr>
              <td style="color: #64748b; padding: 3px 8px; text-align: right;">Jatuh Tempo:</td>
              <td style="font-weight: 700; color: #dc2626; padding: 3px 0 3px 8px; text-align: right;">${dueDateStr}</td>
            </tr>
            ${inv.projectName ? `<tr>
              <td style="color: #64748b; padding: 3px 8px; text-align: right;">Proyek:</td>
              <td style="font-weight: 700; color: #4f46e5; padding: 3px 0 3px 8px; text-align: right;">${escapeHtml(inv.projectName)}</td>
            </tr>` : ""}
          </table>
        </div>
      </div>

      <!-- Tabel Item Tagihan -->
      <table class="table-items">
        <thead>
          <tr>
            <th style="width: 40px; text-align: center;">No</th>
            <th style="text-align: left;">Deskripsi Layanan / Item Produk</th>
            <th style="width: 60px; text-align: center;">Qty</th>
            <th style="width: 140px; text-align: right;">Harga Satuan</th>
            <th style="width: 150px; text-align: right;">Jumlah</th>
          </tr>
        </thead>
        <tbody>
          ${itemsRowsHtml || '<tr><td colspan="5" style="text-align:center; padding:16px; color:#94a3b8;">Tidak ada rincian item tagihan.</td></tr>'}
        </tbody>
      </table>

      <!-- Kalkulasi & Terbilang -->
      <div style="display: flex; justify-content: space-between; align-items: flex-start; margin-top: 20px; gap: 20px;">
        <div style="flex: 1;">
          <div style="background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 8px; padding: 12px;">
            <div style="font-size: 10px; font-weight: 800; text-transform: uppercase; color: #64748b;">TERBILANG :</div>
            <div style="font-size: 12px; font-weight: 700; color: #334155; margin-top: 4px; font-style: italic;">
              "${escapeHtml(terbilangStr)}"
            </div>
          </div>
          ${inv.notes ? `
          <div style="margin-top: 12px; font-size: 11px; color: #64748b; background: #fffbeb; border: 1px solid #fef3c7; border-radius: 8px; padding: 10px;">
            <strong style="color: #b45309; text-transform: uppercase; font-size: 10px;">Catatan & Rekening Pembayaran:</strong>
            <div style="margin-top: 4px; white-space: pre-line; color: #78350f;">${escapeHtml(inv.notes)}</div>
          </div>` : ""}
          ${statusNum === 2 || inv.paidAt || inv.paymentMethod ? `
          <div style="margin-top: 12px; font-size: 11px; background: #f0fdf4; border: 1px solid #bbf7d0; border-radius: 8px; padding: 10px;">
            <div style="display: flex; align-items: center; justify-content: space-between;">
              <strong style="color: #166534; text-transform: uppercase; font-size: 10px; letter-spacing: 0.5px;">✓ Bukti & Rincian Pelunasan:</strong>
              <span style="font-size: 10px; font-weight: 800; color: #15803d; background: #dcfce7; padding: 1px 6px; border-radius: 4px;">TERVERIFIKASI LUNAS</span>
            </div>
            <table style="margin-top: 6px; font-size: 11px; color: #14532d; border-collapse: collapse; width: 100%;">
              ${inv.paidAt ? `<tr><td style="padding: 2px 8px 2px 0; color: #166534; width: 130px;">Tanggal Bayar:</td><td style="padding: 2px 0; font-weight: 700;">${new Date(inv.paidAt).toLocaleDateString("id-ID", { day: "numeric", month: "long", year: "numeric" })}</td></tr>` : ""}
              ${inv.paymentMethod ? `<tr><td style="padding: 2px 8px 2px 0; color: #166534;">Metode Pembayaran:</td><td style="padding: 2px 0; font-weight: 700;">${escapeHtml(inv.paymentMethod)}</td></tr>` : ""}
              ${inv.paymentNotes ? `<tr><td style="padding: 2px 8px 2px 0; color: #166534; vertical-align: top;">Catatan:</td><td style="padding: 2px 0;">${escapeHtml(inv.paymentNotes)}</td></tr>` : ""}
              ${inv.paymentProofUrl ? `<tr><td style="padding: 2px 8px 2px 0; color: #166534;">Dokumen Pembayaran:</td><td style="padding: 2px 0; font-weight: 600;">Bukti Transfer / Dokumen Fisik Terlampir</td></tr>` : ""}
            </table>
          </div>` : ""}
        </div>

        <div style="width: 290px;">
          <table style="width: 100%; border-collapse: collapse; font-size: 12px;">
            <tr>
              <td style="padding: 4px 0; color: #64748b;">Subtotal:</td>
              <td style="padding: 4px 0; text-align: right; font-family: monospace; font-weight: 600; color: #1e293b;">Rp ${subTotal.toLocaleString("id-ID")}</td>
            </tr>
            <tr>
              <td style="padding: 4px 0; color: #64748b;">PPN (${taxRate}%):</td>
              <td style="padding: 4px 0; text-align: right; font-family: monospace; font-weight: 600; color: #1e293b;">Rp ${taxAmount.toLocaleString("id-ID")}</td>
            </tr>
            ${discount > 0 ? `
            <tr>
              <td style="padding: 4px 0; color: #dc2626;">Diskon:</td>
              <td style="padding: 4px 0; text-align: right; font-family: monospace; font-weight: 600; color: #dc2626;">- Rp ${discount.toLocaleString("id-ID")}</td>
            </tr>` : ""}
            <tr style="border-top: 2px solid #cbd5e1;">
              <td style="padding: 10px 0; font-weight: 800; font-size: 13px; color: #0f172a;">TOTAL AKHIR:</td>
              <td style="padding: 10px 0; text-align: right; font-family: monospace; font-weight: 900; font-size: 16px; color: #4338ca;">Rp ${grandTotal.toLocaleString("id-ID")}</td>
            </tr>
          </table>
        </div>
      </div>

      <!-- Lembar Pengesahan / Tanda Tangan -->
      <div style="display: flex; justify-content: space-between; margin-top: 48px; padding-top: 16px; page-break-inside: avoid;">
        <div style="width: 220px; text-align: center;">
          <div style="color: #64748b; font-size: 11px;">Penerima / Klien,</div>
          <div style="height: 60px;"></div>
          <div style="border-top: 1px dashed #94a3b8; padding-top: 4px; font-weight: 700; color: #334155;">
            ${escapeHtml(inv.clientName || "Penerima Tagihan")}
          </div>
        </div>

        <div style="width: 240px; text-align: center;">
          <div style="color: #64748b; font-size: 11px;">Hormat Kami,</div>
          <div style="font-weight: 700; color: #0f172a; margin-top: 2px; font-size: 12px;">${escapeHtml(inv.companyName || "TrackerKerja Korporat")}</div>
          <div style="height: 44px; display: flex; align-items: center; justify-content: center;">
            ${statusNum === 2 ? '<span style="font-size: 10px; font-weight: 800; color: #059669; border: 1px dashed #059669; border-radius: 4px; padding: 2px 8px;">VERIFIED & PAID</span>' : ''}
          </div>
          <div style="border-top: 1px solid #334155; padding-top: 4px; font-weight: 700; color: #0f172a;">
            Bagian Keuangan & Billing
          </div>
        </div>
      </div>
    </div>
  </div>
</body>
</html>`;

    printWindow.document.open();
    printWindow.document.write(html);
    printWindow.document.close();
  };

  const getStatusBadge = (s: any) => {
    const statusNum = parseInvoiceStatus(s);
    switch (statusNum) {
      case 2:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-emerald-100 px-2.5 py-0.5 text-[10px] font-extrabold text-emerald-700 dark:bg-emerald-950/50 dark:text-emerald-300">
            <CheckCircle2 className="h-3 w-3" />
            Lunas (Paid)
          </span>
        );
      case 1:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-blue-100 px-2.5 py-0.5 text-[10px] font-extrabold text-blue-700 dark:bg-blue-950/50 dark:text-blue-300">
            <Send className="h-3 w-3" />
            Terkirim (Sent)
          </span>
        );
      case 3:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-rose-100 px-2.5 py-0.5 text-[10px] font-extrabold text-rose-700 dark:bg-rose-950/50 dark:text-rose-300">
            <AlertTriangle className="h-3 w-3" />
            Jatuh Tempo (Overdue)
          </span>
        );
      case 4:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-gray-200 px-2.5 py-0.5 text-[10px] font-extrabold text-gray-700 dark:bg-gray-800 dark:text-gray-300">
            Dibatalkan
          </span>
        );
      default:
        return (
          <span className="inline-flex items-center gap-1 rounded-full bg-gray-100 px-2.5 py-0.5 text-[10px] font-extrabold text-gray-600 dark:bg-gray-800 dark:text-gray-400">
            <Clock className="h-3 w-3" />
            Draft
          </span>
        );
    }
  };

  if (!isUserLoading && !canManageCompany && !viewInvoiceIdParam) {
    return (
      <div className="flex flex-col items-center justify-center min-h-[60vh] text-center p-8">
        <div className="flex h-16 w-16 items-center justify-center rounded-2xl bg-rose-50 text-rose-600 dark:bg-rose-950/40 dark:text-rose-400 mb-4 shadow-sm">
          <AlertTriangle className="h-8 w-8" />
        </div>
        <h2 className="text-xl font-bold text-gray-900 dark:text-white">
          Akses Ditolak
        </h2>
        <p className="mt-2 max-w-md text-sm text-gray-500 dark:text-gray-400">
          Halaman <strong>Invoice, Items, dan Payment</strong> hanya dapat dilihat dan diakses oleh pengguna dengan role <strong>Project Manager ke atas</strong>.
        </p>
      </div>
    );
  }

  if (!isAdmin && !enableInvoicing && !viewInvoiceIdParam) {
    return (
      <div className="flex flex-col items-center justify-center min-h-[60vh] text-center p-8">
        <div className="flex h-16 w-16 items-center justify-center rounded-2xl bg-emerald-50 text-emerald-600 dark:bg-emerald-950/40 dark:text-emerald-400 mb-4 shadow-sm">
          <Receipt className="h-8 w-8" />
        </div>
        <h2 className="text-xl font-bold text-gray-900 dark:text-white">
          Modul Invoice Management Dinonaktifkan
        </h2>
        <p className="mt-2 max-w-md text-sm text-gray-500 dark:text-gray-400">
          Modul Invoice Management dinonaktifkan untuk perusahaan <strong>{user?.companyName || "Anda"}</strong>. Silakan hubungi Administrator jika perusahaan Anda memerlukan akses ke modul ini.
        </p>
      </div>
    );
  }

  return (
    <div className="space-y-6 px-2 py-4 lg:px-6">
      {/* Header */}
      <div className="flex flex-col gap-3 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <h1 className="text-2xl font-extrabold tracking-tight text-gray-900 dark:text-white flex items-center gap-2.5">
            <Receipt className="h-7 w-7 text-indigo-600" />
            Manajemen Invoice & Penagihan Klien
          </h1>
          <p className="text-xs text-gray-500 dark:text-gray-400 mt-1">
            Penerbitan nota tagihan proyek resmi, pemantauan piutang korporat, dan bukti pembayaran klien.
          </p>
        </div>

        <div className="flex flex-wrap items-center gap-2.5">
          <Link href="/invoices/payments">
            <Button
              variant="outline"
              size="sm"
              className="gap-2 font-semibold text-gray-700 hover:text-emerald-600 dark:border-gray-700 dark:text-gray-200"
            >
              <Wallet className="h-4 w-4 text-emerald-600" />
              Modul Pembayaran
            </Button>
          </Link>
          <Link href="/invoices/items">
            <Button
              variant="outline"
              size="sm"
              className="gap-2 font-semibold text-gray-700 hover:text-indigo-600 dark:border-gray-700 dark:text-gray-200"
            >
              <Package className="h-4 w-4 text-indigo-600" />
              Katalog Item Jasa & Produk
            </Button>
          </Link>

          {(isProjectManager || isAdmin) && (
            <Button
              onClick={handleOpenCreateModal}
              size="sm"
              className="gap-2 bg-indigo-600 font-semibold text-white shadow-md shadow-indigo-500/20 hover:bg-indigo-700"
            >
              <Plus className="h-4 w-4" />
              Terbitkan Invoice Baru
            </Button>
          )}
        </div>
      </div>

      {/* Summary Cards */}
      <div className="grid grid-cols-2 gap-3 sm:grid-cols-3 lg:grid-cols-5">
        <div className="rounded-2xl border border-gray-200/80 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <p className="text-xs font-medium text-gray-400">Total Nilai Tagihan</p>
          <p className="text-xl font-mono font-extrabold text-gray-900 dark:text-white mt-1">
            Rp {(summary?.totalAmount || 0).toLocaleString("id-ID")}
          </p>
          <span className="text-[11px] text-gray-400">{summary?.totalCount || 0} Invoice Terdaftar</span>
        </div>
        <div className="rounded-2xl border border-gray-200/80 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <p className="text-xs font-medium text-emerald-500">Sudah Terbayar (Lunas)</p>
          <p className="text-xl font-mono font-extrabold text-emerald-600 dark:text-emerald-400 mt-1">
            Rp {(summary?.paidAmount || 0).toLocaleString("id-ID")}
          </p>
          <span className="text-[11px] text-emerald-600/80">Arus Kas Diterima</span>
        </div>
        <div className="rounded-2xl border border-gray-200/80 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <p className="text-xs font-medium text-blue-500">Menunggu Pembayaran</p>
          <p className="text-xl font-mono font-extrabold text-blue-600 dark:text-blue-400 mt-1">
            Rp {(summary?.pendingAmount || 0).toLocaleString("id-ID")}
          </p>
          <span className="text-[11px] text-blue-600/80">Piutang Berjalan</span>
        </div>
        <div className="rounded-2xl border border-amber-200/80 bg-amber-50/40 p-4 shadow-xs dark:border-amber-900/50 dark:bg-amber-950/20">
          <p className="text-xs font-medium text-amber-600 dark:text-amber-400">Selisih</p>
          <p className="text-xl font-mono font-extrabold text-amber-600 dark:text-amber-400 mt-1">
            Rp {(summary?.shortfallAmount || 0).toLocaleString("id-ID")}
          </p>
          <span className="text-[11px] text-amber-600/80">
            {summary?.shortfallCount || 0} Invoice Kurang Bayar
          </span>
        </div>
        <div className="rounded-2xl border border-gray-200/80 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900">
          <p className="text-xs font-medium text-rose-500">Jatuh Tempo (Overdue)</p>
          <p className="text-xl font-mono font-extrabold text-rose-600 dark:text-rose-400 mt-1">
            Rp {(summary?.overdueAmount || 0).toLocaleString("id-ID")}
          </p>
          <span className="text-[11px] text-rose-600/80">Perlu Penagihan Lanjutan</span>
        </div>
      </div>

      {/* Filter and Search Bar */}
      <div className="flex flex-col gap-3 rounded-2xl border border-gray-200/80 bg-white p-4 shadow-xs dark:border-gray-800 dark:bg-gray-900 md:flex-row md:items-center md:justify-between">
        <div className="relative flex-1 max-w-md">
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-gray-400" />
          <Input
            placeholder="Cari nomor invoice, klien, atau email..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            className="pl-9 text-xs"
          />
        </div>

        <div className="flex flex-wrap items-center gap-2">
          {/* Status Filter */}
          <select
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="rounded-xl border border-gray-200 bg-gray-50 px-2.5 py-1.5 text-xs text-gray-800 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
          >
            <option value="all">Semua Status</option>
            <option value="0">Draft</option>
            <option value="1">Sent (Terkirim)</option>
            <option value="2">Paid (Lunas)</option>
            <option value="3">Overdue</option>
            <option value="4">Cancelled</option>
          </select>

          {/* Company Filter */}
          <select
            value={companyFilter}
            onChange={(e) => setCompanyFilter(e.target.value)}
            className="rounded-xl border border-gray-200 bg-gray-50 px-2.5 py-1.5 text-xs text-gray-800 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
          >
            <option value="all">Semua Perusahaan</option>
            {companies.map((c) => (
              <option key={c.id} value={String(c.id)}>
                {c.name}
              </option>
            ))}
          </select>

          {/* Project Filter */}
          <select
            value={projectFilter}
            onChange={(e) => setProjectFilter(e.target.value)}
            className="rounded-xl border border-gray-200 bg-gray-50 px-2.5 py-1.5 text-xs text-gray-800 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
          >
            <option value="all">Semua Proyek</option>
            {projects.map((p) => (
              <option key={p.id} value={String(p.id)}>
                {p.name}
              </option>
            ))}
          </select>
        </div>
      </div>

      {/* Invoices List Table */}
      <div className="overflow-hidden rounded-2xl border border-gray-200/80 bg-white shadow-xs dark:border-gray-800 dark:bg-gray-900">
        <div className="overflow-x-auto">
          <table className="w-full text-left text-xs">
            <thead className="border-b border-gray-100 bg-gray-50/70 font-semibold text-gray-600 dark:border-gray-800 dark:bg-gray-800/40 dark:text-gray-300">
              <tr>
                <th className="px-5 py-3.5">Nomor & Klien</th>
                <th className="px-4 py-3.5">Perusahaan & Proyek</th>
                <th className="px-4 py-3.5">Tanggal Terbit / Tempo</th>
                <th className="px-4 py-3.5">Total Tagihan</th>
                <th className="px-4 py-3.5">Status</th>
                <th className="px-5 py-3.5 text-right">Aksi</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100 dark:divide-gray-800 text-gray-700 dark:text-gray-300">
              {invoices.map((inv) => (
                <tr key={inv.id} className="hover:bg-gray-50/50 dark:hover:bg-gray-800/40 transition">
                  <td className="px-5 py-4">
                    <span className="font-mono font-bold text-indigo-600 dark:text-indigo-400">
                      {inv.invoiceNumber}
                    </span>
                    <div className="mt-0.5 font-semibold text-gray-900 dark:text-white">
                      {inv.clientName}
                    </div>
                    {inv.clientEmail && (
                      <span className="text-[11px] text-gray-400">{inv.clientEmail}</span>
                    )}
                  </td>
                  <td className="px-4 py-4 space-y-1">
                    {inv.companyName && (
                      <div className="flex items-center gap-1.5 text-gray-700 dark:text-gray-300">
                        <Building2 className="h-3 w-3 text-gray-400" />
                        <span>{inv.companyName}</span>
                      </div>
                    )}
                    {inv.projectName ? (
                      <div className="flex items-center gap-1.5 text-indigo-600 dark:text-indigo-400 font-medium">
                        <Briefcase className="h-3 w-3" />
                        <span>{inv.projectName}</span>
                      </div>
                    ) : (
                      <span className="text-gray-400 text-[11px]">- Tagihan Umum -</span>
                    )}
                  </td>
                  <td className="px-4 py-4">
                    <div>Terbit: {new Date(inv.issueDate).toLocaleDateString("id-ID")}</div>
                    <div className="text-[11px] text-rose-500 font-medium mt-0.5">
                      Tempo: {new Date(inv.dueDate).toLocaleDateString("id-ID")}
                    </div>
                  </td>
                  <td className="px-4 py-4 font-mono font-bold text-gray-900 dark:text-white text-sm">
                    <div>Rp {Number(inv.totalAmount).toLocaleString("id-ID")}</div>
                    {Number(inv.paidAmount || 0) > 0 && (
                      <div className="text-[11px] font-medium text-emerald-600 dark:text-emerald-400 mt-0.5">
                        Terbayar: Rp {Number(inv.paidAmount).toLocaleString("id-ID")}
                      </div>
                    )}
                    {Number(inv.shortfallAmount || 0) > 0 && (
                      <div className="text-[11px] font-semibold text-amber-600 dark:text-amber-400 mt-0.5">
                        Selisih: Rp {Number(inv.shortfallAmount).toLocaleString("id-ID")}
                      </div>
                    )}
                  </td>
                  <td className="px-4 py-4">
                    <div className="flex flex-col items-start gap-1">
                      {getStatusBadge(inv.status)}
                      {Number(inv.shortfallAmount || 0) > 0 && (
                        <span className="inline-flex items-center gap-1 rounded-full bg-amber-100 px-2 py-0.5 text-[10px] font-bold text-amber-700 dark:bg-amber-950/50 dark:text-amber-300">
                          Ada Selisih
                        </span>
                      )}
                    </div>
                  </td>
                  <td className="px-5 py-4 text-right">
                    <div className="flex items-center justify-end gap-1.5">
                      {inv.isReceivedFromOtherCompany ? (
                        <span className="inline-flex items-center gap-1 rounded-full bg-indigo-50 px-2.5 py-0.5 text-[10px] font-bold text-indigo-700 dark:bg-indigo-950/60 dark:text-indigo-300">
                          Diterima ({inv.companyName || "Perusahaan Lain"})
                        </span>
                      ) : (
                        /* Status Selector */
                        <select
                          value={parseInvoiceStatus(inv.status)}
                          onChange={(e) =>
                            updateStatusMutation.mutate({ id: inv.id, newStatus: Number(e.target.value) })
                          }
                          className="rounded-lg border border-gray-200 bg-white px-2 py-1 text-[11px] font-semibold text-gray-700 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
                        >
                          <option value={0}>Draft</option>
                          <option value={1}>Sent (Terkirim)</option>
                          <option value={2}>Paid (Lunas)</option>
                          <option value={3}>Overdue (Jatuh Tempo)</option>
                          <option value={4}>Cancelled (Dibatalkan)</option>
                        </select>
                      )}

                      {/* PDF Viewer / Print Button */}
                      <Button
                        size="sm"
                        variant="outline"
                        onClick={() => handleOpenInvoicePdf(inv)}
                        title="Tampilkan & Cetak Dokumen PDF"
                        className="text-xs text-indigo-600 hover:bg-indigo-50 dark:text-indigo-400 dark:hover:bg-indigo-950/40"
                      >
                        <FileText className="h-3.5 w-3.5" />
                      </Button>

                      {/* Print / View Modal */}
                      <Button
                        size="sm"
                        variant="outline"
                        onClick={() => setPreviewInvoice(inv)}
                        title={inv.isReceivedFromOtherCompany ? "Lihat Invoice (Mode Baca)" : "Pratinjau Nota"}
                        className="text-xs"
                      >
                        <Eye className="h-3.5 w-3.5" />
                      </Button>

                      {/* Tambah / Kelola Pembayaran (hanya perusahaan pengirim) */}
                      {!inv.isReceivedFromOtherCompany && (
                        <Button
                          size="sm"
                          variant="outline"
                          onClick={() => handleOpenPaymentModal(inv)}
                          title={parseInvoiceStatus(inv.status) === 2 ? "Lihat / Ubah Data Pembayaran" : "Tambah Pembayaran"}
                          className="text-xs text-emerald-600 hover:bg-emerald-50 dark:text-emerald-400 dark:hover:bg-emerald-950/40"
                        >
                          <CreditCard className="h-3.5 w-3.5" />
                        </Button>
                      )}

                      {/* Edit (hanya perusahaan pengirim) */}
                      {!inv.isReceivedFromOtherCompany && (isProjectManager || isAdmin) && (
                        <Button
                          size="sm"
                          variant="outline"
                          onClick={() => handleOpenEditModal(inv)}
                          title="Edit Invoice"
                          className="text-xs"
                        >
                          <Pencil className="h-3.5 w-3.5" />
                        </Button>
                      )}

                      {/* Delete (hanya perusahaan pengirim) */}
                      {!inv.isReceivedFromOtherCompany && (isProjectManager || isAdmin) && (
                        <Button
                          size="sm"
                          variant="outline"
                          onClick={() => {
                            if (confirm(`Yakin ingin menghapus invoice ${inv.invoiceNumber}?`)) {
                              deleteInvoiceMutation.mutate(inv.id);
                            }
                          }}
                          className="text-xs text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-950/30"
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </Button>
                      )}
                    </div>
                  </td>
                </tr>
              ))}

              {invoices.length === 0 && !isLoading && (
                <tr>
                  <td colSpan={6} className="py-16 text-center text-sm text-gray-400">
                    Tidak ada invoice yang sesuai dengan kriteria pencarian.
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* Modal Terbitkan / Edit Invoice */}
      <Dialog open={modalOpen} onOpenChange={setModalOpen}>
        <DialogContent className="max-w-2xl bg-white p-6 shadow-2xl dark:bg-gray-900 max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle className="text-lg font-bold text-gray-900 dark:text-white flex items-center gap-2">
              <Receipt className="h-5 w-5 text-indigo-600" />
              {editingInvoiceId ? "Edit Data Invoice" : "Terbitkan Invoice Baru"}
            </DialogTitle>
          </DialogHeader>

          <form
            onSubmit={(e) => {
              e.preventDefault();
              saveInvoiceMutation.mutate();
            }}
            className="mt-4 space-y-4"
          >
            {/* Row 1: Company & Project */}
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div>
                <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Perusahaan Penerbit *
                </label>
                <select
                  required
                  value={companyId}
                  onChange={(e) => {
                    setCompanyId(e.target.value);
                    setProjectId("");
                  }}
                  className="mt-1 w-full rounded-xl border border-gray-200 bg-transparent p-2.5 text-xs text-gray-900 dark:border-gray-800 dark:bg-gray-900 dark:text-white"
                >
                  <option value="">-- Pilih Perusahaan --</option>
                  {companies.map((c) => (
                    <option key={c.id} value={String(c.id)}>
                      {c.name}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <div className="flex items-center justify-between">
                  <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                    Proyek Terkait (Opsional)
                  </label>
                  <button
                    type="button"
                    onClick={() => {
                      if (!companyId) {
                        toast.error("Pilih perusahaan penerbit invoice terlebih dahulu.");
                        return;
                      }
                      setQuickProjectName(clientName ? `Proyek ${clientName}` : "");
                      setQuickProjectModalOpen(true);
                    }}
                    className="text-[11px] font-bold text-indigo-600 hover:text-indigo-700 dark:text-indigo-400 flex items-center gap-1 cursor-pointer"
                  >
                    <Plus className="h-3 w-3" />
                    + Buat Proyek Baru
                  </button>
                </div>
                <select
                  value={projectId}
                  disabled={!companyId}
                  onChange={(e) => setProjectId(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-gray-200 bg-transparent p-2.5 text-xs text-gray-900 dark:border-gray-800 dark:bg-gray-900 dark:text-white disabled:opacity-50"
                >
                  <option value="">-- Tanpa Asosiasi Proyek --</option>
                  {availableProjectsForModal.map((p) => (
                    <option key={p.id} value={String(p.id)}>
                      {p.name}
                    </option>
                  ))}
                </select>
              </div>
            </div>

            {/* Row 2: Client Picker from `clients` and/or `companies` */}
            <div className="rounded-xl border border-indigo-100 bg-indigo-50/40 p-3.5 space-y-2.5 dark:border-indigo-900/50 dark:bg-indigo-950/20">
              <div className="flex flex-col gap-2 sm:flex-row sm:items-center sm:justify-between">
                <label className="text-xs font-bold text-indigo-950 dark:text-indigo-200 flex items-center gap-1.5">
                  <Building2 className="h-3.5 w-3.5 text-indigo-600 dark:text-indigo-400" />
                  Pilih Klien / Perusahaan yang Ditagihkan
                </label>
                <div className="flex flex-wrap items-center gap-1.5">
                  <Button
                    type="button"
                    size="sm"
                    onClick={() => {
                      resetNewCompanyForm();
                      setNewCompanyModalOpen(true);
                    }}
                    className="gap-1.5 bg-indigo-600 text-white hover:bg-indigo-700 text-[11px] font-bold shadow-xs py-1 px-2.5 h-auto"
                  >
                    <Plus className="h-3.5 w-3.5" />
                    + Tambah Perusahaan Baru
                  </Button>
                  <button
                    type="button"
                    onClick={() => setClientSourceFilter("all")}
                    className={`rounded-lg px-2 py-0.5 text-[10px] font-bold transition ${
                      clientSourceFilter === "all"
                        ? "bg-indigo-600 text-white"
                        : "bg-white text-gray-600 hover:bg-gray-100 dark:bg-gray-800 dark:text-gray-300"
                    }`}
                  >
                    Semua ({clientOptions.length})
                  </button>
                  <button
                    type="button"
                    onClick={() => setClientSourceFilter("company")}
                    className={`rounded-lg px-2 py-0.5 text-[10px] font-bold transition ${
                      clientSourceFilter === "company"
                        ? "bg-indigo-600 text-white"
                        : "bg-white text-gray-600 hover:bg-gray-100 dark:bg-gray-800 dark:text-gray-300"
                    }`}
                  >
                    Perusahaan / Companies ({companyClientList.length})
                  </button>
                  <button
                    type="button"
                    onClick={() => setClientSourceFilter("client")}
                    className={`rounded-lg px-2 py-0.5 text-[10px] font-bold transition ${
                      clientSourceFilter === "client"
                        ? "bg-indigo-600 text-white"
                        : "bg-white text-gray-600 hover:bg-gray-100 dark:bg-gray-800 dark:text-gray-300"
                    }`}
                  >
                    Master Client ({masterClientList.length})
                  </button>
                </div>
              </div>

              <select
                value={selectedClientOptionKey}
                onChange={(e) => handleSelectClientOption(e.target.value)}
                className="w-full rounded-xl border border-indigo-200 bg-white p-2.5 text-xs text-gray-900 focus:border-indigo-500 focus:outline-hidden dark:border-indigo-800 dark:bg-gray-900 dark:text-white"
              >
                <option value="">-- Ketik Klien Manual / Pilih dari Daftar Klien &amp; Perusahaan --</option>
                {(clientSourceFilter === "all" || clientSourceFilter === "company") &&
                  companyClientList.length > 0 && (
                    <optgroup label="Daftar Perusahaan (Tabel companies)">
                      {companyClientList.map((comp: any) => (
                        <option key={comp.key} value={comp.key}>
                          [Company] {comp.name} {comp.code ? `(${comp.code})` : ""} {comp.email ? `- ${comp.email}` : ""}
                        </option>
                      ))}
                    </optgroup>
                  )}
                {(clientSourceFilter === "all" || clientSourceFilter === "client") &&
                  masterClientList.length > 0 && (
                    <optgroup label="Master Data Client (Tabel clients)">
                      {masterClientList.map((c: any) => (
                        <option key={c.key} value={c.key}>
                          [Client] {c.name} {c.code ? `(${c.code})` : ""} {c.email ? `- ${c.email}` : ""}
                        </option>
                      ))}
                    </optgroup>
                  )}
              </select>

              {/* Status Perusahaan Terpilih & Link Anggota Tim */}
              {selectedSourceCompanyClientId && (
                <div className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-indigo-200 bg-white p-2.5 text-xs text-indigo-950 shadow-xs dark:border-indigo-900/60 dark:bg-gray-800 dark:text-indigo-200">
                  <div className="flex items-center gap-2">
                    <span className="flex h-6 w-6 items-center justify-center rounded-lg bg-indigo-100 text-indigo-700 dark:bg-indigo-950 dark:text-indigo-300 font-bold text-[10px]">
                      TK
                    </span>
                    <div>
                      <div className="font-bold text-gray-900 dark:text-white">
                        {clientName}
                      </div>
                      <div className="text-[10px] text-gray-500 dark:text-gray-400">
                        Perusahaan Korporat Terdaftar (ID #{selectedSourceCompanyClientId}) • Anggota tim &amp; proyek dapat dikelola di aplikasi
                      </div>
                    </div>
                  </div>
                  <Link
                    href={`/members`}
                    target="_blank"
                    className="inline-flex items-center gap-1 rounded-lg bg-indigo-50 px-2.5 py-1 text-[11px] font-bold text-indigo-700 hover:bg-indigo-100 dark:bg-indigo-950/60 dark:text-indigo-300"
                  >
                    <Users className="h-3.5 w-3.5" />
                    Kelola Anggota Tim Perusahaan Ini ↗
                  </Link>
                </div>
              )}

              <div className="flex flex-wrap items-center justify-between gap-2 text-[11px] text-indigo-800/80 dark:text-indigo-300/80">
                <span>
                  Perusahaan belum ada pada list? Klik tombol <strong>+ Tambah Perusahaan Baru</strong> untuk mendaftarkan perusahaan.
                </span>
                {!selectedClientId && clientName.trim() && (
                  <label className="inline-flex items-center gap-1.5 font-semibold text-indigo-700 dark:text-indigo-300 cursor-pointer">
                    <input
                      type="checkbox"
                      checked={saveAsNewMasterClient}
                      onChange={(e) => setSaveAsNewMasterClient(e.target.checked)}
                      className="h-3.5 w-3.5 rounded border-indigo-300 text-indigo-600 focus:ring-indigo-500"
                    />
                    <span>Simpan juga ke Master Data Client</span>
                  </label>
                )}
              </div>
            </div>

            {/* Row 2b: Client Info Details */}
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
              <div>
                <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Nama Klien / Perusahaan Klien *
                </label>
                <Input
                  required
                  placeholder="cth. PT Sinar Mandiri"
                  value={clientName}
                  onChange={(e) => setClientName(e.target.value)}
                  className="mt-1 text-xs"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Email Klien
                </label>
                <Input
                  type="email"
                  placeholder="finance@sinarmandiri.com"
                  value={clientEmail}
                  onChange={(e) => setClientEmail(e.target.value)}
                  className="mt-1 text-xs"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Nomor Invoice (Otomatis jika kosong)
                </label>
                <Input
                  placeholder="cth. INV-2026-0012"
                  value={invoiceNumber}
                  onChange={(e) => setInvoiceNumber(e.target.value)}
                  className="mt-1 text-xs font-mono"
                />
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Alamat Penagihan Klien (Opsional)
              </label>
              <Input
                placeholder="cth. Wisma Tugu I, Jl. H.R. Rasuna Said Kav. C8-9, Jakarta Selatan"
                value={clientAddress}
                onChange={(e) => setClientAddress(e.target.value)}
                className="mt-1 text-xs"
              />
            </div>

            {/* Row 3: Dates */}
            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div>
                <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Tanggal Terbit
                </label>
                <Input
                  type="date"
                  value={issueDate}
                  onChange={(e) => setIssueDate(e.target.value)}
                  className="mt-1 text-xs"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Tanggal Batas Pembayaran (Due Date)
                </label>
                <Input
                  type="date"
                  value={dueDate}
                  onChange={(e) => setDueDate(e.target.value)}
                  className="mt-1 text-xs"
                />
              </div>
            </div>

            {/* Dynamic Items Section */}
            <div className="space-y-2 border-t border-gray-100 pt-3 dark:border-gray-800">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <h4 className="text-xs font-bold uppercase tracking-wider text-gray-500">
                  Rincian Item Jasa / Produk Tagihan
                </h4>
                <div className="flex items-center gap-2">
                  {catalogItemOptions.length > 0 && (
                    <select
                      onChange={(e) => {
                        const selectedId = Number(e.target.value);
                        if (!selectedId) return;
                        const found = catalogItemOptions.find((x) => x.id === selectedId);
                        if (found) {
                          setItems((prev) => [
                            ...prev,
                            {
                              description: `[${found.code}] ${found.name}${found.description ? ` - ${found.description}` : ""}`,
                              quantity: 1,
                              unitPrice: found.unitPrice || 0,
                            },
                          ]);
                          toast.success(`Item "${found.name}" ditambahkan`);
                        }
                        e.target.value = "";
                      }}
                      defaultValue=""
                      className="rounded-xl border border-indigo-200 bg-indigo-50/70 px-2.5 py-1 text-xs font-semibold text-indigo-700 dark:border-indigo-800 dark:bg-indigo-950/40 dark:text-indigo-300 transition"
                    >
                      <option value="" disabled>
                        + Tambah dari Katalog Item...
                      </option>
                      {catalogItemOptions.map((opt) => (
                        <option key={opt.id} value={opt.id}>
                          [{opt.code}] {opt.name} ({opt.unit}) - Rp {Number(opt.unitPrice).toLocaleString("id-ID")}
                        </option>
                      ))}
                    </select>
                  )}
                  <Button
                    type="button"
                    size="sm"
                    variant="outline"
                    onClick={addItemRow}
                    className="gap-1 text-xs text-indigo-600"
                  >
                    <Plus className="h-3 w-3" /> Tambah Baris
                  </Button>
                </div>
              </div>

              <div className="space-y-2">
                {items.map((it, idx) => (
                  <div
                    key={idx}
                    className="rounded-xl border border-gray-100 bg-gray-50/40 p-2.5 dark:border-gray-800/80 dark:bg-gray-800/30 space-y-1.5"
                  >
                    {catalogItemOptions.length > 0 && (
                      <div className="flex items-center justify-between text-[11px] text-gray-500 dark:text-gray-400">
                        <span className="flex items-center gap-1 font-medium">
                          <Package className="h-3 w-3 text-indigo-500" /> Baris #{idx + 1}
                        </span>
                        <select
                          onChange={(e) => {
                            const selectedId = Number(e.target.value);
                            if (!selectedId) return;
                            const found = catalogItemOptions.find((x) => x.id === selectedId);
                            if (found) {
                              updateItemRow(
                                idx,
                                "description",
                                `[${found.code}] ${found.name}${found.description ? ` - ${found.description}` : ""}`
                              );
                              updateItemRow(idx, "unitPrice", found.unitPrice || 0);
                            }
                            e.target.value = "";
                          }}
                          defaultValue=""
                          className="rounded-md border border-gray-200 bg-white px-2 py-0.5 text-[10px] text-gray-600 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300"
                        >
                          <option value="" disabled>
                            -- Pilih dari Katalog Item ({catalogItemOptions.length} item) --
                          </option>
                          {catalogItemOptions.map((opt) => (
                            <option key={opt.id} value={opt.id}>
                              [{opt.code}] {opt.name} ({opt.unit}) - Rp {Number(opt.unitPrice).toLocaleString("id-ID")}
                            </option>
                          ))}
                        </select>
                      </div>
                    )}
                    <div className="flex items-center gap-2">
                      <Input
                        placeholder="Deskripsi item jasa..."
                        value={it.description}
                        onChange={(e) => updateItemRow(idx, "description", e.target.value)}
                        className="flex-3 text-xs"
                        required
                      />
                      <Input
                        type="number"
                        min="1"
                        placeholder="Qty"
                        value={it.quantity}
                        onChange={(e) => updateItemRow(idx, "quantity", e.target.value)}
                        className="w-20 text-xs"
                        required
                      />
                      <Input
                        type="number"
                        placeholder="Harga Satuan (Rp)"
                        value={it.unitPrice}
                        onChange={(e) => updateItemRow(idx, "unitPrice", e.target.value)}
                        className="flex-2 text-xs font-mono"
                        required
                      />
                      <div className="w-28 text-right font-mono font-bold text-xs text-gray-900 dark:text-white">
                        Rp {((Number(it.quantity) || 0) * (Number(it.unitPrice) || 0)).toLocaleString("id-ID")}
                      </div>
                      {items.length > 1 && (
                        <button
                          type="button"
                          onClick={() => removeItemRow(idx)}
                          className="text-rose-500 hover:text-rose-700 p-1"
                          title="Hapus baris"
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </button>
                      )}
                    </div>
                  </div>
                ))}
              </div>
            </div>

            {/* Calculation Summary Footer */}
            <div className="rounded-xl bg-gray-50 p-4 dark:bg-gray-800/60 space-y-2">
              <div className="flex justify-between text-xs text-gray-600 dark:text-gray-400">
                <span>Subtotal Rincian Item:</span>
                <span className="font-mono font-bold text-gray-900 dark:text-white">
                  Rp {calculatedSubTotal.toLocaleString("id-ID")}
                </span>
              </div>
              <div className="flex items-center justify-between text-xs text-gray-600 dark:text-gray-400">
                <span className="flex items-center gap-2">
                  PPN / Pajak (%):
                  <input
                    type="number"
                    value={taxRatePercent}
                    onChange={(e) => setTaxRatePercent(Number(e.target.value))}
                    className="w-16 rounded border border-gray-200 px-2 py-0.5 text-xs font-mono dark:bg-gray-900 dark:border-gray-700"
                  />
                </span>
                <span className="font-mono font-bold text-gray-900 dark:text-white">
                  + Rp {calculatedTaxAmount.toLocaleString("id-ID")}
                </span>
              </div>
              <div className="flex items-center justify-between text-xs text-gray-600 dark:text-gray-400">
                <span className="flex items-center gap-2">
                  Potongan Diskon (Rp):
                  <input
                    type="number"
                    value={discountAmount}
                    onChange={(e) => setDiscountAmount(Number(e.target.value))}
                    className="w-28 rounded border border-gray-200 px-2 py-0.5 text-xs font-mono dark:bg-gray-900 dark:border-gray-700"
                  />
                </span>
                <span className="font-mono font-bold text-rose-500">
                  - Rp {Number(discountAmount || 0).toLocaleString("id-ID")}
                </span>
              </div>
              <div className="border-t border-gray-200 pt-2 flex justify-between text-sm font-bold text-gray-900 dark:text-white dark:border-gray-700">
                <span>Total Akhir Tagihan:</span>
                <span className="font-mono text-indigo-600 dark:text-indigo-400 text-base">
                  Rp {calculatedTotalAmount.toLocaleString("id-ID")}
                </span>
              </div>
            </div>

            <div>
              <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Catatan & Ketentuan Pembayaran
              </label>
              <textarea
                rows={2}
                value={notes}
                onChange={(e) => setNotes(e.target.value)}
                placeholder="cth. Rekening BCA 8830192837 a.n PT Wahana Digital"
                className="mt-1 w-full rounded-xl border border-gray-200 bg-transparent p-2 text-xs text-gray-900 dark:border-gray-800 dark:text-white"
              />
            </div>

            <div className="mt-4 flex justify-end gap-2 border-t border-gray-100 pt-3 dark:border-gray-800">
              <Button type="button" variant="outline" onClick={() => setModalOpen(false)}>
                Batal
              </Button>
              <Button
                type="submit"
                disabled={saveInvoiceMutation.isPending || !clientName.trim()}
                className="bg-indigo-600 text-white hover:bg-indigo-700"
              >
                {editingInvoiceId ? "Simpan Perubahan" : "Terbitkan Invoice"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>

      {/* Modal Pratinjau Cetak Invoice Resmi */}
      <Dialog open={!!previewInvoice} onOpenChange={(open) => !open && setPreviewInvoice(null)}>
        <DialogContent className="max-w-2xl bg-white p-8 shadow-2xl dark:bg-gray-900 print:shadow-none print:p-0">
          <div className="flex items-start justify-between border-b border-gray-200 pb-6 dark:border-gray-800">
            <div>
              <div className="flex items-center gap-2">
                <div className="h-8 w-8 rounded-lg bg-indigo-600 flex items-center justify-center text-white font-extrabold text-base">
                  TK
                </div>
                <h2 className="text-xl font-black text-gray-900 dark:text-white">
                  {previewInvoice?.companyName || "TrackerKerja Korporat"}
                </h2>
              </div>
              <p className="mt-1 text-xs text-gray-500">Official Billing Statement & Commercial Invoice</p>
            </div>

            <div className="text-right">
              <span className="font-mono text-sm font-black text-indigo-600 dark:text-indigo-400">
                {previewInvoice?.invoiceNumber}
              </span>
              <div className="mt-1.5">{previewInvoice && getStatusBadge(previewInvoice.status)}</div>
            </div>
          </div>

          {/* Invoice Meta */}
          <div className="mt-6 grid grid-cols-2 gap-4 text-xs">
            <div>
              <p className="font-bold uppercase tracking-wider text-gray-400 text-[10px]">Ditagihkan Kepada:</p>
              <h4 className="mt-1 font-bold text-sm text-gray-900 dark:text-white">
                {previewInvoice?.clientName}
              </h4>
              {previewInvoice?.clientEmail && (
                <p className="text-gray-500">{previewInvoice.clientEmail}</p>
              )}
              {previewInvoice?.clientAddress && (
                <p className="text-gray-500 mt-1 whitespace-pre-line">{previewInvoice.clientAddress}</p>
              )}
            </div>

            <div className="text-right space-y-1">
              <div>
                <span className="text-gray-400">Tanggal Terbit: </span>
                <span className="font-semibold text-gray-800 dark:text-gray-200">
                  {previewInvoice && new Date(previewInvoice.issueDate).toLocaleDateString("id-ID")}
                </span>
              </div>
              <div>
                <span className="text-gray-400">Jatuh Tempo: </span>
                <span className="font-semibold text-rose-600">
                  {previewInvoice && new Date(previewInvoice.dueDate).toLocaleDateString("id-ID")}
                </span>
              </div>
              {previewInvoice?.projectName && (
                <div>
                  <span className="text-gray-400">Proyek: </span>
                  <span className="font-semibold text-indigo-600">{previewInvoice.projectName}</span>
                </div>
              )}
            </div>
          </div>

          {/* Items Table */}
          <div className="mt-6 overflow-hidden rounded-xl border border-gray-200 dark:border-gray-800">
            <table className="w-full text-left text-xs">
              <thead className="bg-gray-50 font-semibold text-gray-600 dark:bg-gray-800 dark:text-gray-300">
                <tr>
                  <th className="px-4 py-2.5">Deskripsi Deliverable</th>
                  <th className="px-3 py-2.5 text-center">Qty</th>
                  <th className="px-3 py-2.5 text-right">Harga Satuan</th>
                  <th className="px-4 py-2.5 text-right">Jumlah</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100 dark:divide-gray-800">
                {previewInvoice?.items?.map((it: any) => (
                  <tr key={it.id}>
                    <td className="px-4 py-3 font-medium text-gray-900 dark:text-white">
                      {it.description}
                    </td>
                    <td className="px-3 py-3 text-center">{it.quantity}</td>
                    <td className="px-3 py-3 text-right font-mono">
                      Rp {Number(it.unitPrice).toLocaleString("id-ID")}
                    </td>
                    <td className="px-4 py-3 text-right font-mono font-bold">
                      Rp {Number(it.amount).toLocaleString("id-ID")}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {/* Summary Total */}
          <div className="mt-4 flex justify-end text-xs">
            <div className="w-64 space-y-1.5">
              <div className="flex justify-between text-gray-500">
                <span>Subtotal:</span>
                <span className="font-mono font-bold text-gray-900 dark:text-white">
                  Rp {Number(previewInvoice?.subTotal || 0).toLocaleString("id-ID")}
                </span>
              </div>
              <div className="flex justify-between text-gray-500">
                <span>PPN ({previewInvoice?.taxRatePercent}%):</span>
                <span className="font-mono font-bold text-gray-900 dark:text-white">
                  Rp {Number(previewInvoice?.taxAmount || 0).toLocaleString("id-ID")}
                </span>
              </div>
              {Number(previewInvoice?.discountAmount) > 0 && (
                <div className="flex justify-between text-rose-500">
                  <span>Diskon:</span>
                  <span className="font-mono font-bold">
                    - Rp {Number(previewInvoice.discountAmount).toLocaleString("id-ID")}
                  </span>
                </div>
              )}
              <div className="border-t border-gray-200 pt-2 flex justify-between font-bold text-sm text-gray-900 dark:text-white dark:border-gray-700">
                <span>Total Tagihan:</span>
                <span className="font-mono text-indigo-600 dark:text-indigo-400 text-base">
                  Rp {Number(previewInvoice?.totalAmount || 0).toLocaleString("id-ID")}
                </span>
              </div>
            </div>
          </div>

          {previewInvoice?.notes && (
            <div className="mt-6 rounded-xl bg-gray-50 p-3 text-xs text-gray-600 dark:bg-gray-800/60 dark:text-gray-300">
              <p className="font-bold text-[10px] uppercase text-gray-400">Catatan Tambahan:</p>
              <p className="mt-0.5">{previewInvoice.notes}</p>
            </div>
          )}

          {/* Rincian Pembayaran Terverifikasi (Lunas / Is Paid) */}
          {(parseInvoiceStatus(previewInvoice?.status) === 2 || previewInvoice?.paidAt || previewInvoice?.paymentMethod) && (
            <div className="mt-6 rounded-2xl border border-emerald-200 bg-emerald-50/80 p-4 dark:border-emerald-800/60 dark:bg-emerald-950/30">
              <div className="flex items-center justify-between border-b border-emerald-200 pb-3 dark:border-emerald-800/60">
                <div className="flex items-center gap-2">
                  <div className="flex h-7 w-7 items-center justify-center rounded-lg bg-emerald-600 text-white">
                    <CheckCircle2 className="h-4 w-4" />
                  </div>
                  <div>
                    <h4 className="font-bold text-emerald-900 dark:text-emerald-200 text-xs">
                      Status Pembayaran: SUDAH TERBAYAR (IS PAID)
                    </h4>
                    <p className="text-[11px] text-emerald-700 dark:text-emerald-400">
                      Pembayaran telah berhasil diverifikasi dan tercatat ke sistem
                    </p>
                  </div>
                </div>
                <Button
                  size="sm"
                  variant="outline"
                  type="button"
                  onClick={() => handleOpenPaymentModal(previewInvoice)}
                  className="h-7 text-xs border-emerald-300 text-emerald-800 hover:bg-emerald-100 dark:border-emerald-700 dark:text-emerald-300 dark:hover:bg-emerald-900/40"
                >
                  <Pencil className="h-3 w-3 mr-1" />
                  Edit Data Bayar
                </Button>
              </div>

              <div className="mt-3 grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
                <div>
                  <span className="text-gray-500 dark:text-gray-400 text-[11px] block">Tanggal Pembayaran:</span>
                  <span className="font-semibold text-gray-900 dark:text-white">
                    {previewInvoice.paidAt
                      ? new Date(previewInvoice.paidAt).toLocaleDateString("id-ID", {
                          day: "numeric",
                          month: "long",
                          year: "numeric",
                        })
                      : "-"}
                  </span>
                </div>
                <div>
                  <span className="text-gray-500 dark:text-gray-400 text-[11px] block">Metode Pembayaran:</span>
                  <span className="inline-flex items-center rounded-md bg-emerald-100 px-2 py-0.5 text-xs font-bold text-emerald-800 dark:bg-emerald-900/50 dark:text-emerald-300">
                    {previewInvoice.paymentMethod || "CASH"}
                  </span>
                </div>
                {previewInvoice.paymentNotes && (
                  <div className="sm:col-span-2">
                    <span className="text-gray-500 dark:text-gray-400 text-[11px] block">Catatan Pembayaran:</span>
                    <p className="mt-0.5 text-gray-800 dark:text-gray-200 italic">{previewInvoice.paymentNotes}</p>
                  </div>
                )}
                {previewInvoice.paymentProofUrl && (
                  <div className="sm:col-span-2 pt-1">
                    <span className="text-gray-500 dark:text-gray-400 text-[11px] block mb-1">Bukti Pembayaran:</span>
                    <div className="flex items-center gap-3">
                      <button
                        type="button"
                        onClick={() => setFullProofModalUrl(previewInvoice.paymentProofUrl)}
                        className="group relative h-16 w-16 overflow-hidden rounded-xl border border-emerald-300 bg-white shadow-sm hover:opacity-90 dark:border-emerald-700"
                      >
                        <img
                          src={previewInvoice.paymentProofUrl}
                          alt="Bukti Bayar"
                          className="h-full w-full object-cover transition duration-200 group-hover:scale-105"
                        />
                      </button>
                      <div className="text-xs">
                        <button
                          type="button"
                          onClick={() => setFullProofModalUrl(previewInvoice.paymentProofUrl)}
                          className="font-medium text-emerald-700 hover:underline dark:text-emerald-400 flex items-center gap-1"
                        >
                          <Eye className="h-3.5 w-3.5" />
                          Lihat Foto Bukti Pembayaran
                        </button>
                        <a
                          href={previewInvoice.paymentProofUrl}
                          target="_blank"
                          rel="noreferrer"
                          className="text-gray-400 hover:text-gray-600 dark:hover:text-gray-200 text-[11px] block mt-0.5"
                        >
                          Buka di tab baru ↗
                        </a>
                      </div>
                    </div>
                  </div>
                )}
              </div>
            </div>
          )}

          {/* Modal Actions */}
          <div className="mt-8 flex flex-wrap items-center justify-between gap-3 border-t border-gray-100 pt-4 dark:border-gray-800 print:hidden">
            {previewInvoice?.isReceivedFromOtherCompany ? (
              <div className="inline-flex items-center gap-2 rounded-lg bg-indigo-50 px-3 py-1.5 text-xs font-semibold text-indigo-700 dark:bg-indigo-950/50 dark:text-indigo-300">
                <Building2 className="h-3.5 w-3.5" />
                Invoice diterima dari {previewInvoice?.companyName || "Perusahaan Lain"} (Mode Baca)
              </div>
            ) : (
              <div className="flex items-center gap-2">
                <span className="text-xs font-semibold text-gray-500">Ubah Status:</span>
                <select
                  value={parseInvoiceStatus(previewInvoice?.status)}
                  onChange={(e) => {
                    const newSt = Number(e.target.value);
                    updateStatusMutation.mutate({ id: previewInvoice.id, newStatus: newSt });
                    setPreviewInvoice((prev: any) => (prev ? { ...prev, status: newSt } : prev));
                  }}
                  className="rounded-lg border border-gray-200 bg-white px-2 py-1 text-xs font-semibold text-gray-700 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
                >
                  <option value={0}>Draft</option>
                  <option value={1}>Sent (Terkirim)</option>
                  <option value={2}>Paid (Lunas)</option>
                  <option value={3}>Overdue (Jatuh Tempo)</option>
                  <option value={4}>Cancelled (Dibatalkan)</option>
                </select>
              </div>
            )}

            <div className="flex flex-wrap items-center gap-2">
              {/* Tombol Tangani Pembayaran (hanya perusahaan pengirim) */}
              {!previewInvoice?.isReceivedFromOtherCompany && (
                <Button
                  type="button"
                  onClick={() => handleOpenPaymentModal(previewInvoice)}
                  className="gap-2 bg-emerald-600 text-white hover:bg-emerald-700 font-bold shadow-md shadow-emerald-500/20"
                >
                  <CreditCard className="h-4 w-4" />
                  {parseInvoiceStatus(previewInvoice?.status) === 2 ? "Ubah Pembayaran" : "Tambah Pembayaran"}
                </Button>
              )}

              <Button variant="outline" onClick={() => setPreviewInvoice(null)}>
                Tutup
              </Button>
              <Button
                type="button"
                onClick={() => handleOpenInvoicePdf(previewInvoice)}
                className="gap-2 bg-indigo-600 text-white hover:bg-indigo-700 font-semibold"
              >
                <FileText className="h-4 w-4" />
                Buka / Simpan Dokumen PDF
              </Button>
              <Button
                type="button"
                variant="outline"
                onClick={() => window.print()}
                className="gap-2"
              >
                <Printer className="h-4 w-4" />
                Cetak Langsung
              </Button>
            </div>
          </div>
        </DialogContent>
      </Dialog>

      {/* Modal Tambah Perusahaan Baru & Anggota Tim */}
      <Dialog open={newCompanyModalOpen} onOpenChange={setNewCompanyModalOpen}>
        <DialogContent className="max-w-xl bg-white p-6 shadow-2xl dark:bg-gray-900 max-h-[90vh] overflow-y-auto">
          <DialogHeader>
            <DialogTitle className="text-lg font-bold text-gray-900 dark:text-white flex items-center gap-2">
              <Building2 className="h-5 w-5 text-indigo-600" />
              Daftarkan Perusahaan Baru untuk Ditagihkan
            </DialogTitle>
          </DialogHeader>

          <p className="text-xs text-gray-500 dark:text-gray-400 mt-1">
            Perusahaan yang didaftarkan akan tersimpan sebagai perusahaan korporat resmi di dalam sistem, dapat diasosiasikan dengan anggota tim, proyek, dan penagihan invoice.
          </p>

          <form
            onSubmit={(e) => {
              e.preventDefault();
              createCompanyMutation.mutate();
            }}
            className="mt-4 space-y-4"
          >
            {/* Bagian 1: Data Identitas Perusahaan */}
            <div className="space-y-3 rounded-xl border border-gray-100 bg-gray-50/70 p-3.5 dark:border-gray-800 dark:bg-gray-800/40">
              <h4 className="text-xs font-bold uppercase tracking-wider text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                <Building2 className="h-3.5 w-3.5 text-indigo-500" />
                Informasi Utama Perusahaan
              </h4>

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-3">
                <div className="sm:col-span-2">
                  <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                    Nama Perusahaan *
                  </label>
                  <Input
                    required
                    placeholder="cth. PT Sinar Mahakarya Indonesia"
                    value={newCompName}
                    onChange={(e) => setNewCompName(e.target.value)}
                    className="mt-1 text-xs"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                    Kode Singkatan
                  </label>
                  <Input
                    placeholder="cth. SMI"
                    value={newCompCode}
                    onChange={(e) => setNewCompCode(e.target.value)}
                    className="mt-1 text-xs font-mono uppercase"
                  />
                </div>
              </div>

              <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                <div>
                  <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                    Email Kontak / Finance
                  </label>
                  <Input
                    type="email"
                    placeholder="finance@sinarmahakarya.co.id"
                    value={newCompEmail}
                    onChange={(e) => setNewCompEmail(e.target.value)}
                    className="mt-1 text-xs"
                  />
                </div>
                <div>
                  <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                    Bidang Usaha / Kategori
                  </label>
                  <Input
                    placeholder="cth. Vendor IT &amp; Konstruksi"
                    value={newCompDescription}
                    onChange={(e) => setNewCompDescription(e.target.value)}
                    className="mt-1 text-xs"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Alamat Kantor &amp; Penagihan
                </label>
                <textarea
                  rows={2}
                  placeholder="cth. Wisma GKBI Lt. 12, Jl. Jend. Sudirman No. 28, Jakarta Pusat"
                  value={newCompAddress}
                  onChange={(e) => setNewCompAddress(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-gray-200 bg-white p-2 text-xs text-gray-900 dark:border-gray-700 dark:bg-gray-900 dark:text-white"
                />
              </div>
            </div>

            {/* Bagian 2: Anggota Tim / PIC Perusahaan (Opsional) */}
            <div className="space-y-3 rounded-xl border border-indigo-100 bg-indigo-50/40 p-3.5 dark:border-indigo-950/60 dark:bg-indigo-950/20">
              <div className="flex items-center justify-between">
                <label className="text-xs font-bold text-indigo-950 dark:text-indigo-200 flex items-center gap-1.5 cursor-pointer">
                  <input
                    type="checkbox"
                    checked={withInitialMember}
                    onChange={(e) => setWithInitialMember(e.target.checked)}
                    className="h-3.5 w-3.5 rounded border-indigo-300 text-indigo-600 focus:ring-indigo-500"
                  />
                  <span>Tambahkan Anggota Tim / PIC untuk Perusahaan Ini Sekaligus</span>
                </label>
                <span className="text-[10px] font-semibold text-indigo-600 dark:text-indigo-400">
                  (Opsional)
                </span>
              </div>

              {withInitialMember && (
                <div className="space-y-2.5 pt-2 border-t border-indigo-100 dark:border-indigo-900/60">
                  <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                    <div>
                      <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                        Nama Lengkap Anggota Tim / PIC *
                      </label>
                      <Input
                        required={withInitialMember}
                        placeholder="cth. Budi Setiawan"
                        value={initialMemberName}
                        onChange={(e) => setInitialMemberName(e.target.value)}
                        className="mt-1 text-xs"
                      />
                    </div>
                    <div>
                      <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                        Email Anggota Tim / PIC *
                      </label>
                      <Input
                        required={withInitialMember}
                        type="email"
                        placeholder="budi.setiawan@sinarmahakarya.co.id"
                        value={initialMemberEmail}
                        onChange={(e) => setInitialMemberEmail(e.target.value)}
                        className="mt-1 text-xs"
                      />
                    </div>
                  </div>

                  <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                    <div>
                      <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                        Jabatan / Posisi
                      </label>
                      <Input
                        placeholder="cth. Finance Manager &amp; PIC Penagihan"
                        value={initialMemberJobTitle}
                        onChange={(e) => setInitialMemberJobTitle(e.target.value)}
                        className="mt-1 text-xs"
                      />
                    </div>
                    <div>
                      <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                        Kata Sandi Awal Akun
                      </label>
                      <Input
                        type="text"
                        placeholder="Tracker2026!"
                        value={initialMemberPassword}
                        onChange={(e) => setInitialMemberPassword(e.target.value)}
                        className="mt-1 text-xs font-mono"
                      />
                    </div>
                  </div>
                </div>
              )}

              <p className="text-[11px] text-gray-500 dark:text-gray-400">
                💡 Anggota tim lain juga dapat ditambahkan atau dikelola kapan saja melalui menu <strong>Anggota Tim</strong> di sidebar aplikasi.
              </p>
            </div>

            {/* Bagian 3: Asosiasi Proyek Kerja Sama & Penagihan */}
            <div className="space-y-3 rounded-xl border border-blue-100 bg-blue-50/40 p-3.5 dark:border-blue-950/60 dark:bg-blue-950/20">
              <div className="flex items-center justify-between">
                <h4 className="text-xs font-bold uppercase tracking-wider text-blue-950 dark:text-blue-200 flex items-center gap-1.5">
                  <FolderKanban className="h-3.5 w-3.5 text-blue-600 dark:text-blue-400" />
                  Asosiasi Proyek untuk Kolaborasi &amp; Tagihan
                </h4>
                <span className="text-[10px] font-semibold text-blue-600 dark:text-blue-400">
                  (Otomatis Terhubung)
                </span>
              </div>

              <p className="text-[11px] text-blue-900/80 dark:text-blue-300">
                Perusahaan baru yang didaftarkan akan dimasukkan ke dalam suatu proyek. User pembuat invoice dan anggota tim PIC perusahaan baru akan ditempatkan bersama dalam 1 proyek (lintas perusahaan).
              </p>

              <div className="grid grid-cols-1 sm:grid-cols-3 gap-2">
                <label className={`flex items-center gap-2 rounded-lg border p-2.5 cursor-pointer text-xs font-medium transition ${newCompProjectMode === "new" ? "border-indigo-600 bg-indigo-50 text-indigo-900 dark:border-indigo-500 dark:bg-indigo-950/40 dark:text-white" : "border-gray-200 bg-white text-gray-700 dark:border-gray-800 dark:bg-gray-900 dark:text-gray-300"}`}>
                  <input
                    type="radio"
                    name="newCompProjectMode"
                    value="new"
                    checked={newCompProjectMode === "new"}
                    onChange={() => setNewCompProjectMode("new")}
                    className="text-indigo-600"
                  />
                  <span>Buat Proyek Baru Langsung</span>
                </label>

                <label className={`flex items-center gap-2 rounded-lg border p-2.5 cursor-pointer text-xs font-medium transition ${newCompProjectMode === "existing" ? "border-indigo-600 bg-indigo-50 text-indigo-900 dark:border-indigo-500 dark:bg-indigo-950/40 dark:text-white" : "border-gray-200 bg-white text-gray-700 dark:border-gray-800 dark:bg-gray-900 dark:text-gray-300"}`}>
                  <input
                    type="radio"
                    name="newCompProjectMode"
                    value="existing"
                    checked={newCompProjectMode === "existing"}
                    onChange={() => setNewCompProjectMode("existing")}
                    className="text-indigo-600"
                  />
                  <span>Pilih Proyek yang Ada</span>
                </label>

                <label className={`flex items-center gap-2 rounded-lg border p-2.5 cursor-pointer text-xs font-medium transition ${newCompProjectMode === "none" ? "border-indigo-600 bg-indigo-50 text-indigo-900 dark:border-indigo-500 dark:bg-indigo-950/40 dark:text-white" : "border-gray-200 bg-white text-gray-700 dark:border-gray-800 dark:bg-gray-900 dark:text-gray-300"}`}>
                  <input
                    type="radio"
                    name="newCompProjectMode"
                    value="none"
                    checked={newCompProjectMode === "none"}
                    onChange={() => setNewCompProjectMode("none")}
                    className="text-indigo-600"
                  />
                  <span>Tanpa Proyek</span>
                </label>
              </div>

              {newCompProjectMode === "new" && (
                <div className="space-y-2.5 pt-2 border-t border-blue-100 dark:border-blue-900/60">
                  <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                    <div>
                      <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                        Nama Proyek Baru *
                      </label>
                      <Input
                        placeholder={newCompName ? `Proyek ${newCompName}` : "cth. Implementasi Sistem & Penagihan"}
                        value={newCompProjectName}
                        onChange={(e) => setNewCompProjectName(e.target.value)}
                        className="mt-1 text-xs"
                      />
                    </div>
                    <div>
                      <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                        Target Selesai / Deadline Proyek
                      </label>
                      <Input
                        type="date"
                        value={newCompProjectDeadline}
                        onChange={(e) => setNewCompProjectDeadline(e.target.value)}
                        className="mt-1 text-xs"
                      />
                    </div>
                  </div>

                  <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
                    <div>
                      <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                        Estimasi Pagu Anggaran (Budget)
                      </label>
                      <Input
                        type="number"
                        placeholder="cth. 50000000"
                        value={newCompProjectBudget}
                        onChange={(e) => setNewCompProjectBudget(e.target.value)}
                        className="mt-1 text-xs"
                      />
                    </div>
                    <div>
                      <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                        Deskripsi Ruang Lingkup Proyek
                      </label>
                      <Input
                        placeholder="cth. Ruang lingkup kerja sama penagihan dan operasional"
                        value={newCompProjectDescription}
                        onChange={(e) => setNewCompProjectDescription(e.target.value)}
                        className="mt-1 text-xs"
                      />
                    </div>
                  </div>
                </div>
              )}

              {newCompProjectMode === "existing" && (
                <div className="pt-2 border-t border-blue-100 dark:border-blue-900/60">
                  <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                    Pilih Proyek dari Daftar yang Sudah Ada *
                  </label>
                  <select
                    value={newCompExistingProjectId}
                    onChange={(e) => setNewCompExistingProjectId(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-gray-200 bg-white p-2 text-xs text-gray-900 dark:border-gray-700 dark:bg-gray-900 dark:text-white"
                  >
                    <option value="">-- Pilih Proyek --</option>
                    {availableProjectsForModal.map((p) => (
                      <option key={p.id} value={String(p.id)}>
                        {p.name}
                      </option>
                    ))}
                  </select>
                </div>
              )}
            </div>

            <div className="flex items-center justify-end gap-2 border-t border-gray-100 pt-3 dark:border-gray-800">
              <Button
                type="button"
                variant="outline"
                onClick={() => {
                  setNewCompanyModalOpen(false);
                  resetNewCompanyForm();
                }}
              >
                Batal
              </Button>
              <Button
                type="submit"
                disabled={createCompanyMutation.isPending || !newCompName.trim()}
                className="bg-indigo-600 text-white hover:bg-indigo-700 font-semibold"
              >
                {createCompanyMutation.isPending
                  ? "Menyimpan Perusahaan..."
                  : "Daftarkan Perusahaan & Pilih"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>

      {/* Modal Tambah Pembayaran Invoice */}
      <Dialog open={paymentModalOpen} onOpenChange={setPaymentModalOpen}>
        <DialogContent className="max-w-lg bg-white p-6 shadow-2xl dark:bg-gray-900 rounded-2xl">
          <DialogHeader className="border-b border-gray-100 pb-4 dark:border-gray-800">
            <div className="flex items-center gap-3">
              <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-emerald-100 text-emerald-600 dark:bg-emerald-950/60 dark:text-emerald-400">
                <CreditCard className="h-5 w-5" />
              </div>
              <div>
                <DialogTitle className="text-base font-bold text-gray-900 dark:text-white">
                  Tambah Pembayaran Invoice
                </DialogTitle>
                <p className="text-xs text-gray-500">
                  Faktur:{" "}
                  <span className="font-mono font-bold text-indigo-600 dark:text-indigo-400">
                    {paymentTargetInvoice?.invoiceNumber}
                  </span>{" "}
                  — Total:{" "}
                  <span className="font-bold text-gray-900 dark:text-white font-mono">
                    Rp {Number(paymentTargetInvoice?.totalAmount || 0).toLocaleString("id-ID")}
                  </span>
                </p>
              </div>
            </div>
          </DialogHeader>

          <form onSubmit={handleSubmitPayment} className="mt-4 space-y-4">
            {/* 1. Tanggal Pembayaran */}
            <div>
              <label className="block text-xs font-bold text-gray-700 dark:text-gray-300 mb-1">
                1. Tanggal Pembayaran <span className="text-rose-500">*</span>
              </label>
              <Input
                type="date"
                value={paymentDate}
                onChange={(e) => setPaymentDate(e.target.value)}
                required
                className="w-full text-xs"
              />
              <p className="text-[11px] text-gray-400 mt-1">Tanggal saat dana pembayaran diterima atau transaksi dibukukan.</p>
            </div>

            {/* 2. Nominal Pembayaran */}
            <div>
              <label className="block text-xs font-bold text-gray-700 dark:text-gray-300 mb-1">
                2. Nominal Pembayaran (Rp) <span className="text-rose-500">*</span>
              </label>
              <Input
                type="number"
                step="0.01"
                min="0.01"
                value={paymentAmount}
                onChange={(e) => setPaymentAmount(e.target.value)}
                required
                placeholder="Masukkan nominal pembayaran..."
                className="w-full text-xs font-mono font-bold"
              />
              {(() => {
                const totalTagihan = Number(paymentTargetInvoice?.totalAmount || 0);
                const alreadyPaid = Number(paymentTargetInvoice?.paidAmount || 0);
                const sisaTagihan = Math.max(0, totalTagihan - alreadyPaid);
                const nominal = parseFloat(paymentAmount || "0");
                if (!isNaN(nominal) && nominal > 0 && nominal < sisaTagihan) {
                  const selisih = sisaTagihan - nominal;
                  return (
                    <div className="mt-1.5 rounded-lg border border-amber-200 bg-amber-50 p-2 text-[11px] text-amber-800 dark:border-amber-900/50 dark:bg-amber-950/40 dark:text-amber-200">
                      Nominal kurang dari {alreadyPaid > 0 ? "sisa tagihan" : "total tagihan"} (Rp {sisaTagihan.toLocaleString("id-ID")}). Pembayaran tetap dicatat dengan <strong>selisih Rp {selisih.toLocaleString("id-ID")}</strong>.
                    </div>
                  );
                }
                return (
                  <p className="text-[11px] text-gray-400 mt-1">
                    {alreadyPaid > 0
                      ? `Sudah terbayar Rp ${alreadyPaid.toLocaleString("id-ID")} • Sisa tagihan Rp ${sisaTagihan.toLocaleString("id-ID")}.`
                      : `Total tagihan Rp ${totalTagihan.toLocaleString("id-ID")}. Jika nominal kurang, selisih otomatis tercatat.`}
                  </p>
                );
              })()}
            </div>

            {/* 3. Pembayaran Via (Dropdown) */}
            <div>
              <label className="block text-xs font-bold text-gray-700 dark:text-gray-300 mb-1">
                3. Pembayaran Via (Metode Pembayaran) <span className="text-rose-500">*</span>
              </label>
              <select
                value={paymentMethod}
                onChange={(e) => setPaymentMethod(e.target.value as any)}
                required
                className="w-full rounded-xl border border-gray-200 bg-white px-3 py-2 text-xs font-semibold text-gray-800 focus:border-emerald-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              >
                <option value="CASH">CASH</option>
                <option value="BANK TRANSFER">BANK TRANSFER</option>
                <option value="CREDIT">CREDIT</option>
                <option value="OTHERS">OTHERS</option>
              </select>
              <p className="text-[11px] text-gray-400 mt-1">Pilih metode instrumen pembayaran yang digunakan klien.</p>
            </div>

            {/* 4. Upload Foto Bukti Pembayaran */}
            <div>
              <label className="block text-xs font-bold text-gray-700 dark:text-gray-300 mb-1">
                4. Upload Foto Bukti Pembayaran
              </label>
              <div className="relative rounded-xl border-2 border-dashed border-gray-200 p-4 text-center hover:border-emerald-400 dark:border-gray-700 dark:hover:border-emerald-500 transition">
                {paymentProofPreview ? (
                  <div className="relative inline-block">
                    <img
                      src={paymentProofPreview}
                      alt="Pratinjau Bukti Bayar"
                      className="max-h-36 max-w-full rounded-lg object-contain mx-auto shadow-sm"
                    />
                    <button
                      type="button"
                      onClick={() => {
                        setPaymentProofFile(null);
                        setPaymentProofPreview(null);
                      }}
                      className="absolute -top-2 -right-2 flex h-6 w-6 items-center justify-center rounded-full bg-rose-600 text-white shadow-md hover:bg-rose-700"
                      title="Hapus Bukti"
                    >
                      <X className="h-3.5 w-3.5" />
                    </button>
                    {paymentProofFile && (
                      <p className="text-[10px] text-gray-500 mt-1 font-mono">
                        {paymentProofFile.name} ({(paymentProofFile.size / 1024).toFixed(1)} KB)
                      </p>
                    )}
                  </div>
                ) : (
                  <label className="cursor-pointer block">
                    <Upload className="mx-auto h-7 w-7 text-gray-400 mb-1.5" />
                    <span className="text-xs font-semibold text-emerald-600 dark:text-emerald-400 hover:underline">
                      Pilih foto bukti pembayaran
                    </span>
                    <p className="text-[11px] text-gray-400 mt-0.5">Mendukung format gambar (JPG, PNG, WEBP) atau PDF</p>
                    <input
                      type="file"
                      accept="image/*,.pdf"
                      className="hidden"
                      onChange={(e) => {
                        const file = e.target.files?.[0];
                        if (file) {
                          setPaymentProofFile(file);
                          setPaymentProofPreview(URL.createObjectURL(file));
                        }
                      }}
                    />
                  </label>
                )}
              </div>
            </div>

            {/* 5. Catatan Pembayaran */}
            <div>
              <label className="block text-xs font-bold text-gray-700 dark:text-gray-300 mb-1">
                5. Catatan Pembayaran
              </label>
              <textarea
                rows={3}
                value={paymentNotes}
                onChange={(e) => setPaymentNotes(e.target.value)}
                placeholder="Contoh: Pembayaran transfer melalui Bank Mandiri No. Referensi 998231 a/n PT ABC, lunas tanpa sisa."
                className="w-full rounded-xl border border-gray-200 bg-white p-2.5 text-xs text-gray-800 placeholder-gray-400 focus:border-emerald-500 focus:outline-none dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              />
            </div>

            {/* Info Notice */}
            <div className="rounded-xl bg-emerald-50/80 p-3 text-xs text-emerald-800 dark:bg-emerald-950/40 dark:text-emerald-300 flex items-start gap-2 border border-emerald-200 dark:border-emerald-800/60">
              <CheckCircle2 className="h-4 w-4 shrink-0 text-emerald-600 mt-0.5" />
              <span>
                Jika nominal memenuhi sisa tagihan, status invoice otomatis menjadi <strong>Lunas (Paid)</strong>. Jika nominal lebih kecil, pembayaran tetap dicatat dan selisihnya ditampilkan pada card <strong>Selisih</strong>.
              </span>
            </div>

            {/* Action Buttons */}
            <div className="flex items-center justify-end gap-2 border-t border-gray-100 pt-3 dark:border-gray-800">
              <Button
                type="button"
                variant="outline"
                onClick={() => setPaymentModalOpen(false)}
                disabled={recordPaymentMutation.isPending}
                className="text-xs"
              >
                Batal
              </Button>
              <Button
                type="submit"
                disabled={recordPaymentMutation.isPending}
                className="gap-2 bg-emerald-600 text-white hover:bg-emerald-700 font-bold text-xs shadow-md shadow-emerald-500/20"
              >
                <CheckCircle2 className="h-4 w-4" />
                {recordPaymentMutation.isPending ? "Menyimpan Pembayaran..." : "Simpan Pembayaran (Tandai Lunas)"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>

      {/* Modal Foto Bukti Pembayaran Penuh */}
      <Dialog open={!!fullProofModalUrl} onOpenChange={(open) => !open && setFullProofModalUrl(null)}>
        <DialogContent className="max-w-3xl bg-white p-5 dark:bg-gray-900 rounded-2xl">
          <DialogHeader className="border-b border-gray-100 pb-3 dark:border-gray-800 flex justify-between items-center">
            <DialogTitle className="text-sm font-bold text-gray-900 dark:text-white flex items-center gap-2">
              <CreditCard className="h-4 w-4 text-emerald-600" />
              Foto Bukti Pembayaran
            </DialogTitle>
          </DialogHeader>
          <div className="mt-3 flex justify-center overflow-auto max-h-[75vh]">
            {fullProofModalUrl && (
              <img
                src={fullProofModalUrl}
                alt="Foto Bukti Pembayaran Penuh"
                className="rounded-xl object-contain max-h-[70vh] shadow-lg border border-gray-200 dark:border-gray-800"
              />
            )}
          </div>
        </DialogContent>
      </Dialog>
      {/* Modal Quick Buat Proyek Baru Langsung dari Form Invoice */}
      <Dialog open={quickProjectModalOpen} onOpenChange={setQuickProjectModalOpen}>
        <DialogContent className="max-w-md bg-white p-6 shadow-2xl dark:bg-gray-900 rounded-2xl">
          <DialogHeader className="border-b border-gray-100 pb-3 dark:border-gray-800">
            <DialogTitle className="text-base font-bold text-gray-900 dark:text-white flex items-center gap-2">
              <FolderKanban className="h-5 w-5 text-indigo-600" />
              Buat Proyek Baru Langsung
            </DialogTitle>
          </DialogHeader>

          <p className="text-xs text-gray-500 dark:text-gray-400 mt-1">
            Proyek ini akan langsung diasosiasikan dengan invoice yang sedang dibuat dan dapat diakses bersama oleh tim kolaborator.
          </p>

          <form
            onSubmit={(e) => {
              e.preventDefault();
              createQuickProjectMutation.mutate();
            }}
            className="mt-4 space-y-3.5"
          >
            <div>
              <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Nama Proyek *
              </label>
              <Input
                required
                placeholder="cth. Pengembangan Aplikasi CRM & Billing"
                value={quickProjectName}
                onChange={(e) => setQuickProjectName(e.target.value)}
                className="mt-1 text-xs"
              />
            </div>

            <div>
              <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                Deskripsi Singkat Ruang Lingkup
              </label>
              <textarea
                rows={2}
                placeholder="Penjelasan ringkas target dan ruang lingkup proyek..."
                value={quickProjectDescription}
                onChange={(e) => setQuickProjectDescription(e.target.value)}
                className="mt-1 w-full rounded-xl border border-gray-200 bg-white p-2 text-xs text-gray-900 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              />
            </div>

            <div className="grid grid-cols-1 gap-3 sm:grid-cols-2">
              <div>
                <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Pagu Anggaran (Rp)
                </label>
                <Input
                  type="number"
                  placeholder="cth. 50000000"
                  value={quickProjectBudget}
                  onChange={(e) => setQuickProjectBudget(e.target.value)}
                  className="mt-1 text-xs"
                />
              </div>
              <div>
                <label className="block text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Target Selesai (Deadline)
                </label>
                <Input
                  type="date"
                  value={quickProjectDeadline}
                  onChange={(e) => setQuickProjectDeadline(e.target.value)}
                  className="mt-1 text-xs"
                />
              </div>
            </div>

            <div className="flex items-center justify-end gap-2 border-t border-gray-100 pt-3 dark:border-gray-800">
              <Button
                type="button"
                variant="outline"
                onClick={() => setQuickProjectModalOpen(false)}
                disabled={createQuickProjectMutation.isPending}
                className="text-xs"
              >
                Batal
              </Button>
              <Button
                type="submit"
                disabled={createQuickProjectMutation.isPending || !quickProjectName.trim()}
                className="bg-indigo-600 text-white hover:bg-indigo-700 font-bold text-xs"
              >
                {createQuickProjectMutation.isPending ? "Membuat Proyek..." : "Buat & Pilih Proyek"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>
    </div>
  );
}

