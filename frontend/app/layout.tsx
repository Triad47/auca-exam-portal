import type { Metadata } from "next";
import type { ReactNode } from "react";
import { PortalProvider } from "../components/portal-provider";

export const dynamic = "force-dynamic";
export const metadata: Metadata = { title: "AUCA Exam Portal", robots: { index: false, follow: false } };

export default function RootLayout({ children }: { children: ReactNode }) {
  return <html lang="en"><head>
    <link rel="icon" href="/images/auca-logo-64.png" />
    <link rel="stylesheet" href="/lib/bootstrap/css/bootstrap.min.css" />
    <link rel="stylesheet" href="/css/tokens.css" />
    <link rel="stylesheet" href="/css/site.css" />
    <link rel="stylesheet" href="/css/shell.css" />
  </head><body className="app-body"><PortalProvider>{children}</PortalProvider></body></html>;
}
