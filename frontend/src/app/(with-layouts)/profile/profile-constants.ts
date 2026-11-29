import type React from "react";

export interface CoverPreset {
  id: string;
  name: string;
  category: string;
  gradient: string;
  accent: string;
  svgDataUri: string;
}

function encodeSvg(svg: string): string {
  return `data:image/svg+xml;utf8,${encodeURIComponent(svg.trim())}`;
}

export const COVER_PRESETS: CoverPreset[] = [
  {
    id: "awan",
    name: "Hamparan Awan Cerah",
    category: "Awan",
    gradient: "from-sky-400 via-blue-500 to-indigo-600",
    accent: "#0EA5E9",
    svgDataUri: encodeSvg(`
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 360" preserveAspectRatio="xMidYMid slice">
        <defs>
          <linearGradient id="sky" x1="0%" y1="0%" x2="100%" y2="100%">
            <stop offset="0%" stop-color="#0284c7"/>
            <stop offset="50%" stop-color="#38bdf8"/>
            <stop offset="100%" stop-color="#bae6fd"/>
          </linearGradient>
          <radialGradient id="sun" cx="82%" cy="24%" r="28%">
            <stop offset="0%" stop-color="#fef9c3" stop-opacity="0.95"/>
            <stop offset="45%" stop-color="#fde047" stop-opacity="0.35"/>
            <stop offset="100%" stop-color="#38bdf8" stop-opacity="0"/>
          </radialGradient>
        </defs>
        <rect width="1200" height="360" fill="url(#sky)"/>
        <rect width="1200" height="360" fill="url(#sun)"/>
        <g fill="#ffffff" opacity="0.35">
          <ellipse cx="220" cy="210" rx="180" ry="55"/>
          <ellipse cx="640" cy="195" rx="230" ry="60"/>
          <ellipse cx="1020" cy="215" rx="200" ry="55"/>
        </g>
        <g fill="#ffffff" opacity="0.65">
          <circle cx="150" cy="255" r="70"/>
          <circle cx="240" cy="240" r="95"/>
          <circle cx="345" cy="260" r="75"/>
          <circle cx="520" cy="265" r="80"/>
          <circle cx="640" cy="235" r="105"/>
          <circle cx="770" cy="255" r="85"/>
          <circle cx="950" cy="250" r="90"/>
          <circle cx="1070" cy="265" r="80"/>
        </g>
        <g fill="#ffffff" opacity="0.92">
          <ellipse cx="200" cy="325" rx="210" ry="70"/>
          <ellipse cx="520" cy="330" rx="250" ry="78"/>
          <ellipse cx="860" cy="325" rx="240" ry="74"/>
          <ellipse cx="1120" cy="335" rx="190" ry="68"/>
          <circle cx="110" cy="295" r="65"/>
          <circle cx="310" cy="290" r="82"/>
          <circle cx="480" cy="285" r="88"/>
          <circle cx="690" cy="292" r="78"/>
          <circle cx="880" cy="285" r="86"/>
          <circle cx="1050" cy="295" r="72"/>
        </g>
      </svg>
    `),
  },
  {
    id: "gunung",
    name: "Puncak Pegunungan Alpin",
    category: "Gunung",
    gradient: "from-slate-800 via-indigo-900 to-sky-800",
    accent: "#6366F1",
    svgDataUri: encodeSvg(`
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 360" preserveAspectRatio="xMidYMid slice">
        <defs>
          <linearGradient id="mSky" x1="0%" y1="0%" x2="0%" y2="100%">
            <stop offset="0%" stop-color="#1e1b4b"/>
            <stop offset="55%" stop-color="#312e81"/>
            <stop offset="100%" stop-color="#fed7aa"/>
          </linearGradient>
        </defs>
        <rect width="1200" height="360" fill="url(#mSky)"/>
        <circle cx="930" cy="115" r="46" fill="#fde68a" opacity="0.85"/>
        <polygon points="0,360 180,145 390,360" fill="#4338ca" opacity="0.55"/>
        <polygon points="270,360 540,95 820,360" fill="#3730a3" opacity="0.75"/>
        <polygon points="540,95 475,160 515,150 540,175 568,148 605,160" fill="#e0e7ff" opacity="0.85"/>
        <polygon points="670,360 920,120 1200,360" fill="#312e81" opacity="0.85"/>
        <polygon points="920,120 865,175 900,168 922,190 950,165 980,178" fill="#f1f5f9" opacity="0.85"/>
        <polygon points="-40,360 310,165 650,360" fill="#1e293b"/>
        <polygon points="310,165 255,212 290,204 310,224 335,202 368,214" fill="#f8fafc" opacity="0.9"/>
        <polygon points="480,360 760,185 1060,360" fill="#0f172a"/>
        <rect y="320" width="1200" height="40" fill="#020617" opacity="0.45"/>
      </svg>
    `),
  },
  {
    id: "perkebunan",
    name: "Perkebunan Hijau Asri",
    category: "Perkebunan",
    gradient: "from-emerald-800 via-green-600 to-lime-500",
    accent: "#10B981",
    svgDataUri: encodeSvg(`
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 360" preserveAspectRatio="xMidYMid slice">
        <defs>
          <linearGradient id="pSky" x1="0%" y1="0%" x2="0%" y2="100%">
            <stop offset="0%" stop-color="#a7f3d0"/>
            <stop offset="60%" stop-color="#fef3c7"/>
            <stop offset="100%" stop-color="#d9f99d"/>
          </linearGradient>
        </defs>
        <rect width="1200" height="360" fill="url(#pSky)"/>
        <circle cx="210" cy="88" r="52" fill="#fef08a" opacity="0.9"/>
        <path d="M0,230 Q260,145 560,210 T1200,180 L1200,360 L0,360 Z" fill="#15803d" opacity="0.55"/>
        <path d="M0,260 Q360,175 740,245 T1200,215 L1200,360 L0,360 Z" fill="#16a34a" opacity="0.8"/>
        <path d="M0,295 Q280,220 620,285 T1200,255 L1200,360 L0,360 Z" fill="#22c55e"/>
        <path d="M0,330 Q420,265 860,320 T1200,295 L1200,360 L0,360 Z" fill="#15803d"/>
        <g stroke="#bbf7d0" stroke-width="2" fill="none" opacity="0.45">
          <path d="M0,280 Q280,205 620,270 T1200,240"/>
          <path d="M0,310 Q280,235 620,300 T1200,270"/>
          <path d="M0,340 Q420,275 860,330 T1200,305"/>
        </g>
      </svg>
    `),
  },
  {
    id: "pantai",
    name: "Pantai Tropis & Samudra",
    category: "Pantai",
    gradient: "from-cyan-500 via-teal-500 to-amber-300",
    accent: "#06B6D4",
    svgDataUri: encodeSvg(`
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 360" preserveAspectRatio="xMidYMid slice">
        <defs>
          <linearGradient id="bSky" x1="0%" y1="0%" x2="0%" y2="65%">
            <stop offset="0%" stop-color="#0284c7"/>
            <stop offset="65%" stop-color="#38bdf8"/>
            <stop offset="100%" stop-color="#a5f3fc"/>
          </linearGradient>
          <linearGradient id="sand" x1="0%" y1="0%" x2="100%" y2="100%">
            <stop offset="0%" stop-color="#fde68a"/>
            <stop offset="100%" stop-color="#f59e0b"/>
          </linearGradient>
        </defs>
        <rect width="1200" height="230" fill="url(#bSky)"/>
        <circle cx="960" cy="95" r="45" fill="#fef08a" opacity="0.95"/>
        <rect y="195" width="1200" height="90" fill="#0891b2"/>
        <path d="M0,235 Q300,215 600,235 T1200,230 L1200,360 L0,360 Z" fill="#06b6d4"/>
        <path d="M0,275 Q340,245 720,280 T1200,265 L1200,360 L0,360 Z" fill="#e0f2fe"/>
        <path d="M0,290 Q340,260 720,295 T1200,280 L1200,360 L0,360 Z" fill="url(#sand)"/>
        <g fill="#0f172a" opacity="0.45">
          <path d="M115,360 Q135,230 175,155 L186,158 Q152,235 135,360 Z"/>
          <path d="M180,158 Q115,135 80,175 Q130,162 180,158 Z"/>
          <path d="M180,158 Q145,105 95,125 Q145,132 180,158 Z"/>
          <path d="M180,158 Q225,110 265,140 Q218,136 180,158 Z"/>
          <path d="M180,158 Q235,145 255,185 Q215,165 180,158 Z"/>
        </g>
      </svg>
    `),
  },
  {
    id: "kota-modern",
    name: "Skyline Kota Modern",
    category: "Kota Modern",
    gradient: "from-slate-950 via-indigo-950 to-purple-900",
    accent: "#8B5CF6",
    svgDataUri: encodeSvg(`
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 360" preserveAspectRatio="xMidYMid slice">
        <defs>
          <linearGradient id="cSky" x1="0%" y1="0%" x2="0%" y2="100%">
            <stop offset="0%" stop-color="#090d16"/>
            <stop offset="55%" stop-color="#1e1b4b"/>
            <stop offset="100%" stop-color="#4c1d95"/>
          </linearGradient>
        </defs>
        <rect width="1200" height="360" fill="url(#cSky)"/>
        <circle cx="1020" cy="82" r="34" fill="#e0e7ff" opacity="0.8"/>
        <g fill="#312e81" opacity="0.6">
          <rect x="40" y="160" width="75" height="200"/>
          <rect x="140" y="125" width="90" height="235"/>
          <rect x="260" y="175" width="70" height="185"/>
          <rect x="360" y="105" width="110" height="255"/>
          <rect x="510" y="150" width="85" height="210"/>
          <rect x="640" y="115" width="105" height="245"/>
          <rect x="780" y="145" width="90" height="215"/>
          <rect x="910" y="120" width="100" height="240"/>
          <rect x="1040" y="165" width="95" height="195"/>
        </g>
        <g fill="#0f172a">
          <rect x="0" y="210" width="85" height="150"/>
          <rect x="95" y="170" width="85" height="190"/>
          <polygon points="180,360 180,115 225,75 270,115 270,360"/>
          <rect x="285" y="190" width="95" height="170"/>
          <rect x="395" y="140" width="105" height="220"/>
          <rect x="515" y="195" width="85" height="165"/>
          <polygon points="615,360 615,95 655,55 695,95 695,360"/>
          <rect x="710" y="175" width="110" height="185"/>
          <rect x="835" y="150" width="95" height="210"/>
          <rect x="945" y="185" width="105" height="175"/>
          <rect x="1065" y="140" width="135" height="220"/>
        </g>
        <g fill="#fde047" opacity="0.75">
          <rect x="115" y="195" width="10" height="10"/>
          <rect x="140" y="195" width="10" height="10"/>
          <rect x="115" y="220" width="10" height="10"/>
          <rect x="205" y="135" width="12" height="110"/>
          <rect x="230" y="135" width="12" height="110"/>
          <rect x="420" y="165" width="12" height="12"/>
          <rect x="450" y="165" width="12" height="12"/>
          <rect x="420" y="195" width="12" height="12"/>
          <rect x="450" y="225" width="12" height="12"/>
          <rect x="640" y="120" width="8" height="150"/>
          <rect x="662" y="120" width="8" height="150"/>
          <rect x="735" y="200" width="14" height="10"/>
          <rect x="765" y="200" width="14" height="10"/>
          <rect x="860" y="175" width="12" height="12"/>
          <rect x="885" y="205" width="12" height="12"/>
          <rect x="1095" y="170" width="14" height="14"/>
          <rect x="1130" y="170" width="14" height="14"/>
          <rect x="1095" y="205" width="14" height="14"/>
        </g>
      </svg>
    `),
  },
  {
    id: "gurun",
    name: "Gurun Pasir & Senja",
    category: "Gurun",
    gradient: "from-amber-700 via-orange-600 to-yellow-500",
    accent: "#F59E0B",
    svgDataUri: encodeSvg(`
      <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1200 360" preserveAspectRatio="xMidYMid slice">
        <defs>
          <linearGradient id="dSky" x1="0%" y1="0%" x2="0%" y2="100%">
            <stop offset="0%" stop-color="#7c2d12"/>
            <stop offset="45%" stop-color="#ea580c"/>
            <stop offset="100%" stop-color="#fde047"/>
          </linearGradient>
        </defs>
        <rect width="1200" height="360" fill="url(#dSky)"/>
        <circle cx="620" cy="145" r="72" fill="#fef08a" opacity="0.85"/>
        <path d="M0,250 Q240,175 540,235 T1200,205 L1200,360 L0,360 Z" fill="#d97706" opacity="0.75"/>
        <path d="M0,285 Q380,200 760,275 T1200,240 L1200,360 L0,360 Z" fill="#b45309"/>
        <path d="M0,315 Q290,245 660,310 T1200,280 L1200,360 L0,360 Z" fill="#92400e"/>
      </svg>
    `),
  },
];

