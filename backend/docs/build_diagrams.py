from __future__ import annotations

import xml.etree.ElementTree as ET
from pathlib import Path


OUTPUT = Path(__file__).with_name("exam-portal-diagrams.drawio")

INK = "#263747"
BLUE = "#EAF2FA"
BLUE_LINE = "#7895B2"
GREEN = "#E8F4E9"
GREEN_LINE = "#7DA987"
AMBER = "#FFF3D8"
AMBER_LINE = "#CAAA5D"
GRAY = "#F3F5F7"
GRAY_LINE = "#A7B1BC"


def page(book: ET.Element, name: str, width: int, height: int) -> ET.Element:
    diagram = ET.SubElement(book, "diagram", id=name.lower().replace(" ", "-"), name=name)
    model = ET.SubElement(diagram, "mxGraphModel", dx="1200", dy="800", grid="1", gridSize="10",
                          guides="1", tooltips="1", connect="1", arrows="1", fold="1",
                          page="1", pageScale="1", pageWidth=str(width), pageHeight=str(height), math="0",
                          adaptiveColors="auto")
    root = ET.SubElement(model, "root")
    ET.SubElement(root, "mxCell", id="0")
    ET.SubElement(root, "mxCell", id="1", parent="0")
    return root


def node(root: ET.Element, id: str, value: str, x: int, y: int, w: int, h: int, style: str) -> None:
    cell = ET.SubElement(root, "mxCell", id=id, value=value, style=style, vertex="1", parent="1")
    ET.SubElement(cell, "mxGeometry", x=str(x), y=str(y), width=str(w), height=str(h), **{"as": "geometry"})


def text(root, id, value, x, y, w, h, size=14, align="left", bold=False, color=INK):
    node(root, id, value, x, y, w, h,
         f"text;whiteSpace=wrap;html=1;align={align};verticalAlign=middle;spacing=0;"
         f"fontSize={size};fontColor={color};fontStyle={1 if bold else 0};")


def shape(root, id, value, x, y, w=245, h=64, fill=BLUE, stroke=BLUE_LINE, kind="rounded=1", size=14):
    node(root, id, value, x, y, w, h,
         f"{kind};whiteSpace=wrap;html=1;align=center;verticalAlign=middle;spacing=8;"
         f"fillColor={fill};strokeColor={stroke};strokeWidth=1.5;fontColor={INK};fontSize={size};")


