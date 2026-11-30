import type { NextConfig } from "next";

// No default: a guessed port can belong to another program on the computer, which would then receive passwords.
if (!process.env.PORTAL_API_ORIGIN) {
  throw new Error("Set PORTAL_API_ORIGIN to the backend address, for example http://127.0.0.1:5100, before running Next.js.");
}
const backend = new URL(process.env.PORTAL_API_ORIGIN);
if (!["http:", "https:"].includes(backend.protocol) || backend.username || backend.password || backend.pathname !== "/") {
  throw new Error("PORTAL_API_ORIGIN must be an HTTP origin without a path or credentials.");
}

const config: NextConfig = {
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

export default config;
