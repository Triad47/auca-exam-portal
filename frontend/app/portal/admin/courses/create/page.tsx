"use client";

import { useEffect, useRef, useState, type FormEvent } from "react";
import { ApiError, request } from "../../../../../lib/api";
import type { Department } from "../../../../../lib/contracts";
import { FieldError, fieldErrors } from "../../../../../components/field-error";
import { useBranding } from "../../../../../components/portal-provider";

export default function CreateCoursePage() {
  const portal = useBranding();
  const [departments, setDepartments] = useState<Department[]>([]);
  const [loaded, setLoaded] = useState(false);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState("");
  const [errors, setErrors] = useState<Record<string, string[]>>({});
  const summary = useRef<HTMLDivElement>(null);
  useEffect(() => {
    const controller = new AbortController();
    request<Department[]>("/api/v1/courses/departments", { signal: controller.signal }).then(rows => { setDepartments(rows); setLoaded(true); }).catch(error => {
      if (!controller.signal.aborted) setMessage(error instanceof Error ? error.message : "Departments could not be loaded. Reload the page.");
    });
    return () => controller.abort();
  }, []);
  useEffect(() => { document.title = `Add course | ${portal.shortName} Exam Portal`; }, [portal.shortName]);
  async function create(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || !loaded) return;
    const formElement = event.currentTarget;
    const form = new FormData(formElement);
    setBusy(true); setMessage(""); setErrors({});
    try {
      await request<{ id: number }>("/api/v1/courses", { method: "POST", body: JSON.stringify({
        departmentId: Number(form.get("departmentId")), code: form.get("code"), title: form.get("title"), credits: Number(form.get("credits")),
      }) });
      window.location.assign("/portal/admin/courses?added=1");
    } catch (error) {
      const fields = error instanceof ApiError ? error.problem.errors ?? {} : {};
      setErrors(fields);
      setMessage(Object.keys(fields).length ? "Check the marked fields and try again." : error instanceof Error ? error.message : "The course could not be added. Check your connection and try again.");
      requestAnimationFrame(() => {
        const first = ["departmentId", "code", "title", "credits"].find(name => fieldErrors(fields, name).length > 0);
        if (first) formElement.querySelector<HTMLElement>(`[name="${first}"]`)?.focus();
        else summary.current?.focus();
      });
    } finally { setBusy(false); }
  }
  return <div className="narrow"><p className="breadcrumb-link"><a href="/portal/admin/courses">Courses</a></p><h1>Add course</h1>
    <form onSubmit={create} noValidate aria-busy={busy}>
      <div ref={summary} tabIndex={-1} className="form-error" role="alert">{message}</div>
      <div className="field"><label htmlFor="departmentId">Department</label><select id="departmentId" name="departmentId" className="form-select" aria-describedby="departmentId-error" aria-invalid={fieldErrors(errors, "departmentId").length > 0} disabled={!loaded} required>
        <option value="">{loaded ? "Choose a department" : "Loading departments…"}</option>{departments.map(department => <option key={department.id} value={department.id}>{department.name} ({department.facultyName})</option>)}
      </select><FieldError errors={errors} field="departmentId" /></div>
      <div className="field"><label htmlFor="code">Course code</label><input id="code" name="code" className="form-control field--short" maxLength={16} aria-describedby="code-hint code-error" aria-invalid={fieldErrors(errors, "code").length > 0} required />
        <p id="code-hint" className="hint">For example SENG 2111. Letters are saved in capitals.</p><FieldError errors={errors} field="code" /></div>
      <div className="field"><label htmlFor="title">Course title</label><input id="title" name="title" className="form-control" maxLength={200} aria-describedby="title-error" aria-invalid={fieldErrors(errors, "title").length > 0} required /><FieldError errors={errors} field="title" /></div>
      <div className="field"><label htmlFor="credits">Credits</label><input id="credits" name="credits" className="form-control field--short" inputMode="numeric" aria-describedby="credits-error" aria-invalid={fieldErrors(errors, "credits").length > 0} required /><FieldError errors={errors} field="credits" /></div>
      <div className="form-actions"><button type="submit" className="btn btn-primary" disabled={busy || !loaded}>{busy ? "Adding course…" : "Add course"}</button><a href="/portal/admin/courses" className="btn btn-link">Cancel</a></div>
    </form>
  </div>;
}
