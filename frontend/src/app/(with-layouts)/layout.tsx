"use client";

import Header from "@/components/common/header";
import Sidebar from "@/components/common/sidebar";
import { FloatingTimerBar } from "@/components/common/floating-timer-bar";
import { FloatingSyncImportBar } from "@/components/common/floating-sync-import-bar";
import { AnnouncementModal } from "@/components/common/announcement-modal";
import { UserGuideModal } from "@/components/common/user-guide-modal";
import { useIsMobileDevice } from "@/hooks/use-is-mobile";
import { OnboardingTour } from "@/components/common/onboarding-tour";
import { SheetContent, SheetOverlay, SheetTitle } from "@/components/tailgrids/core/sheet";
import { cn } from "@/utils/cn";
import { ReactNode, useState, useEffect } from "react";
import { useNotificationHub } from "@/hooks/use-notification-hub";

export default function WithLayout({ children }: { children: ReactNode }) {
  // Mount real-time SignalR notifications
  useNotificationHub();

  // XL+ sidebar expand/collapse state
  const [isSidebarOpen, setIsSidebarOpen] = useState(true);
  // Mobile sheet open state (< xl breakpoint)
  const [isMobileSheetOpen, setIsMobileSheetOpen] = useState(false);
  // User guide modal state
  const [isUserGuideOpen, setIsUserGuideOpen] = useState(false);
  const isMobile = useIsMobileDevice();

  useEffect(() => {
    const handleOpenUserGuide = () => {
      if (!isMobile) {
        setIsUserGuideOpen(true);
      }
    };
    window.addEventListener("wtp:open_user_guide", handleOpenUserGuide);
    return () => {
      window.removeEventListener("wtp:open_user_guide", handleOpenUserGuide);
    };
  }, [isMobile]);

  const toggleSidebar = () => setIsSidebarOpen((prev) => !prev);

  return (
    <div className="flex h-full">
      {/*  Desktop sidebar (xl+) — always in DOM, toggles width  */}
      <aside
        style={{
          width: isSidebarOpen ? "270px" : "72px",
          minWidth: isSidebarOpen ? "270px" : "72px",
          transition:
            "width 300ms cubic-bezier(0.4,0,0.2,1), min-width 300ms cubic-bezier(0.4,0,0.2,1)",
        }}
        className="hidden shrink-0 overflow-hidden xl:block"
      >
        <Sidebar isSidebarOpen={isSidebarOpen} toggleSidebar={toggleSidebar} />
      </aside>

      {/*  Mobile sidebar (< xl) — Sheet sliding from the left  */}

      <SheetOverlay isOpen={isMobileSheetOpen} onOpenChange={setIsMobileSheetOpen}>
        <SheetContent
          side="left"
          showCloseButton={false}
          className="w-67.5! max-w-67.5! border-r border-card-border bg-card-surface-area p-0"
        >
          <SheetTitle className="sr-only">Sidebar</SheetTitle>
          <Sidebar
            isSidebarOpen={true}
            toggleSidebar={() => {
              setIsMobileSheetOpen(false);
            }}
            onItemClick={() => {
              setIsMobileSheetOpen(false);
            }}
            isMobileSheet
          />
        </SheetContent>
      </SheetOverlay>

      {/*  Main content column  */}
      <div className={cn("min-w-0 flex-1", isSidebarOpen ? "lg:p-4 xl:pr-4" : "lg:py-4 xl:px-4")}>
        <div className="flex h-full flex-col overflow-hidden border-[0.5px] border-card-surface-border bg-card-surface-area lg:rounded-2xl lg:shadow-[0_3px_6px_-2px_rgba(0,0,0,0.02),0_1px_1px_0_rgba(0,0,0,0.04)]">
          <Header onMenuClick={() => setIsMobileSheetOpen(true)} />

          <main className="scrollbar-thin flex-1 min-h-0 overflow-y-auto">
            <div className="mx-auto w-full max-w-none pb-16">{children}</div>
          </main>
        </div>
      </div>

      {/* Floating Active Multi-Timer Bar */}
      <FloatingTimerBar />

      {/* Floating Background ZIP/SQL Import Progress Toast Menu */}
      <FloatingSyncImportBar />

      {/* Global User-Facing Announcement Modal (FSD 5.23.3) */}
      <AnnouncementModal />

      {/* Global Interactive User Guide & Help Modal (Desktop only) */}
      {!isMobile && (
        <UserGuideModal
          isOpen={isUserGuideOpen}
          onClose={() => setIsUserGuideOpen(false)}
        />
      )}

      {/* Global Interactive Onboarding Tour (FSD 5.19 - 6 Spotlights) */}
      <OnboardingTour />
    </div>
  );
}
