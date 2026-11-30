"use client";

import { useEffect, useState } from "react";
import { useSearchParams } from "next/navigation";
import { request } from "../../../../lib/api";
import type { Course, PagedList } from "../../../../lib/contracts";
import { Icon } from "../../../../components/icon";
import { useBranding } from "../../../../components/portal-provider";

export default function CoursesPage() {
  const portal = useBranding();
  const query = useSearchParams();
  const page = Math.max(1, Number(query.get("pageNumber")) || 1);
  const [courses, setCourses] = useState<PagedList<Course> | null>(null);
  const [message, setMessage] = useState("");
  const [filter, setFilter] = useState("");
  useEffect(() => {
    const controller = new AbortController();
    request<PagedList<Course>>(`/api/v1/courses?page=${page}`, { signal: controller.signal }).then(setCourses).catch(error => {
      if (!controller.signal.aborted) setMessage(error instanceof Error ? error.message : "Courses could not be loaded. Reload the page.");
    });
    return () => controller.abort();
  }, [page]);
  useEffect(() => { document.title = `Courses | ${portal.shortName} Exam Portal`; }, [portal.shortName]);
  const term = filter.trim().toLowerCase();
  const visible = courses?.items.filter(course => `${course.code} ${course.title} ${course.departmentName}`.toLowerCase().includes(term)) ?? [];
  return <><div className="page-header"><h1>Courses</h1><a className="btn btn-primary" href="/portal/admin/courses/create">Add course</a></div>
    {query.get("added") === "1" && <p className="status-message" role="status">Course added.</p>}
    {message && <p className="form-error" role="alert">{message}</p>}
    {!courses && !message && <p role="status">Loading courses…</p>}
    {courses?.totalCount === 0 && <div className="empty-state"><p>No courses yet. Add the first course so lecturers can start building their question banks.</p></div>}
    {courses && courses.totalCount > 0 && <><div className="toolbar"><div className="toolbar__search"><Icon name="search" />
      <label htmlFor="course-filter" className="visually-hidden">{courses.totalPages > 1 ? "Filter this page by code, title or department" : "Filter by code, title or department"}</label>
      <input id="course-filter" className="form-control" placeholder={courses.totalPages > 1 ? "Filter this page by code, title or department" : "Filter by code, title or department"} autoComplete="off" value={filter} onChange={event => setFilter(event.target.value)} /></div></div>
      <div className="table-wrap"><table className="table table--stack" id="courses-table"><thead><tr><th scope="col">Code</th><th scope="col">Title</th><th scope="col">Department</th><th scope="col" className="num">Credits</th></tr></thead>
        <tbody>{visible.map(course => <tr key={course.id}><td className="code" data-label="Code"><a href={`/Admin/Courses/Details/${course.id}`}>{course.code}</a></td>
          <td data-label="Title">{course.title}</td><td data-label="Department">{course.departmentName}</td><td className="num" data-label="Credits">{course.credits}</td></tr>)}</tbody></table></div>
      {visible.length === 0 && <p className="hint" role="status">{courses.totalPages > 1
        ? "No course on this page matches that filter. Clear the filter and open the next page to keep looking."
        : "No course matches that filter."}</p>}
      {courses.totalPages > 1 && <nav className="pager" aria-label="Pages">
        {courses.hasPrevious && <a href={`?pageNumber=${page - 1}`}>Previous page</a>}
        <span>Page {courses.page} of {courses.totalPages} ({courses.totalCount} courses)</span>
        {courses.hasNext && <a href={`?pageNumber=${page + 1}`}>Next page</a>}
      </nav>}</>}
  </>;
}
