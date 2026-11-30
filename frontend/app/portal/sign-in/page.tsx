"use client";

import { useEffect, useRef, useState, type FormEvent } from "react";
import { ApiError, request } from "../../../lib/api";
import { useBranding } from "../../../components/portal-provider";
import { FieldError } from "../../../components/field-error";

function returnPath(): string {
  const value = new URL(window.location.href).searchParams.get("returnUrl") ?? "/";
  if (!value.startsWith("/") || value.startsWith("//") || /[\\\u0000-\u001f]/.test(value)) return "/";
  const target = new URL(value, window.location.origin);
  return target.origin === window.location.origin && target.pathname !== "/portal/sign-in"
    ? `${target.pathname}${target.search}${target.hash}` : "/";
}

export default function SignInPage() {
  const portal = useBranding();
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState("");
  const [errors, setErrors] = useState<Record<string, string[]>>({});
  const summary = useRef<HTMLDivElement>(null);
  useEffect(() => { document.title = `Sign in | ${portal.shortName} Exam Portal`; }, [portal.shortName]);
  useEffect(() => {
    const controller = new AbortController();
    request("/api/v1/auth/session", { signal: controller.signal }).then(() => window.location.replace(returnPath())).catch(error => {
      if (!controller.signal.aborted && !(error instanceof ApiError && error.status === 401)) {
        setMessage("Your session could not be checked. You can try signing in below.");
      }
    });
    return () => controller.abort();
  }, []);
  async function signIn(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy) return;
    const form = new FormData(event.currentTarget);
    setBusy(true); setMessage(""); setErrors({});
    try {
      await request<void>("/api/v1/auth/login", { method: "POST", body: JSON.stringify({
        email: form.get("email"), password: form.get("password"), rememberMe: form.get("rememberMe") === "on",
      }) });
      window.location.assign(returnPath());
    } catch (error) {
      setErrors(error instanceof ApiError ? error.problem.errors ?? {} : {});
      setMessage(error instanceof Error ? error.message : "Sign in could not be completed. Check your connection and try again.");
      requestAnimationFrame(() => summary.current?.focus());
    } finally { setBusy(false); }
  }
  return <div className="public">
    <section className="public__brand" aria-label={`${portal.shortName} Exam Portal`}>
      <a className="brand brand--large" href="/"><img className="brand__logo" src={portal.logoUrl} alt="" width="64" height="64" />
        <span className="brand__text"><b>{portal.shortName}</b><span>Exam Portal</span></span></a>
      <div className="public__pitch"><img className="public__seal" src={portal.logoUrl} alt={`${portal.institutionName} logo`} width="160" height="160" />
        <h2>Examinations at the {portal.institutionName}</h2>
        <p>Write, sit, mark and publish exams in one place. Every mark is kept in a record that cannot be changed without a trace, so any transcript can be checked.</p></div>
      <p className="public__foot">Kigali, Rwanda</p>
    </section>
    <main id="main" className="public__main"><div className="public__card">
      <h1 className="public__title">Sign in</h1><p className="public__lead">Use your AUCA email address and password.</p>
      <form onSubmit={signIn} noValidate aria-busy={busy}>
        <div ref={summary} tabIndex={-1} className="form-error" role="alert">{message}</div>
        <div className="field"><label htmlFor="email">Email address</label>
          <input id="email" name="email" type="email" className="form-control" autoComplete="username" aria-describedby="email-error" />
          <FieldError errors={errors} field="email" /></div>
        <div className="field"><label htmlFor="password">Password</label>
          <input id="password" name="password" type="password" className="form-control" autoComplete="current-password" aria-describedby="password-error" />
          <FieldError errors={errors} field="password" /></div>
        <div className="field field--check"><input id="rememberMe" name="rememberMe" type="checkbox" className="form-check-input" />
          <label htmlFor="rememberMe">Keep me signed in on this computer</label></div>
        <button type="submit" className="btn btn-primary btn-block" disabled={busy}>{busy ? "Signing in…" : "Sign in"}</button>
      </form><p className="hint">Forgot your password? Ask your administrator to reset it.</p>
    </div></main>
  </div>;
}
