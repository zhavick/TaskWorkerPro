"use client";

import React, { useState, useEffect, useRef, useMemo } from "react";
import Link from "next/link";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { useSearchParams } from "next/navigation";
import { apiClient } from "@/services/api/client";
import { toast } from "sonner";
import {
  MessageSquare,
  Send,
  Paperclip,
  FileText,
  RefreshCw,
  CheckCheck,
  Check,
  Search,
  Plus,
  Users,
  Building2,
  Download,
  Eye,
  X,
  Clock,
  Inbox,
  SendHorizontal,
  Mail,
  ShieldCheck,
  Briefcase,
  AlertCircle,
  Sparkles,
  File,
  Image as ImageIcon,
} from "lucide-react";
import { Button } from "@/components/tailgrids/core/button";
import { Input } from "@/components/tailgrids/core/input";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
} from "@/components/tailgrids/core/dialog";
import { useCurrentUser } from "@/hooks/use-current-user";

function formatFileSize(bytes?: number | null): string {
  if (!bytes || bytes <= 0) return "0 B";
  const k = 1024;
  const sizes = ["B", "KB", "MB", "GB"];
  const i = Math.floor(Math.log(bytes) / Math.log(k));
  return `${parseFloat((bytes / Math.pow(k, i)).toFixed(1))} ${sizes[i]}`;
}

