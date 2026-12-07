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
  const requestedPage = Number(query.get("pageNumber"));
  const page = Number.isSafeInteger(requestedPage) && requestedPage > 0 ? requestedPage : 1;
  const search = query.get("search")?.trim() ?? "";
  const [courses, setCourses] = useState<PagedList<Course> | null>(null);
  const [message, setMessage] = useState("");
  useEffect(() => {
    const controller = new AbortController();
    setCourses(null); setMessage("");
    const parameters = new URLSearchParams({ page: String(page) });
    if (search) parameters.set("search", search);
    request<PagedList<Course>>(`/api/v1/courses?${parameters}`, { signal: controller.signal }).then(setCourses).catch(error => {
      if (!controller.signal.aborted) setMessage(error instanceof Error ? error.message : "Courses could not be loaded. Reload the page.");
    });
    return () => controller.abort();
  }, [page, search]);
  useEffect(() => { document.title = `Courses | ${portal.shortName} Exam Portal`; }, [portal.shortName]);
  const pageLink = (target: number) => {
    const parameters = new URLSearchParams({ pageNumber: String(target) });
    if (search) parameters.set("search", search);
    return `?${parameters}`;
  };
  return <><div className="page-header"><h1>Courses</h1><a className="btn btn-primary" href="/portal/admin/courses/create">Add course</a></div>
    {query.get("added") === "1" && <p className="status-message" role="status">Course added.</p>}
    {message && <p className="form-error" role="alert">{message}</p>}
    {!courses && !message && <p role="status">Loading courses…</p>}
    {courses && <form className="toolbar" role="search" method="get" action="/portal/admin/courses"><div className="toolbar__search"><Icon name="search" />
      <label htmlFor="course-search" className="visually-hidden">Search all courses by code, title or department</label>
      <input key={search} id="course-search" name="search" className="form-control" placeholder="Search all courses" autoComplete="off" maxLength={100} defaultValue={search} /></div>
      <button type="submit" className="btn btn-outline-primary">Search courses</button>{search && <a href="/portal/admin/courses" className="btn btn-link">Clear search</a>}</form>}
    {courses?.totalCount === 0 && <div className="empty-state"><p>{search ? "No courses match that search. Try another code, title or department." : "No courses yet. Add the first course so lecturers can start building their question banks."}</p></div>}
    {courses && courses.totalCount > 0 && <>
      <div className="table-wrap"><table className="table table--stack" id="courses-table"><thead><tr><th scope="col">Code</th><th scope="col">Title</th><th scope="col">Department</th><th scope="col" className="num">Credits</th></tr></thead>
        <tbody>{courses.items.map(course => <tr key={course.id}><td className="code" data-label="Code"><a href={`/Admin/Courses/Details/${course.id}`}>{course.code}</a></td>
          <td data-label="Title">{course.title}</td><td data-label="Department">{course.departmentName}</td><td className="num" data-label="Credits">{course.credits}</td></tr>)}</tbody></table></div>
      {courses.items.length === 0 && <p className="hint" role="status">No courses on this page. Return to the first page.</p>}
      {courses.totalPages > 1 && <nav className="pager" aria-label="Pages">
        {courses.hasPrevious && <a href={pageLink(courses.page - 1)}>Previous page</a>}
        <span>Page {courses.page} of {courses.totalPages} ({courses.totalCount} courses)</span>
        {courses.hasNext && <a href={pageLink(courses.page + 1)}>Next page</a>}
      </nav>}</>}
  </>;
}
