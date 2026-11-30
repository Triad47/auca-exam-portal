"use client";

import { createContext, useContext, useEffect, useState, type ReactNode } from "react";
import { request } from "../lib/api";
import type { Branding } from "../lib/contracts";

const initial: Branding = {
  institutionName: "Adventist University of Central Africa", shortName: "AUCA", logoUrl: "/images/auca-logo-256.png",
};
const PortalContext = createContext<Branding>(initial);

export function PortalProvider({ children }: { children: ReactNode }) {
  const [branding, setBranding] = useState(initial);
  const [unavailable, setUnavailable] = useState(false);
  useEffect(() => {
    const controller = new AbortController();
    request<Branding>("/api/v1/branding", { signal: controller.signal }).then(setBranding).catch(() => {
      if (!controller.signal.aborted) setUnavailable(true);
    });
    return () => controller.abort();
  }, []);
  useEffect(() => {
    document.querySelector<HTMLLinkElement>('link[rel="icon"]')?.setAttribute("href", branding.logoUrl);
  }, [branding.logoUrl]);
  return <PortalContext.Provider value={branding}>{unavailable && <p role="status" className="status-message">
    Institution settings could not be loaded. Default branding is shown. Reload the page to try again.</p>}{children}</PortalContext.Provider>;
}

export const useBranding = () => useContext(PortalContext);