const LEGACY_PRESET_MAP: Record<string, string> = {
  nebula: "awan",
  emerald: "perkebunan",
  sunset: "gurun",
  cyberpunk: "kota-modern",
  oceanic: "pantai",
  obsidian: "gunung",
};

export const AVATAR_COLORS = [
  { name: "Indigo", value: "#6366F1" },
  { name: "Emerald", value: "#10B981" },
  { name: "Amber", value: "#F59E0B" },
  { name: "Rose", value: "#EF4444" },
  { name: "Blue", value: "#3B82F6" },
  { name: "Purple", value: "#8B5CF6" },
  { name: "Pink", value: "#EC4899" },
  { name: "Cyan", value: "#06B6D4" },
];

export function resolveCoverPreset(coverPictureUrl?: string | null): CoverPreset | null {
  if (!coverPictureUrl) {
    return COVER_PRESETS[0];
  }
  const clean = coverPictureUrl.replace(/^preset:/i, "").trim().toLowerCase();
  const mappedId = LEGACY_PRESET_MAP[clean] || clean;
  return COVER_PRESETS.find((p) => p.id === mappedId) || null;
}

export function getCoverGradientClass(coverPictureUrl?: string | null): string {
  const preset = resolveCoverPreset(coverPictureUrl);
  return preset ? preset.gradient : COVER_PRESETS[0].gradient;
}

