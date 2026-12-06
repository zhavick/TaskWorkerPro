"use client";

import React, { useEffect, useMemo, useState } from "react";
import { useQuery, useMutation, useQueryClient } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import {
  Briefcase,
  Award,
  Plus,
  Save,
  Loader2,
  Building,
  Calendar,
  X,
  Check,
  Trash2,
  Sparkles,
  CheckCircle2,
  AlertCircle,
} from "lucide-react";
import { Button } from "@/components/tailgrids/core/button";
import { Input } from "@/components/tailgrids/core/input";
import { toast } from "sonner";
import {
  Dialog,
  DialogContent,
  DialogHeader,
  DialogTitle,
  DialogFooter,
} from "@/components/tailgrids/core/dialog";
import {
  MAX_USER_SKILLS,
  MONTH_OPTIONS,
  SUGGESTED_SKILLS,
  getSkillLevelMeta,
  type UserCareerItem,
  type UserSkillItem,
} from "../profile-constants";
import type { UserProfileResponse } from "../layout";
import { CareerTimeline } from "@/components/profile/career-skill-showcase";

const CURRENT_YEAR = new Date().getFullYear();

const EMPTY_CAREER_FORM: UserCareerItem = {
  companyName: "",
  startYear: CURRENT_YEAR,
  startMonth: 1,
  endYear: CURRENT_YEAR,
  endMonth: 12,
  isCurrent: false,
  jobTitle: "",
  position: "",
  description: "",
};

