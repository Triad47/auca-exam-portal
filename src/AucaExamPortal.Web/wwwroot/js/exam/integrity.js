// Integrity tracking: copy/paste prevention, tab switch tracking, and fullscreen enforcement.
// In accordance with university policy, all events are recorded solely as flags for human invigilator review.
// No event automatically penalizes, blocks, or fails a student.

export function initIntegrity() {
    const container = document.querySelector(".exam-room");
    if (!container) {
        return;
    }

    const attemptId = parseInt(container.dataset.attemptId || "0", 10);
    const examSessionId = parseInt(container.dataset.examSessionId || "0", 10);
    const sessionToken = container.dataset.sessionToken || "";
    const blockCopyPaste = container.dataset.blockCopyPaste === "True";
    const trackTabSwitches = container.dataset.trackTabSwitches === "True";
    const maxTabSwitches = container.dataset.maxTabSwitches ? parseInt(container.dataset.maxTabSwitches, 10) : null;
    const enforceFullscreen = container.dataset.enforceFullscreen === "True";

    const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
    const verificationToken = tokenInput ? tokenInput.value : "";

    const noticeBanner = document.getElementById("exam-integrity-notice");
    const noticeText = document.getElementById("exam-integrity-notice-text");

    // Must match IntegrityEventType on the server.
    const EventType = { TabSwitched: 1, FullscreenExited: 2, CopyPasteAttempted: 3 };

    function showNotice(message) {
        if (!noticeBanner || !noticeText) {
            return;
        }
        noticeText.textContent = message;
        noticeBanner.classList.remove("exam-notice--danger", "d-none");
        // The exam room script listens for resize to keep the sticky bar height current.
        window.dispatchEvent(new Event("resize"));
    }

    async function sendIntegrityFlag(eventType, details) {
        try {
            const response = await fetch("?handler=RecordIntegrityEvent", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "RequestVerificationToken": verificationToken,
                },
                body: JSON.stringify({
                    examSessionId: examSessionId,
                    attemptId: attemptId,
                    sessionToken: sessionToken,
                    eventType: eventType,
                    details: details,
                }),
            });
            if (!response.ok) {
                showNotice("An integrity flag could not be sent. Check your connection. Your exam is still in progress.");
            }
        } catch {
            showNotice("An integrity flag could not be sent. Check your connection. Your exam is still in progress.");
        }
    }

    // 1. Copy and paste blocking
    if (blockCopyPaste) {
        const preventCopyPaste = (event) => {
            event.preventDefault();
            const action = event.type;
            showNotice("Copying and pasting is disabled for this exam. This action has been noted for invigilator review.");
            sendIntegrityFlag(EventType.CopyPasteAttempted, `Tried to ${action} exam content.`);
        };

        const preventContextMenu = (event) => {
            event.preventDefault();
            showNotice("The right click menu is turned off for this exam. This has been noted for invigilator review.");
            sendIntegrityFlag(EventType.CopyPasteAttempted, "Opened the right click menu.");
        };

        container.addEventListener("copy", preventCopyPaste);
        container.addEventListener("cut", preventCopyPaste);
        container.addEventListener("paste", preventCopyPaste);
        container.addEventListener("contextmenu", preventContextMenu);
    }

    // 2. Tab switch tracking
    if (trackTabSwitches) {
        let switchCount = 0;
        let hiddenAt = null;

        const handleVisibilityChange = () => {
            if (document.hidden) {
                hiddenAt = Date.now();
            } else if (hiddenAt !== null) {
                const durationSeconds = Math.max(1, Math.round((Date.now() - hiddenAt) / 1000));
                hiddenAt = null;
                switchCount++;

                let details = `Left the exam for ${durationSeconds} seconds. Switch ${switchCount}.`;
                if (maxTabSwitches !== null && switchCount > maxTabSwitches) {
                    details += ` Over the limit of ${maxTabSwitches}.`;
                    showNotice(`You have switched away from the exam ${switchCount} times. This has been flagged for invigilator review.`);
                } else {
                    showNotice("Window switch recorded for invigilator review.");
                }

                sendIntegrityFlag(EventType.TabSwitched, details);
            }
        };

        document.addEventListener("visibilitychange", handleVisibilityChange);
    }

    // 3. Fullscreen enforcement
    if (enforceFullscreen) {
        const fullscreenBtn = document.getElementById("btn-enter-fullscreen");

        const checkFullscreen = () => {
            const isFullscreen = Boolean(
                document.fullscreenElement ||
                document.webkitFullscreenElement ||
                document.mozFullScreenElement ||
                document.msFullscreenElement
            );

            if (!isFullscreen) {
                if (fullscreenBtn) {
                    fullscreenBtn.classList.remove("d-none");
                }
                showNotice("This exam runs in full screen. Select Enter full screen to continue.");
                sendIntegrityFlag(EventType.FullscreenExited, "Left full screen.");
            } else if (fullscreenBtn) {
                fullscreenBtn.classList.add("d-none");
            }
        };

        const requestFullscreen = () => {
            const root = document.documentElement;
            if (root.requestFullscreen) {
                root.requestFullscreen().catch(() => {});
            } else if (root.webkitRequestFullscreen) {
                root.webkitRequestFullscreen();
            }
        };

        if (fullscreenBtn) {
            fullscreenBtn.addEventListener("click", () => {
                requestFullscreen();
            });
        }

        document.addEventListener("fullscreenchange", checkFullscreen);
        document.addEventListener("webkitfullscreenchange", checkFullscreen);

        // Browsers only allow full screen after a click, so show the button from the start.
        if (!document.fullscreenElement && fullscreenBtn) {
            fullscreenBtn.classList.remove("d-none");
            showNotice("This exam runs in full screen. Select Enter full screen to start.");
        }
    }
}

if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initIntegrity);
} else {
    initIntegrity();
}
