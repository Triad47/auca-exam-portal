// Exam room logic: server-controlled countdown timer, debounced idempotent autosave with retry,
// the answered count and question list, and the review step before submission.

// Minutes are calmer to read than a ticking clock, so seconds appear only in the last ten minutes.
function describeTime(totalSeconds) {
    const seconds = Math.max(0, totalSeconds);
    if (seconds === 0) {
        return "Time is up";
    }
    if (seconds > 600) {
        const minutes = Math.ceil(seconds / 60);
        const hours = Math.floor(minutes / 60);
        return hours > 0 ? `${hours} h ${minutes % 60} min left` : `${minutes} min left`;
    }
    return `${Math.floor(seconds / 60)}:${String(seconds % 60).padStart(2, "0")} left`;
}

const kigaliTime = new Intl.DateTimeFormat("en-GB", { hour: "2-digit", minute: "2-digit", timeZone: "Africa/Kigali" });

function clearStored(attemptId) {
    try {
        sessionStorage.removeItem(`exam-unsaved-${attemptId}`);
        sessionStorage.removeItem(`exam-position-${attemptId}`);
    } catch {
        // The browser may have disabled tab storage.
    }
}

export function initExamRoom() {
    const container = document.querySelector(".exam-room");
    if (!container) {
        const receipt = document.querySelector(".exam-receipt[data-attempt-id]");
        if (receipt) {
            clearStored(receipt.dataset.attemptId);
        }
        return;
    }

    const attemptId = parseInt(container.dataset.attemptId || "0", 10);
    const viewId = container.dataset.viewId || "";
    let remainingSeconds = parseInt(container.dataset.remainingSeconds || "0", 10);
    // Counting down from a fixed end time, not by subtracting one each tick, keeps the clock right
    // when the browser slows timers in a background tab.
    let endsAtMs = Date.now() + remainingSeconds * 1000;

    const timerElement = document.getElementById("exam-timer");
    const endsElement = document.getElementById("exam-ends");
    const announcer = document.getElementById("exam-announcer");
    const autosaveElement = document.getElementById("exam-autosave");
    const submitButton = document.getElementById("btn-submit-exam");
    const reviewButton = document.getElementById("btn-review-exam");
    const reviewDialog = document.getElementById("exam-review");
    const submitError = document.getElementById("exam-submit-error");
    const examForm = document.getElementById("exam-form");
    const bar = document.getElementById("exam-bar");
    const questionListButton = document.getElementById("btn-question-list");
    const questionList = document.getElementById("exam-qlist");
    const answeredLabel = document.getElementById("exam-answered");
    const notice = document.getElementById("exam-integrity-notice");
    const noticeText = document.getElementById("exam-integrity-notice-text");
    const tokenInput = document.querySelector('input[name="__RequestVerificationToken"]');
    const verificationToken = tokenInput ? tokenInput.value : "";

    examForm?.addEventListener("submit", (event) => event.preventDefault());

    let isSubmitting = false;
    let isSessionEnded = false;
    let expiryHandled = false;
    let expiryReload;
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
        if (expiryHandled) {
            clearTimeout(expiryReload);
            window.location.reload();
            return;
        }

        remainingSeconds = newRemainingSeconds;
        endsAtMs = Date.now() + newRemainingSeconds * 1000;
        const endsAt = kigaliTime.format(new Date(endsAtMs));
        if (endsElement) {
            endsElement.textContent = endsAt;
        }
        updateTimerDisplay();
        showLiveNotice(`The invigilator added time. The exam now ends at ${endsAt}.`);
    });

    connection.on("ForceSubmitted", () => {
        isSessionEnded = true;
        clearStored(attemptId);
        window.location.reload();
    });

    function joinAttempt() {
        return connection.invoke("JoinAttempt", attemptId, viewId)
            .catch(() => showLiveNotice("Live invigilator messages are temporarily unavailable. Your answers still save automatically."));
    }

    connection.onreconnected(joinAttempt);
    connection.start()
        .then(joinAttempt)
        .catch(() => showLiveNotice("Live invigilator messages are unavailable. Your answers still save automatically."));

    // Messages sit inside the sticky bar, so a student scrolled deep into the paper still sees them.
    function showLiveNotice(message, danger = false) {
        if (!notice || !noticeText) {
            return;
        }

        noticeText.textContent = message;
        notice.classList.toggle("exam-notice--danger", danger);
        notice.classList.remove("d-none");
        updateBarHeight();
    }

    document.getElementById("btn-hide-notice")?.addEventListener("click", () => {
        notice?.classList.add("d-none");
        updateBarHeight();
    });

    // Questions reached from the list must land below the sticky bar, whose height changes with messages.
    function updateBarHeight() {
        if (bar) {
            document.documentElement.style.setProperty("--exam-bar-height", `${bar.offsetHeight}px`);
        }
    }

    updateBarHeight();
    window.addEventListener("resize", updateBarHeight);

    const announcedAt = new Set();

    // Server-controlled timer: counts down second by second and flags warning/danger states.
    function updateTimerDisplay() {
        if (!timerElement) {
            return;
        }

        timerElement.textContent = describeTime(remainingSeconds);

        // Screen reader users hear the time only at these points, not every second.
        for (const mark of [600, 300, 120, 60]) {
            if (remainingSeconds <= mark && remainingSeconds > mark - 5 && !announcedAt.has(mark) && announcer) {
                announcedAt.add(mark);
                announcer.textContent = `${mark / 60} ${mark === 60 ? "minute" : "minutes"} left.`;
            }
        }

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
        if (isSessionEnded) {
            clearInterval(countdownInterval);
            return;
        }

        remainingSeconds = Math.max(0, Math.round((endsAtMs - Date.now()) / 1000));
        updateTimerDisplay();

        // Send any answer still waiting on the typing pause while the server still accepts it.
        if (remainingSeconds <= 5 && remainingSeconds > 0 && !isSubmitting) {
            flushSaves();
        }

        if (remainingSeconds <= 0 && !expiryHandled) {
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

        const request = performSave(questionId, answer, retryCount).finally(() => {
            if (inFlight.get(questionId) === request) {
                inFlight.delete(questionId);
            }
        });
        inFlight.set(questionId, request);
        return request;
    }

    // Submission must wait for newer edits started after an older save, and refuse to proceed after a failed save.
    async function flushSaves() {
        pendingSaves.forEach((answer, questionId) => {
            if (saveTimers.has(questionId)) {
                clearTimeout(saveTimers.get(questionId));
                saveTimers.delete(questionId);
            }
            if (retryTimers.has(questionId)) {
                clearTimeout(retryTimers.get(questionId));
                retryTimers.delete(questionId);
            }
            if (!inFlight.has(questionId)) {
                sendSaveRequest(questionId, answer);
            }
        });
        while (inFlight.size > 0) {
            await Promise.allSettled([...inFlight.values()]);
        }
        return pendingSaves.size === 0;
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
                    viewId,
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
                    clearStored(attemptId);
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
                storePending();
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
        storePending();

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

    function isAnswered(questionElement) {
        const answer = readAnswer(questionElement);
        return answer.optionIds.length > 0 || (answer.answerText !== null && answer.answerText.trim() !== "");
    }

    function unansweredQuestions() {
        return [...questionElements].filter((questionElement) => !isAnswered(questionElement));
    }

    function updateAnsweredCount() {
        const total = questionElements.length;
        let answered = 0;
        questionElements.forEach((questionElement) => {
            const done = isAnswered(questionElement);
            if (done) {
                answered++;
            }
            const link = questionList?.querySelector(`a[data-question-number="${questionElement.dataset.questionNumber}"]`);
            if (link) {
                link.classList.toggle("is-answered", done);
                link.querySelector(".visually-hidden").textContent = done ? " answered" : " not answered";
            }
        });
        if (answeredLabel) {
            answeredLabel.textContent = `${answered} of ${total} answered`;
        }
    }

    examForm?.addEventListener("input", updateAnsweredCount);
    examForm?.addEventListener("change", updateAnsweredCount);
    updateAnsweredCount();

    // Answers typed but not yet saved are also kept in this tab's own storage, so reloading the page while the
    // connection is down does not lose them. Tab storage is cleared when the tab closes, so nothing is left behind
    // on a shared lab computer. The server copy stays the record; this only bridges the gap until a save succeeds.
    const unsavedKey = `exam-unsaved-${attemptId}`;
    const positionKey = `exam-position-${attemptId}`;

    function readStored(key) {
        try {
            return JSON.parse(sessionStorage.getItem(key) || "null");
        } catch {
            return null;
        }
    }

    function writeStored(key, value) {
        try {
            if (value === null) {
                sessionStorage.removeItem(key);
            } else {
                sessionStorage.setItem(key, JSON.stringify(value));
            }
        } catch {
            // Storage can be full or switched off. Saved answers are still on the server, so the exam carries on.
        }
    }

    function storePending() {
        writeStored(unsavedKey, pendingSaves.size > 0 ? { viewId, answers: Object.fromEntries(pendingSaves) } : null);
    }

    function applyAnswer(questionElement, answer) {
        const optionIds = Array.isArray(answer.optionIds) ? answer.optionIds : [];
        questionElement.querySelectorAll(".exam-answer-option").forEach((input) => {
            input.checked = optionIds.includes(input.value);
        });
        questionElement.querySelectorAll(".exam-answer-text").forEach((input) => {
            if (input.type === "radio") {
                input.checked = input.value === answer.answerText;
            } else {
                input.value = typeof answer.answerText === "string" ? answer.answerText : "";
            }
        });
    }

    const stored = readStored(unsavedKey);
    const unsaved = stored?.viewId === viewId ? stored.answers : null;
    if (stored && !unsaved) {
        writeStored(unsavedKey, null);
    }
    if (unsaved && typeof unsaved === "object") {
        let restoredCount = 0;
        questionElements.forEach((questionElement) => {
            const answer = unsaved[questionElement.dataset.questionId];
            if (!answer || typeof answer !== "object") {
                return;
            }
            applyAnswer(questionElement, answer);
            queueAutosave(questionElement.dataset.questionId, readAnswer(questionElement), true);
            restoredCount++;
        });
        if (restoredCount > 0) {
            updateAnsweredCount();
            showLiveNotice(restoredCount === 1
                ? "An answer you typed before the page reloaded was put back and is being saved."
                : `${restoredCount} answers you typed before the page reloaded were put back and are being saved.`);
        }
    }

    // After a reload the student returns to the question they were working on, not the top of the paper.
    examForm?.addEventListener("focusin", (event) => {
        const questionElement = event.target.closest(".exam-question");
        if (questionElement) {
            writeStored(positionKey, questionElement.dataset.questionNumber);
        }
    });
    const lastPosition = readStored(positionKey);
    if (lastPosition && lastPosition !== "1") {
        requestAnimationFrame(() => goToQuestion(lastPosition));
    }

    // Closing the tab clears tab storage, so leaving with an answer still unsaved asks first.
    window.addEventListener("beforeunload", (event) => {
        if (pendingSaves.size > 0 && !isSessionEnded && !isSubmitting) {
            event.preventDefault();
            event.returnValue = "";
        }
    });

    function goToQuestion(number) {
        const target = document.getElementById(`question-${number}`);
        if (!target) {
            return;
        }
        // Bootstrap turns on smooth scrolling, but the exam room allows no animation.
        target.scrollIntoView({ block: "start", behavior: "instant" });
        target.focus({ preventScroll: true });
    }

    function setQuestionListOpen(open) {
        if (!questionList || !questionListButton) {
            return;
        }
        questionList.hidden = !open;
        questionListButton.setAttribute("aria-expanded", String(open));
        updateBarHeight();
    }

    questionListButton?.addEventListener("click", () => setQuestionListOpen(questionList.hidden));
    questionList?.addEventListener("click", (event) => {
        const link = event.target.closest("a[data-question-number]");
        if (!link) {
            return;
        }
        event.preventDefault();
        setQuestionListOpen(false);
        goToQuestion(link.dataset.questionNumber);
    });
    document.addEventListener("keydown", (event) => {
        if (event.key === "Escape" && questionList && !questionList.hidden) {
            setQuestionListOpen(false);
            questionListButton.focus();
        }
    });

    // The review step replaces the browser's own confirm box. It names unanswered questions and lets the student go back to them.
    function openReview() {
        if (!reviewDialog || isSessionEnded) {
            return;
        }
        const missing = unansweredQuestions();
        const total = questionElements.length;
        document.getElementById("exam-review-summary").textContent =
            `You answered ${total - missing.length} of ${total} questions. ${describeTime(remainingSeconds)}.`;
        const missingList = document.getElementById("exam-review-missing");
        missingList.replaceChildren(...missing.map((questionElement) => {
            const item = document.createElement("li");
            const button = document.createElement("button");
            button.type = "button";
            button.className = "btn btn-outline-primary";
            button.textContent = `Question ${questionElement.dataset.questionNumber}`;
            button.addEventListener("click", () => {
                // Closing a dialog hands focus back to the button that opened it, so the jump waits until that is done.
                reviewDialog.addEventListener("close", () => setTimeout(() => goToQuestion(questionElement.dataset.questionNumber)), { once: true });
                reviewDialog.close();
            });
            item.append(button);
            return item;
        }));
        document.getElementById("exam-review-missing-block").hidden = missing.length === 0;
        submitError?.classList.add("d-none");
        reviewDialog.showModal();
    }

    reviewButton?.addEventListener("click", openReview);
    document.getElementById("btn-keep-working")?.addEventListener("click", () => reviewDialog?.close());

    function disableExam() {
        if (reviewDialog?.open) {
            reviewDialog.close();
        }
        [submitButton, reviewButton].forEach((button) => {
            if (button) {
                button.disabled = true;
            }
        });
        answerInputs.forEach((input) => {
            input.disabled = true;
        });
    }

    function showDeviceInvalidatedWarning() {
        showLiveNotice("This exam was opened on another device, so it has ended here. Changes on this device are no longer saved.", true);
        disableExam();
    }

    async function submitExam() {
        if (isSubmitting || isSessionEnded) {
            return;
        }

        isSubmitting = true;
        // Freeze the answer snapshot while its final saves and submission are in progress.
        answerInputs.forEach((input) => { input.disabled = true; });
        if (submitButton) {
            submitButton.disabled = true;
            submitButton.textContent = "Submitting…";
        }

        // The server grades the answers it has saved, so the last few keystrokes must reach it first.
        const saved = await flushSaves();
        if (isSessionEnded) {
            return;
        }
        if (!saved) {
            isSubmitting = false;
            if (remainingSeconds <= 0) {
                handleExpiry();
                return;
            }
            answerInputs.forEach((input) => { input.disabled = false; });
            submitButton.disabled = false;
            submitButton.textContent = "Submit exam";
            showSubmitError("Your exam was not submitted because some answers have not saved. Check your connection, then submit your exam again.");
            return;
        }

        try {
            const response = await fetch("?handler=Submit", {
                method: "POST",
                headers: {
                    "Content-Type": "application/json",
                    "RequestVerificationToken": verificationToken,
                },
                body: JSON.stringify({
                    attemptId: attemptId,
                    viewId,
                }),
            });

            const data = await response.json();
            if (response.ok && data.success) {
                clearStored(attemptId);
                window.location.reload();
            } else {
                const errorMsg = data && data.error ? data.error : "Exam submission failed. Check your connection and try again.";
                if (errorMsg.includes("time has expired")) {
                    handleExpiry();
                    return;
                }

                isSubmitting = false;
                if (remainingSeconds <= 0) {
                    handleExpiry();
                    return;
                }
                answerInputs.forEach((input) => { input.disabled = false; });
                if (submitButton) {
                    submitButton.disabled = false;
                    submitButton.textContent = "Submit exam";
                }
                showSubmitError(errorMsg);
            }
        } catch {
            isSubmitting = false;
            if (remainingSeconds <= 0) {
                handleExpiry();
                return;
            }
            answerInputs.forEach((input) => { input.disabled = false; });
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
        if (isSessionEnded) {
            return;
        }
        isSessionEnded = true;
        expiryHandled = true;
        autosaveElement.textContent = "Time is up";
        showLiveNotice("Time is up. Your saved answers are being submitted, and your receipt will appear here shortly.");
        disableExam();
        expiryReload = setTimeout(() => window.location.reload(), 20000);
    }

    submitButton?.addEventListener("click", submitExam);
}

// Auto-run if loaded as a module in the browser.
if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initExamRoom);
} else {
    initExamRoom();
}
