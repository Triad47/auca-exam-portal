// Live invigilator monitor: connects to ExamMonitoringHub and handles all invigilator actions.
// No console.log. All fetch failures are shown in plain words to the user.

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

    connection.on("StudentWarned", ({ attemptId, message }) => {
        const row = document.getElementById(`student-row-${attemptId}`);
        if (row) {
            flashRow(row, "monitor-flash--warning");
        }
        showNotice(`Warning sent to student (attempt ${attemptId}): ${message}`);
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
        showNotice(`Time extended for attempt ${attemptId}. Total extra time: ${totalExtraMinutes} minutes.`);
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
        showNotice(`Attempt ${attemptId} submitted. Reference: ${reference}`);
    }

    connection.on("StudentForceSubmitted", markStudentSubmitted);
    connection.on("StudentSubmitted", markStudentSubmitted);

    connection.on("AnnouncementSent", ({ message }) => {
        showNotice(`Announcement sent: ${message}`);
    });

    connection.on("IntegrityFlag", (flag) => {
        prependFlagRow(flag);
        const row = document.querySelector(`[data-attempt-id='${flag.attemptId}']`);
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

    document.addEventListener("click", (event) => {
        const target = event.target;
        if (!(target instanceof Element)) {
            return;
        }

        const button = target.closest(".monitor-btn-warn, .monitor-btn-extend, .monitor-btn-force-submit");
        if (!button) {
            return;
        }

        const attemptId = parseInt(button.dataset.attemptId || "0", 10);
        if (button.classList.contains("monitor-btn-warn")) {
            const message = window.prompt("Warning message to send to the student:");
            if (message && message.trim()) {
                connection.invoke("WarnStudent", sessionId, attemptId, message.trim())
                    .catch((err) => showError(`Could not send warning: ${err.message}`));
            }
        } else if (button.classList.contains("monitor-btn-extend")) {
            const minutesRaw = window.prompt("Minutes to add (e.g. 10):");
            if (!minutesRaw) {
                return;
            }
            const minutes = parseInt(minutesRaw, 10);
            if (!minutes || minutes < 1) {
                showError("Enter a whole number of minutes (at least 1).");
                return;
            }
            const reason = window.prompt("Reason for the extra time:");
            if (reason && reason.trim()) {
                connection.invoke("ExtendStudentTime", sessionId, attemptId, minutes, reason.trim())
                    .catch((err) => showError(`Could not extend time: ${err.message}`));
            }
        } else if (button.classList.contains("monitor-btn-force-submit")) {
            const reason = window.prompt("Reason for force submitting this student's exam:");
            if (reason && reason.trim()) {
                if (window.confirm(`Force submit attempt ${attemptId}? This cannot be undone.`)) {
                    connection.invoke("ForceSubmitStudent", sessionId, attemptId, reason.trim())
                        .catch((err) => showError(`Could not force submit: ${err.message}`));
                }
            }
        }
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
            .catch((err) => showError(`Could not send announcement: ${err.message}`));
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

    function showError(message) {
        showNotice(`Not sent. ${message}`);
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
        if (table && table.hidden) {
            table.hidden = false;
        }
        if (empty) {
            empty.hidden = true;
        }
        const tr = document.createElement("tr");
        tr.innerHTML = `
            <td data-label="Time">${flag.timestamp ? new Date(flag.timestamp).toLocaleTimeString("en-GB", { timeZone: "Africa/Kigali", hour: "2-digit", minute: "2-digit" }) : ""}</td>
            <td data-label="Student">${escapeHtml(String(flag.studentId || `Attempt ${flag.attemptId}`))}</td>
            <td data-label="Event">${escapeHtml(String(flag.eventType || ""))}</td>
            <td data-label="Details">${escapeHtml(String(flag.details || ""))}</td>
        `;
        tbody.prepend(tr);
    }

    function escapeHtml(text) {
        return text
            .replace(/&/g, "&amp;")
            .replace(/</g, "&lt;")
            .replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;");
    }

    // ---- Connect ----

    connection.start()
        .then(() => connection.invoke("JoinSession", sessionId))
        .catch((err) => showError(`Could not connect to live monitor: ${err.message}`));

    connection.onreconnected(() => connection.invoke("JoinSession", sessionId)
        .catch((err) => showError(`Could not reconnect to live monitor: ${err.message}`)));
}
