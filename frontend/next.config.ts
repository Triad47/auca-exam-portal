import type { NextConfig } from "next";

const backend = new URL(process.env.PORTAL_API_ORIGIN ?? "http://127.0.0.1:5000");
if (!["http:", "https:"].includes(backend.protocol) || backend.username || backend.password || backend.pathname !== "/") {
  throw new Error("PORTAL_API_ORIGIN must be an HTTP origin without a path or credentials.");
}

const config: NextConfig = {
  agentRules: false,
  poweredByHeader: false,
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
