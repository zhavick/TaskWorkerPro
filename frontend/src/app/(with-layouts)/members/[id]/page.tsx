"use client";

import React, { useState } from "react";
import { useParams, useRouter } from "next/navigation";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import {
  ArrowLeft,
  Building,
  Sparkles,
  KeyRound,
  Edit3,
  Loader2,
  Check,
  AlertCircle,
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
import {
  AVATAR_COLORS,
  GENDER_OPTIONS,
  RELIGION_OPTIONS,
} from "../../profile/profile-constants";
import {
  PublicProfileView,
  type PublicProfileData,
} from "@/components/profile/public-profile-view";

export default function MemberSpecialProfilePage() {
  const params = useParams();
  const router = useRouter();
  const queryClient = useQueryClient();
  const memberId = params.id as string;

  // Edit Modal State
  const [isEditOpen, setIsEditOpen] = useState(false);
  const [editFullName, setEditFullName] = useState("");
  const [editEmail, setEditEmail] = useState("");
  const [editRole, setEditRole] = useState<"Member" | "DataPurgeAdmin" | "Administrator">(
    "Member"
  );
  const [editJobTitle, setEditJobTitle] = useState("");
  const [editPhoneNumber, setEditPhoneNumber] = useState("");
  const [editGender, setEditGender] = useState("");
  const [editReligion, setEditReligion] = useState("");
  const [editHobby, setEditHobby] = useState("");
  const [editAvatarColor, setEditAvatarColor] = useState("#6366F1");
  const [editCompanyId, setEditCompanyId] = useState<number | undefined>(undefined);

  // Reset Password Modal State
  const [isResetOpen, setIsResetOpen] = useState(false);
  const [newPassword, setNewPassword] = useState("");

  // Current logged in user info (from localStorage)
  const [currentUser, setCurrentUser] = useState<any>(null);

  React.useEffect(() => {
    try {
      const stored = localStorage.getItem("user_profile");
      if (stored) setCurrentUser(JSON.parse(stored));
    } catch {}
  }, []);

  const isAdmin =
    currentUser?.roles?.includes("Administrator") ||
    currentUser?.email === "admin@trackerkerja.local" ||
    currentUser?.id === "usr-superadmin";

  // Fetch Companies for Admin re-assignment
  const { data: companies = [] } = useQuery<any[]>({
    queryKey: ["masterCompaniesForMemberDetail"],
    queryFn: async () => {
      const res = await apiClient.get("/companies");
      return res.data?.data || [];
    },
    enabled: isAdmin,
  });

  // Fetch Member Details
  const {
    data: memberData,
    isLoading,
    error,
  } = useQuery<PublicProfileData>({
    queryKey: ["memberDetailSpecial", memberId],
    queryFn: async () => {
      const res = await apiClient.get(`/members/${memberId}`);
      return res.data.data;
    },
    enabled: !!memberId,
  });

  // Mutation: Update Member
  const updateMemberMutation = useMutation({
    mutationFn: async () => {
      const res = await apiClient.put(`/members/${memberId}`, {
        fullName: editFullName.trim(),
        email: isAdmin ? editEmail.trim() || undefined : undefined,
        jobTitle: editJobTitle.trim(),
        phoneNumber: editPhoneNumber.trim() || null,
        gender: editGender.trim(),
        religion: editReligion.trim(),
        hobby: editHobby.trim(),
        avatarColor: editAvatarColor,
        companyId: isAdmin && editCompanyId ? editCompanyId : undefined,
        role: isAdmin && memberId !== "usr-superadmin" ? editRole : undefined,
        canPurgeData:
          isAdmin && memberId !== "usr-superadmin"
            ? editRole === "DataPurgeAdmin"
            : undefined,
      });
      return res.data;
    },
    onSuccess: (data) => {
      toast.success(data.message || "Data profil berhasil diperbarui!");
      setIsEditOpen(false);
      queryClient.invalidateQueries({ queryKey: ["memberDetailSpecial", memberId] });
      queryClient.invalidateQueries({ queryKey: ["publicUserProfile", memberId] });
      queryClient.invalidateQueries({ queryKey: ["membersList"] });
    },
    onError: (err: any) => {
      toast.error(err.response?.data?.message || "Gagal memperbarui data profil anggota");
    },
  });

  // Mutation: Reset Password
  const resetPasswordMutation = useMutation({
    mutationFn: async () => {
      const res = await apiClient.post(`/members/${memberId}/reset-password`, {
        newPassword,
      });
      return res.data;
    },
    onSuccess: (data) => {
      toast.success(data.message || "Kata sandi berhasil direset!");
      setIsResetOpen(false);
      setNewPassword("");
    },
    onError: (err: any) => {
      toast.error(err.response?.data?.message || "Gagal mereset kata sandi");
    },
  });

  const openEditModal = () => {
    if (memberData) {
      setEditFullName(memberData.fullName);
      setEditEmail(memberData.email);
      setEditCompanyId(memberData.companyId ?? undefined);
      if (
        memberData.roles?.includes("Administrator") ||
        memberData.id === "usr-superadmin"
      ) {
        setEditRole("Administrator");
      } else if (memberData.roles?.includes("DataPurgeAdmin")) {
        setEditRole("DataPurgeAdmin");
      } else {
        setEditRole("Member");
      }
      setEditJobTitle(memberData.jobTitle);
      setEditPhoneNumber(memberData.phoneNumber || "");
      setEditGender(memberData.gender || "");
      setEditReligion(memberData.religion || "");
      setEditHobby(memberData.hobby || "");
      setEditAvatarColor(memberData.avatarColor || "#6366F1");
      setIsEditOpen(true);
    }
  };

  const generateRandomPassword = () => {
    const chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789!@#$%";
    let gen = "K3rja!";
    for (let i = 0; i < 6; i++) {
      gen += chars.charAt(Math.floor(Math.random() * chars.length));
    }
    setNewPassword(gen);
  };

  if (isLoading) {
    return (
      <div className="flex h-96 items-center justify-center">
        <div className="text-center space-y-3">
          <Loader2 className="mx-auto h-8 w-8 animate-spin text-indigo-600" />
          <p className="text-xs text-gray-500 font-medium">
            Memuat profil lengkap anggota...
          </p>
        </div>
      </div>
    );
  }

  if (error || !memberData) {
    return (
      <div className="py-20 text-center space-y-4 px-4">
        <AlertCircle className="mx-auto h-12 w-12 text-rose-500" />
        <h2 className="text-lg font-bold text-gray-900 dark:text-white">
          Profil Anggota Tidak Ditemukan
        </h2>
        <p className="text-xs text-gray-500 max-w-md mx-auto">
          Anggota ini tidak terdaftar, telah dihapus, atau Anda tidak memiliki hak akses
          multi-tenant untuk melihat data ini.
        </p>
        <Button
          onClick={() => router.push("/members")}
          className="gap-2 bg-indigo-600 text-white text-xs font-semibold"
        >
          <ArrowLeft className="h-4 w-4" />
          Kembali ke Direktori Tim
        </Button>
      </div>
    );
  }

  const adminActions = (
    <>
      {(memberData.canManage ?? true) && (isAdmin || currentUser?.id === memberId) && (
        <Button
          size="sm"
          variant="outline"
          onClick={openEditModal}
          className="gap-1.5 text-xs text-primary-500 border-primary-500/30 hover:bg-primary-50 dark:border-primary-500/30 dark:text-primary-400"
        >
          <Edit3 className="h-3.5 w-3.5" />
          <span>Edit Profil</span>
        </Button>
      )}

      {(memberData.canManage ?? true) && isAdmin && (
        <Button
          size="sm"
          variant="outline"
          onClick={() => {
            setNewPassword("");
            setIsResetOpen(true);
          }}
          className="gap-1.5 text-xs text-amber-600 border-amber-200 hover:bg-amber-50 dark:border-amber-900/40 dark:text-amber-400"
        >
          <KeyRound className="h-3.5 w-3.5" />
          <span>Reset Sandi</span>
        </Button>
      )}
    </>
  );

  return (
    <>
      <PublicProfileView
        profileData={memberData}
        currentUserId={currentUser?.id}
        backHref="/members"
        backLabel="Direktori Tim"
        headerTitle="Profil Spesial Anggota"
        breadcrumbItems={[
          { href: "/", label: "Home" },
          { href: "/members", label: "Members" },
          { href: `/members/${memberId}`, label: memberData.fullName },
        ]}
        extraActions={adminActions}
      />

      {/* MODAL EDIT PROFIL ANGGOTA */}
      <Dialog isOpen={isEditOpen} onOpenChange={setIsEditOpen}>
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="text-base font-bold text-gray-900 dark:text-white flex items-center gap-2">
              <Edit3 className="h-5 w-5 text-indigo-600" />
              <span>Edit Profil Anggota</span>
            </DialogTitle>
          </DialogHeader>

          <form
            onSubmit={(e) => {
              e.preventDefault();
              updateMemberMutation.mutate();
            }}
            className="space-y-4 py-2"
          >
            <div className="space-y-1">
              <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                Nama Lengkap *
              </label>
              <Input
                value={editFullName}
                onChange={(e) => setEditFullName(e.target.value)}
                required
                className="text-xs"
              />
            </div>

            {isAdmin && (
              <div className="space-y-1">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Email *
                </label>
                <Input
                  type="email"
                  value={editEmail}
                  onChange={(e) => setEditEmail(e.target.value)}
                  required
                  className="text-xs"
                />
              </div>
            )}

            {isAdmin && memberId !== "usr-superadmin" && (
              <div className="space-y-1">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Hak Akses
                </label>
                <select
                  value={editRole}
                  onChange={(e) =>
                    setEditRole(
                      e.target.value as "Member" | "DataPurgeAdmin" | "Administrator"
                    )
                  }
                  className="w-full text-xs rounded-xl border border-gray-300 bg-white p-2.5 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                >
                  <option value="Member">Pengguna Biasa (Member)</option>
                  <option value="DataPurgeAdmin">
                    Admin Pembersihan Data (terbatas cleaning & purging)
                  </option>
                  <option value="Administrator">Administrator Penuh</option>
                </select>
              </div>
            )}

            {isAdmin && companies.length > 0 && (
              <div className="space-y-1">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                  <Building className="h-3.5 w-3.5 text-indigo-500" />
                  Perusahaan / Tenant Tujuan
                </label>
                <select
                  value={editCompanyId ?? memberData?.companyId ?? ""}
                  onChange={(e) => setEditCompanyId(Number(e.target.value))}
                  className="w-full text-xs font-medium rounded-xl border border-gray-300 bg-white p-2.5 text-gray-800 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                >
                  {companies.map((c: any) => (
                    <option key={c.id} value={c.id}>
                      [{c.code}] {c.name}
                    </option>
                  ))}
                </select>
                <p className="text-[10px] text-gray-400">
                  Memindahkan anggota ini akan otomatis menyelaraskan seluruh daftar
                  tugasnya ke perusahaan tujuan.
                </p>
              </div>
            )}

            <div className="space-y-1">
              <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                Jabatan / Spesialisasi *
              </label>
              <Input
                value={editJobTitle}
                onChange={(e) => setEditJobTitle(e.target.value)}
                required
                className="text-xs"
              />
            </div>

            <div className="space-y-1">
              <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                Nomor WhatsApp / Telepon
              </label>
              <Input
                value={editPhoneNumber}
                onChange={(e) => setEditPhoneNumber(e.target.value)}
                placeholder="+62 812-..."
                className="text-xs"
              />
            </div>

            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-1">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Jenis Kelamin
                </label>
                <select
                  value={editGender}
                  onChange={(e) => setEditGender(e.target.value)}
                  className="w-full text-xs rounded-xl border border-gray-300 bg-white p-2.5 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                >
                  <option value="">-- Pilih --</option>
                  {GENDER_OPTIONS.map((g) => (
                    <option key={g.value} value={g.value}>
                      {g.label}
                    </option>
                  ))}
                </select>
              </div>

              <div className="space-y-1">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Agama
                </label>
                <select
                  value={editReligion}
                  onChange={(e) => setEditReligion(e.target.value)}
                  className="w-full text-xs rounded-xl border border-gray-300 bg-white p-2.5 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                >
                  <option value="">-- Pilih --</option>
                  {RELIGION_OPTIONS.map((r) => (
                    <option key={r} value={r}>
                      {r}
                    </option>
                  ))}
                </select>
              </div>
            </div>

            <div className="space-y-1">
              <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                Hobi
              </label>
              <Input
                value={editHobby}
                onChange={(e) => setEditHobby(e.target.value)}
                placeholder="contoh: Membaca, Olahraga, Coding"
                className="text-xs"
              />
            </div>

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                Pilih Warna Aksen Avatar:
              </label>
              <div className="grid grid-cols-8 gap-2">
                {AVATAR_COLORS.map((col) => {
                  const isSelected =
                    editAvatarColor.toLowerCase() === col.value.toLowerCase();
                  return (
                    <button
                      key={col.value}
                      type="button"
                      onClick={() => setEditAvatarColor(col.value)}
                      style={{ backgroundColor: col.value }}
                      className="size-7 rounded-lg flex items-center justify-center text-white shadow-2xs hover:scale-110 transition"
                    >
                      {isSelected && <Check className="h-3.5 w-3.5 stroke-[3]" />}
                    </button>
                  );
                })}
              </div>
            </div>

            <DialogFooter className="pt-2">
              <Button
                size="sm"
                variant="outline"
                type="button"
                onClick={() => setIsEditOpen(false)}
                className="text-xs"
              >
                Batal
              </Button>
              <Button
                size="sm"
                type="submit"
                disabled={updateMemberMutation.isPending}
                className="bg-indigo-600 text-white text-xs font-semibold"
              >
                {updateMemberMutation.isPending ? "Menyimpan..." : "Simpan Perubahan"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>

      {/* MODAL RESET SANDI (ADMIN ONLY) */}
      <Dialog isOpen={isResetOpen} onOpenChange={setIsResetOpen}>
        <DialogContent className="max-w-md">
          <DialogHeader>
            <DialogTitle className="text-base font-bold text-gray-900 dark:text-white flex items-center gap-2">
              <KeyRound className="h-5 w-5 text-indigo-600" />
              <span>Reset Kata Sandi Anggota</span>
            </DialogTitle>
          </DialogHeader>

          <form
            onSubmit={(e) => {
              e.preventDefault();
              if (!newPassword || newPassword.length < 6) {
                toast.error("Kata sandi minimal 6 karakter.");
                return;
              }
              resetPasswordMutation.mutate();
            }}
            className="space-y-4 py-2"
          >
            <p className="text-xs text-gray-500">
              Reset kredensial masuk untuk <strong>{memberData.fullName}</strong> (
              {memberData.email}).
            </p>

            <div className="space-y-1.5">
              <div className="flex items-center justify-between">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Kata Sandi Baru
                </label>
                <button
                  type="button"
                  onClick={generateRandomPassword}
                  className="text-[11px] font-bold text-indigo-600 hover:text-indigo-700 flex items-center gap-1"
                >
                  <Sparkles className="h-3 w-3" />
                  Buat Acak
                </button>
              </div>

              <Input
                type="text"
                placeholder="Kata sandi baru (min. 6 karakter)..."
                value={newPassword}
                onChange={(e) => setNewPassword(e.target.value)}
                required
                className="text-xs font-mono"
              />
            </div>

            <DialogFooter className="pt-2">
              <Button
                size="sm"
                variant="outline"
                type="button"
                onClick={() => setIsResetOpen(false)}
                className="text-xs"
              >
                Batal
              </Button>
              <Button
                size="sm"
                type="submit"
                disabled={resetPasswordMutation.isPending}
                className="bg-indigo-600 text-white text-xs font-semibold"
              >
                {resetPasswordMutation.isPending ? "Mereset..." : "Reset Sandi"}
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>
    </>
  );
}
