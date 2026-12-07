import type { NextConfig } from "next";
import { PHASE_DEVELOPMENT_SERVER } from "next/constants";

// On a laptop, "npm run dev" talks to the backend where VS Code and the launch profile start it. Builds for a server
// get no default: a guessed address could belong to another program, which would then receive passwords.
const developmentBackend = "http://127.0.0.1:5002";

export default function config(phase: string): NextConfig {
  const origin = process.env.PORTAL_API_ORIGIN || (phase === PHASE_DEVELOPMENT_SERVER ? developmentBackend : undefined);
  if (!origin) {
    throw new Error("Set PORTAL_API_ORIGIN to the backend address before building, for example $env:PORTAL_API_ORIGIN = 'http://127.0.0.1:5002'.");
  }
  const backend = new URL(origin);
  if (!["http:", "https:"].includes(backend.protocol) || backend.username || backend.password || backend.pathname !== "/") {
    throw new Error("PORTAL_API_ORIGIN must be an HTTP origin without a path or credentials.");
  }

  return {
    output: "standalone",
    agentRules: false,
    poweredByHeader: false,
    async headers() {
      return [{ source: "/_next/:path*", headers: [{ key: "X-Content-Type-Options", value: "nosniff" }] }];
    },
    async rewrites() {
      return {
        beforeFiles: [
          { source: "/api/:path*", destination: `${backend.origin}/api/:path*` },
          { source: "/branding/:path*", destination: `${backend.origin}/branding/:path*` },
          { source: "/css/:path*", destination: `${backend.origin}/css/:path*` },
          { source: "/fonts/:path*", destination: `${backend.origin}/fonts/:path*` },
          { source: "/images/:path*", destination: `${backend.origin}/images/:path*` },
          { source: "/lib/:path*", destination: `${backend.origin}/lib/:path*` },
        ],
        afterFiles: [],
        fallback: [{ source: "/:path*", destination: `${backend.origin}/:path*` }],
      };
    },
  };
}
