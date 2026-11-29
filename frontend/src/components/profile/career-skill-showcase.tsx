"use client";

import React from "react";
import {
  Briefcase,
  Building,
  Calendar,
  Award,
  Edit3,
  Trash2,
  User,
  BookOpen,
  Heart,
} from "lucide-react";
import {
  calculateCareerDuration,
  formatCareerPeriod,
  getSkillLevelMeta,
  sortCareersTimeline,
  type UserCareerItem,
  type UserSkillItem,
} from "@/app/(with-layouts)/profile/profile-constants";

export function PersonalInfoSummaryGrid({
  gender,
  religion,
  hobby,
}: {
  gender?: string | null;
  religion?: string | null;
  hobby?: string | null;
}) {
  const hobbyList = (hobby || "")
    .split(",")
    .map((h) => h.trim())
    .filter(Boolean);

  return (
    <div className="grid grid-cols-1 sm:grid-cols-3 gap-3">
      <div className="p-3.5 rounded-xl bg-gray-50 dark:bg-gray-800/50 border border-gray-100 dark:border-gray-800 space-y-1">
        <span className="text-[10px] font-semibold uppercase tracking-wider text-gray-400 flex items-center gap-1.5">
          <User className="h-3 w-3 text-indigo-500" />
          Jenis Kelamin
        </span>
        <p className="font-bold text-xs text-gray-900 dark:text-white">
          {gender || "Belum diisi"}
        </p>
      </div>

      <div className="p-3.5 rounded-xl bg-gray-50 dark:bg-gray-800/50 border border-gray-100 dark:border-gray-800 space-y-1">
        <span className="text-[10px] font-semibold uppercase tracking-wider text-gray-400 flex items-center gap-1.5">
          <BookOpen className="h-3 w-3 text-indigo-500" />
          Agama
        </span>
        <p className="font-bold text-xs text-gray-900 dark:text-white">
          {religion || "Belum diisi"}
        </p>
      </div>

      <div className="p-3.5 rounded-xl bg-gray-50 dark:bg-gray-800/50 border border-gray-100 dark:border-gray-800 space-y-1">
        <span className="text-[10px] font-semibold uppercase tracking-wider text-gray-400 flex items-center gap-1.5">
          <Heart className="h-3 w-3 text-rose-500" />
          Hobi
        </span>
        {hobbyList.length > 0 ? (
          <div className="flex flex-wrap gap-1 pt-0.5">
            {hobbyList.map((item, idx) => (
              <span
                key={`${item}-${idx}`}
                className="inline-flex items-center rounded-md bg-white dark:bg-gray-900 border border-gray-200 dark:border-gray-700 px-2 py-0.5 text-[11px] font-semibold text-gray-700 dark:text-gray-200"
              >
                {item}
              </span>
            ))}
          </div>
        ) : (
          <p className="font-bold text-xs text-gray-900 dark:text-white">Belum diisi</p>
        )}
      </div>
    </div>
  );
}

