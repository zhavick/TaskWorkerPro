"use client";

import React from "react";
import { useParams, useRouter } from "next/navigation";
import { useQuery } from "@tanstack/react-query";
import { apiClient } from "@/services/api/client";
import { AlertCircle, ArrowLeft, Loader2 } from "lucide-react";
import { Button } from "@/components/tailgrids/core/button";
import { useCurrentUser } from "@/hooks/use-current-user";
import {
  PublicProfileView,
  type PublicProfileData,
} from "@/components/profile/public-profile-view";

export default function PublicUserProfilePage() {
  const params = useParams();
  const router = useRouter();
  const userId = params.id as string;
  const { userId: currentUserId } = useCurrentUser();

  const {
    data: profileData,
    isLoading,
    error,
  } = useQuery<PublicProfileData>({
    queryKey: ["publicUserProfile", userId],
    queryFn: async () => {
      const res = await apiClient.get(`/profile/${userId}`);
      return res.data.data;
    },
    enabled: !!userId,
  });

  if (isLoading) {
    return (
      <div className="flex h-96 items-center justify-center">
        <div className="text-center space-y-3">
          <Loader2 className="mx-auto h-8 w-8 animate-spin text-indigo-600" />
          <p className="text-xs text-gray-500 font-medium">
            Memuat profil lengkap pengguna...
          </p>
        </div>
      </div>
    );
  }

  if (error || !profileData) {
    return (
      <div className="py-20 text-center space-y-4 px-4">
        <AlertCircle className="mx-auto h-12 w-12 text-rose-500" />
        <h2 className="text-lg font-bold text-gray-900 dark:text-white">
          Profil Pengguna Tidak Ditemukan
        </h2>
        <p className="text-xs text-gray-500 max-w-md mx-auto">
          Pengguna ini tidak terdaftar, telah dihapus, atau Anda tidak memiliki hak akses
          untuk melihat profil ini.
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

  return (
    <PublicProfileView
      profileData={profileData}
      currentUserId={currentUserId}
      backHref="/members"
      backLabel="Direktori Tim"
      headerTitle="Profil Publik Pengguna"
      breadcrumbItems={[
        { href: "/", label: "Home" },
        { href: "/members", label: "Anggota Tim" },
        { href: `/profile/${userId}`, label: profileData.fullName },
      ]}
    />
  );
}