export default function CareerAndSkillPage() {
  const queryClient = useQueryClient();

  const { data: profile, isLoading } = useQuery<UserProfileResponse>({
    queryKey: ["user-profile"],
    queryFn: async () => {
      const response = await apiClient.get("/profile");
      return response.data.data;
    },
  });

  const [careers, setCareers] = useState<UserCareerItem[]>([]);
  const [skills, setSkills] = useState<UserSkillItem[]>([]);

  // Career Modal State
  const [isCareerModalOpen, setIsCareerModalOpen] = useState(false);
  const [editingCareerIndex, setEditingCareerIndex] = useState<number | null>(null);
  const [careerForm, setCareerForm] = useState<UserCareerItem>(EMPTY_CAREER_FORM);

  // Custom Skill Add Input
  const [newSkillName, setNewSkillName] = useState("");
  const [newSkillPercentage, setNewSkillPercentage] = useState<number>(80);

  useEffect(() => {
    if (profile) {
      setCareers(profile.careers || []);
      setSkills(profile.skills || []);
    }
  }, [profile]);

  const isSkillsDirty = useMemo(() => {
    const serverSkills = profile?.skills || [];
    if (serverSkills.length !== skills.length) return true;
    return skills.some(
      (s, i) =>
        s.name !== serverSkills[i]?.name || s.percentage !== serverSkills[i]?.percentage
    );
  }, [profile?.skills, skills]);

  const saveDetailsMutation = useMutation({
    mutationFn: async (payload: {
      careers: UserCareerItem[];
      skills: UserSkillItem[];
    }) => {
      const response = await apiClient.put("/profile/details", {
        careers: (payload.careers || []).map((c) => {
          const isCurr = Boolean(c.isCurrent);
          const sYear = Number(c.startYear) || CURRENT_YEAR;
          const sMonth = Math.max(1, Math.min(12, Number(c.startMonth) || 1));
          const eYear = isCurr ? null : (Number(c.endYear) || Math.max(sYear, CURRENT_YEAR));
          const eMonth = isCurr ? null : Math.max(1, Math.min(12, Number(c.endMonth) || 12));
          return {
            companyName: (c.companyName ?? "").trim(),
            startYear: sYear,
            startMonth: sMonth,
            endYear: eYear,
            endMonth: eMonth,
            isCurrent: isCurr,
            jobTitle: (c.jobTitle ?? "").trim(),
            position: (c.position ?? "").trim(),
            description: c.description?.trim() || null,
          };
        }),
        skills: (payload.skills || []).map((s) => ({
          name: (s.name ?? "").trim(),
          percentage: Math.max(0, Math.min(100, Math.round(Number(s.percentage) || 0))),
        })),
      });
      return response.data;
    },
    onSuccess: (res) => {
      if (res?.data) {
        setCareers(res.data.careers || []);
        setSkills(res.data.skills || []);
      }
      queryClient.invalidateQueries({ queryKey: ["user-profile"] });
      queryClient.invalidateQueries({ queryKey: ["currentUserProfile"] });
    },
    onError: (err: any) => {
      const validationErrors = err?.response?.data?.errors
        ? Object.values(err.response.data.errors).flat().join(" ")
        : null;
      toast.error(
        err?.response?.data?.message ||
          validationErrors ||
          err?.response?.data?.title ||
          err?.message ||
          "Gagal menyimpan data karir dan skill."
      );
    },
  });

  // Career Handlers
  const openAddCareerModal = () => {
    setEditingCareerIndex(null);
    setCareerForm({ ...EMPTY_CAREER_FORM });
    setIsCareerModalOpen(true);
  };

  const openEditCareerModal = (item: UserCareerItem, idx: number) => {
    setEditingCareerIndex(idx);
    setCareerForm({
      ...item,
      endYear: item.endYear ?? CURRENT_YEAR,
      endMonth: item.endMonth ?? 12,
      description: item.description || "",
    });
    setIsCareerModalOpen(true);
  };

  const handleSaveCareerItem = async (e?: React.FormEvent) => {
    if (e) e.preventDefault();
    if (saveDetailsMutation.isPending) return;

    if (!careerForm.companyName.trim()) {
      toast.error("Nama perusahaan wajib diisi.");
      return;
    }
    if (!careerForm.jobTitle.trim()) {
      toast.error("Jabatan wajib diisi.");
      return;
    }

    const parsedStartYear = Number(careerForm.startYear);
    const parsedStartMonth = Number(careerForm.startMonth) || 1;
    if (!parsedStartYear || parsedStartYear < 1950 || parsedStartYear > 2100) {
      toast.error("Tahun bergabung harus antara 1950 hingga 2100.");
      return;
    }

    const startTotal = parsedStartYear * 12 + parsedStartMonth;
    let parsedEndYear: number | null = null;
    let parsedEndMonth: number | null = null;
    if (!careerForm.isCurrent) {
      parsedEndYear = Number(careerForm.endYear);
      parsedEndMonth = Number(careerForm.endMonth) || 12;
      if (!parsedEndYear || parsedEndYear < 1950 || parsedEndYear > 2100) {
        toast.error("Tahun keluar harus antara 1950 hingga 2100.");
        return;
      }
      const endTotal = parsedEndYear * 12 + parsedEndMonth;
      if (endTotal < startTotal) {
        toast.error("Tanggal keluar tidak boleh lebih awal dari tanggal bergabung.");
        return;
      }
    }

    const sanitized: UserCareerItem = {
      ...careerForm,
      companyName: careerForm.companyName.trim(),
      jobTitle: careerForm.jobTitle.trim(),
      position: (careerForm.position ?? "").trim(),
      startYear: parsedStartYear,
      startMonth: parsedStartMonth,
      endYear: careerForm.isCurrent ? null : parsedEndYear,
      endMonth: careerForm.isCurrent ? null : parsedEndMonth,
      description: careerForm.description?.trim() || null,
    };

    const nextCareers =
      editingCareerIndex !== null
        ? careers.map((c, idx) => (idx === editingCareerIndex ? sanitized : c))
        : [sanitized, ...careers];

    try {
      await saveDetailsMutation.mutateAsync({ careers: nextCareers, skills });
      toast.success(
        editingCareerIndex !== null
          ? "Riwayat karir berhasil diperbarui!"
          : "Pengalaman karir berhasil ditambahkan ke timeline!"
      );
      setIsCareerModalOpen(false);
    } catch {
      // handled by mutation onError
    }
  };

  const handleDeleteCareerItem = async (idx: number) => {
    const nextCareers = careers.filter((_, i) => i !== idx);
    try {
      await saveDetailsMutation.mutateAsync({ careers: nextCareers, skills });
      toast.success("Riwayat karir berhasil dihapus.");
    } catch {
      // handled by mutation onError
    }
  };

  // Skill Handlers
  const addSkillItem = async (nameRaw: string, percentageRaw: number) => {
    const trimmed = nameRaw.trim();
    if (!trimmed) {
      toast.error("Nama skill wajib diisi.");
      return;
    }
    if (skills.some((s) => s.name.toLowerCase() === trimmed.toLowerCase())) {
      toast.info(`Skill "${trimmed}" sudah ada di daftar Anda.`);
      return;
    }
    if (skills.length >= MAX_USER_SKILLS) {
      toast.error(`Maksimal ${MAX_USER_SKILLS} skill yang dapat dipilih.`);
      return;
    }

    const clampedPct = Math.max(0, Math.min(100, Math.round(percentageRaw)));
    const nextSkills = [...skills, { name: trimmed, percentage: clampedPct }];

    try {
      await saveDetailsMutation.mutateAsync({ careers, skills: nextSkills });
      toast.success(`Skill "${trimmed}" ditambahkan (${clampedPct}%).`);
      setNewSkillName("");
      setNewSkillPercentage(80);
    } catch {
      // handled by mutation onError
    }
  };

  const handleTogglePresetSkill = async (presetName: string) => {
    const existingIdx = skills.findIndex(
      (s) => s.name.toLowerCase() === presetName.toLowerCase()
    );
    if (existingIdx !== -1) {
      const nextSkills = skills.filter((_, i) => i !== existingIdx);
      try {
        await saveDetailsMutation.mutateAsync({ careers, skills: nextSkills });
        toast.success(`Skill "${presetName}" dihapus.`);
      } catch {
        // handled
      }
      return;
    }
    await addSkillItem(presetName, 80);
  };

  const handleRemoveSkill = async (idx: number) => {
    const removed = skills[idx];
    const nextSkills = skills.filter((_, i) => i !== idx);
    try {
      await saveDetailsMutation.mutateAsync({ careers, skills: nextSkills });
      toast.success(`Skill "${removed?.name || ""}" dihapus.`);
    } catch {
      // handled
    }
  };

  const handleSkillPercentChange = (idx: number, val: number) => {
    const clamped = Math.max(0, Math.min(100, Number.isNaN(val) ? 0 : val));
    setSkills((prev) =>
      prev.map((s, i) => (i === idx ? { ...s, percentage: clamped } : s))
    );
  };

  const handleSaveSkillsOrderAndPct = async () => {
    try {
      await saveDetailsMutation.mutateAsync({ careers, skills });
      toast.success("Persentase skill berhasil disimpan!");
    } catch {
      // handled
    }
  };

  if (isLoading) {
    return (
      <div className="flex h-64 items-center justify-center rounded-2xl border border-card-border bg-card-surface-area">
        <div className="text-center space-y-2">
          <Loader2 className="mx-auto h-7 w-7 animate-spin text-indigo-600" />
          <p className="text-xs text-gray-500">Memuat data karir & skill...</p>
        </div>
      </div>
    );
  }

  return (
    <div className="space-y-6">
      {/* Section 1: Timeline Karir Pekerjaan */}
      <div className="rounded-2xl border border-card-border bg-card-surface-area p-5 sm:p-6 shadow-sm space-y-5">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 pb-4 border-b border-card-border">
          <div className="flex items-center gap-3">
            <div className="flex size-9 items-center justify-center rounded-lg bg-indigo-50 text-indigo-600 dark:bg-indigo-950/60 dark:text-indigo-400">
              <Briefcase className="h-5 w-5" />
            </div>
            <div>
              <h3 className="text-base font-bold text-gray-900 dark:text-white">
                Timeline Karir Pekerjaan
              </h3>
              <p className="text-xs text-gray-500 dark:text-gray-400">
                Catat riwayat perusahaan, periode bergabung & keluar, jabatan, serta posisi Anda dalam bentuk timeline
              </p>
            </div>
          </div>

          <Button
            type="button"
            size="sm"
            onClick={openAddCareerModal}
            className="gap-1.5 bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold shrink-0"
          >
            <Plus className="h-4 w-4" />
            <span>Tambah Karir</span>
          </Button>
        </div>

        <CareerTimeline
          careers={careers}
          editable
          onEdit={openEditCareerModal}
          onDelete={handleDeleteCareerItem}
          emptyMessage='Belum ada riwayat karir pekerjaan. Klik "Tambah Karir" untuk memulai timeline Anda.'
        />
      </div>

      {/* Section 2: Skill & Keahlian (Max 10 dengan Progress Bar) */}
      <div className="rounded-2xl border border-card-border bg-card-surface-area p-5 sm:p-6 shadow-sm space-y-5">
        <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-3 pb-4 border-b border-card-border">
          <div className="flex items-center gap-3">
            <div className="flex size-9 items-center justify-center rounded-lg bg-emerald-50 text-emerald-600 dark:bg-emerald-950/60 dark:text-emerald-400">
              <Award className="h-5 w-5" />
            </div>
            <div>
              <h3 className="text-base font-bold text-gray-900 dark:text-white flex items-center gap-2">
                <span>Skill & Tingkat Penguasaan</span>
                <span
                  className={`rounded-full px-2.5 py-0.5 text-xs font-bold border ${
                    skills.length >= MAX_USER_SKILLS
                      ? "bg-amber-50 text-amber-700 border-amber-200 dark:bg-amber-950/50 dark:text-amber-300 dark:border-amber-800"
                      : "bg-indigo-50 text-indigo-700 border-indigo-200 dark:bg-indigo-950/50 dark:text-indigo-300 dark:border-indigo-800"
                  }`}
                >
                  {skills.length} / {MAX_USER_SKILLS} Skill
                </span>
              </h3>
              <p className="text-xs text-gray-500 dark:text-gray-400">
                Pilih hingga maksimal {MAX_USER_SKILLS} skill utama dan atur persentase penguasaan Anda
              </p>
            </div>
          </div>

          {isSkillsDirty ? (
            <Button
              type="button"
              size="sm"
              disabled={saveDetailsMutation.isPending}
              onClick={handleSaveSkillsOrderAndPct}
              className="gap-1.5 bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold shrink-0"
            >
              {saveDetailsMutation.isPending ? (
                <Loader2 className="h-3.5 w-3.5 animate-spin" />
              ) : (
                <Save className="h-3.5 w-3.5" />
              )}
              <span>Simpan Persentase Skill</span>
            </Button>
          ) : (
            <span className="inline-flex items-center gap-1 text-[11px] font-semibold text-emerald-600 dark:text-emerald-400 bg-emerald-50 dark:bg-emerald-950/60 px-2.5 py-1 rounded-full border border-emerald-200 dark:border-emerald-800 self-start sm:self-center">
              <CheckCircle2 className="h-3.5 w-3.5" />
              Tersimpan
            </span>
          )}
        </div>

        {/* Preset Skill Chips */}
        <div className="space-y-2">
          <div className="flex items-center justify-between">
            <span className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
              <Sparkles className="h-3.5 w-3.5 text-amber-500" />
              Pilih Cepat Skill Populer (klik untuk tambah / hapus):
            </span>
            {skills.length >= MAX_USER_SKILLS && (
              <span className="text-[11px] font-semibold text-amber-600 dark:text-amber-400 flex items-center gap-1">
                <AlertCircle className="h-3 w-3" /> Batas maksimal {MAX_USER_SKILLS} skill tercapai
              </span>
            )}
          </div>

          <div className="flex flex-wrap gap-2">
            {SUGGESTED_SKILLS.map((preset) => {
              const isSelected = skills.some(
                (s) => s.name.toLowerCase() === preset.toLowerCase()
              );
              const isDisabled =
                saveDetailsMutation.isPending ||
                (!isSelected && skills.length >= MAX_USER_SKILLS);
              return (
                <button
                  key={preset}
                  type="button"
                  disabled={isDisabled}
                  onClick={() => handleTogglePresetSkill(preset)}
                  className={`inline-flex items-center gap-1.5 rounded-full border px-3 py-1.5 text-xs font-semibold transition-all ${
                    isSelected
                      ? "border-indigo-600 bg-indigo-600 text-white shadow-xs"
                      : isDisabled
                      ? "border-gray-200 bg-gray-100 text-gray-400 cursor-not-allowed dark:border-gray-800 dark:bg-gray-800/40 dark:text-gray-600"
                      : "border-gray-200 bg-white text-gray-700 hover:border-indigo-400 hover:text-indigo-600 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-300 dark:hover:border-indigo-500"
                  }`}
                >
                  {isSelected ? <Check className="h-3 w-3" /> : <Plus className="h-3 w-3" />}
                  <span>{preset}</span>
                </button>
              );
            })}
          </div>
        </div>

        {/* Custom Skill Input */}
        <form
          onSubmit={(e) => {
            e.preventDefault();
            addSkillItem(newSkillName, newSkillPercentage);
          }}
          className="rounded-xl border border-card-border bg-gray-50/70 dark:bg-gray-800/40 p-4 space-y-3"
        >
          <p className="text-xs font-bold text-gray-700 dark:text-gray-200">
            Atau Tambahkan Skill Kustom:
          </p>
          <div className="grid grid-cols-1 sm:grid-cols-12 gap-3 items-center">
            <div className="sm:col-span-5">
              <Input
                value={newSkillName}
                onChange={(e) => setNewSkillName(e.target.value)}
                placeholder="Nama skill (contoh: Kubernetes, Copywriting)"
                disabled={skills.length >= MAX_USER_SKILLS || saveDetailsMutation.isPending}
                className="text-xs w-full"
              />
            </div>

            <div className="sm:col-span-5 flex items-center gap-3">
              <input
                type="range"
                min={0}
                max={100}
                step={5}
                value={newSkillPercentage}
                onChange={(e) => setNewSkillPercentage(Number(e.target.value))}
                disabled={skills.length >= MAX_USER_SKILLS || saveDetailsMutation.isPending}
                className="w-full accent-indigo-600 cursor-pointer"
              />
              <span className="font-mono text-xs font-bold text-indigo-600 dark:text-indigo-400 w-10 text-right shrink-0">
                {newSkillPercentage}%
              </span>
            </div>

            <div className="sm:col-span-2">
              <Button
                type="submit"
                size="sm"
                disabled={
                  !newSkillName.trim() ||
                  skills.length >= MAX_USER_SKILLS ||
                  saveDetailsMutation.isPending
                }
                className="w-full justify-center gap-1 bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold"
              >
                <Plus className="h-3.5 w-3.5" />
                <span>Tambah</span>
              </Button>
            </div>
          </div>
        </form>

        {/* Active Skills List with Interactive Progress Bars */}
        {skills.length === 0 ? (
          <div className="rounded-xl border border-dashed border-gray-200 dark:border-gray-700 py-10 px-4 text-center space-y-2">
            <Award className="mx-auto h-8 w-8 text-gray-300 dark:text-gray-600" />
            <p className="text-xs font-medium text-gray-500 dark:text-gray-400">
              Belum ada skill dipilih. Klik chip di atas atau tambahkan skill kustom (maksimal {MAX_USER_SKILLS}).
            </p>
          </div>
        ) : (
          <div className="grid grid-cols-1 md:grid-cols-2 gap-4">
            {skills.map((skill, idx) => {
              const pct = Math.max(0, Math.min(100, skill.percentage));
              const meta = getSkillLevelMeta(pct);
              return (
                <div
                  key={`${skill.name}-${idx}`}
                  className="rounded-xl border border-card-border bg-white dark:bg-gray-900/40 p-4 space-y-3 shadow-2xs"
                >
                  <div className="flex items-center justify-between gap-2">
                    <div className="flex items-center gap-2 min-w-0">
                      <span className="font-bold text-sm text-gray-900 dark:text-white truncate">
                        {skill.name}
                      </span>
                      <span
                        className={`rounded-md border px-1.5 py-0.5 text-[10px] font-semibold shrink-0 ${meta.badgeClass}`}
                      >
                        {meta.label}
                      </span>
                    </div>

                    <div className="flex items-center gap-2 shrink-0">
                      <div className="flex items-center gap-1">
                        <input
                          type="number"
                          min={0}
                          max={100}
                          value={pct}
                          onChange={(e) =>
                            handleSkillPercentChange(idx, Number(e.target.value))
                          }
                          className="w-14 rounded-lg border border-gray-300 dark:border-gray-700 bg-gray-50 dark:bg-gray-800 px-2 py-1 text-right font-mono text-xs font-bold text-gray-800 dark:text-gray-100 focus:outline-none focus:ring-2 focus:ring-indigo-500"
                        />
                        <span className="text-xs font-bold text-gray-500">%</span>
                      </div>

                      <button
                        type="button"
                        onClick={() => handleRemoveSkill(idx)}
                        disabled={saveDetailsMutation.isPending}
                        title="Hapus skill"
                        className="p-1.5 rounded-lg text-gray-400 hover:text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-950/50 transition"
                      >
                        <Trash2 className="h-3.5 w-3.5" />
                      </button>
                    </div>
                  </div>

                  {/* Progress Bar */}
                  <div
                    className="relative h-2.5 w-full overflow-hidden rounded-full bg-gray-200 dark:bg-gray-800"
                    role="progressbar"
                    aria-valuemin={0}
                    aria-valuemax={100}
                    aria-valuenow={pct}
                  >
                    <div
                      className="h-full rounded-full transition-all duration-300"
                      style={{
                        width: `${pct}%`,
                        backgroundColor: meta.barColor,
                      }}
                    />
                  </div>

                  {/* Fine-tuning Range Slider */}
                  <input
                    type="range"
                    min={0}
                    max={100}
                    step={1}
                    value={pct}
                    onChange={(e) =>
                      handleSkillPercentChange(idx, Number(e.target.value))
                    }
                    className="w-full h-1.5 accent-indigo-600 cursor-pointer"
                  />
                </div>
              );
            })}
          </div>
        )}
      </div>

      {/* Modal Tambah / Edit Karir Pekerjaan */}
      <Dialog isOpen={isCareerModalOpen} onOpenChange={setIsCareerModalOpen}>
        <DialogContent className="max-w-lg">
          <DialogHeader>
            <DialogTitle className="text-base font-bold text-gray-900 dark:text-white flex items-center gap-2">
              <Briefcase className="h-5 w-5 text-indigo-600" />
              <span>
                {editingCareerIndex !== null
                  ? "Edit Riwayat Karir Pekerjaan"
                  : "Tambah Riwayat Karir Pekerjaan"}
              </span>
            </DialogTitle>
          </DialogHeader>

          <form onSubmit={handleSaveCareerItem} className="space-y-4 py-2">
            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                <Building className="h-3.5 w-3.5 text-indigo-500" />
                Nama Perusahaan <span className="text-rose-500">*</span>
              </label>
              <Input
                value={careerForm.companyName}
                onChange={(e) =>
                  setCareerForm((prev) => ({ ...prev, companyName: e.target.value }))
                }
                placeholder="contoh: PT Teknologi Nusantara Tbk"
                required
                className="text-xs"
              />
            </div>

            <div className="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Jabatan <span className="text-rose-500">*</span>
                </label>
                <Input
                  value={careerForm.jobTitle}
                  onChange={(e) =>
                    setCareerForm((prev) => ({ ...prev, jobTitle: e.target.value }))
                  }
                  placeholder="contoh: Senior Developer"
                  required
                  className="text-xs"
                />
              </div>

              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Posisi / Status Kerja (Opsional)
                </label>
                <Input
                  value={careerForm.position}
                  onChange={(e) =>
                    setCareerForm((prev) => ({ ...prev, position: e.target.value }))
                  }
                  placeholder="contoh: Full-time / Tech Lead"
                  className="text-xs"
                />
              </div>
            </div>

            {/* Tahun & Bulan Bergabung */}
            <div className="grid grid-cols-2 gap-3">
              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                  <Calendar className="h-3.5 w-3.5 text-indigo-500" />
                  Bulan Bergabung <span className="text-rose-500">*</span>
                </label>
                <select
                  value={careerForm.startMonth}
                  onChange={(e) =>
                    setCareerForm((prev) => ({
                      ...prev,
                      startMonth: Number(e.target.value),
                    }))
                  }
                  className="w-full h-9 rounded-xl border border-gray-300 bg-white px-2.5 text-xs font-medium text-gray-800 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                >
                  {MONTH_OPTIONS.map((m) => (
                    <option key={m.value} value={m.value}>
                      {m.label}
                    </option>
                  ))}
                </select>
              </div>

              <div className="space-y-1.5">
                <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                  Tahun Bergabung <span className="text-rose-500">*</span>
                </label>
                <Input
                  type="number"
                  min={1950}
                  max={2100}
                  value={careerForm.startYear}
                  onChange={(e) =>
                    setCareerForm((prev) => ({
                      ...prev,
                      startYear: Number(e.target.value),
                    }))
                  }
                  required
                  className="text-xs"
                />
              </div>
            </div>

            {/* Checkbox Masih Bekerja */}
            <label className="flex items-center gap-2.5 rounded-xl border border-card-border bg-gray-50 dark:bg-gray-800/50 px-3 py-2.5 cursor-pointer">
              <input
                type="checkbox"
                checked={careerForm.isCurrent}
                onChange={(e) =>
                  setCareerForm((prev) => ({
                    ...prev,
                    isCurrent: e.target.checked,
                  }))
                }
                className="size-4 rounded accent-indigo-600"
              />
              <span className="text-xs font-semibold text-gray-700 dark:text-gray-200">
                Masih bekerja di perusahaan ini (Saat ini)
              </span>
            </label>

            {/* Tahun & Bulan Keluar */}
            {!careerForm.isCurrent && (
              <div className="grid grid-cols-2 gap-3">
                <div className="space-y-1.5">
                  <label className="text-xs font-semibold text-gray-700 dark:text-gray-300 flex items-center gap-1.5">
                    <Calendar className="h-3.5 w-3.5 text-gray-400" />
                    Bulan Keluar <span className="text-rose-500">*</span>
                  </label>
                  <select
                    value={careerForm.endMonth ?? 12}
                    onChange={(e) =>
                      setCareerForm((prev) => ({
                        ...prev,
                        endMonth: Number(e.target.value),
                      }))
                    }
                    className="w-full h-9 rounded-xl border border-gray-300 bg-white px-2.5 text-xs font-medium text-gray-800 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
                  >
                    {MONTH_OPTIONS.map((m) => (
                      <option key={m.value} value={m.value}>
                        {m.label}
                      </option>
                    ))}
                  </select>
                </div>

                <div className="space-y-1.5">
                  <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                    Tahun Keluar <span className="text-rose-500">*</span>
                  </label>
                  <Input
                    type="number"
                    min={1950}
                    max={2100}
                    value={careerForm.endYear ?? CURRENT_YEAR}
                    onChange={(e) =>
                      setCareerForm((prev) => ({
                        ...prev,
                        endYear: Number(e.target.value),
                      }))
                    }
                    required
                    className="text-xs"
                  />
                </div>
              </div>
            )}

            <div className="space-y-1.5">
              <label className="text-xs font-semibold text-gray-700 dark:text-gray-300">
                Deskripsi / Tanggung Jawab (Opsional)
              </label>
              <textarea
                rows={3}
                value={careerForm.description || ""}
                onChange={(e) =>
                  setCareerForm((prev) => ({ ...prev, description: e.target.value }))
                }
                placeholder="Ringkasan pencapaian atau ruang lingkup pekerjaan..."
                className="w-full rounded-xl border border-gray-300 bg-white px-3 py-2 text-xs text-gray-800 focus:border-indigo-500 focus:outline-none focus:ring-2 focus:ring-indigo-500/20 dark:border-gray-700 dark:bg-gray-800 dark:text-gray-200"
              />
            </div>

            <DialogFooter className="pt-2">
              <Button
                type="button"
                variant="outline"
                size="sm"
                onClick={() => setIsCareerModalOpen(false)}
                className="text-xs gap-1"
              >
                <X className="h-3.5 w-3.5" />
                Batal
              </Button>
              <Button
                type="button"
                size="sm"
                onClick={() => handleSaveCareerItem()}
                disabled={saveDetailsMutation.isPending}
                className="bg-indigo-600 hover:bg-indigo-700 text-white text-xs font-semibold gap-1.5"
              >
                {saveDetailsMutation.isPending ? (
                  <Loader2 className="h-3.5 w-3.5 animate-spin" />
                ) : (
                  <Save className="h-3.5 w-3.5" />
                )}
                <span>Simpan Karir</span>
              </Button>
            </DialogFooter>
          </form>
        </DialogContent>
      </Dialog>
    </div>
  );
}