export function CareerTimeline({
  careers,
  editable = false,
  onEdit,
  onDelete,
  emptyMessage = "Belum ada riwayat karir pekerjaan yang ditambahkan.",
}: {
  careers: UserCareerItem[];
  editable?: boolean;
  onEdit?: (career: UserCareerItem, originalIndex: number) => void;
  onDelete?: (originalIndex: number) => void;
  emptyMessage?: string;
}) {
  const indexed = careers.map((item, idx) => ({ item, idx }));
  const sorted = [...indexed].sort((a, b) => {
    const ordered = sortCareersTimeline([a.item, b.item]);
    return ordered[0] === a.item ? -1 : 1;
  });

  if (sorted.length === 0) {
    return (
      <div className="rounded-xl border border-dashed border-gray-200 dark:border-gray-700 py-10 px-4 text-center space-y-2">
        <Briefcase className="mx-auto h-8 w-8 text-gray-300 dark:text-gray-600" />
        <p className="text-xs font-medium text-gray-500 dark:text-gray-400">{emptyMessage}</p>
      </div>
    );
  }

  return (
    <div className="relative pl-6 sm:pl-8 space-y-6 before:absolute before:left-[11px] sm:before:left-[15px] before:top-2 before:bottom-2 before:w-0.5 before:bg-gradient-to-b before:from-indigo-500 before:via-indigo-300 before:to-gray-200 dark:before:from-indigo-400 dark:before:via-indigo-800 dark:before:to-gray-800">
      {sorted.map(({ item, idx }) => {
        const periodLabel = formatCareerPeriod(item);
        const durationLabel = calculateCareerDuration(item);

        return (
          <div key={item.id ?? `${item.companyName}-${idx}`} className="relative group">
            {/* Timeline Node */}
            <span
              className={`absolute -left-6 sm:-left-8 top-1.5 flex size-6 sm:size-8 items-center justify-center rounded-full ring-4 ring-white dark:ring-gray-900 shadow-xs transition-transform group-hover:scale-110 ${
                item.isCurrent
                  ? "bg-emerald-500 text-white"
                  : "bg-indigo-600 text-white dark:bg-indigo-500"
              }`}
            >
              <Briefcase className="h-3 w-3 sm:h-3.5 sm:w-3.5" />
            </span>

            {/* Timeline Card */}
            <div className="rounded-xl border border-card-border bg-gray-50/70 dark:bg-gray-800/40 p-4 hover:border-indigo-300 dark:hover:border-indigo-700 transition-all shadow-2xs">
              <div className="flex flex-col sm:flex-row sm:items-start justify-between gap-2">
                <div className="space-y-1">
                  <div className="flex flex-wrap items-center gap-2">
                    <h4 className="text-sm font-bold text-gray-900 dark:text-white">
                      {item.jobTitle}
                    </h4>
                    {item.position && (
                      <span className="inline-flex items-center rounded-md bg-indigo-50 dark:bg-indigo-950/60 border border-indigo-200/80 dark:border-indigo-800 px-2 py-0.5 text-[11px] font-semibold text-indigo-700 dark:text-indigo-300">
                        {item.position}
                      </span>
                    )}
                    {item.isCurrent && (
                      <span className="inline-flex items-center gap-1 rounded-full bg-emerald-50 dark:bg-emerald-950/60 border border-emerald-200 dark:border-emerald-800 px-2 py-0.5 text-[10px] font-bold text-emerald-700 dark:text-emerald-300">
                        <span className="size-1.5 rounded-full bg-emerald-500 animate-pulse" />
                        Saat Ini
                      </span>
                    )}
                  </div>

                  <div className="flex items-center gap-1.5 text-xs font-semibold text-gray-700 dark:text-gray-300">
                    <Building className="h-3.5 w-3.5 text-indigo-500 shrink-0" />
                    <span>{item.companyName}</span>
                  </div>
                </div>

                <div className="flex items-center gap-2 shrink-0">
                  <div className="text-left sm:text-right">
                    <span className="inline-flex items-center gap-1 text-[11px] font-semibold text-gray-600 dark:text-gray-300">
                      <Calendar className="h-3 w-3 text-gray-400" />
                      {periodLabel}
                    </span>
                    <div className="text-[10px] font-medium text-gray-400">
                      Durasi: {durationLabel}
                    </div>
                  </div>

                  {editable && (
                    <div className="flex items-center gap-1 ml-1">
                      {onEdit && (
                        <button
                          type="button"
                          onClick={() => onEdit(item, idx)}
                          title="Edit karir"
                          className="p-1.5 rounded-lg text-gray-400 hover:text-indigo-600 hover:bg-indigo-50 dark:hover:bg-indigo-950/50 transition"
                        >
                          <Edit3 className="h-3.5 w-3.5" />
                        </button>
                      )}
                      {onDelete && (
                        <button
                          type="button"
                          onClick={() => onDelete(idx)}
                          title="Hapus karir"
                          className="p-1.5 rounded-lg text-gray-400 hover:text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-950/50 transition"
                        >
                          <Trash2 className="h-3.5 w-3.5" />
                        </button>
                      )}
                    </div>
                  )}
                </div>
              </div>

              {item.description && (
                <p className="mt-2.5 text-xs text-gray-600 dark:text-gray-400 leading-relaxed border-t border-gray-200/70 dark:border-gray-700/70 pt-2">
                  {item.description}
                </p>
              )}
            </div>
          </div>
        );
      })}
    </div>
  );
}

export function SkillsProgressList({
  skills,
  emptyMessage = "Belum ada skill yang dipilih.",
}: {
  skills: UserSkillItem[];
  emptyMessage?: string;
}) {
  if (skills.length === 0) {
    return (
      <div className="rounded-xl border border-dashed border-gray-200 dark:border-gray-700 py-10 px-4 text-center space-y-2">
        <Award className="mx-auto h-8 w-8 text-gray-300 dark:text-gray-600" />
        <p className="text-xs font-medium text-gray-500 dark:text-gray-400">{emptyMessage}</p>
      </div>
    );
  }

  return (
    <div className="grid grid-cols-1 md:grid-cols-2 gap-3.5">
      {skills.map((skill, idx) => {
        const pct = Math.max(0, Math.min(100, skill.percentage));
        const meta = getSkillLevelMeta(pct);

        return (
          <div
            key={skill.id ?? `${skill.name}-${idx}`}
            className="rounded-xl border border-card-border bg-gray-50/70 dark:bg-gray-800/40 p-3.5 space-y-2"
          >
            <div className="flex items-center justify-between gap-2">
              <div className="flex items-center gap-2 min-w-0">
                <span className="font-bold text-xs sm:text-sm text-gray-900 dark:text-white truncate">
                  {skill.name}
                </span>
                <span
                  className={`rounded-md border px-1.5 py-0.5 text-[10px] font-semibold shrink-0 ${meta.badgeClass}`}
                >
                  {meta.label}
                </span>
              </div>
              <span className="font-mono text-xs font-extrabold text-gray-800 dark:text-gray-200 shrink-0">
                {pct}%
              </span>
            </div>

            <div
              className="relative h-2 w-full overflow-hidden rounded-full bg-gray-200/80 dark:bg-gray-700/80"
              role="progressbar"
              aria-valuemin={0}
              aria-valuemax={100}
              aria-valuenow={pct}
            >
              <div
                className="h-full rounded-full transition-all duration-500"
                style={{
                  width: `${pct}%`,
                  backgroundColor: meta.barColor,
                }}
              />
            </div>
          </div>
        );
      })}
    </div>
  );
}
