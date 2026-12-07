"use client";

import { useEffect, useRef, useState, type ReactNode } from "react";
import { ApiError, request } from "../lib/api";
import type { Presentation, Session } from "../lib/contracts";
import { useBranding } from "./portal-provider";
import { Navigation } from "./navigation";
import { Icon } from "./icon";

export function ApplicationShell({ children }: { children: ReactNode }) {
  const portal = useBranding();
  const [session, setSession] = useState<Session | null>(null);
  const [presentation, setPresentation] = useState<Presentation | null>(null);
  const [message, setMessage] = useState("");
  const [open, setOpen] = useState(false);
  const [narrow, setNarrow] = useState(false);
  const [signingOut, setSigningOut] = useState(false);
  const toggle = useRef<HTMLButtonElement>(null);
  const sidebar = useRef<HTMLElement>(null);
  const menu = useRef<HTMLDetailsElement>(null);
  const wasOpen = useRef(false);
  useEffect(() => {
    const controller = new AbortController();
    Promise.all([
      request<Session>("/api/v1/auth/session", { signal: controller.signal }),
      request<Presentation>("/api/v1/presentation", { signal: controller.signal }),
    ]).then(([account, settings]) => {
      if (account.mustChangePassword) { window.location.replace("/Account/ChangePassword"); return; }
      if (account.twoFactorSetupRequired) { window.location.replace("/Account/TwoFactor"); return; }
      setSession(account); setPresentation(settings);
    }).catch(error => {
      if (controller.signal.aborted) return;
      if (error instanceof ApiError && error.status === 401) {
        window.location.replace(`/portal/sign-in?returnUrl=${encodeURIComponent(window.location.pathname + window.location.search)}`);
      } else setMessage(error instanceof Error ? error.message : "Your account could not be loaded. Reload the page.");
    });
    const media = window.matchMedia("(max-width: 60rem)");
    const sync = () => { setNarrow(media.matches); if (!media.matches) setOpen(false); };
    sync(); media.addEventListener("change", sync);
    return () => { controller.abort(); media.removeEventListener("change", sync); };
  }, []);
  useEffect(() => {
    document.body.classList.toggle("sidebar-collapsible", narrow);
    document.body.classList.toggle("sidebar-open", open);
    if (open) sidebar.current?.querySelector<HTMLButtonElement>(".sidebar__close")?.focus();
    else if (wasOpen.current && narrow) toggle.current?.focus();
    wasOpen.current = open;
    return () => { document.body.classList.remove("sidebar-collapsible", "sidebar-open"); };
  }, [narrow, open]);
  useEffect(() => {
    const handleKey = (event: KeyboardEvent) => {
      if (open && event.key === "Tab") {
        const controls = sidebar.current?.querySelectorAll<HTMLElement>("a[href], button:not([hidden]):not([disabled])");
        const first = controls?.[0];
        const last = controls?.[controls.length - 1];
        if (event.shiftKey ? document.activeElement === first : document.activeElement === last) {
          event.preventDefault();
          (event.shiftKey ? last : first)?.focus();
        }
      } else if (event.key === "Escape") {
        if (open) setOpen(false);
        else if (menu.current?.open) { menu.current.open = false; menu.current.querySelector("summary")?.focus(); }
      }
    };
    const dismiss = (event: MouseEvent) => { if (menu.current && !menu.current.contains(event.target as Node)) menu.current.open = false; };
    document.addEventListener("keydown", handleKey); document.addEventListener("click", dismiss);
    return () => { document.removeEventListener("keydown", handleKey); document.removeEventListener("click", dismiss); };
  }, [open]);
  async function signOut() {
    if (signingOut) return;
    setSigningOut(true);
    try { await request<void>("/api/v1/auth/logout", { method: "POST" }); setSession(null); window.location.assign("/portal/sign-in"); }
    catch (error) { setMessage(error instanceof Error ? error.message : "Sign out failed. Try again."); setSigningOut(false); }
  }
  if (!session) return <main id="main" className="page"><p role={message ? "alert" : "status"}>{message || "Loading your account…"}</p></main>;
  if (!session.roles.includes("Administrator")) return <main id="main" className="page"><h1>Access denied</h1>
    <p>This page is for administrators. Open your home page to continue.</p><a href="/" className="btn btn-primary">Open home page</a></main>;
  const initials = session.fullName.split(" ").slice(0, 2).map(part => part[0]).join("").toUpperCase();
  return <><a className="skip-link" href="#main" inert={open}>Skip to main content</a><div className="app">
    <aside ref={sidebar} className="sidebar" id="sidebar" aria-label="Main menu" role={open ? "dialog" : undefined}
      aria-modal={open || undefined} inert={narrow && !open}><div className="sidebar__brand">
      <a className="brand" href="/"><img className="brand__logo" src={portal.logoUrl} alt="" width="40" height="40" />
        <span className="brand__text"><b>{portal.shortName}</b><span>Exam Portal</span></span></a>
      <button type="button" className="sidebar__close" aria-label="Close menu" hidden={!narrow} onClick={() => setOpen(false)}><Icon name="close" /></button>
    </div><nav className="sidebar__nav" aria-label="Main"><Navigation session={session} /></nav><p className="sidebar__foot">{portal.institutionName}</p></aside>
    <div className="sidebar-backdrop" hidden={!open} onClick={() => setOpen(false)} />
    <div className="app__main" inert={open}><header className="topbar">
      <button ref={toggle} type="button" className="topbar__menu" aria-controls="sidebar" aria-expanded={open} aria-label="Open menu" hidden={!narrow} onClick={() => setOpen(true)}><Icon name="menu" /><span>Menu</span></button>
      <a className="brand topbar__brand" href="/" aria-label={`${portal.shortName} Exam Portal home`}><img className="brand__logo" src={portal.logoUrl} alt="" width="32" height="32" /></a>
      <p className="topbar__area">Administration</p><p className="topbar__term">{presentation?.academicYear}, semester {presentation?.semester}</p>
      <form className="topbar__search" action="/Search" method="get" role="search"><Icon name="search" /><label htmlFor="site-search" className="visually-hidden">Search people, courses and exams</label>
        <input id="site-search" name="q" type="search" className="form-control" placeholder="Search people, courses and exams" autoComplete="off" minLength={2} /></form>
      <details ref={menu} className="usermenu"><summary className="usermenu__toggle" aria-label={`Open account menu for ${session.fullName}`}><span className="avatar" aria-hidden="true">{initials}</span>
        <span className="usermenu__who"><b>{session.fullName}</b><span>Administrator</span></span><Icon name="chevron" /></summary>
        <div className="usermenu__panel"><p className="usermenu__email">{session.email}</p><a className="usermenu__item" href="/Account/ChangePassword"><Icon name="user" />Account settings</a>
          <button className="usermenu__item" onClick={signOut} disabled={signingOut}><Icon name="logout" />Sign out</button></div></details>
    </header>{presentation?.announcementEnabled && presentation.announcement && <div className="announcement" role="status"><Icon name="message" /><p>{presentation.announcement}</p></div>}
    <main id="main" className="page" tabIndex={-1}>{message && <p className="form-error" role="alert">{message}</p>}{children}</main></div>
  </div></>;
}
