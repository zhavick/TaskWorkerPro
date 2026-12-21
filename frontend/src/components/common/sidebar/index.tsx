'use client';

import { CollapsibleGroup } from '@/components/tailgrids/core/collapsible';
import { useAppSettings } from '@/hooks/use-app-settings';
import { cn } from '@/utils/cn';
import { Logo } from '@/utils/icon';
import { useTheme } from 'next-themes';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { useMemo, useState } from 'react';
import type { Key } from 'react-aria-components';
import { useQuery } from '@tanstack/react-query';
import { apiClient } from '@/services/api/client';
import { NAV_DATA } from './data';
import { CloseIcon, SidebarExpandedIcon, ThreeDots } from './icon';
import NavItem from './nav-item';
import { findActiveGroupKey } from './utils';
import { useCurrentUser } from '@/hooks/use-current-user';
import { useIsMobileDevice } from '@/hooks/use-is-mobile';

export default function Sidebar({
    isSidebarOpen,
    toggleSidebar,
    isMobileSheet = false,
    onItemClick,
}: {
    isSidebarOpen: boolean;
    toggleSidebar: () => void;
    isMobileSheet?: boolean;
    onItemClick?: () => void;
}) {
    const pathname = usePathname();
    const { theme } = useTheme();
    const { appName } = useAppSettings();
    const { isAdmin, isStaff, canManageCompany, isPurgeAdmin, enableDms, enableTicketing, enableInvoicing, enableWorkload, enableSignOff, enableGamification } = useCurrentUser();
    const isMobileDevice = useIsMobileDevice();

    // Query unread messages count untuk badge dinamis pada menu "Pesan & Komunikasi"
    const { data: messagesUnreadData } = useQuery<{ unreadCount: number }>({
        queryKey: ['messagesUnreadCount'],
        queryFn: async () => {
            try {
                const res = await apiClient.get('/messages/unread-count');
                return res.data || { unreadCount: 0 };
            } catch {
                return { unreadCount: 0 };
            }
        },
        refetchInterval: 4000,
        refetchOnWindowFocus: true,
    });
    const unreadMessagesCount = messagesUnreadData?.unreadCount ?? 0;

    // Query unread general notifications count untuk badge pada menu "Pusat Notifikasi"
    const { data: notificationsUnreadData } = useQuery<{ unreadCount: number }>({
        queryKey: ['notifications-unread-count'],
        queryFn: async () => {
            try {
                const res = await apiClient.get('/notifications/unread-count');
                return res.data?.data || { unreadCount: 0 };
            } catch {
                return { unreadCount: 0 };
            }
        },
        refetchInterval: 8000,
        refetchOnWindowFocus: true,
    });
    const unreadNotificationsCount = notificationsUnreadData?.unreadCount ?? 0;

    // Filter navigasi berdasarkan 3 Role: Admin (Perawatan), Project Manager (Admin Perusahaan), Staff (Pengguna Biasa)
    const filteredNavData = useMemo(() => {
        return NAV_DATA.map((section) => ({
            ...section,
            items: section.items.filter((item: any) => {
                // Sembunyikan Panduan Pengguna jika user mengakses lewat perangkat mobile
                if ((isMobileSheet || isMobileDevice) && (item.url === '/guide' || item.title === 'Panduan Pengguna')) {
                    return false;
                }
                if (item.adminOnly) {
                    return isAdmin || (item.url === '/configuration' && isPurgeAdmin);
                }
                if (item.companyAdminOnly) {
                    return canManageCompany;
                }
                if (isStaff && (item.title === 'Gamifikasi & Hadiah' || item.items?.some((sub: any) => sub.url?.startsWith('/gamification')))) {
                    if (!enableGamification) return false;
                }
                if (!isAdmin) {
                    if (item.url === '/issues' && !enableTicketing) return false;
                    if ((item.url === '/invoices' || item.title === 'Invoice & Tagihan' || item.items?.some((sub: any) => sub.url?.startsWith('/invoices'))) && (!canManageCompany || !enableInvoicing)) return false;
                    if (item.url === '/documents' && !enableDms) return false;
                    if (item.url === '/workload-planner' && !enableWorkload) return false;
                    if (item.url === '/sign-offs' && !enableSignOff) return false;
                }
                return true;
            }),
        })).filter((section) => section.items.length > 0);
    }, [isAdmin, isStaff, canManageCompany, isPurgeAdmin, enableDms, enableTicketing, enableInvoicing, enableWorkload, enableSignOff, enableGamification, isMobileSheet, isMobileDevice]);

    // Compute which group should be open based on the current route
    const activeGroupKey = useMemo(
        () => findActiveGroupKey(pathname),
        [pathname],
    );

    const [expandedKeys, setExpandedKeys] = useState<Set<Key>>(
        () => new Set<Key>(activeGroupKey ? [activeGroupKey] : []),
    );

    return (
        <div className='flex h-full flex-col overflow-hidden'>
            {/* Header */}
            <div
                className={cn(
                    'flex items-center px-4 pt-7 text-text-primary',
                    isSidebarOpen
                        ? 'justify-between'
                        : 'flex-col justify-center gap-4',
                )}
            >
                <Link
                    href='/'
                    className='flex items-center gap-3 overflow-hidden min-w-0 group'
                    title={appName}
                >
                    <Logo className='h-8 w-8 shrink-0' />
                    {isSidebarOpen && (
                        <span className='truncate text-lg font-bold tracking-tight text-text-primary transition-colors group-hover:text-primary'>
                            {appName}
                        </span>
                    )}
                </Link>

                <button
                    onClick={() => toggleSidebar()}
                    className={cn(
                        'p-1.5 transition-colors',
                        isMobileSheet
                            ? 'rounded-lg text-icon-tertiary hover:bg-background-gray-primary hover:text-text-primary'
                            : 'text-icon-tertiary hover:text-text-secondary',
                    )}
                    aria-label={
                        isMobileSheet ? 'Close sidebar' : 'Toggle sidebar'
                    }
                >
                    {isMobileSheet ? <CloseIcon /> : <SidebarExpandedIcon />}
                </button>
            </div>

            {/* Navigation */}
            <nav
                className={cn(
                    'scrollbar-thin flex-1 overflow-y-auto',
                    isSidebarOpen ? 'mt-7 space-y-6 px-4' : 'mt-5 px-2',
                )}
            >
                <CollapsibleGroup
                    expandedKeys={expandedKeys}
                    onExpandedChange={setExpandedKeys}
                >
                    {filteredNavData.map((section) => (
                        <div key={section.label}>
                            {/* Expanded: show section label | Collapsed: show divider between sections */}
                            {isSidebarOpen ? (
                                <p className='mt-6 mb-4 text-xs text-text-tertiary uppercase'>
                                    {section.label}
                                </p>
                            ) : (
                                section.label && (
                                    <span className='flex items-center justify-center pt-6 pb-4 text-icon-secondary'>
                                        <ThreeDots />
                                    </span>
                                )
                            )}

                            <div
                                className={cn(
                                    'space-y-1',
                                    !isSidebarOpen && 'space-y-1.5',
                                )}
                            >
                                {section.items.map((item) => {
                                    let badgeCount: number | undefined = undefined;
                                    if (item.url === '/messages') {
                                        badgeCount = unreadMessagesCount > 0 ? unreadMessagesCount : undefined;
                                    } else if (item.url === '/notifications') {
                                        badgeCount = unreadNotificationsCount > 0 ? unreadNotificationsCount : undefined;
                                    }

                                    return (
                                        <NavItem
                                            key={item.title}
                                            id={(item as any).id || item.title}
                                            icon={item.icon}
                                            label={item.title}
                                            href={item.url}
                                            items={item.items}
                                            collapsed={!isSidebarOpen}
                                            onItemClick={onItemClick}
                                            badge={badgeCount}
                                        />
                                    );
                                })}
                            </div>
                        </div>
                    ))}
                </CollapsibleGroup>
            </nav>
        </div>
    );
}
