import { NextRequest, NextResponse } from "next/server";

// Next.js passes X-Forwarded-For from the visitor to the backend unchanged, and the backend believes it because the
// request comes from this machine. Without an HTTPS proxy in front that sets these headers, any visitor could choose
// the address the backend uses for sign in limits and the exam network check, so they are removed.
const proxySetsForwardedHeaders = process.env.PORTAL_BEHIND_PROXY === "true";
const forwardedHeaders = ["x-forwarded-for", "x-forwarded-proto", "x-real-ip", "forwarded"];

export function proxy(request: NextRequest) {
  const headers = new Headers(request.headers);
  if (!proxySetsForwardedHeaders) forwardedHeaders.forEach(name => headers.delete(name));
  if (!request.nextUrl.pathname.startsWith("/portal")) return NextResponse.next({ request: { headers } });

  const nonce = btoa(crypto.randomUUID());
  const development = process.env.NODE_ENV === "development";
  const policy = [
    "default-src 'self'",
    `script-src 'self' 'nonce-${nonce}' 'strict-dynamic'${development ? " 'unsafe-eval'" : ""}`,
    `style-src 'self' 'nonce-${nonce}'`,
    "img-src 'self' data:",
    "font-src 'self'",
    `connect-src 'self'${development ? " ws://localhost:* wss://localhost:* ws://127.0.0.1:* wss://127.0.0.1:*" : ""}`,
    "object-src 'none'",
    "base-uri 'self'",
    "form-action 'self'",
    "frame-ancestors 'none'",
  ].join("; ");
  headers.set("x-nonce", nonce);
  headers.set("Content-Security-Policy", policy);
  const response = NextResponse.next({ request: { headers } });
  response.headers.set("Content-Security-Policy", policy);
  response.headers.set("Cache-Control", "no-store");
  response.headers.set("X-Content-Type-Options", "nosniff");
  response.headers.set("Referrer-Policy", "strict-origin-when-cross-origin");
  response.headers.set("Permissions-Policy", "camera=(), microphone=(), geolocation=(), payment=()");
  if (!development) response.headers.set("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
  return response;
}

// Every request except Next.js's own build files, because the backend pages and API are reached through rewrites.
export const config = { matcher: ["/((?!_next/static|_next/image).*)"] };