export function getCoverBackgroundStyle(coverPictureUrl?: string | null): React.CSSProperties {
  if (
    coverPictureUrl &&
    (coverPictureUrl.startsWith("http") ||
      coverPictureUrl.startsWith("/uploads") ||
      coverPictureUrl.startsWith("data:"))
  ) {
    return {
      backgroundImage: `url("${coverPictureUrl}")`,
      backgroundSize: "cover",
      backgroundPosition: "center",
    };
  }
  const preset = resolveCoverPreset(coverPictureUrl) || COVER_PRESETS[0];
  return {
    backgroundImage: `url("${preset.svgDataUri}")`,
    backgroundSize: "cover",
    backgroundPosition: "center",
  };
}

export function getInitials(name?: string | null): string {
  if (!name) return "U";
  const parts = name.trim().split(/\s+/);
  if (parts.length === 1) return parts[0].substring(0, 2).toUpperCase();
  return (parts[0][0] + parts[parts.length - 1][0]).toUpperCase();
}

export interface UserCareerItem {
  id?: number;
  companyName: string;
  startYear: number;
  startMonth: number;
  endYear?: number | null;
  endMonth?: number | null;
  isCurrent: boolean;
  jobTitle: string;
  position: string;
  description?: string | null;
}

export interface UserSkillItem {
  id?: number;
  name: string;
  percentage: number;
}