def wire(root, id, points, label="", dashed=False, arrow=True, color="#61778B", label_at=None):
    cell = ET.SubElement(root, "mxCell", id=id, value="",
                         style=f"edgeStyle=orthogonalEdgeStyle;rounded=0;html=1;jettySize=auto;"
                               f"endArrow={'block' if arrow else 'none'};endFill=1;strokeWidth=1.5;"
                               f"strokeColor={color};dashed={1 if dashed else 0};",
                         edge="1", parent="1")
    geo = ET.SubElement(cell, "mxGeometry", relative="1", **{"as": "geometry"})
    ET.SubElement(geo, "mxPoint", x=str(points[0][0]), y=str(points[0][1]), **{"as": "sourcePoint"})
    ET.SubElement(geo, "mxPoint", x=str(points[-1][0]), y=str(points[-1][1]), **{"as": "targetPoint"})
    if len(points) > 2:
        arr = ET.SubElement(geo, "Array", **{"as": "points"})
        for x, y in points[1:-1]:
            ET.SubElement(arr, "mxPoint", x=str(x), y=str(y))
    if label:
        lx, ly, lw = label_at or ((points[0][0] + points[-1][0]) // 2 - 65, min(points[0][1], points[-1][1]) - 24, 130)
        text(root, id + "_label", label, lx, ly, lw, 22, 12, "center", color=color)


def header(root, title, subtitle, width):
    text(root, "title", title, 60, 26, width - 120, 42, 25, "left", True)
    text(root, "subtitle", subtitle, 62, 71, width - 124, 32, 13, color="#586A7A")
    shape(root, "rule", "", 60, 112, width - 120, 2, "#B7C7D5", "#B7C7D5", "rounded=0", 1)


book = ET.Element("mxfile", host="app.diagrams.net", modified="2026-12-07T00:00:00.000Z",
                  agent="AUCA Exam Portal", version="24.7.17", type="device")


# 1. Role based use cases. All associations stay inside a role band.
r = page(book, "Use cases", 1590, 1510)
header(r, "AUCA EXAM PORTAL  /  USE CASES",
       "Implemented backend capabilities. Each actor connects only to use cases available to that role.", 1590)
shape(r, "boundary", "", 193, 132, 1200, 1280, "#FFFFFF", "#A7B1BC", "rounded=0", 1)
text(r, "boundary_label", "SYSTEM BOUNDARY  ·  ASP.NET CORE PORTAL", 219, 142, 870, 25, 12, bold=True, color="#607386")
roles = [
    ("admin", "Administrator", "left", 193, [
        "Create and manage accounts / roles", "Create faculties, departments and courses",
        "Assign lecturers and enrol students", "Configure settings and sign-in rules"]),
    ("student", "Student", "right", 193, [
        "Read briefing; start or resume attempt", "Save answers and submit attempt",
        "View published marks; submit appeal", "Issue, view and download transcript"]),
    ("officer", "Exam officer", "left", 505, [
        "Manage rooms and schedule sessions", "Set accommodations and integrity policy",
        "Review conduct, audit and student records", "Publish results and decide appeals"]),
    ("invigilator", "Invigilator", "right", 505, [
        "Monitor attempts and review flags", "Mark attendance and report incidents",
        "Warn or announce; extend time", "Force submit an active attempt"]),
    ("lecturer", "Lecturer", "left", 817, [
        "Create, import and submit questions", "Build, publish or unpublish exam",
        "Grade essays and record totals", "Review results and appeals"]),
    ("registered", "Registered user", "right", 817, [
        "Sign in, including two-step sign-in", "Change password and search portal"]),
    ("moderator", "Moderator", "left", 1129, [
        "Review submitted questions", "Approve or return with comment"]),
    ("verifier", "Public verifier", "right", 1129, [
        "Verify transcript code"]),
]
for rid, label, side, y, cases in roles:
    actor_x = 22 if side == "left" else 1412
    case_x = 228 if side == "left" else 1030
    actor_cx = actor_x + 75
    actor_cy = y + 125
    node(r, rid, label, actor_x, y + 72, 150, 100,
         "shape=umlActor;html=1;verticalLabelPosition=bottom;verticalAlign=top;"
         f"fontColor={INK};fontSize=14;strokeColor={INK};")
    for j, label_case in enumerate(cases):
        cy = y + 38 + j * 58
        cid = f"{rid}_{j}"
        shape(r, cid, label_case, case_x, cy, 330, 48, "#FFFFFF", BLUE_LINE, "ellipse", 13)
        if side == "left":
            wire(r, f"link_{cid}", [(actor_x + 150, actor_cy), (case_x, cy + 24)], arrow=False, color="#8796A4")
        else:
            wire(r, f"link_{cid}", [(actor_x, actor_cy), (case_x + 330, cy + 24)], arrow=False, color="#8796A4")
    if y < 1129:
        shape(r, "divider_" + rid, "", 210 if side == "left" else 826, y + 298, 553, 1,
              "#E3E9EF", "#E3E9EF", "rounded=0", 1)
text(r, "uc_admin_note", "Administrators inherit the exam officer, lecturer, moderator and invigilator roles, but never the student role.",
     210, 1420, 1180, 24, 12, "center", color="#607386")
text(r, "uc_note", "Sources: Web/Program.cs, Identity/AdministratorRoles.cs, Application services and Razor Page handlers. Service ownership checks still apply.",
     210, 1446, 1180, 24, 12, "center", color="#607386")


# 2. Sequence: successful start, autosave and submission, including transaction and objective grading.
r = page(book, "Sequence", 1550, 1610)
header(r, "EXAM ATTEMPT  /  SEQUENCE",
       "Normal student path. Resume reuses the saved paper; expired and forced submission use the same completion method.", 1550)
lanes = [("student", "Student", 110), ("page", "Razor pages", 350), ("attempt", "AttemptService", 590),
         ("paper", "ExamPaperService", 830), ("grading", "GradingService", 1070), ("database", "SQL Server", 1310)]
for lid, name, x in lanes:
    shape(r, "head_" + lid, name, x - 95, 142, 190, 54, BLUE if lid != "database" else GRAY,
          BLUE_LINE if lid != "database" else GRAY_LINE, "rounded=0", 14)
    wire(r, "life_" + lid, [(x, 198), (x, 1515)], dashed=True, arrow=False, color="#A8B5C1")

def msg(num, src, dst, caption, y, reply=False):
    sx = dict((a, x) for a, _, x in lanes)[src]
    tx = dict((a, x) for a, _, x in lanes)[dst]
    wire(r, f"msg_{num}", [(sx, y), (tx, y)], dashed=reply, color="#4C6B82")
    left = min(sx, tx) + 12
    width = max(205, abs(tx - sx) - 24)
    text(r, f"msg_text_{num}", f"{num:02d}  {caption}", left, y - 24, width, 22, 11, color="#344D61")

text(r, "phase1", "START / RESUME", 63, 210, 250, 25, 13, bold=True, color="#355C7D")
for args in [
    (1, "student", "page", "Start exam", 253),
    (2, "page", "attempt", "StartOrResumeAttemptAsync", 297),
    (3, "attempt", "database", "Load session, enrollment and existing attempt", 341),
    (4, "database", "attempt", "Session and attempt", 385, True),
    (5, "attempt", "paper", "GetOrCreateAsync if new", 429),
    (6, "paper", "database", "Read published exam; save personal paper", 473),
    (7, "paper", "attempt", "Saved paper", 517, True),
    (8, "attempt", "database", "Save attempt and audit; or refresh resume token", 561),
    (9, "attempt", "page", "Attempt ID and session token", 605, True),
    (10, "page", "student", "Set cookie; redirect", 649, True),
]: msg(*args)
text(r, "phase2", "ANSWER / AUTOSAVE", 63, 687, 250, 25, 13, bold=True, color="#355C7D")
for args in [
    (11, "student", "page", "Open attempt and saved answers", 730),
    (12, "page", "attempt", "GetAttemptForStudentAsync", 774),
    (13, "attempt", "paper", "GetSavedPaperAsync", 818),
    (14, "paper", "attempt", "Student-safe paper", 862, True),
    (15, "student", "page", "Change answer", 906),
    (16, "page", "attempt", "SaveAnswerAsync", 950),
    (17, "attempt", "database", "Save validated answer", 994),
    (18, "attempt", "page", "SavedAt", 1038, True),
]: msg(*args)
text(r, "phase3", "SUBMIT / GRADE", 63, 1075, 250, 25, 13, bold=True, color="#355C7D")
for args in [
    (19, "student", "page", "Submit", 1119),
    (20, "page", "attempt", "SubmitAttemptAsync", 1163),
    (21, "attempt", "database", "Check owner, status, token and deadline", 1207),
    (22, "attempt", "database", "Begin transaction; save Submitted and audit", 1251),
    (23, "attempt", "grading", "SubmitAttemptAsync(paper, saved answers)", 1295),
    (24, "grading", "database", "Store submission and objective marks", 1339),
    (25, "grading", "attempt", "Success", 1383, True),
    (26, "attempt", "database", "Commit transaction", 1427),
    (27, "attempt", "page", "Submission reference", 1471, True),
    (28, "page", "student", "Submission receipt", 1515, True),
]: msg(*args)
text(r, "sq_note", "Sources: Student/Index and Attempt pages; AttemptService.CompleteAsync; ExamPaperService; GradingService.SubmitAttemptAsync. The page also notifies the live monitor.",
     62, 1558, 1425, 30, 11, color="#607386")


# 3. Activity: independent prerequisites converge, then sitting, marking and post-publication paths.
r = page(book, "Activity", 1580, 1560)
header(r, "EXAM DELIVERY  /  ACTIVITY",
       "A complete route from course setup to verified transcript; branches show implemented alternatives and guards.", 1580)
for sid, title, y, h in [
    ("prep", "01  PREPARE", 135, 325), ("sit", "02  SIT AND SUPERVISE", 475, 330),
    ("mark", "03  MARK AND PUBLISH", 820, 305), ("after", "04  AFTER PUBLICATION", 1140, 345)]:
    shape(r, "panel_" + sid, "", 55, y, 1470, h, "#FAFBFC", "#CED8E2", "rounded=0", 1)
    text(r, "panel_title_" + sid, title, 78, y + 14, 400, 25, 15, bold=True, color="#45647E")

shape(r, "setup", "Administrator:<br>accounts, course, lecturer, enrollment", 95, 205, 300, 70)
shape(r, "schedule", "Exam officer:<br>session, room, invigilators, policy", 465, 205, 300, 70)
shape(r, "questions", "Lecturer:<br>create and submit questions", 845, 205, 270, 70)
shape(r, "review", "Moderator<br>approves?", 1190, 200, 145, 80, AMBER, AMBER_LINE, "rhombus", 14)
shape(r, "revise", "Return with comment;<br>lecturer revises", 1190, 325, 260, 60, AMBER, AMBER_LINE)
shape(r, "exam", "Lecturer builds and<br>publishes exam", 620, 365, 320, 70, GREEN, GREEN_LINE)
wire(r, "a1", [(395, 240), (465, 240)])
wire(r, "a2", [(765, 240), (765, 330), (780, 330), (780, 365)])
wire(r, "a2b", [(765, 240), (845, 240)])
wire(r, "a3", [(1115, 240), (1190, 240)])
wire(r, "a4", [(1262, 280), (1262, 325)], "No", label_at=(1270, 287, 45))
wire(r, "a5", [(1450, 355), (1475, 355), (1475, 165), (980, 165), (980, 205)])
wire(r, "a6", [(1226, 260), (1160, 260), (1160, 400), (940, 400)], "Yes", label_at=(1165, 286, 45))

shape(r, "brief", "Student reads briefing<br>and starts attempt", 90, 550, 260, 70)
shape(r, "personal", "Service creates or reuses<br>personal paper", 390, 550, 260, 70)
shape(r, "save", "Student saves answers;<br>server enforces deadline", 690, 550, 260, 70)
shape(r, "submit", "Attempt submitted;<br>receipt issued", 1020, 550, 245, 70, GREEN, GREEN_LINE)
shape(r, "monitor", "Invigilator: attendance, flags,<br>warnings and incidents", 555, 680, 300, 75, GRAY, GRAY_LINE)
shape(r, "alternatives", "Submission may be student,<br>force submit or deadline worker", 1000, 680, 310, 75, AMBER, AMBER_LINE)
wire(r, "a7", [(780, 435), (780, 520), (220, 520), (220, 550)])
wire(r, "a8", [(350, 585), (390, 585)])
wire(r, "a9", [(650, 585), (690, 585)])
wire(r, "a10", [(950, 585), (1020, 585)])
wire(r, "a11", [(820, 620), (820, 680)], dashed=True, arrow=False)
wire(r, "a12", [(1155, 680), (1155, 620)], dashed=True)

shape(r, "objective", "GradingService saves<br>objective marks", 85, 895, 250, 70)
shape(r, "essay", "Essay question?", 390, 885, 165, 90, AMBER, AMBER_LINE, "rhombus")
shape(r, "manual", "Lecturer grades<br>rubric criteria", 595, 895, 240, 70)
shape(r, "record", "Lecturer finalizes;<br>ResultService records total", 880, 895, 260, 70, GREEN, GREEN_LINE)
shape(r, "guard", "Session over and<br>at least one mark?", 1190, 885, 165, 90, AMBER, AMBER_LINE, "rhombus")
shape(r, "publish", "Exam officer publishes<br>available results", 1135, 1020, 280, 65, GREEN, GREEN_LINE)
wire(r, "a13", [(1265, 585), (1465, 585), (1465, 865), (210, 865), (210, 895)])
wire(r, "a14", [(335, 930), (390, 930)])
wire(r, "a15", [(555, 930), (595, 930)], "Yes", label_at=(550, 901, 52))
wire(r, "a16", [(472, 975), (472, 1000), (1000, 1000), (1000, 965)], "No", label_at=(660, 972, 52))
wire(r, "a17", [(835, 930), (880, 930)])
wire(r, "a18", [(1140, 930), (1190, 930)])
wire(r, "a19", [(1272, 975), (1272, 1020)], "Yes", label_at=(1280, 983, 55))
text(r, "guard_note", "Wait if still writing<br>or no marks yet", 1350, 893, 155, 65, 12, color="#7D6739")

shape(r, "view", "Student views<br>published mark", 90, 1225, 230, 65)
shape(r, "appeal", "Student submits appeal", 370, 1225, 230, 65)
shape(r, "decide", "Exam office decides<br>appeal", 655, 1225, 230, 65)
shape(r, "correct", "If upheld: append<br>corrected result entry", 945, 1225, 260, 65, GREEN, GREEN_LINE)
shape(r, "reject", "If rejected: original<br>result stands", 945, 1360, 260, 65, GRAY, GRAY_LINE)
shape(r, "transcript", "Student issues<br>transcript snapshot", 370, 1360, 230, 65)
shape(r, "verify", "Anyone verifies<br>transcript code", 655, 1360, 230, 65, GRAY, GRAY_LINE)
wire(r, "a20", [(1275, 1085), (1275, 1195), (205, 1195), (205, 1225)])
wire(r, "a21", [(320, 1258), (370, 1258)], dashed=True)
wire(r, "a22", [(600, 1258), (655, 1258)])
wire(r, "a23", [(885, 1258), (945, 1258)], "Upheld", label_at=(880, 1228, 75))
wire(r, "a23b", [(770, 1290), (770, 1320), (1330, 1320), (1330, 1392), (1205, 1392)],
     "Rejected", label_at=(920, 1295, 75))
wire(r, "a24", [(205, 1290), (205, 1392), (370, 1392)], dashed=True)
wire(r, "a25", [(600, 1392), (655, 1392)])
text(r, "ac_note", "Sources: Academic, Scheduling, QuestionBank, Exams, Attempts, Integrity, Grading and Results services. A returned question loops to review; flags require human judgment.",
     70, 1499, 1450, 42, 11, "center", color="#607386")


# 4. Actual attempt persistence states and the operations that cause transitions.
r = page(book, "State", 1330, 815)
header(r, "ATTEMPT  /  STATE MACHINE",
       "Domain/Attempts/AttemptStatus.cs defines exactly these three persisted states.", 1330)
shape(r, "initial", "", 105, 295, 34, 34, INK, INK, "ellipse", 1)
shape(r, "progress", "InProgress", 300, 260, 260, 100, BLUE, BLUE_LINE, size=20)
shape(r, "ended", "EndedByNewSession", 300, 505, 260, 100, AMBER, AMBER_LINE, size=18)
shape(r, "submitted", "Submitted", 890, 370, 260, 100, GREEN, GREEN_LINE, size=20)
wire(r, "s1", [(139, 312), (300, 312)], "Create after enrollment and time checks", label_at=(151, 277, 176))
wire(r, "s2", [(380, 360), (380, 505)], "Start another exam", label_at=(220, 415, 145))
wire(r, "s3", [(490, 505), (490, 360)], "Resume same exam<br>before deadline", label_at=(510, 411, 165))
wire(r, "s4", [(560, 310), (770, 310), (770, 420), (890, 420)],
     "Student / invigilator / deadline", label_at=(585, 277, 205))
wire(r, "s5", [(560, 555), (770, 555), (770, 445), (890, 445)],
     "Deadline worker", label_at=(580, 567, 170))
shape(r, "internal", "While InProgress: save answers, extend time, or replace device token. These operations do not change status.",
      240, 670, 510, 80, GRAY, GRAY_LINE, size=14)
shape(r, "terminal", "Submitted has a receipt and submitted time. A repeated student submission returns the same receipt.",
      790, 670, 440, 80, GRAY, GRAY_LINE, size=14)
text(r, "st_note", "Sources: Attempt.cs; AttemptService.StartOrResumeAttemptAsync, SubmitAttemptAsync, ForceSubmitAsync, SubmitExpiredAttemptsAsync.",
     60, 772, 1210, 30, 11, "center", color="#607386")


ET.indent(book, space="  ")
ET.ElementTree(book).write(OUTPUT, encoding="utf-8", xml_declaration=True)
print(OUTPUT)
