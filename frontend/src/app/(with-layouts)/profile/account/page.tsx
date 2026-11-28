"use client";

import React, { useState, useEffect } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import {
  User,
  Mail,
  Briefcase,
  Phone,
  Save,
  RotateCcw,
  Palette,
  Sparkles,
  ShieldCheck,
  Building,
  Calendar,
  Lock,
  Check,
  CheckCircle2,
  AlertCircle,
  Loader2,
  ArrowRight,
  Camera,
  Upload,
  Trash2,
  Image as ImageIcon,
  Heart,
  BookOpen,
  Users,
} from "lucide-react";
import { Button } from "@/components/tailgrids/core/button";
import { Input } from "@/components/tailgrids/core/input";
import { toast } from "sonner";
import Link from "next/link";
import {
  AVATAR_COLORS,
  COVER_PRESETS,
  GENDER_OPTIONS,
  RELIGION_OPTIONS,
  getCoverGradientClass,
  getInitials,
  resolveCoverPreset,
} from "../profile-constants";
import type { UserProfileResponse } from "../layout";

export default function AccountPage() {
  const queryClient = useQueryClient();

  const { data: profile, isLoading } = useQuery<UserProfileResponse>({
    queryKey: ["user-profile"],
    queryFn: async () => {
      const response = await apiClient.get("/profile");
      return response.data.data;
    },
  });

  // Form State
  const [fullName, setFullName] = useState("");
  const [jobTitle, setJobTitle] = useState("");
  const [phoneNumber, setPhoneNumber] = useState("");
  const [gender, setGender] = useState("");
  const [religion, setReligion] = useState("");
  const [hobby, setHobby] = useState("");
  const [avatarColor, setAvatarColor] = useState("#6366F1");
  const [coverPictureUrl, setCoverPictureUrl] = useState("awan");
  const [customCoverUrl, setCustomCoverUrl] = useState("");
  const [isCustomCover, setIsCustomCover] = useState(false);
  const [currentAvatarUrl, setCurrentAvatarUrl] = useState<string | null>(null);

  // Upload States & Refs
  const [isUploadingAvatar, setIsUploadingAvatar] = useState(false);
  const [isUploadingCover, setIsUploadingCover] = useState(false);
  const avatarInputRef = React.useRef<HTMLInputElement>(null);
  const coverInputRef = React.useRef<HTMLInputElement>(null);

  const handleAvatarUpload = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;

    if (file.size > 5 * 1024 * 1024) {
      toast.error("Ukuran file foto profil maksimal 5MB.");
      return;
    }

    const formData = new FormData();
    formData.append("file", file);

    setIsUploadingAvatar(true);
    try {
      const res = await apiClient.post("/profile/avatar", formData, {
        headers: {
          "Content-Type": "multipart/form-data",
        },
      });
      const newUrl = res.data?.url;
      if (newUrl) {
        setCurrentAvatarUrl(newUrl);
        if (typeof window !== "undefined") {
          try {
            const stored = localStorage.getItem("user_profile");
            if (stored) {
              const parsed = JSON.parse(stored);
              parsed.profilePictureUrl = newUrl;
              localStorage.setItem("user_profile", JSON.stringify(parsed));
              window.dispatchEvent(new Event("profile-updated"));
            }
          } catch { /* ignore */ }
        }
      }
      toast.success(res.data?.message || "Foto profil berhasil diperbarui!");
      queryClient.invalidateQueries({ queryKey: ["user-profile"] });
      queryClient.invalidateQueries({ queryKey: ["currentUserProfile"] });
    } catch (err: any) {
      toast.error(err?.response?.data?.message || "Gagal mengunggah foto profil.");
    } finally {
      setIsUploadingAvatar(false);
      if (avatarInputRef.current) avatarInputRef.current.value = "";
    }
  };

  const handleRemoveAvatar = async () => {
    try {
      await apiClient.put("/profile", {
        fullName: fullName.trim() || profile?.fullName,
        jobTitle: jobTitle.trim() || profile?.jobTitle,
        avatarColor,
        phoneNumber: phoneNumber.trim() || null,
        coverPictureUrl: profile?.coverPictureUrl || null,
        profilePictureUrl: "",
      });
      setCurrentAvatarUrl(null);
      if (typeof window !== "undefined") {
        try {
          const stored = localStorage.getItem("user_profile");
          if (stored) {
            const parsed = JSON.parse(stored);
            parsed.profilePictureUrl = null;
            localStorage.setItem("user_profile", JSON.stringify(parsed));
            window.dispatchEvent(new Event("profile-updated"));
          }
        } catch { /* ignore */ }
      }
      toast.success("Foto profil telah dihapus.");
      queryClient.invalidateQueries({ queryKey: ["user-profile"] });
      queryClient.invalidateQueries({ queryKey: ["currentUserProfile"] });
    } catch (err: any) {
      toast.error("Gagal menghapus foto profil.");
    }
  };

  const handleCoverUpload = async (e: React.ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0];
    if (!file) return;

    if (file.size > 10 * 1024 * 1024) {
      toast.error("Ukuran file banner cover maksimal 10MB.");
      return;
    }

    const formData = new FormData();
    formData.append("file", file);

    setIsUploadingCover(true);
    try {
      const res = await apiClient.post("/profile/cover", formData, {
        headers: {
          "Content-Type": "multipart/form-data",
        },
      });
      const newUrl = res.data?.url;
      toast.success(res.data?.message || "Banner sampul berhasil diperbarui!");
      setIsCustomCover(true);
      setCustomCoverUrl(newUrl || "");
      if (newUrl && typeof window !== "undefined") {
        try {
          const stored = localStorage.getItem("user_profile");
          if (stored) {
            const parsed = JSON.parse(stored);
            parsed.coverPictureUrl = newUrl;
            localStorage.setItem("user_profile", JSON.stringify(parsed));
            window.dispatchEvent(new Event("profile-updated"));
          }
        } catch { /* ignore */ }
      }
      queryClient.invalidateQueries({ queryKey: ["user-profile"] });
      queryClient.invalidateQueries({ queryKey: ["currentUserProfile"] });
    } catch (err: any) {
      toast.error(err?.response?.data?.message || "Gagal mengunggah banner cover.");
    } finally {
      setIsUploadingCover(false);
      if (coverInputRef.current) coverInputRef.current.value = "";
    }
  };

  // Sync state when profile loads
  useEffect(() => {
    if (profile) {
      setFullName(profile.fullName || "");
      setJobTitle(profile.jobTitle || "");
      setPhoneNumber(profile.phoneNumber || "");
      setGender(profile.gender || "");
      setReligion(profile.religion || "");
      setHobby(profile.hobby || "");
      setAvatarColor(profile.avatarColor || "#6366F1");
      setCurrentAvatarUrl(profile.profilePictureUrl || null);

      const cover = profile.coverPictureUrl || "awan";
      const resolvedPreset = resolveCoverPreset(cover);
      if (resolvedPreset && !cover.startsWith("http") && !cover.startsWith("/uploads")) {
        setCoverPictureUrl(resolvedPreset.id);
        setIsCustomCover(false);
      } else {
        setCustomCoverUrl(cover);
        setIsCustomCover(true);
      }
    }
  }, [profile]);

  // Check if form is dirty
  const resolvedProfilePresetId = resolveCoverPreset(profile?.coverPictureUrl)?.id || "awan";
  const isDirty =
    profile &&
    (fullName !== (profile.fullName || "") ||
      jobTitle !== (profile.jobTitle || "") ||
      phoneNumber !== (profile.phoneNumber || "") ||
      gender !== (profile.gender || "") ||
      religion !== (profile.religion || "") ||
      hobby !== (profile.hobby || "") ||
      avatarColor !== (profile.avatarColor || "#6366F1") ||
      currentAvatarUrl !== (profile.profilePictureUrl || null) ||
      (isCustomCover
        ? customCoverUrl !== (profile.coverPictureUrl || "")
        : coverPictureUrl !== resolvedProfilePresetId));

  const updateProfileMutation = useMutation({
    mutationFn: async () => {
      const activeCover = isCustomCover ? customCoverUrl.trim() : coverPictureUrl;
      const payload = {
        fullName: fullName.trim(),
        jobTitle: jobTitle.trim(),
        avatarColor,
        phoneNumber: phoneNumber.trim() || null,
        gender: gender.trim(),
        religion: religion.trim(),
        hobby: hobby.trim(),
        coverPictureUrl: activeCover || null,
        profilePictureUrl: currentAvatarUrl || null,
      };
      const response = await apiClient.put("/profile", payload);
      return response.data;
    },
    onSuccess: () => {
      toast.success("Profil Anda berhasil diperbarui!");
      if (typeof window !== "undefined") {
        try {
          const stored = localStorage.getItem("user_profile");
          if (stored) {
            const parsed = JSON.parse(stored);
            parsed.fullName = fullName.trim();
            parsed.jobTitle = jobTitle.trim();
            parsed.avatarColor = avatarColor;
            parsed.phoneNumber = phoneNumber.trim() || null;
            parsed.gender = gender.trim() || null;
            parsed.religion = religion.trim() || null;
            parsed.hobby = hobby.trim() || null;
            parsed.profilePictureUrl = currentAvatarUrl || null;
            parsed.coverPictureUrl = isCustomCover ? customCoverUrl.trim() : coverPictureUrl;
            localStorage.setItem("user_profile", JSON.stringify(parsed));
            window.dispatchEvent(new Event("profile-updated"));
          }
        } catch {
          // ignore
        }
      }
      queryClient.invalidateQueries({ queryKey: ["user-profile"] });
      queryClient.invalidateQueries({ queryKey: ["currentUserProfile"] });
    },
    onError: (error: any) => {
      toast.error(
        error?.response?.data?.message || "Gagal memperbarui data profil."
      );
    },
  });

  const handleReset = () => {
    if (profile) {
      setFullName(profile.fullName || "");
      setJobTitle(profile.jobTitle || "");
      setPhoneNumber(profile.phoneNumber || "");
      setGender(profile.gender || "");
      setReligion(profile.religion || "");
      setHobby(profile.hobby || "");
      setAvatarColor(profile.avatarColor || "#6366F1");
      setCurrentAvatarUrl(profile.profilePictureUrl || null);
      const cover = profile.coverPictureUrl || "awan";
      const resolvedPreset = resolveCoverPreset(cover);
      if (resolvedPreset && !cover.startsWith("http") && !cover.startsWith("/uploads")) {
        setCoverPictureUrl(resolvedPreset.id);
        setIsCustomCover(false);
      } else {
        setCustomCoverUrl(cover);
        setIsCustomCover(true);
      }
    }
  };

  const handleFormSubmit = (e: React.FormEvent) => {
    e.preventDefault();
    if (!fullName.trim()) {
      toast.error("Nama lengkap tidak boleh kosong.");
      return;
    }
    updateProfileMutation.mutate();
  };

  const activeCoverClass = isCustomCover
    ? COVER_PRESETS[0].gradient
    : getCoverGradientClass(coverPictureUrl);

  const initials = getInitials(fullName || profile?.fullName || "User");

  return (
    <form onSubmit={handleFormSubmit} className="space-y-6">
      {/* 12-Column Responsive Layout */}
      <div className="grid grid-cols-1 lg:grid-cols-12 gap-6 items-start">
        {/* Left Column (8 Kolom): Main Personal Data & Visual Pickers */}
        <div className="lg:col-span-8 space-y-6">
          {/* Card 1: Identitas Pribadi */}
          <div className="rounded-2xl border border-card-border bg-card-surface-area p-5 sm:p-6 shadow-sm space-y-5">
            <div className="flex items-center gap-3 pb-3 border-b border-card-border">
              <div className="flex size-9 items-center justify-center rounded-lg bg-indigo-50 text-indigo-600 dark:bg-indigo-950/60 dark:text-indigo-400">
                <User className="h-5 w-5" />
              </div>
              <div>
                <h3 className="text-base font-bold text-gray-900 dark:text-white">
                  Identitas & Informasi Akun
                </h3>
                <p className="text-xs text-gray-500 dark:text-gray-400">
                  Data utama yang ditampilkan pada kartu tugas dan direktori tim
                </p>
              </div>
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-4">
              {/* Full Name */}
              <div className="space-y-1.5 sm:col-span-2">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                  <User className="h-3.5 w-3.5 text-indigo-500" />
                  Nama Lengkap <span className="text-rose-500">*</span>
                </label>
                <Input
                  value={fullName}
                  onChange={(e) => setFullName(e.target.value)}
                  placeholder="Masukkan nama lengkap"
                  required
                  className="w-full text-sm font-medium"
                />
              </div>

              {/* Email (Readonly) */}
              <div className="space-y-1.5 sm:col-span-2">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center justify-between">
                  <span className="flex items-center gap-1.5">
                    <Mail className="h-3.5 w-3.5 text-indigo-500" />
                    Alamat Email Terdaftar
                  </span>
                  <span className="text-[11px] text-gray-400 flex items-center gap-1">
                    <Lock className="h-3 w-3" /> Permanen
                  </span>
                </label>
                <div className="relative">
                  <Input
                    value={profile?.email || ""}
                    readOnly
                    disabled
                    className="w-full text-sm bg-gray-100 text-gray-500 dark:bg-gray-800 dark:text-gray-400 cursor-not-allowed"
                  />
                </div>
                <p className="text-[11px] text-gray-400 dark:text-gray-500">
                  Alamat email digunakan sebagai kredensial login utama dan notifikasi sistem.
                </p>
              </div>

              {/* Job Title / Specialization */}
              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                  <Briefcase className="h-3.5 w-3.5 text-indigo-500" />
                  Spesialisasi / Jabatan <span className="text-rose-500">*</span>
                </label>
                <Input
                  value={jobTitle}
                  onChange={(e) => setJobTitle(e.target.value)}
                  placeholder="contoh: Senior Frontend Engineer"
                  required
                  className="w-full text-sm font-medium"
                />
              </div>

              {/* Phone / WhatsApp */}
              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                  <Phone className="h-3.5 w-3.5 text-indigo-500" />
                  Nomor WhatsApp / Kontak
                </label>
                <Input
                  value={phoneNumber}
                  onChange={(e) => setPhoneNumber(e.target.value)}
                  placeholder="contoh: +62 812-3456-7890"
                  className="w-full text-sm font-medium"
                />
              </div>

              {/* Sub-Header: Data Pribadi */}
              <div className="sm:col-span-2 pt-2 border-t border-card-border/70">
                <p className="text-xs font-bold uppercase tracking-wider text-gray-500 dark:text-gray-400">
                  Data Pribadi
                </p>
              </div>

              {/* Jenis Kelamin */}
              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                  <Users className="h-3.5 w-3.5 text-indigo-500" />
                  Jenis Kelamin
                </label>
                <div className="grid grid-cols-2 gap-2">
                  {GENDER_OPTIONS.map((opt) => {
                    const isSelected = gender === opt.value;
                    return (
                      <button
                        key={opt.value}
                        type="button"
                        onClick={() => setGender(isSelected ? "" : opt.value)}
                        className={`flex items-center justify-center gap-1.5 rounded-xl border px-3 py-2 text-xs font-semibold transition-all ${
                          isSelected
                            ? "border-indigo-600 bg-indigo-50 text-indigo-700 shadow-xs dark:border-indigo-400 dark:bg-indigo-950/60 dark:text-indigo-300"
                            : "border-gray-200 bg-white text-gray-600 hover:bg-gray-50 dark:border-gray-700 dark:bg-gray-800/60 dark:text-gray-300 dark:hover:bg-gray-800"
                        }`}
                      >
                        {isSelected && <Check className="h-3.5 w-3.5 shrink-0" />}
                        <span>{opt.label}</span>
                      </button>
                    );
                  })}
                </div>
              </div>

              {/* Agama */}
              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                  <BookOpen className="h-3.5 w-3.5 text-indigo-500" />
                  Agama
                </label>
                <select
                  value={religion}
                  onChange={(e) => setReligion(e.target.value)}
                  className="w-full h-10 rounded-xl border border-gray-300 bg-white px-3 text-sm font-medium text-gray-800 focus:border-indigo-500 focus:outline-none focus:ring-2 focus:ring-indigo-500/20 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                >
                  <option value="">-- Pilih Agama --</option>
                  {RELIGION_OPTIONS.map((rel) => (
                    <option key={rel} value={rel}>
                      {rel}
                    </option>
                  ))}
                  {religion && !RELIGION_OPTIONS.includes(religion as any) && (
                    <option value={religion}>{religion}</option>
                  )}
                </select>
              </div>

              {/* Hobi */}
              <div className="space-y-1.5 sm:col-span-2">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                  <Heart className="h-3.5 w-3.5 text-indigo-500" />
                  Hobi & Minat
                </label>
                <Input
                  value={hobby}
                  onChange={(e) => setHobby(e.target.value)}
                  placeholder="contoh: Membaca, Bersepeda, Fotografi, Ngoding"
                  className="w-full text-sm font-medium"
                />
                <p className="text-[11px] text-gray-400 dark:text-gray-500">
                  Pisahkan beberapa hobi dengan tanda koma (,) untuk ditampilkan sebagai label di profil Anda.
                </p>
              </div>
            </div>
          </div>

          {/* Card 2: Foto Profil & Warna Aksen Avatar */}
          <div className="rounded-2xl border border-card-border bg-card-surface-area p-5 sm:p-6 shadow-sm space-y-5">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between pb-4 border-b border-card-border gap-4">
              <div className="flex items-center gap-3">
                <div className="flex size-9 items-center justify-center rounded-lg bg-pink-50 text-pink-600 dark:bg-pink-950/60 dark:text-pink-400">
                  <Palette className="h-5 w-5" />
                </div>
                <div>
                  <h3 className="text-base font-bold text-gray-900 dark:text-white">
                    Foto Profil & Aksen Avatar Pengguna
                  </h3>
                  <p className="text-xs text-gray-500 dark:text-gray-400">
                    Gunakan foto personal atau inisial nama dengan palet warna aksen
                  </p>
                </div>
              </div>

              {/* Upload & Action Buttons */}
              <div className="flex items-center gap-2">
                <input
                  type="file"
                  ref={avatarInputRef}
                  onChange={handleAvatarUpload}
                  accept="image/png,image/jpeg,image/webp"
                  className="hidden"
                />
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  disabled={isUploadingAvatar}
                  onClick={() => avatarInputRef.current?.click()}
                  className="gap-1.5 text-xs font-semibold text-indigo-600 border-indigo-200 hover:bg-indigo-50 dark:border-indigo-900/40 dark:text-indigo-400"
                >
                  {isUploadingAvatar ? (
                    <>
                      <Loader2 className="h-3.5 w-3.5 animate-spin" />
                      Mengunggah...
                    </>
                  ) : (
                    <>
                      <Camera className="h-3.5 w-3.5" />
                      Unggah Foto
                    </>
                  )}
                </Button>

                {currentAvatarUrl && (
                  <Button
                    type="button"
                    variant="outline"
                    size="sm"
                    onClick={handleRemoveAvatar}
                    className="gap-1.5 text-xs text-rose-600 border-rose-200 hover:bg-rose-50 dark:border-rose-900/40 dark:text-rose-400"
                    title="Gunakan avatar inisial"
                  >
                    <Trash2 className="h-3.5 w-3.5" />
                    Hapus Foto
                  </Button>
                )}
              </div>
            </div>

            {/* Live Preview & Info Row */}
            <div className="flex items-center gap-4 p-3 rounded-xl bg-gray-50/80 dark:bg-gray-800/40 border border-card-border/60">
              {currentAvatarUrl ? (
                <img
                  src={currentAvatarUrl}
                  alt={fullName}
                  className="size-14 rounded-full ring-2 ring-indigo-500 object-cover shadow-sm shrink-0"
                />
              ) : (
                <div
                  style={{ backgroundColor: avatarColor }}
                  className="size-14 rounded-full flex items-center justify-center text-white font-extrabold text-lg shadow-sm ring-2 ring-card-border select-none shrink-0"
                >
                  {initials}
                </div>
              )}
              <div className="text-xs space-y-0.5">
                <div className="font-bold text-gray-900 dark:text-white flex items-center gap-1.5">
                  {currentAvatarUrl ? "Foto Profil Kustom Aktif" : "Avatar Inisial Aktif"}
                  <span className="text-[10px] font-normal text-gray-400">
                    (Maks. 2MB, format .png, .jpg, .webp)
                  </span>
                </div>
                <p className="text-gray-500 dark:text-gray-400">
                  {profile?.profilePictureUrl
                    ? "Foto ini ditampilkan di avatar header profil dan direktori tim."
                    : "Warna di bawah menentukan latar belakang inisial avatar Anda."}
                </p>
              </div>
            </div>

            {/* Color Swatches Grid */}
            <div className="space-y-2">
              <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                Pilih Warna Aksen Avatar Inisial:
              </label>
              <div className="grid grid-cols-4 sm:grid-cols-8 gap-3 pt-1">
                {AVATAR_COLORS.map((c) => {
                  const isSelected = avatarColor.toLowerCase() === c.value.toLowerCase();
                  return (
                    <button
                      key={c.value}
                      type="button"
                      onClick={() => setAvatarColor(c.value)}
                      title={c.name}
                      className={`group relative flex flex-col items-center gap-1.5 p-2 rounded-xl transition-all border ${
                        isSelected
                          ? "bg-gray-100 border-indigo-600 dark:bg-gray-800 dark:border-indigo-400 shadow-sm"
                          : "border-transparent hover:bg-gray-50 dark:hover:bg-gray-800/60"
                      }`}
                    >
                      <div
                        style={{ backgroundColor: c.value }}
                        className="size-8 rounded-full flex items-center justify-center text-white shadow-sm ring-2 ring-black/5 dark:ring-white/10 group-hover:scale-105 transition-transform"
                      >
                        {isSelected && <Check className="h-4 w-4 stroke-[3]" />}
                      </div>
                      <span className="text-[11px] font-medium text-gray-600 dark:text-gray-300">
                        {c.name}
                      </span>
                    </button>
                  );
                })}
              </div>
            </div>
          </div>

          {/* Card 3: Galeri Cover Banner Panoramik */}
          <div className="rounded-2xl border border-card-border bg-card-surface-area p-5 sm:p-6 shadow-sm space-y-4">
            <div className="flex flex-col sm:flex-row sm:items-center justify-between pb-3 border-b border-card-border gap-3">
              <div className="flex items-center gap-3">
                <div className="flex size-9 items-center justify-center rounded-lg bg-amber-50 text-amber-600 dark:bg-amber-950/60 dark:text-amber-400">
                  <Sparkles className="h-5 w-5" />
                </div>
                <div>
                  <h3 className="text-base font-bold text-gray-900 dark:text-white">
                    Galeri Banner Cover Panoramik
                  </h3>
                  <p className="text-xs text-gray-500 dark:text-gray-400">
                    Pilih panorama lanskap (Awan, Gunung, Perkebunan, Pantai, Kota Modern, Gurun) atau unggah banner kustom
                  </p>
                </div>
              </div>

              {/* Cover File Upload Trigger */}
              <div>
                <input
                  type="file"
                  ref={coverInputRef}
                  onChange={handleCoverUpload}
                  accept="image/png,image/jpeg,image/webp"
                  className="hidden"
                />
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  disabled={isUploadingCover}
                  onClick={() => coverInputRef.current?.click()}
                  className="gap-1.5 text-xs font-semibold text-indigo-600 border-indigo-200 hover:bg-indigo-50 dark:border-indigo-900/40 dark:text-indigo-400"
                >
                  {isUploadingCover ? (
                    <>
                      <Loader2 className="h-3.5 w-3.5 animate-spin" />
                      Mengunggah...
                    </>
                  ) : (
                    <>
                      <Upload className="h-3.5 w-3.5" />
                      Unggah File Banner
                    </>
                  )}
                </Button>
              </div>
            </div>

            {/* Presets Grid */}
            <div className="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-3">
              {COVER_PRESETS.map((preset) => {
                const isSelected = !isCustomCover && coverPictureUrl === preset.id;
                return (
                  <button
                    key={preset.id}
                    type="button"
                    onClick={() => {
                      setCoverPictureUrl(preset.id);
                      setIsCustomCover(false);
                    }}
                    className={`relative rounded-xl border p-2 text-left transition-all overflow-hidden group ${
                      isSelected
                        ? "border-indigo-600 ring-2 ring-indigo-600/30 dark:border-indigo-400"
                        : "border-card-border hover:border-gray-400 dark:hover:border-gray-600"
                    }`}
                  >
                    {/* Visual Scenic Landscape Preview */}
                    <div
                      style={{
                        backgroundImage: `url("${preset.svgDataUri}")`,
                        backgroundSize: "cover",
                        backgroundPosition: "center",
                      }}
                      className={`h-20 w-full rounded-lg bg-gradient-to-r ${preset.gradient} relative overflow-hidden flex items-end p-2 mb-2 shadow-inner transition-transform duration-300 group-hover:scale-[1.02]`}
                    >
                      <div className="absolute inset-0 bg-gradient-to-t from-black/45 via-transparent to-transparent" />
                      <span className="relative z-10 inline-flex items-center rounded-md bg-black/45 backdrop-blur-xs px-2 py-0.5 text-[10px] font-semibold text-white border border-white/15">
                        {preset.category}
                      </span>
                      {isSelected && (
                        <div className="absolute top-1.5 right-1.5 size-5 rounded-full bg-white text-indigo-600 flex items-center justify-center shadow-md">
                          <Check className="h-3 w-3 stroke-[3]" />
                        </div>
                      )}
                    </div>
                    <div className="flex items-center justify-between">
                      <span className="text-xs font-semibold text-gray-800 dark:text-gray-200">
                        {preset.name}
                      </span>
                      {isSelected && (
                        <span className="text-[10px] font-bold text-indigo-600 dark:text-indigo-400 bg-indigo-50 dark:bg-indigo-950/60 px-1.5 py-0.5 rounded">
                          Aktif
                        </span>
                      )}
                    </div>
                  </button>
                );
              })}
            </div>

            {/* Custom URL Option */}
            <div className="pt-3 border-t border-card-border/80">
              <label className="text-xs font-medium text-gray-700 dark:text-gray-300 flex items-center gap-1.5 mb-1.5">
                Atau gunakan URL Gambar Kustom:
              </label>
              <div className="flex gap-2">
                <Input
                  value={customCoverUrl}
                  onChange={(e) => {
                    setCustomCoverUrl(e.target.value);
                    if (e.target.value.trim()) {
                      setIsCustomCover(true);
                    }
                  }}
                  placeholder="https://images.unsplash.com/photo-..."
                  className="text-xs font-mono"
                />
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  onClick={() => {
                    if (customCoverUrl.trim()) {
                      setIsCustomCover(true);
                      toast.info("Cover kustom diaktifkan");
                    }
                  }}
                  className="text-xs whitespace-nowrap"
                >
                  Terapkan URL
                </Button>
              </div>
            </div>
          </div>
        </div>

        {/* Right Column (4 Kolom): Summary, Actions & Security Shortcuts */}
        <div className="lg:col-span-4 space-y-6">
          {/* Action Card (Sticky) */}
          <div className="rounded-2xl border border-card-border bg-card-surface-area p-5 shadow-sm space-y-4 lg:sticky lg:top-24">
            <h4 className="text-sm font-bold text-gray-900 dark:text-white flex items-center justify-between">
              <span>Tindakan Profil</span>
              {isDirty ? (
                <span className="flex items-center gap-1 text-[11px] font-semibold text-amber-600 dark:text-amber-400 bg-amber-50 dark:bg-amber-950/60 px-2 py-0.5 rounded-full border border-amber-200 dark:border-amber-800">
                  <AlertCircle className="h-3 w-3" /> Ada Perubahan
                </span>
              ) : (
                <span className="flex items-center gap-1 text-[11px] font-semibold text-emerald-600 dark:text-emerald-400 bg-emerald-50 dark:bg-emerald-950/60 px-2 py-0.5 rounded-full border border-emerald-200 dark:border-emerald-800">
                  <CheckCircle2 className="h-3 w-3" /> Tersimpan
                </span>
              )}
            </h4>

            <div className="space-y-2.5">
              <Button
                type="submit"
                disabled={updateProfileMutation.isPending || !isDirty}
                className="w-full justify-center gap-2 bg-indigo-600 hover:bg-indigo-700 text-white shadow-md shadow-indigo-600/20 py-2.5 font-semibold text-sm"
              >
                {updateProfileMutation.isPending ? (
                  <>
                    <Loader2 className="h-4 w-4 animate-spin" />
                    Menyimpan Perubahan...
                  </>
                ) : (
                  <>
                    <Save className="h-4 w-4" />
                    Simpan Semua Perubahan
                  </>
                )}
              </Button>

              <Button
                type="button"
                variant="outline"
                disabled={!isDirty || updateProfileMutation.isPending}
                onClick={handleReset}
                className="w-full justify-center gap-2 text-xs font-medium text-gray-600 hover:text-gray-900 dark:text-gray-300 dark:hover:text-white"
              >
                <RotateCcw className="h-3.5 w-3.5" />
                Kembalikan Perubahan
              </Button>
            </div>

            <div className="border-t border-card-border pt-4 space-y-3">
              <h5 className="text-xs font-semibold text-gray-500 uppercase tracking-wider">
                Informasi Keanggotaan
              </h5>

              <div className="space-y-2 text-xs">
                <div className="flex justify-between py-1 border-b border-card-border/60">
                  <span className="text-gray-500">Perusahaan</span>
                  <span className="font-semibold text-gray-800 dark:text-gray-200 flex items-center gap-1">
                    <Building className="h-3 w-3 text-gray-400" />
                    {profile?.companyName || "Holding"}
                  </span>
                </div>
                <div className="flex justify-between py-1 border-b border-card-border/60">
                  <span className="text-gray-500">Kode Perusahaan</span>
                  <span className="font-mono font-bold text-indigo-600 dark:text-indigo-400">
                    {profile?.companyCode || "DEFAULT"}
                  </span>
                </div>
                <div className="flex justify-between py-1 border-b border-card-border/60">
                  <span className="text-gray-500">Peran Akses</span>
                  <span className="font-semibold text-gray-800 dark:text-gray-200">
                    {profile?.roles?.join(", ") || "Member"}
                  </span>
                </div>
                <div className="flex justify-between py-1 border-b border-card-border/60">
                  <span className="text-gray-500">Nomor Kontak</span>
                  <span className="font-semibold text-gray-800 dark:text-gray-200 flex items-center gap-1">
                    <Phone className="h-3 w-3 text-gray-400" />
                    {profile?.phoneNumber || "Belum diisi"}
                  </span>
                </div>
                <div className="flex justify-between py-1 border-b border-card-border/60">
                  <span className="text-gray-500">Jenis Kelamin</span>
                  <span className="font-semibold text-gray-800 dark:text-gray-200">
                    {profile?.gender || "Belum diisi"}
                  </span>
                </div>
                <div className="flex justify-between py-1 border-b border-card-border/60">
                  <span className="text-gray-500">Agama</span>
                  <span className="font-semibold text-gray-800 dark:text-gray-200">
                    {profile?.religion || "Belum diisi"}
                  </span>
                </div>
                <div className="flex justify-between items-start gap-3 py-1 border-b border-card-border/60">
                  <span className="text-gray-500 shrink-0">Hobi</span>
                  <span className="font-semibold text-gray-800 dark:text-gray-200 text-right">
                    {profile?.hobby || "Belum diisi"}
                  </span>
                </div>
                <div className="flex justify-between py-1 border-b border-card-border/60">
                  <span className="text-gray-500">Terdaftar Sejak</span>
                  <span className="font-semibold text-gray-800 dark:text-gray-200 flex items-center gap-1">
                    <Calendar className="h-3 w-3 text-gray-400" />
                    {profile?.createdAt
                      ? new Date(profile.createdAt).toLocaleDateString("id-ID", {
                          day: "numeric",
                          month: "long",
                          year: "numeric",
                        })
                      : "Oktober 2026"}
                  </span>
                </div>
                <div className="flex justify-between py-1 border-b border-card-border/60">
                  <span className="text-gray-500">Status Akun</span>
                  <span className="inline-flex items-center gap-1 text-emerald-600 dark:text-emerald-400 font-bold">
                    <ShieldCheck className="h-3.5 w-3.5" /> Aktif & Disetujui
                  </span>
                </div>
              </div>
            </div>

            {/* Quick Link to Security */}
            <div className="pt-2">
              <Link
                href="/profile/security"
                className="flex items-center justify-between p-3 rounded-xl bg-gray-50 hover:bg-gray-100 dark:bg-gray-800/60 dark:hover:bg-gray-800 text-xs font-medium text-gray-700 dark:text-gray-300 transition-colors border border-card-border/80"
              >
                <div className="flex items-center gap-2">
                  <Lock className="h-4 w-4 text-indigo-500" />
                  <span>Ingin Mengubah Kata Sandi?</span>
                </div>
                <ArrowRight className="h-3.5 w-3.5 text-gray-400" />
              </Link>
            </div>
          </div>
        </div>
      </div>
    </form>
  );
}