export const MAX_USER_SKILLS = 10;

export const GENDER_OPTIONS = [
  { value: "Laki-laki", label: "Laki-laki" },
  { value: "Perempuan", label: "Perempuan" },
] as const;

export const RELIGION_OPTIONS = [
  "Islam",
  "Kristen Protestan",
  "Katolik",
  "Hindu",
  "Buddha",
  "Konghucu",
  "Lainnya",
] as const;

export const MONTH_OPTIONS = [
  { value: 1, label: "Januari", short: "Jan" },
  { value: 2, label: "Februari", short: "Feb" },
  { value: 3, label: "Maret", short: "Mar" },
  { value: 4, label: "April", short: "Apr" },
  { value: 5, label: "Mei", short: "Mei" },
  { value: 6, label: "Juni", short: "Jun" },
  { value: 7, label: "Juli", short: "Jul" },
  { value: 8, label: "Agustus", short: "Agu" },
  { value: 9, label: "September", short: "Sep" },
  { value: 10, label: "Oktober", short: "Okt" },
  { value: 11, label: "November", short: "Nov" },
  { value: 12, label: "Desember", short: "Des" },
] as const;

export const SUGGESTED_SKILLS = [
  "Project Management",
  "TypeScript / JavaScript",
  "React / Next.js",
  ".NET / C#",
  "PostgreSQL",
  "UI/UX Design",
  "Figma",
  "Docker & DevOps",
  "Python",
  "Node.js",
  "Data Analysis",
  "QA & Testing",
  "REST API Design",
  "Leadership",
  "Komunikasi Tim",
] as const;

