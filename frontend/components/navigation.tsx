import { usePathname } from "next/navigation";
import { Icon } from "./icon";
import type { Session } from "../lib/contracts";

type NavLink = [string, string, string];
const sections: [string, string, NavLink[]][] = [
  ["Administrator", "Administration", [["Users", "/Admin/Users", "users"], ["Courses", "/portal/admin/courses", "book"], ["Faculties", "/Admin/Academic", "building"], ["Settings", "/Admin/Settings", "sliders"]]],
  ["ExamOfficer", "Exam office", [["Exam sessions", "/ExamOfficer", "calendar"], ["Appeals", "/ExamOfficer/Appeals", "message"], ["Integrity reports", "/ExamOfficer/Reports", "eye"], ["Rooms", "/ExamOfficer/Rooms", "door"], ["Extra time", "/ExamOfficer/Accommodations", "clock"], ["Record check", "/ExamOfficer/Integrity", "shield"], ["Audit log", "/ExamOfficer/AuditLog", "log"]]],
  ["Lecturer", "Teaching", [["My courses", "/Lecturer", "book"], ["Exam builder", "/Lecturer/Exams", "layers"], ["Grading", "/Lecturer/Grading", "check"], ["Results", "/Lecturer/Results", "chart"], ["Appeals", "/Lecturer/Appeals", "message"]]],
  ["Moderator", "Moderation", [["Questions to review", "/Moderator", "eye"]]],
  ["Invigilator", "Invigilation", [["Live sessions", "/Invigilator", "monitor"]]],
  ["Student", "", [["My exams", "/Student", "pen"], ["My results", "/Student/Results", "chart"], ["Transcripts", "/Student/Transcripts", "file"]]],
];

export function Navigation({ session }: { session: Session }) {
  const path = usePathname();
  const allowed = sections.filter(([role]) => session.roles.includes(role));
  return <><ul className="nav-list"><li><a className="nav-link" href="/"><Icon name="home" /><span>Home</span></a></li></ul>
    {allowed.map(([role, heading, links]) => <div key={role}>
      {allowed.length > 1 && heading && <p className="nav-heading">{heading}</p>}
      <ul className="nav-list">{links.map(([text, href, icon]) => <li key={href}><a className="nav-link" href={href}
        aria-current={path.startsWith(href) ? "page" : undefined}><Icon name={icon} />
        <span>{text === "My courses" && session.roles.includes("Administrator") ? "Courses and questions" : text}</span></a></li>)}</ul>
    </div>)}</>;
}
