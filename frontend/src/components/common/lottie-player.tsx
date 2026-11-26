"use client";

import React, { useState, useEffect, useMemo } from "react";
import { Lottie } from "lottie-react";
import defaultAnimationData from "@/assets/login-animation";

export interface LottiePlayerProps {
  className?: string;
  loop?: boolean;
  autoplay?: boolean;
  mediaUrl?: string | null;
  mediaType?: "lottie" | "image" | "default" | "auto" | string | null;
  animationData?: any;
}

export default function LottiePlayer({
  className = "w-full h-full",
  loop = true,
  autoplay = true,
  mediaUrl,
  mediaType = "auto",
  animationData,
}: LottiePlayerProps) {
  const [isMounted, setIsMounted] = useState(false);
  const [hasError, setHasError] = useState(false);

  useEffect(() => {
    setIsMounted(true);
    setHasError(false);
  }, [mediaUrl, mediaType]);

  // Determine whether to treat media as a static image or a Lottie animation
  const isImage = useMemo(() => {
    if (!mediaUrl || hasError) return false;
    const type = (mediaType || "auto").toLowerCase();
    if (type === "image") return true;
    if (type === "lottie" || type === "default") return false;

    // Auto-detect based on file extension
    const cleanUrl = mediaUrl.split("?")[0].toLowerCase();
    return (
      cleanUrl.endsWith(".png") ||
      cleanUrl.endsWith(".jpg") ||
      cleanUrl.endsWith(".jpeg") ||
      cleanUrl.endsWith(".webp") ||
      cleanUrl.endsWith(".svg") ||
      cleanUrl.endsWith(".gif")
    );
  }, [mediaUrl, mediaType, hasError]);

  if (!isMounted) {
    return (
      <div className={`flex items-center justify-center animate-pulse ${className}`}>
        <div className="h-40 w-40 rounded-full bg-indigo-100/50 dark:bg-indigo-950/30" />
      </div>
    );
  }

  // Render static image
  if (isImage && mediaUrl && !hasError) {
    return (
      <div className={`flex items-center justify-center overflow-hidden p-2 ${className}`}>
        <img
          src={mediaUrl}
          alt="Login Media Illustration"
          className="max-h-full max-w-full object-contain rounded-2xl drop-shadow-md transition-transform duration-300 hover:scale-105"
          onError={() => setHasError(true)}
        />
      </div>
    );
  }

  // Render Lottie animation (custom JSON URL or default)
  const lottieSource =
    !hasError && mediaUrl && !isImage
      ? mediaUrl
      : animationData || defaultAnimationData;

  return (
    <div className={className}>
      <Lottie
        key={typeof lottieSource === "string" ? lottieSource : "default-lottie"}
        src={lottieSource}
        loop={loop}
        autoplay={autoplay}
        className="w-full h-full"
        style={{ width: "100%", height: "100%" }}
      />
    </div>
  );
}