export function getMonthLabel(month?: number | null, short = false): string {
  const found = MONTH_OPTIONS.find((m) => m.value === month);
  if (!found) return "-";
  return short ? found.short : found.label;
}

export function formatCareerPeriod(career: UserCareerItem): string {
  const startText = `${getMonthLabel(career.startMonth)} ${career.startYear}`;
  if (career.isCurrent || !career.endYear || !career.endMonth) {
    return `${startText} — Saat Ini`;
  }
  const endText = `${getMonthLabel(career.endMonth)} ${career.endYear}`;
  return `${startText} — ${endText}`;
}

export function calculateCareerDuration(career: UserCareerItem): string {
  const now = new Date();
  const startTotal = career.startYear * 12 + (career.startMonth - 1);
  const endYear = career.isCurrent || !career.endYear ? now.getFullYear() : career.endYear;
  const endMonth = career.isCurrent || !career.endMonth ? now.getMonth() + 1 : career.endMonth;
  const endTotal = endYear * 12 + (endMonth - 1);
  const diffMonths = Math.max(1, endTotal - startTotal + 1);
  const years = Math.floor(diffMonths / 12);
  const months = diffMonths % 12;
  if (years > 0 && months > 0) return `${years} thn ${months} bln`;
  if (years > 0) return `${years} thn`;
  return `${months} bln`;
}

export function sortCareersTimeline(careers: UserCareerItem[]): UserCareerItem[] {
  return [...careers].sort((a, b) => {
    if (a.isCurrent !== b.isCurrent) return a.isCurrent ? -1 : 1;
    if (a.startYear !== b.startYear) return b.startYear - a.startYear;
    return b.startMonth - a.startMonth;
  });
}

export function getSkillLevelMeta(percentage: number): {
  label: string;
  barColor: string;
  badgeClass: string;
} {
  if (percentage >= 85) {
    return {
      label: "Ahli",
      barColor: "#10B981",
      badgeClass:
        "bg-emerald-50 text-emerald-700 border-emerald-200 dark:bg-emerald-950/60 dark:text-emerald-300 dark:border-emerald-800",
    };
  }
  if (percentage >= 70) {
    return {
      label: "Mahir",
      barColor: "#6366F1",
      badgeClass:
        "bg-indigo-50 text-indigo-700 border-indigo-200 dark:bg-indigo-950/60 dark:text-indigo-300 dark:border-indigo-800",
    };
  }
  if (percentage >= 45) {
    return {
      label: "Menengah",
      barColor: "#0EA5E9",
      badgeClass:
        "bg-sky-50 text-sky-700 border-sky-200 dark:bg-sky-950/60 dark:text-sky-300 dark:border-sky-800",
    };
  }
  return {
    label: "Dasar",
    barColor: "#F59E0B",
    badgeClass:
      "bg-amber-50 text-amber-700 border-amber-200 dark:bg-amber-950/60 dark:text-amber-300 dark:border-amber-800",
  };
}
