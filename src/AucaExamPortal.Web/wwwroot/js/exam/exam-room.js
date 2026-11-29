// Exam room logic: server-controlled countdown timer, debounced idempotent autosave with retry,
// and submission with receipt display.

function formatTime(totalSeconds) {
    if (totalSeconds < 0) {
        totalSeconds = 0;
    }
    const hours = Math.floor(totalSeconds / 3600);
    const minutes = Math.floor((totalSeconds % 3600) / 60);
    const seconds = totalSeconds % 60;
    const pad = (n) => String(n).padStart(2, "0");

    if (hours > 0) {
        return `${pad(hours)}:${pad(minutes)}:${pad(seconds)}`;
    }
    return `${pad(minutes)}:${pad(seconds)}`;
}

export function initExamRoom() {
    const container = document.querySelector(".exam-room");
    if (!container) {
        return;
    }

    const attemptId = parseInt(container.dataset.attemptId || "0", 10);
    const sessionToken = container.dataset.sessionToken || "";
    let remainingSeconds = parseInt(container.dataset.remainingSeconds || "0", 10);
    // Counting down from a fixed end time, not by subtracting one each tick, keeps the clock right
    // when the browser slows timers in a background tab.
    let endsAtMs = Date.now() + remainingSeconds * 1000;

    const timerElement = document.getElementById("exam-timer");
    const autosaveElement = document.getElementById("exam-autosave");
    const submitButton = document.getElementById("btn-submit-exam");
    const submitError = document.getElementById("exam-submit-error");
    const examForm = document.getElementById("exam-form");
    const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
    const verificationToken = tokenInput ? tokenInput.value : "";

    examForm?.addEventListener("submit", (event) => event.preventDefault());

    let isSubmitting = false;
    let isSessionEnded = false;
    let expiryHandled = false;
    const saveTimers = new Map();
    const retryTimers = new Map();
    const pendingSaves = new Map();
    const savingQuestions = new Set();
    const retryDelays = [3000, 6000, 12000];
    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/exam-monitoring")
        .withAutomaticReconnect()
        .build();

    connection.on("InvigilatorWarning", ({ message }) => {
        showLiveNotice(`Message from your invigilator: ${message}`);
    });

    connection.on("Announcement", ({ message }) => {
        showLiveNotice(message);
    });

    connection.on("TimeExtended", ({ newRemainingSeconds }) => {
        remainingSeconds = newRemainingSeconds;
        endsAtMs = Date.now() + newRemainingSeconds * 1000;
        expiryHandled = false;
        updateTimerDisplay();
    });

    connection.on("ForceSubmitted", () => {
        isSessionEnded = true;
        window.location.reload();
    });

    function joinAttempt() {
        return connection.invoke("JoinAttempt", attemptId, sessionToken)
            .catch(() => showLiveNotice("Live invigilator messages are temporarily unavailable. Your answers still save automatically."));
    }

    connection.onreconnected(joinAttempt);
    connection.start()
        .then(joinAttempt)
        .catch(() => showLiveNotice("Live invigilator messages are unavailable. Your answers still save automatically."));

    function showLiveNotice(message) {
        const notice = document.getElementById("exam-integrity-notice");
        if (!notice) {
            return;
        }

        notice.textContent = message;
        notice.classList.remove("d-none");
    }

    // Server-controlled timer: counts down second by second and flags warning/danger states.
    function updateTimerDisplay() {
        if (!timerElement) {
            return;
        }

        timerElement.textContent = `Time remaining: ${formatTime(remainingSeconds)}`;

        if (remainingSeconds <= 120) {
            timerElement.classList.add("exam-timer--danger");
            timerElement.classList.remove("exam-timer--warning");
        } else if (remainingSeconds <= 600) {
            timerElement.classList.add("exam-timer--warning");
            timerElement.classList.remove("exam-timer--danger");
        } else {
            timerElement.classList.remove("exam-timer--warning", "exam-timer--danger");
        }
    }

    updateTimerDisplay();

    const countdownInterval = setInterval(() => {
        if (isSessionEnded || isSubmitting) {
            clearInterval(countdownInterval);
            return;
        }

        remainingSeconds = Math.max(0, Math.round((endsAtMs - Date.now()) / 1000));
        updateTimerDisplay();

        // Send any answer still waiting on the typing pause while the server still accepts it.
        if (remainingSeconds <= 5 && remainingSeconds > 0) {
            flushSaves();
        }

        if (remainingSeconds <= 0 && !expiryHandled) {
            expiryHandled = true;
            handleExpiry();
        }
    }, 1000);

    // One answer per question: the selected option IDs for choice questions, text for everything else.
    function readAnswer(questionElement) {
        const optionIds = [...questionElement.querySelectorAll(".exam-answer-option:checked")].map((input) => input.value);
        const textInput = questionElement.querySelector(".exam-answer-text:checked, input.exam-answer-text:not([type=radio]), textarea.exam-answer-text");
        return { optionIds, answerText: textInput ? textInput.value : null };
    }

    const inFlight = new Map();

    function sendSaveRequest(questionId, answer, retryCount = 0) {
        if (isSessionEnded || savingQuestions.has(questionId)) {
            return inFlight.get(questionId) || Promise.resolve();
        }

        const request = performSave(questionId, answer, retryCount).finally(() => inFlight.delete(questionId));
        inFlight.set(questionId, request);
        return request;
    }

    // Sends every answer that is waiting on the typing pause and waits for all saves in progress.
    async function flushSaves() {
        saveTimers.forEach((timer, questionId) => {
            clearTimeout(timer);
            saveTimers.delete(questionId);
            sendSaveRequest(questionId, pendingSaves.get(questionId));
        });
        await Promise.allSettled([...inFlight.values()]);
    }

    async function performSave(questionId, answer, retryCount) {
        savingQuestions.add(questionId);
        autosaveElement.textContent = "Saving…";
        autosaveElement.classList.remove("exam-autosave--error");

        try {
            const response = await fetch("?handler=SaveAnswer", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "RequestVerificationToken": verificationToken,
                },
                body: JSON.stringify({
                    attemptId: attemptId,
                    sessionToken: sessionToken,
                    questionId: questionId,
                    optionIds: answer.optionIds,
                    answerText: answer.answerText,
                }),
            });

            const data = await response.json();

            if (!response.ok || !data.success) {
                const errorMessage = data && data.error ? data.error : "";

                if (errorMessage.includes("another device")) {
                    isSessionEnded = true;
                    showDeviceInvalidatedWarning();
                    return;
                }

                if (errorMessage.includes("expired")) {
                    handleExpiry();
                    return;
                }

                scheduleRetry(questionId, answer, retryCount);
                return;
            }

            if (pendingSaves.get(questionId) === answer) {
                pendingSaves.delete(questionId);
                autosaveElement.textContent = `Saved ${data.savedAt}`;
                autosaveElement.classList.remove("exam-autosave--error");
            }
        } catch {
            scheduleRetry(questionId, answer, retryCount);
        } finally {
            savingQuestions.delete(questionId);
            if (pendingSaves.has(questionId) && !retryTimers.has(questionId) && !isSessionEnded) {
                sendSaveRequest(questionId, pendingSaves.get(questionId));
            }
        }
    }

    function scheduleRetry(questionId, answer, retryCount) {
        autosaveElement.textContent = "Not saved yet. Trying again…";
        autosaveElement.classList.add("exam-autosave--error");

        if (retryTimers.has(questionId)) {
            clearTimeout(retryTimers.get(questionId));
        }
        const delay = retryDelays[Math.min(retryCount, retryDelays.length - 1)];
        const timer = setTimeout(() => {
            retryTimers.delete(questionId);
            if (!isSessionEnded) {
                // If a newer edit occurred, save the latest content.
                const latest = pendingSaves.has(questionId) ? pendingSaves.get(questionId) : answer;
                sendSaveRequest(questionId, latest, retryCount + 1);
            }
        }, delay);
        retryTimers.set(questionId, timer);
    }

    function queueAutosave(questionId, answer, immediate = false) {
        if (isSessionEnded) {
            return;
        }

        pendingSaves.set(questionId, answer);

        if (retryTimers.has(questionId)) {
            clearTimeout(retryTimers.get(questionId));
            retryTimers.delete(questionId);
        }

        if (saveTimers.has(questionId)) {
            clearTimeout(saveTimers.get(questionId));
        }

        if (immediate) {
            sendSaveRequest(questionId, answer);
        } else {
            const timer = setTimeout(() => {
                sendSaveRequest(questionId, answer);
                saveTimers.delete(questionId);
            }, 800);
            saveTimers.set(questionId, timer);
        }
    }

    // Typing is debounced; picking an option saves at once.
    const questionElements = container.querySelectorAll(".exam-question");
    const answerInputs = container.querySelectorAll(".exam-answer-option, .exam-answer-text");
    questionElements.forEach((questionElement) => {
        const questionId = questionElement.dataset.questionId;
        questionElement.addEventListener("change", (event) => {
            if (event.target.type === "radio" || event.target.type === "checkbox") {
                queueAutosave(questionId, readAnswer(questionElement), true);
            }
        });
        questionElement.addEventListener("input", (event) => {
            if (event.target.type !== "radio" && event.target.type !== "checkbox") {
                queueAutosave(questionId, readAnswer(questionElement), false);
            }
        });
    });

    function showDeviceInvalidatedWarning() {
        const alertBox = document.createElement("div");
        alertBox.className = "alert alert-danger";
        alertBox.setAttribute("role", "alert");
        alertBox.textContent = "This session was ended because the exam was opened on another device. Changes on this device are no longer saved.";
        container.prepend(alertBox);
        if (submitButton) {
            submitButton.disabled = true;
        }
        answerInputs.forEach((input) => {
            input.disabled = true;
        });
    }

    async function submitExam() {
        if (isSubmitting || isSessionEnded) {
            return;
        }

        isSubmitting = true;
        if (submitButton) {
            submitButton.disabled = true;
            submitButton.textContent = "Submitting…";
        }

        // The server grades the answers it has saved, so the last few keystrokes must reach it first.
        await flushSaves();

        try {
            const response = await fetch("?handler=Submit", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "RequestVerificationToken": verificationToken,
                },
                body: JSON.stringify({
                    attemptId: attemptId,
                    sessionToken: sessionToken,
                }),
            });

            const data = await response.json();
            if (response.ok && data.success) {
                window.location.reload();
            } else {
                const errorMsg = data && data.error ? data.error : "Exam submission failed. Check your connection and try again.";
                if (errorMsg.includes("time has expired")) {
                    handleExpiry();
                    return;
                }

                isSubmitting = false;
                if (submitButton) {
                    submitButton.disabled = false;
                    submitButton.textContent = "Submit exam";
                }
                showSubmitError(errorMsg);
            }
        } catch {
            isSubmitting = false;
            if (submitButton) {
                submitButton.disabled = false;
                submitButton.textContent = "Submit exam";
            }
            showSubmitError("Could not reach the server to submit your exam. Check your connection, then submit your exam again.");
        }
    }

    function showSubmitError(message) {
        if (submitError) {
            submitError.textContent = message;
            submitError.classList.remove("d-none");
        }
    }

    // When time runs out the server submits the saved answers itself within a few seconds and tells this
    // page through the live connection. Reloading later covers a page that lost that connection.
    function handleExpiry() {
        isSessionEnded = true;
        autosaveElement.textContent = "Time is up. The server is submitting your saved answers.";
        if (submitButton) {
            submitButton.disabled = true;
        }
        answerInputs.forEach((input) => {
            input.disabled = true;
        });
        setTimeout(() => window.location.reload(), 20000);
    }

    if (submitButton) {
        submitButton.addEventListener("click", () => {
            const confirmed = window.confirm("Are you sure you want to submit your exam? You cannot change your answers after submitting.");
            if (confirmed) {
                submitExam();
            }
        });
    }
}

// Auto-run if loaded as a module in the browser.
if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initExamRoom);
} else {
    initExamRoom();
}
