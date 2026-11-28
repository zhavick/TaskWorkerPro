import { Metadata } from "next";

export const metadata: Metadata = {
  title: "Karir & Skill - Profil",
};

export default function CareerPageLayout({ children }: { children: React.ReactNode }) {
  return <>{children}</>;
}
