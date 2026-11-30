// Live invigilator monitor: connects to ExamMonitoringHub and handles all invigilator actions.
// Every failure is shown in plain words on the page.

const container = document.querySelector(".monitor-room");
if (container) {
    const sessionId = parseInt(container.dataset.sessionId || "0", 10);
    const hubUrl = container.dataset.hubUrl || "/hubs/exam-monitoring";

    const connection = new signalR.HubConnectionBuilder()
        .withUrl(hubUrl)
        .withAutomaticReconnect()
        .build();

    // ---- Incoming messages from the server ----

    let receivedInitialOverview = false;
    connection.on("SessionOverview", () => {
        if (receivedInitialOverview) {
            window.location.reload();
            return;
        }

        receivedInitialOverview = true;
    });

    connection.on("StudentStatusChanged", ({ attemptId, studentId, status, endsAt }) => {
        const row = Array.from(document.querySelectorAll("tr[data-student-id]"))
            .find((studentRow) => studentRow.dataset.studentId === studentId);
        if (!row) {
            return;
        }

        row.id = `student-row-${attemptId}`;
        row.dataset.attemptId = String(attemptId);
        const statusPill = row.querySelector("[data-label='Status'] .status-pill");
        if (statusPill) {
            statusPill.textContent = status === "InProgress" ? "In progress" : status;
            statusPill.className = "status-pill status-pill--ok";
        }

        const timerCell = row.querySelector(".monitor-timer");
        if (timerCell) {
            timerCell.dataset.endsAt = endsAt;
            timerCell.replaceChildren(document.createElement("span"));
        }

        const actionsCell = row.querySelector("[data-label='Actions']");
        if (actionsCell && !actionsCell.querySelector(".monitor-actions")) {
            const actions = document.createElement("div");
            actions.className = "monitor-actions";
            [
                ["monitor-btn-warn", "Send warning"],
                ["monitor-btn-extend", "Extend time"],
                ["monitor-btn-force-submit", "Force submit"],
            ].forEach(([className, label]) => {
                const button = document.createElement("button");
                button.type = "button";
                const styleClass = className === "monitor-btn-force-submit" ? "btn-outline-danger" : "btn-outline-primary";
                button.className = `btn btn-sm ${styleClass} ${className}`;
                button.dataset.attemptId = String(attemptId);
                button.textContent = label;
                actions.append(button);
            });
            actionsCell.replaceChildren(actions);
        }
    });

    connection.on("StudentTimeExtended", ({ attemptId, totalExtraMinutes, newEndsAt }) => {
        const row = document.getElementById(`student-row-${attemptId}`);
        if (row) {
            const timerCell = row.querySelector(".monitor-timer");
            if (timerCell) {
                timerCell.dataset.endsAt = newEndsAt;
            }
            flashRow(row, "monitor-flash--info");
        }
        showNotice(`Time extended for ${studentName(attemptId)}. Total extra time: ${totalExtraMinutes} minutes.`);
    });

    function markStudentSubmitted({ attemptId, reference }) {
        const row = document.getElementById(`student-row-${attemptId}`);
        if (row) {
            const statusCell = row.querySelector("[data-label='Status'] .status-pill");
            if (statusCell) {
                statusCell.textContent = "Submitted";
                statusCell.className = "status-pill status-pill--submitted";
            }
            const actionsCell = row.querySelector(".monitor-actions");
            if (actionsCell) {
                actionsCell.textContent = "";
            }
            const timerCell = row.querySelector(".monitor-timer");
            if (timerCell) {
                delete timerCell.dataset.endsAt;
                timerCell.textContent = "Submitted";
            }
            flashRow(row, "monitor-flash--info");
        }
        showNotice(`${studentName(attemptId)} submitted. Reference: ${reference}`);
    }

    connection.on("StudentForceSubmitted", markStudentSubmitted);
    connection.on("StudentSubmitted", markStudentSubmitted);

    connection.on("AnnouncementSent", ({ message }) => {
        showNotice(`Announcement sent: ${message}`);
    });

    connection.on("IntegrityFlag", (flag) => {
        prependFlagRow(flag);
        const row = document.getElementById(`student-row-${flag.attemptId}`);
        if (row) {
            const flagCell = row.querySelector(".monitor-flags");
            if (flagCell) {
                const current = parseInt(flagCell.textContent || "0", 10);
                flagCell.textContent = String(current + 1);
                flagCell.classList.add("monitor-flags--alert");
            }
            flashRow(row, "monitor-flash--warning");
        }
    });

    // ---- Timer countdowns ----

    function updateTimers() {
        const now = Date.now();
        document.querySelectorAll(".monitor-timer[data-ends-at]").forEach((cell) => {
            const endsAt = Date.parse(cell.dataset.endsAt);
            if (!endsAt) {
                return;
            }
            const remaining = Math.max(0, Math.round((endsAt - now) / 1000));
            const mins = Math.floor(remaining / 60);
            const secs = remaining % 60;
            const span = cell.querySelector("span");
            if (span) {
                span.textContent = `${String(mins).padStart(2, "0")}:${String(secs).padStart(2, "0")}`;
            }
        });
    }

    setInterval(updateTimers, 1000);
    updateTimers();

    // ---- Invigilator actions ----

    const panel = document.getElementById("student-action");
    const panelForm = document.getElementById("student-action-form");
    const panelHeading = document.getElementById("student-action-heading");
    const panelHint = document.getElementById("student-action-hint");
    const panelError = document.getElementById("student-action-error");
    const panelSubmit = document.getElementById("student-action-submit");
    const actions = {
        warn: {
            heading: (name) => `Send a warning to ${name}`,
            hint: "The student sees this message at once. It is also recorded as a flag.",
            submit: "Send warning",
            fields: ["message"],
        },
        extend: {
            heading: (name) => `Give ${name} extra time`,
            hint: "The minutes are added to this student's deadline only.",
            submit: "Add time",
            fields: ["minutes", "reason"],
        },
        force: {
            heading: (name) => `Force submit the exam for ${name}`,
            hint: "The exam is submitted now with the answers already saved. This cannot be undone.",
            submit: "Force submit exam",
            fields: ["reason"],
        },
    };
    let current = null;

    function openPanel(kind, attemptId) {
        const action = actions[kind];
        current = { kind, attemptId };
        panelForm.reset();
        panelHeading.textContent = action.heading(studentName(attemptId));
        panelHint.textContent = action.hint;
        panelSubmit.textContent = action.submit;
        panelSubmit.className = kind === "force" ? "btn btn-danger" : "btn btn-primary";
        panelForm.querySelectorAll("[data-action-field]").forEach((field) => {
            field.hidden = !action.fields.includes(field.dataset.actionField);
        });
        hidePanelError();
        panel.hidden = false;
        panel.querySelector(`[data-action-field='${action.fields[0]}'] input`).focus();
    }

    function closePanel() {
        panel.hidden = true;
        current = null;
    }

    function showPanelError(message) {
        panelError.textContent = message;
        panelError.hidden = false;
    }

    function hidePanelError() {
        panelError.textContent = "";
        panelError.hidden = true;
    }

    document.addEventListener("click", (event) => {
        const button = event.target instanceof Element
            ? event.target.closest(".monitor-btn-warn, .monitor-btn-extend, .monitor-btn-force-submit")
            : null;
        if (!button || !panel) {
            return;
        }

        const attemptId = parseInt(button.dataset.attemptId || "0", 10);
        const kind = button.classList.contains("monitor-btn-warn") ? "warn"
            : button.classList.contains("monitor-btn-extend") ? "extend" : "force";
        openPanel(kind, attemptId);
    });

    document.getElementById("student-action-cancel")?.addEventListener("click", closePanel);

    panelForm?.addEventListener("submit", (event) => {
        event.preventDefault();
        if (!current) {
            return;
        }

        const message = document.getElementById("action-message").value.trim();
        const minutes = parseInt(document.getElementById("action-minutes").value, 10);
        const reason = document.getElementById("action-reason").value.trim();
        let call;
        if (current.kind === "warn") {
            if (!message) {
                showPanelError("Enter the message to send to the student.");
                return;
            }
            call = connection.invoke("WarnStudent", sessionId, current.attemptId, message);
        } else if (current.kind === "extend") {
            if (!Number.isInteger(minutes) || minutes < 1) {
                showPanelError("Enter a whole number of minutes, 1 or more.");
                return;
            }
            if (!reason) {
                showPanelError("Enter the reason for the extra time.");
                return;
            }
            call = connection.invoke("ExtendStudentTime", sessionId, current.attemptId, minutes, reason);
        } else {
            if (!reason) {
                showPanelError("Enter the reason for submitting this exam.");
                return;
            }
            call = connection.invoke("ForceSubmitStudent", sessionId, current.attemptId, reason);
        }

        panelSubmit.disabled = true;
        call.then(closePanel)
            .catch((err) => showPanelError(serverMessage(err)))
            .finally(() => {
                panelSubmit.disabled = false;
            });
    });

    document.getElementById("btn-announce")?.addEventListener("click", () => {
        const input = document.getElementById("announce-text");
        const message = input ? input.value.trim() : "";
        if (!message) {
            showError("Enter announcement text before sending.");
            return;
        }
        connection.invoke("SendAnnouncement", sessionId, message)
            .then(() => {
                if (input) {
                    input.value = "";
                }
            })
            .catch((err) => showError(serverMessage(err)));
    });

    // ---- Helpers ----

    function showNotice(message) {
        const banner = document.getElementById("monitor-announcement-banner");
        if (!banner) {
            return;
        }
        banner.textContent = message;
        banner.classList.remove("d-none");
        setTimeout(() => banner.classList.add("d-none"), 6000);
    }

    // Errors stay on screen until the next action, unlike notices, so they are not missed.
    function showError(message) {
        const box = document.getElementById("monitor-error");
        if (box) {
            box.textContent = message;
            box.hidden = false;
        }
    }

    // SignalR prefixes server messages with technical text. Show only the sentence the service wrote.
    function serverMessage(err) {
        const text = err && err.message ? err.message : "";
        const marker = "HubException: ";
        return text.includes(marker)
            ? text.substring(text.indexOf(marker) + marker.length)
            : "The live connection failed. Check your network, then try again.";
    }

    function studentName(attemptId) {
        const row = document.getElementById(`student-row-${attemptId}`);
        return row && row.dataset.studentName ? row.dataset.studentName : "the student";
    }

    function flashRow(row, cls) {
        row.classList.add(cls);
        setTimeout(() => row.classList.remove(cls), 2000);
    }

    function prependFlagRow(flag) {
        const tbody = document.getElementById("flags-tbody");
        const table = document.getElementById("flags-table");
        const empty = document.getElementById("flags-empty");
        if (!tbody) {
            return;
        }
        // The table sits in a panel that stays hidden until the first flag arrives.
        if (table?.parentElement?.hidden) {
            table.parentElement.hidden = false;
        }
        if (empty) {
            empty.hidden = true;
        }
        const tr = document.createElement("tr");
        const time = flag.timestamp
            ? new Date(flag.timestamp).toLocaleTimeString("en-GB", { timeZone: "Africa/Kigali", hour: "2-digit", minute: "2-digit" })
            : "";
        [
            ["Time", time],
            ["Student", studentName(flag.attemptId)],
            ["Event", String(flag.eventType || "")],
            ["Details", String(flag.details || "")],
            ["Review", ""],
        ].forEach(([label, value]) => {
            const cell = document.createElement("td");
            cell.dataset.label = label;
            cell.textContent = value;
            tr.appendChild(cell);
        });
        if (flag.eventId && flag.eventType !== "Invigilator warning") {
            tr.lastElementChild.appendChild(reviewForm(flag.eventId));
        }
        tbody.prepend(tr);
    }

    // The same review form the page draws for older flags, so a flag that arrives live can be reviewed at once.
    function reviewForm(eventId) {
        const form = document.createElement("form");
        form.method = "post";
        form.action = `/Invigilator/Monitor/${sessionId}?handler=Review`;
        form.className = "monitor-review";
        const token = document.querySelector('input[name="__RequestVerificationToken"]')?.value ?? "";
        const fields = [["__RequestVerificationToken", token], ["eventId", String(eventId)]];
        fields.forEach(([name, value]) => {
            const input = document.createElement("input");
            input.type = "hidden";
            input.name = name;
            input.value = value;
            form.appendChild(input);
        });
        const label = document.createElement("label");
        label.className = "visually-hidden";
        label.htmlFor = `review-notes-${eventId}`;
        label.textContent = "Review note";
        const notes = document.createElement("input");
        notes.type = "text";
        notes.name = "notes";
        notes.id = `review-notes-${eventId}`;
        notes.className = "form-control";
        notes.maxLength = 1000;
        notes.placeholder = "Optional note";
        const button = document.createElement("button");
        button.type = "submit";
        button.className = "btn btn-sm btn-outline-primary";
        button.textContent = "Mark reviewed";
        form.append(label, notes, button);
        return form;
    }

    // ---- Connect ----

    connection.start()
        .then(() => connection.invoke("JoinSession", sessionId))
        .catch(() => showError("The live monitor could not connect. Reload the page to try again."));

    connection.onreconnected(() => connection.invoke("JoinSession", sessionId)
        .catch(() => showError("The live monitor lost its connection. Reload the page to try again.")));
}