function formatMessageTime(dateString: string): string {
  if (!dateString) return "-";
  const d = new Date(dateString);
  const now = new Date();
  const isToday =
    d.getDate() === now.getDate() &&
    d.getMonth() === now.getMonth() &&
    d.getFullYear() === now.getFullYear();

  if (isToday) {
    return d.toLocaleTimeString("id-ID", { hour: "2-digit", minute: "2-digit" });
  }
  return d.toLocaleDateString("id-ID", {
    day: "numeric",
    month: "short",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export default function MessagesPage() {
  const queryClient = useQueryClient();
  const searchParams = useSearchParams();
  const { user: currentUser } = useCurrentUser();

  const [selectedContactId, setSelectedContactId] = useState<string | null>(null);
  const [activeTab, setActiveTab] = useState<"all" | "inbox" | "sent" | "unread">("all");
  const [searchQuery, setSearchQuery] = useState("");
  const [lastSyncTime, setLastSyncTime] = useState<Date>(new Date());
  const [isManualSyncing, setIsManualSyncing] = useState(false);

  // New Message Modal State
  const [newMsgModalOpen, setNewMsgModalOpen] = useState(false);
  const [receiverId, setReceiverId] = useState("");
  const [subject, setSubject] = useState("");
  const [content, setContent] = useState("");
  const [attachmentFile, setAttachmentFile] = useState<File | null>(null);
  const [attachmentPreview, setAttachmentPreview] = useState<string | null>(null);

  // Quick Reply State (in thread view)
  const [quickReplyContent, setQuickReplyContent] = useState("");
  const [quickReplySubject, setQuickReplySubject] = useState("");
  const [quickReplyFile, setQuickReplyFile] = useState<File | null>(null);
  const [quickReplyPreview, setQuickReplyPreview] = useState<string | null>(null);

  // Lightbox Modal for Image Attachment
  const [lightboxImageUrl, setLightboxImageUrl] = useState<string | null>(null);

  const messagesEndRef = useRef<HTMLDivElement>(null);

  // Check URL query param for contactId
  useEffect(() => {
    const contactFromUrl = searchParams.get("contactId") || searchParams.get("user");
    if (contactFromUrl) {
      setSelectedContactId(contactFromUrl);
    }
  }, [searchParams]);

  // 1. Fetch Contact Options (Scoped to RBAC on Backend)
  const { data: contactsData, isLoading: isLoadingContacts } = useQuery<{
    data: any[];
    isPrivileged: boolean;
  }>({
    queryKey: ["messageContacts"],
    queryFn: async () => {
      const res = await apiClient.get("/messages/contacts");
      return res.data;
    },
  });

  const contacts = contactsData?.data || [];
  const isPrivilegedUser = contactsData?.isPrivileged || false;

  // 2. Fetch Conversations Summary (Scheduled polling every 3 seconds - Aturan 7)
  const {
    data: conversations = [],
    isLoading: isLoadingConversations,
    refetch: refetchConversations,
  } = useQuery<any[]>({
    queryKey: ["messageConversations"],
    queryFn: async () => {
      const res = await apiClient.get("/messages/conversations");
      setLastSyncTime(new Date());
      return res.data.data || [];
    },
    refetchInterval: 3000, // Background scheduling polling
    refetchOnWindowFocus: true,
  });

  // 3. Fetch Messages in Active Thread (Scheduled polling every 3 seconds - Aturan 7)
  const {
    data: threadMessages = [],
    isLoading: isLoadingMessages,
    refetch: refetchThreadMessages,
  } = useQuery<any[]>({
    queryKey: ["threadMessages", selectedContactId],
    queryFn: async () => {
      if (!selectedContactId) return [];
      const res = await apiClient.get(`/messages?contactId=${selectedContactId}`);
      // Sinkronisasikan counter badge pesan dan notifikasi navbar secara instan
      queryClient.invalidateQueries({ queryKey: ["messagesUnreadCount"] });
      queryClient.invalidateQueries({ queryKey: ["notifications-unread-count"] });
      queryClient.invalidateQueries({ queryKey: ["notifications-header"] });
      return res.data.data || [];
    },
    enabled: !!selectedContactId,
    refetchInterval: 3000, // Background scheduling polling
    refetchOnWindowFocus: true,
  });

  // 4. Fetch Unread Count
  const { data: unreadData, refetch: refetchUnreadCount } = useQuery<{ unreadCount: number }>({
    queryKey: ["messagesUnreadCount"],
    queryFn: async () => {
      const res = await apiClient.get("/messages/unread-count");
      return res.data;
    },
    refetchInterval: 3000,
  });

  const totalUnreadCount = unreadData?.unreadCount || 0;

  // 5. Fetch Konfigurasi Batas Ukuran Upload Lampiran Percakapan
  const { data: uploadLimitData } = useQuery<{
    maxUploadSizeMb: number;
    maxUploadSizeBytes: number;
  }>({
    queryKey: ["messagesUploadLimit"],
    queryFn: async () => {
      try {
        const res = await apiClient.get("/messages/upload-limit");
        return res.data;
      } catch {
        return { maxUploadSizeMb: 25, maxUploadSizeBytes: 25 * 1024 * 1024 };
      }
    },
    staleTime: 60000,
  });

  const maxUploadSizeMb = uploadLimitData?.maxUploadSizeMb ?? 25;
  const maxUploadSizeBytes = uploadLimitData?.maxUploadSizeBytes ?? maxUploadSizeMb * 1024 * 1024;

  // Scroll to bottom of message thread on update
  useEffect(() => {
    if (threadMessages.length > 0) {
      messagesEndRef.current?.scrollIntoView({ behavior: "smooth" });
    }
  }, [threadMessages]);

  // Selected contact object details
  const activeContact = useMemo(() => {
    if (!selectedContactId) return null;
    return (
      contacts.find((c) => c.id === selectedContactId) ||
      conversations.find((c) => c.contactId === selectedContactId) ||
      null
    );
  }, [selectedContactId, contacts, conversations]);

  // Set default subject for quick reply based on last message
  useEffect(() => {
    if (threadMessages.length > 0) {
      const lastMsg = threadMessages[threadMessages.length - 1];
      if (lastMsg && lastMsg.subject) {
        const sub = lastMsg.subject.startsWith("Re:") ? lastMsg.subject : `Re: ${lastMsg.subject}`;
        setQuickReplySubject(sub);
      }
    } else {
      setQuickReplySubject("Koordinasi Pekerjaan");
    }
  }, [threadMessages]);

  // Manual Trigger Sync (Aturan 8)
  const handleManualSync = async () => {
    setIsManualSyncing(true);
    try {
      await apiClient.post("/messages/sync");
      await Promise.all([
        refetchConversations(),
        refetchThreadMessages(),
        refetchUnreadCount(),
        queryClient.invalidateQueries({ queryKey: ["notifications-unread-count"] }),
        queryClient.invalidateQueries({ queryKey: ["notifications-header"] }),
      ]);
      setLastSyncTime(new Date());
      toast.success("Pesan berhasil disinkronkan langsung!");
    } catch {
      toast.error("Gagal melakukan sinkronisasi pesan.");
    } finally {
      setIsManualSyncing(false);
    }
  };

  // 5. Send Message Mutation (Modal Form & Quick Reply)
  const sendMessageMutation = useMutation({
    mutationFn: async ({
      targetReceiverId,
      msgSubject,
      msgContent,
      file,
    }: {
      targetReceiverId: string;
      msgSubject: string;
      msgContent: string;
      file?: File | null;
    }) => {
      const formData = new FormData();
      formData.append("receiverId", targetReceiverId);
      formData.append("subject", msgSubject);
      formData.append("content", msgContent);
      if (file) {
        formData.append("attachment", file);
      }

      const res = await apiClient.post("/messages", formData, {
        headers: { "Content-Type": "multipart/form-data" },
      });
      return res.data;
    },
    onSuccess: (resData, variables) => {
      toast.success(resData.message || "Pesan berhasil dikirim!");
      setSelectedContactId(variables.targetReceiverId);

      // Reset modal form
      setNewMsgModalOpen(false);
      setReceiverId("");
      setSubject("");
      setContent("");
      setAttachmentFile(null);
      setAttachmentPreview(null);

      // Reset quick reply
      setQuickReplyContent("");
      setQuickReplyFile(null);
      setQuickReplyPreview(null);

      // Invalidate queries for immediate display
      queryClient.invalidateQueries({ queryKey: ["messageConversations"] });
      queryClient.invalidateQueries({ queryKey: ["threadMessages", variables.targetReceiverId] });
      queryClient.invalidateQueries({ queryKey: ["messagesUnreadCount"] });
      queryClient.invalidateQueries({ queryKey: ["messageContacts"] });
      queryClient.invalidateQueries({ queryKey: ["notifications-unread-count"] });
      queryClient.invalidateQueries({ queryKey: ["notifications-header"] });
    },
    onError: (err: any) => {
      const msg = err.response?.data?.message || err.message || "Gagal mengirim pesan.";
      toast.error(msg);
    },
  });

  // Handle Send from New Message Modal
  const handleSendNewMessage = (e: React.FormEvent) => {
    e.preventDefault();
    if (!receiverId) {
      toast.error("Harap pilih penerima pesan.");
      return;
    }
    if (!subject.trim()) {
      toast.error("Subjek pesan wajib diisi.");
      return;
    }
    if (!content.trim()) {
      toast.error("Isi pesan wajib diisi.");
      return;
    }

    sendMessageMutation.mutate({
      targetReceiverId: receiverId,
      msgSubject: subject.trim(),
      msgContent: content.trim(),
      file: attachmentFile,
    });
  };

  // Handle Quick Reply in active thread
  const handleSendQuickReply = (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedContactId) return;
    if (!quickReplyContent.trim()) {
      toast.error("Tulis isi pesan terlebih dahulu.");
      return;
    }

    sendMessageMutation.mutate({
      targetReceiverId: selectedContactId,
      msgSubject: quickReplySubject.trim() || "Pesan Balasan",
      msgContent: quickReplyContent.trim(),
      file: quickReplyFile,
    });
  };

  // Filter conversations
  const filteredConversations = useMemo(() => {
    let list = conversations;
    if (activeTab === "unread") {
      list = list.filter((c) => c.unreadCount > 0);
    } else if (activeTab === "inbox") {
      list = list.filter((c) => !c.lastMessageIsMine);
    } else if (activeTab === "sent") {
      list = list.filter((c) => c.lastMessageIsMine);
    }

    if (searchQuery.trim()) {
      const q = searchQuery.toLowerCase();
      list = list.filter(
        (c) =>
          c.contactName.toLowerCase().includes(q) ||
          c.lastSubject.toLowerCase().includes(q) ||
          c.lastMessageSnippet.toLowerCase().includes(q) ||
          (c.contactCompanyName && c.contactCompanyName.toLowerCase().includes(q))
      );
    }
    return list;
  }, [conversations, activeTab, searchQuery]);

  return (
    <div className="mx-auto max-w-7xl p-4 sm:p-6 space-y-5">
      {/* 1. Header Bar */}
      <div className="flex flex-col gap-3 rounded-2xl border border-gray-200/80 bg-white p-5 shadow-xs dark:border-gray-800 dark:bg-gray-900 sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-3">
          <div className="flex h-12 w-12 items-center justify-center rounded-2xl bg-indigo-600 text-white shadow-md shadow-indigo-500/20">
            <MessageSquare className="h-6 w-6" />
          </div>
          <div>
            <div className="flex items-center gap-2">
              <h1 className="text-lg font-black tracking-tight text-gray-900 dark:text-white sm:text-xl">
                Pesan &amp; Komunikasi Internal
              </h1>
              {totalUnreadCount > 0 && (
                <span className="inline-flex items-center rounded-full bg-rose-500 px-2 py-0.5 text-xs font-black text-white animate-pulse">
                  {totalUnreadCount} baru
                </span>
              )}
            </div>
            <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
              Saluran komunikasi langsung, koordinasi tugas, dan pengiriman berkas antar-anggota tim serta mitra proyek.
            </p>
          </div>
        </div>

        {/* Action Controls & Manual Trigger Sync (Aturan 8) */}
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={handleManualSync}
            disabled={isManualSyncing}
            title="Klik untuk memicu pengecekan & update pesan terbaru secara langsung (Aturan 8)"
            className="flex items-center gap-1.5 rounded-xl border border-gray-200 bg-gray-50 px-3 py-2 text-xs font-semibold text-gray-700 hover:bg-gray-100 hover:text-indigo-600 dark:border-gray-800 dark:bg-gray-800 dark:text-gray-300 dark:hover:bg-gray-700 transition"
          >
            <RefreshCw className={`h-3.5 w-3.5 ${isManualSyncing ? "animate-spin text-indigo-600" : ""}`} />
            <span>Sinkronkan Pesan</span>
          </button>

          <Button
            type="button"
            onClick={() => setNewMsgModalOpen(true)}
            className="flex items-center gap-2 bg-indigo-600 text-white hover:bg-indigo-700 font-bold text-xs shadow-md shadow-indigo-500/20 px-4 py-2 h-auto"
          >
            <Plus className="h-4 w-4" />
            <span>+ Kirim Pesan Baru</span>
          </Button>
        </div>
      </div>

      {/* RBAC Communication Rules Banner */}
      <div className="flex flex-col sm:flex-row items-start sm:items-center justify-between gap-2 rounded-xl border border-indigo-100 bg-indigo-50/50 px-4 py-2.5 text-xs text-indigo-900 dark:border-indigo-900/60 dark:bg-indigo-950/30 dark:text-indigo-200">
        <div className="flex items-center gap-2">
          <ShieldCheck className="h-4 w-4 text-indigo-600 dark:text-indigo-400 shrink-0" />
          <span>
            {currentUser?.jobTitle?.toLowerCase().includes("admin") || (currentUser as any)?.roles?.includes("Administrator") ? (
              <strong>Hak Akses Administrator:</strong>
            ) : currentUser?.jobTitle?.toLowerCase().includes("project manager") || currentUser?.jobTitle?.toLowerCase().includes("pm") ? (
              <strong>Hak Akses Project Manager:</strong>
            ) : (
              <strong>Hak Akses Anggota Tim:</strong>
            )}{" "}
            {isPrivilegedUser
              ? "Anda memiliki otoritas penuh untuk berkomunikasi dengan anggota tim sesama perusahaan, perusahaan client/pembuat, dan lintas perusahaan mitra."
              : "Anda dapat berkomunikasi dengan sesama anggota perusahaan maupun pengguna dari perusahaan pembuat, perusahaan client, dan proyek bersama (shared) yang terhubung."}
          </span>
        </div>
        <div className="text-[11px] text-gray-500 dark:text-gray-400 flex items-center gap-1">
          <Clock className="h-3 w-3" />
          <span>Update otomatis aktif ({lastSyncTime.toLocaleTimeString("id-ID")})</span>
        </div>
      </div>

      {/* 2. Main Messaging Split View */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-5 min-h-[640px]">
        {/* Left Column: Conversations & Search (4 Cols) */}
        <div className="lg:col-span-4 flex flex-col rounded-2xl border border-gray-200/80 bg-white shadow-xs dark:border-gray-800 dark:bg-gray-900 overflow-hidden">
          {/* Search Box */}
          <div className="p-3.5 border-b border-gray-100 dark:border-gray-800 space-y-2.5">
            <div className="relative">
              <Search className="absolute left-3 top-2.5 h-4 w-4 text-gray-400" />
              <Input
                placeholder="Cari percakapan, nama, atau subjek..."
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                className="pl-9 text-xs"
              />
            </div>

            {/* Filter Tabs */}
            <div className="flex items-center gap-1 overflow-x-auto pb-0.5">
              {(["all", "unread", "inbox", "sent"] as const).map((tab) => (
                <button
                  key={tab}
                  type="button"
                  onClick={() => setActiveTab(tab)}
                  className={`rounded-lg px-2.5 py-1 text-[11px] font-bold capitalize transition whitespace-nowrap ${
                    activeTab === tab
                      ? "bg-indigo-600 text-white"
                      : "bg-gray-100 text-gray-600 hover:bg-gray-200 dark:bg-gray-800 dark:text-gray-400"
                  }`}
                >
                  {tab === "all"
                    ? "Semua"
                    : tab === "unread"
                    ? "Belum Dibaca"
                    : tab === "inbox"
                    ? "Kotak Masuk"
                    : "Terkirim"}
                </button>
              ))}
            </div>
          </div>

          {/* Conversations List */}
          <div className="flex-1 overflow-y-auto divide-y divide-gray-100 dark:divide-gray-800 max-h-[560px]">
            {isLoadingConversations && conversations.length === 0 ? (
              <div className="p-8 text-center text-xs text-gray-400">
                <RefreshCw className="h-5 w-5 animate-spin mx-auto mb-2 text-indigo-500" />
                Memuat percakapan...
              </div>
            ) : filteredConversations.length === 0 ? (
              <div className="p-8 text-center space-y-3">
                <Inbox className="h-8 w-8 text-gray-300 dark:text-gray-600 mx-auto" />
                <p className="text-xs text-gray-500 dark:text-gray-400">
                  {searchQuery ? "Tidak ada percakapan yang cocok." : "Belum ada riwayat pesan."}
                </p>
                <Button
                  size="sm"
                  variant="outline"
                  onClick={() => setNewMsgModalOpen(true)}
                  className="text-xs gap-1"
                >
                  <Plus className="h-3.5 w-3.5" />
                  Mulai Pesan Baru
                </Button>
              </div>
            ) : (
              filteredConversations.map((conv) => {
                const isSelected = selectedContactId === conv.contactId;
                return (
                  <button
                    key={conv.contactId}
                    type="button"
                    onClick={() => setSelectedContactId(conv.contactId)}
                    className={`w-full text-left p-3.5 transition flex items-start gap-3 hover:bg-gray-50 dark:hover:bg-gray-800/50 ${
                      isSelected ? "bg-indigo-50/80 dark:bg-indigo-950/40 border-l-4 border-indigo-600" : ""
                    }`}
                  >
                    {/* Contact Avatar */}
                    <div className="relative shrink-0">
                      <span
                        className="flex h-10 w-10 items-center justify-center rounded-xl text-xs font-black text-white shadow-xs"
                        style={{ backgroundColor: conv.contactAvatarColor || "#6366F1" }}
                      >
                        {conv.contactName.charAt(0).toUpperCase()}
                      </span>
                      {conv.unreadCount > 0 && (
                        <span className="absolute -top-1 -right-1 flex h-4 w-4 items-center justify-center rounded-full bg-rose-500 text-[9px] font-black text-white">
                          {conv.unreadCount}
                        </span>
                      )}
                    </div>

                    {/* Details */}
                    <div className="flex-1 min-w-0">
                      <div className="flex items-center justify-between gap-1">
                        <span className="text-xs font-bold text-gray-900 dark:text-white truncate">
                          {conv.contactName}
                        </span>
                        <span className="text-[10px] text-gray-400 whitespace-nowrap">
                          {formatMessageTime(conv.lastMessageAt)}
                        </span>
                      </div>

                      {/* Company Badge */}
                      <div className="flex items-center gap-1.5 mt-0.5">
                        <span
                          className={`inline-flex items-center gap-1 rounded-md px-1.5 py-0.2 text-[9px] font-bold ${
                            conv.isSameCompany
                              ? "bg-blue-50 text-blue-700 dark:bg-blue-950/50 dark:text-blue-300"
                              : "bg-purple-50 text-purple-700 dark:bg-purple-950/50 dark:text-purple-300"
                          }`}
                        >
                          <Building2 className="h-2.5 w-2.5" />
                          {conv.contactCompanyName || "Perusahaan Mitra"}
                          {!conv.isSameCompany && ` (${conv.relationshipLabel || "Mitra"})`}
                        </span>
                      </div>

                      {/* Subject & Snippet */}
                      <p className="text-[11px] font-semibold text-gray-700 dark:text-gray-300 truncate mt-1">
                        {conv.lastSubject}
                      </p>
                      <p className="text-[11px] text-gray-500 dark:text-gray-400 truncate">
                        {conv.lastMessageIsMine ? "Anda: " : ""}
                        {conv.lastMessageSnippet}
                      </p>
                    </div>
                  </button>
                );
              })
            )}
          </div>
        </div>

        {/* Right Column: Active Thread & Quick Reply (8 Cols) */}
        <div className="lg:col-span-8 flex flex-col rounded-2xl border border-gray-200/80 bg-white shadow-xs dark:border-gray-800 dark:bg-gray-900 overflow-hidden">
          {selectedContactId ? (
            <>
              {/* Thread Header */}
              <div className="flex items-center justify-between border-b border-gray-100 p-4 dark:border-gray-800 bg-gray-50/50 dark:bg-gray-800/40">
                <div className="flex items-center gap-3">
                  <span
                    className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl text-sm font-black text-white shadow-xs"
                    style={{
                      backgroundColor: activeContact?.avatarColor || activeContact?.contactAvatarColor || "#6366F1",
                    }}
                  >
                    {(activeContact?.fullName || activeContact?.contactName || "U").charAt(0).toUpperCase()}
                  </span>
                  <div>
                    <div className="flex items-center gap-2">
                      <h2 className="text-sm font-bold text-gray-900 dark:text-white">
                        {activeContact?.fullName || activeContact?.contactName || "Kontak"}
                      </h2>
                      <span
                        className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[10px] font-bold ${
                          activeContact?.isSameCompany
                            ? "bg-emerald-50 text-emerald-700 dark:bg-emerald-950/50 dark:text-emerald-300"
                            : "bg-purple-50 text-purple-700 dark:bg-purple-950/50 dark:text-purple-300"
                        }`}
                      >
                        <Building2 className="h-3 w-3" />
                        {activeContact?.companyName || activeContact?.contactCompanyName || "Perusahaan Mitra"}
                        {!activeContact?.isSameCompany && ` (${activeContact?.relationshipLabel || "Mitra Terhubung"})`}
                      </span>
                    </div>
                    <p className="text-xs text-gray-500 dark:text-gray-400">
                      {activeContact?.jobTitle || activeContact?.contactJobTitle || "Anggota Tim"}
                    </p>
                  </div>
                </div>

                <div className="flex items-center gap-2">
                  <Link
                    href={`/members/${selectedContactId}`}
                    className="inline-flex items-center gap-1.5 rounded-lg border border-indigo-200 bg-indigo-50 px-2.5 py-1.5 text-xs font-semibold text-indigo-700 hover:bg-indigo-100 dark:border-indigo-900/60 dark:bg-indigo-950/50 dark:text-indigo-300 transition"
                  >
                    <Eye className="h-3.5 w-3.5" />
                    <span>Lihat Profil</span>
                  </Link>
                  <Button
                    size="sm"
                    variant="outline"
                    onClick={() => setSelectedContactId(null)}
                    className="text-xs lg:hidden"
                  >
                    ✕ Tutup
                  </Button>
                </div>
              </div>

              {/* Message Stream */}
              <div className="flex-1 overflow-y-auto p-4 space-y-4 max-h-[460px] min-h-[380px] bg-gray-50/20 dark:bg-gray-950/20">
                {isLoadingMessages && threadMessages.length === 0 ? (
                  <div className="p-12 text-center text-xs text-gray-400">
                    <RefreshCw className="h-6 w-6 animate-spin mx-auto mb-2 text-indigo-500" />
                    Memuat riwayat pesan...
                  </div>
                ) : threadMessages.length === 0 ? (
                  <div className="p-12 text-center text-xs text-gray-400 space-y-2">
                    <MessageSquare className="h-8 w-8 text-gray-300 dark:text-gray-600 mx-auto" />
                    <p>Belum ada pesan dalam percakapan ini.</p>
                    <p className="text-[11px]">Gunakan kolom balasan di bawah untuk mengirim pesan pertama.</p>
                  </div>
                ) : (
                  threadMessages.map((msg) => {
                    const isMine = msg.isMine;
                    return (
                      <div
                        key={msg.id}
                        className={`flex flex-col ${isMine ? "items-end" : "items-start"}`}
                      >
                        <div
                          className={`max-w-[85%] rounded-2xl p-4 shadow-xs transition ${
                            isMine
                              ? "bg-indigo-600 text-white rounded-br-xs"
                              : "bg-white text-gray-900 border border-gray-200/80 dark:border-gray-800 dark:bg-gray-800 dark:text-white rounded-bl-xs"
                          }`}
                        >
                          {/* Sender & Timestamp Header */}
                          <div
                            className={`flex items-center justify-between gap-3 text-[11px] pb-2 border-b mb-2 ${
                              isMine
                                ? "border-indigo-500/60 text-indigo-100"
                                : "border-gray-100 dark:border-gray-700/60 text-gray-500 dark:text-gray-400"
                            }`}
                          >
                            <span className="font-bold">
                              {isMine ? "Anda" : msg.senderName}
                            </span>
                            <span>{formatMessageTime(msg.createdAt)}</span>
                          </div>

                          {/* Subject Pill */}
                          <div
                            className={`inline-flex items-center gap-1 rounded-md px-2 py-0.5 text-[10px] font-bold mb-2.5 ${
                              isMine
                                ? "bg-indigo-700 text-indigo-100"
                                : "bg-indigo-50 text-indigo-700 dark:bg-indigo-950/60 dark:text-indigo-300"
                            }`}
                          >
                            <Mail className="h-3 w-3" />
                            <span>Subjek: {msg.subject}</span>
                          </div>

                          {/* Body Content */}
                          <div className="text-xs leading-relaxed whitespace-pre-line font-normal">
                            {msg.content}
                          </div>

                          {/* File Attachment Pill (Aturan 4 & 5) */}
                          {msg.attachmentUrl && (
                            <div
                              className={`mt-3 rounded-xl p-2.5 flex items-center justify-between gap-3 border ${
                                isMine
                                  ? "bg-indigo-700/60 border-indigo-500/80 text-white"
                                  : "bg-gray-50 border-gray-200 dark:bg-gray-900 dark:border-gray-700 text-gray-800 dark:text-gray-200"
                              }`}
                            >
                              <div className="flex items-center gap-2 min-w-0">
                                {msg.attachmentContentType?.startsWith("image/") ? (
                                  <ImageIcon className="h-5 w-5 text-indigo-300 shrink-0" />
                                ) : (
                                  <FileText className="h-5 w-5 text-indigo-300 shrink-0" />
                                )}
                                <div className="min-w-0">
                                  <p className="text-xs font-bold truncate">
                                    {msg.attachmentFileName || "Lampiran Berkas"}
                                  </p>
                                  <p
                                    className={`text-[10px] ${
                                      isMine ? "text-indigo-200" : "text-gray-500"
                                    }`}
                                  >
                                    {formatFileSize(msg.attachmentFileSize)}
                                  </p>
                                </div>
                              </div>

                              <div className="flex items-center gap-1.5 shrink-0">
                                {msg.attachmentContentType?.startsWith("image/") && (
                                  <button
                                    type="button"
                                    onClick={() => setLightboxImageUrl(msg.attachmentUrl)}
                                    className={`rounded-lg p-1.5 hover:bg-black/10 dark:hover:bg-white/10 text-xs font-semibold flex items-center gap-1 ${
                                      isMine ? "text-white" : "text-indigo-600 dark:text-indigo-400"
                                    }`}
                                    title="Lihat Foto"
                                  >
                                    <Eye className="h-3.5 w-3.5" />
                                  </button>
                                )}
                                <a
                                  href={msg.attachmentUrl}
                                  target="_blank"
                                  rel="noopener noreferrer"
                                  download={msg.attachmentFileName}
                                  className={`rounded-lg p-1.5 hover:bg-black/10 dark:hover:bg-white/10 text-xs font-semibold flex items-center gap-1 ${
                                    isMine ? "text-white" : "text-indigo-600 dark:text-indigo-400"
                                  }`}
                                  title="Unduh Berkas"
                                >
                                  <Download className="h-3.5 w-3.5" />
                                </a>
                              </div>
                            </div>
                          )}

                          {/* Read Status Checkmarks */}
                          {isMine && (
                            <div className="flex items-center justify-end gap-1 mt-1.5 text-[10px] text-indigo-200">
                              {msg.isRead ? (
                                <span className="flex items-center gap-0.5 text-emerald-300 font-semibold">
                                  <CheckCheck className="h-3 w-3" /> Dibaca
                                </span>
                              ) : (
                                <span className="flex items-center gap-0.5 text-indigo-200">
                                  <Check className="h-3 w-3" /> Terkirim
                                </span>
                              )}
                            </div>
                          )}
                        </div>
                      </div>
                    );
                  })
                )}
                <div ref={messagesEndRef} />
              </div>

              {/* Quick Reply Form */}
              <form
                onSubmit={handleSendQuickReply}
                className="p-3.5 border-t border-gray-100 dark:border-gray-800 bg-white dark:bg-gray-900 space-y-2.5"
              >
                {/* Subject Header */}
                <div className="flex items-center gap-2">
                  <span className="text-[11px] font-bold text-gray-500 uppercase tracking-wider">
                    Subjek:
                  </span>
                  <input
                    type="text"
                    value={quickReplySubject}
                    onChange={(e) => setQuickReplySubject(e.target.value)}
                    placeholder="Subjek pesan balasan..."
                    className="flex-1 bg-transparent border-b border-gray-200 dark:border-gray-800 text-xs font-semibold text-gray-900 dark:text-white outline-none focus:border-indigo-500 py-0.5"
                  />
                </div>

                {/* File Attachment preview pill */}
                {quickReplyFile && (
                  <div className="flex items-center justify-between gap-2 rounded-lg bg-indigo-50 px-3 py-1.5 text-xs text-indigo-900 dark:bg-indigo-950/50 dark:text-indigo-200">
                    <div className="flex items-center gap-2 truncate">
                      <Paperclip className="h-3.5 w-3.5 shrink-0 text-indigo-600" />
                      <span className="truncate font-semibold">{quickReplyFile.name}</span>
                      <span className="text-[10px] text-gray-500">
                        ({formatFileSize(quickReplyFile.size)})
                      </span>
                    </div>
                    <button
                      type="button"
                      onClick={() => {
                        setQuickReplyFile(null);
                        setQuickReplyPreview(null);
                      }}
                      className="text-gray-400 hover:text-rose-500"
                    >
                      <X className="h-3.5 w-3.5" />
                    </button>
                  </div>
                )}

                {/* Textarea & Send Button */}
                <div className="flex items-end gap-2">
                  <div className="flex-1 relative">
                    <textarea
                      rows={2}
                      value={quickReplyContent}
                      onChange={(e) => setQuickReplyContent(e.target.value)}
                      onKeyDown={(e) => {
                        if (e.key === "Enter" && (e.ctrlKey || e.metaKey)) {
                          handleSendQuickReply(e);
                        }
                      }}
                      placeholder="Ketik pesan balasan... (Tekan Ctrl+Enter untuk kirim)"
                      className="w-full rounded-xl border border-gray-200 bg-gray-50/70 p-3 text-xs text-gray-900 outline-none transition focus:border-indigo-500 focus:bg-white dark:border-gray-700 dark:bg-gray-800 dark:text-white"
                    />
                  </div>

                  <div className="flex items-center gap-1.5 pb-1">
                    <label 
                      title={`Lampirkan berkas (maksimal ${maxUploadSizeMb} MB)`}
                      className="flex h-9 w-9 cursor-pointer items-center justify-center rounded-xl border border-gray-200 bg-white text-gray-600 hover:bg-gray-50 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300"
                    >
                      <Paperclip className="h-4 w-4" />
                      <input
                        type="file"
                        className="hidden"
                        onChange={(e) => {
                          const f = e.target.files?.[0];
                          if (f) {
                            if (f.size > maxUploadSizeBytes) {
                              toast.error(`Ukuran file "${f.name}" (${formatFileSize(f.size)}) melebihi batas maksimal ${maxUploadSizeMb} MB yang diizinkan.`);
                              e.target.value = "";
                              return;
                            }
                            setQuickReplyFile(f);
                            if (f.type.startsWith("image/")) {
                              setQuickReplyPreview(URL.createObjectURL(f));
                            }
                          }
                        }}
                      />
                    </label>

                    <Button
                      type="submit"
                      disabled={sendMessageMutation.isPending || !quickReplyContent.trim()}
                      className="h-9 px-4 bg-indigo-600 text-white hover:bg-indigo-700 font-bold text-xs shadow-md shadow-indigo-500/20"
                    >
                      <Send className="h-4 w-4 mr-1" />
                      Kirim
                    </Button>
                  </div>
                </div>
              </form>
            </>
          ) : (
            /* Empty State when no conversation is selected */
            <div className="flex-1 flex flex-col items-center justify-center p-12 text-center space-y-4">
              <div className="h-16 w-16 rounded-3xl bg-indigo-50 flex items-center justify-center text-indigo-600 dark:bg-indigo-950/40 dark:text-indigo-400">
                <MessageSquare className="h-8 w-8" />
              </div>
              <div>
                <h3 className="text-base font-bold text-gray-900 dark:text-white">
                  Pilih Percakapan untuk Memulai
                </h3>
                <p className="text-xs text-gray-500 dark:text-gray-400 max-w-sm mt-1">
                  Pilih kontak di sebelah kiri atau klik tombol kirim pesan baru untuk memulai komunikasi resmi.
                </p>
              </div>
              <Button
                type="button"
                onClick={() => setNewMsgModalOpen(true)}
                className="gap-2 bg-indigo-600 text-white hover:bg-indigo-700 text-xs font-bold"
              >
                <Plus className="h-4 w-4" />
                Mulai Pesan Baru
              </Button>
            </div>
          )}
        </div>
      </div>

      {/* 3. Modal Kirim Pesan Baru (Aturan 1, 2, 3, 4, 5) */}
      <Dialog open={newMsgModalOpen} onOpenChange={setNewMsgModalOpen}>
        <DialogContent className="max-w-lg bg-white p-6 shadow-2xl dark:bg-gray-900 rounded-2xl max-h-[90vh] overflow-y-auto">
          <DialogHeader className="border-b border-gray-100 pb-3 dark:border-gray-800">
            <DialogTitle className="text-base font-bold text-gray-900 dark:text-white flex items-center gap-2">
              <SendHorizontal className="h-5 w-5 text-indigo-600" />
              Tulis &amp; Kirim Pesan Baru
            </DialogTitle>
          </DialogHeader>

          {/* RBAC Info Notice */}
          <div className="mt-2 rounded-xl bg-indigo-50/70 p-3 text-xs text-indigo-900 dark:bg-indigo-950/40 dark:text-indigo-200 border border-indigo-100 dark:border-indigo-900/60">
            <div className="flex items-center gap-1.5 font-bold mb-1">
              <ShieldCheck className="h-4 w-4 text-indigo-600" />
              <span>Otoritas Komunikasi Pesan</span>
            </div>
            <p className="text-[11px] leading-relaxed">
              {isPrivilegedUser
                ? "Sebagai Administrator atau Project Manager, Anda dapat memilih penerima sesama perusahaan maupun lintas perusahaan mitra."
                : "Sebagai Anggota Tim reguler, Anda hanya dapat memilih penerima sesama anggota perusahaan Anda."}
            </p>
          </div>

          <form onSubmit={handleSendNewMessage} className="mt-4 space-y-4">
            {/* Field 1: Penerima Pesan */}
            <div>
              <label className="block text-xs font-bold text-gray-700 dark:text-gray-300">
                Pilih Penerima Pesan *
              </label>
              <select
                required
                value={receiverId}
                onChange={(e) => setReceiverId(e.target.value)}
                className="mt-1 w-full rounded-xl border border-gray-200 bg-white p-2.5 text-xs text-gray-900 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              >
                <option value="">-- Pilih Anggota Tim / Penerima --</option>
                {contacts.map((c) => (
                  <option key={c.id} value={c.id}>
                    {c.fullName} — {c.jobTitle || "Member"} ({c.companyName || "Perusahaan"}{" "}
                    [{c.relationshipLabel || (c.isSameCompany ? "Internal" : "Lintas Perusahaan")}])
                  </option>
                ))}
              </select>
            </div>

            {/* Field 2: Subjek Pesan (Aturan 4) */}
            <div>
              <label className="block text-xs font-bold text-gray-700 dark:text-gray-300">
                Subjek Pesan *
              </label>
              <Input
                required
                placeholder="cth. Koordinasi Pengerjaan Modul API &amp; Penagihan"
                value={subject}
                onChange={(e) => setSubject(e.target.value)}
                className="mt-1 text-xs"
              />
            </div>

            {/* Field 3: Isi Pesan (Aturan 4) */}
            <div>
              <label className="block text-xs font-bold text-gray-700 dark:text-gray-300">
                Isi Pesan / Komunikasi *
              </label>
              <textarea
                required
                rows={4}
                placeholder="Tuliskan isi pesan, instruksi kerja, koordinasi teknis, atau keterangan lengkap..."
                value={content}
                onChange={(e) => setContent(e.target.value)}
                className="mt-1 w-full rounded-xl border border-gray-200 bg-white p-3 text-xs text-gray-900 dark:border-gray-700 dark:bg-gray-800 dark:text-white"
              />
            </div>

            {/* Field 4: Lampiran Berkas (Aturan 4 & 5) */}
            <div>
              <label className="block text-xs font-bold text-gray-700 dark:text-gray-300">
                Lampiran Berkas (Opsional)
              </label>
              <p className="text-[10px] text-gray-500 dark:text-gray-400 mt-0.5">
                Berkas akan disimpan aman dalam folder profil pengguna Anda (maksimal {maxUploadSizeMb} MB).
              </p>

              <div className="mt-1.5 flex items-center gap-3">
                <label className="flex items-center gap-2 rounded-xl border border-gray-200 bg-gray-50 px-3 py-2 text-xs font-semibold text-gray-700 hover:bg-gray-100 cursor-pointer dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300">
                  <Paperclip className="h-4 w-4 text-indigo-600" />
                  <span>Pilih Berkas Lampiran</span>
                  <input
                    type="file"
                    className="hidden"
                    onChange={(e) => {
                      const f = e.target.files?.[0];
                      if (f) {
                        if (f.size > maxUploadSizeBytes) {
                          toast.error(`Ukuran file "${f.name}" (${formatFileSize(f.size)}) melebihi batas maksimal ${maxUploadSizeMb} MB yang diizinkan.`);
                          e.target.value = "";
                          return;
                        }
                        setAttachmentFile(f);
                        if (f.type.startsWith("image/")) {
                          setAttachmentPreview(URL.createObjectURL(f));
                        } else {
                          setAttachmentPreview(null);
                        }
                      }
                    }}
                  />
                </label>

                {attachmentFile && (
                  <div className="flex items-center gap-2 rounded-xl bg-indigo-50 px-3 py-1.5 text-xs text-indigo-900 dark:bg-indigo-950/50 dark:text-indigo-200 truncate">
                    <span className="truncate font-semibold">{attachmentFile.name}</span>
                    <span className="text-[10px] text-gray-500">
                      ({formatFileSize(attachmentFile.size)})
                    </span>
                    <button
                      type="button"
                      onClick={() => {
                        setAttachmentFile(null);
                        setAttachmentPreview(null);
                      }}
                      className="text-gray-400 hover:text-rose-500 ml-1"
                    >
                      <X className="h-3.5 w-3.5" />
                    </button>
                  </div>
                )}
              </div>

              {attachmentPreview && (
                <div className="mt-2.5">
                  <img
                    src={attachmentPreview}
                    alt="Pratinjau Foto"
                    className="h-24 w-auto rounded-xl border border-gray-200 object-cover shadow-xs dark:border-gray-700"
                  />
                </div>
              )}
            </div>

            {/* Action Buttons */}
            <div className="flex items-center justify-end gap-2 border-t border-gray-100 pt-3 dark:border-gray-800">
              <Button
                type="button"
                variant="outline"
                onClick={() => setNewMsgModalOpen(false)}
                disabled={sendMessageMutation.isPending}
                className="text-xs"
              >
                Batal
              </Button>
              <Button
                type="submit"
                disabled={sendMessageMutation.isPending || !receiverId || !subject.trim() || !content.trim()}
                className="bg-indigo-600 text-white hover:bg-indigo-700 font-bold text-xs shadow-md shadow-indigo-500/20"
              >
                {sendMessageMutation.isPending ? "Mengirim Pesan..." : "Kirim Pesan Sekarang"}
              </Button>
            </div>
          </form>
        </DialogContent>
      </Dialog>

      {/* 4. Lightbox Modal for Full Image View */}
      <Dialog open={!!lightboxImageUrl} onOpenChange={(open) => !open && setLightboxImageUrl(null)}>
        <DialogContent className="max-w-3xl bg-white p-5 dark:bg-gray-900 rounded-2xl">
          <DialogHeader className="border-b border-gray-100 pb-3 dark:border-gray-800 flex justify-between items-center">
            <DialogTitle className="text-sm font-bold text-gray-900 dark:text-white flex items-center gap-2">
              <ImageIcon className="h-4 w-4 text-indigo-600" />
              Foto Lampiran Pesan
            </DialogTitle>
          </DialogHeader>
          <div className="mt-3 flex justify-center overflow-auto max-h-[75vh]">
            {lightboxImageUrl && (
              <img
                src={lightboxImageUrl}
                alt="Foto Lampiran Penuh"
                className="rounded-xl object-contain max-h-[70vh] shadow-lg border border-gray-200 dark:border-gray-800"
              />
            )}
          </div>
        </DialogContent>
      </Dialog>
    </div>
  );
}
