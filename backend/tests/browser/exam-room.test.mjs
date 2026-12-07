import assert from "node:assert/strict";
import { readFile } from "node:fs/promises";
import test from "node:test";

const source = await readFile(new URL("../../src/AucaExamPortal.Web/wwwroot/js/exam/exam-room.js", import.meta.url), "utf8");

function element() {
    const events = new Map();
    const classes = new Set();
    return {
        events,
        classList: {
            add: name => classes.add(name),
            remove: name => classes.delete(name),
            toggle: (name, enabled) => enabled ? classes.add(name) : classes.delete(name),
        },
        addEventListener: (name, callback) => events.set(name, callback),
        textContent: "",
    };
}

async function runSubmissionScenario(expireDuringSave, addTime = false) {
    const original = {
        document: globalThis.document, window: globalThis.window, signalR: globalThis.signalR,
        fetch: globalThis.fetch, sessionStorage: globalThis.sessionStorage,
        setInterval: globalThis.setInterval, clearInterval: globalThis.clearInterval,
        setTimeout: globalThis.setTimeout, clearTimeout: globalThis.clearTimeout,
        dateNow: Date.now,
    };
    let now = 1_000_000;
    let tick;
    let saveAttempts = 0;
    let submissions = 0;
    let reloads = 0;
    let releaseSecondSave;
    let expiryReload;
    const storage = new Map();
    const liveMessages = new Map();
    const answer = { ...element(), value: "Final answer" };
    const question = {
        ...element(), dataset: { questionId: "question-1", questionNumber: "1" },
        querySelectorAll: selector => selector.startsWith(".exam-answer-option:checked") ? [] : [answer],
        querySelector: () => answer,
    };
    const container = {
        dataset: { attemptId: "1", viewId: "test-view", remainingSeconds: "120" },
        querySelectorAll: selector => selector === ".exam-question" ? [question] : [answer],
    };
    const ids = new Map(["exam-timer", "exam-autosave", "btn-submit-exam", "exam-submit-error", "exam-form"]
        .map(id => [id, element()]));
    try {
        Date.now = () => now;
        globalThis.setInterval = callback => { tick = callback; return 1; };
        globalThis.clearInterval = () => {};
        globalThis.setTimeout = (callback, delay) => {
            if (delay === 20_000) expiryReload = callback;
            return callback;
        };
        globalThis.clearTimeout = timer => {
            if (timer === expiryReload) expiryReload = undefined;
        };
        globalThis.sessionStorage = {
            getItem: key => storage.get(key) ?? null,
            setItem: (key, value) => storage.set(key, value),
            removeItem: key => storage.delete(key),
        };
        globalThis.window = {
            addEventListener: () => {},
            location: { reload: () => { reloads++; } },
        };
        globalThis.document = {
            readyState: "complete",
            querySelector: selector => selector === ".exam-room" ? container : { value: "csrf-token" },
            getElementById: id => ids.get(id) ?? null,
            addEventListener: () => {},
            documentElement: { style: { setProperty: () => {} } },
        };
        globalThis.signalR = { HubConnectionBuilder: class {
            withUrl() { return this; }
            withAutomaticReconnect() { return this; }
            build() { return { on: (name, callback) => liveMessages.set(name, callback), onreconnected: () => {}, start: async () => {}, invoke: async () => {} }; }
        } };
        globalThis.fetch = async (path, options) => {
            const payload = JSON.parse(options.body);
            assert.equal(payload.viewId, "test-view");
            assert.equal(Object.hasOwn(payload, "sessionToken"), false);
            if (path.includes("SaveAnswer")) {
                saveAttempts++;
                if (saveAttempts === 1) throw new Error("Connection lost");
                if (saveAttempts === 2) await new Promise(resolve => { releaseSecondSave = resolve; });
                return { ok: true, json: async () => ({ success: true, savedAt: "14:32" }) };
            }
            submissions++;
            return { ok: true, json: async () => ({ success: true }) };
        };

        await import(`data:text/javascript;base64,${Buffer.from(source).toString("base64")}#${expireDuringSave}-${addTime}`);
        question.events.get("input")({ target: { type: "text" } });
        await ids.get("btn-submit-exam").events.get("click")();

        assert.equal(saveAttempts, 1);
        assert.equal(submissions, 0);
        assert.equal(answer.disabled, false);
        assert.match(ids.get("exam-submit-error").textContent, /not submitted because some answers have not saved/);
        now += 1_000;
        tick();
        assert.equal(ids.get("exam-timer").textContent, "1:59 left");

        const submit = ids.get("btn-submit-exam").events.get("click")();
        assert.equal(answer.disabled, true);
        assert.equal(submissions, 0);
        if (expireDuringSave) {
            now += 120_000;
            tick();
            assert.equal(ids.get("exam-timer").textContent, "Time is up");
            assert.equal(ids.get("exam-autosave").textContent, "Time is up");
            assert.equal(typeof expiryReload, "function");
            assert.equal(storage.has("exam-unsaved-1"), true);
            if (addTime) {
                liveMessages.get("TimeExtended")({ newRemainingSeconds: 60 });
                assert.equal(expiryReload, undefined);
                assert.equal(storage.has("exam-unsaved-1"), true);
            } else {
                expiryReload();
            }
            assert.equal(reloads, 1);
        }
        releaseSecondSave();
        await submit;
        assert.equal(saveAttempts, 2);
        assert.equal(submissions, expireDuringSave ? 0 : 1);
        assert.equal(reloads, 1);
    } finally {
        Object.assign(globalThis, original);
        Date.now = original.dateNow;
    }
}

test("a failed answer save blocks submission and a retry succeeds", () => runSubmissionScenario(false));
test("expiry updates the page and reloads while submission waits for a stalled save", () => runSubmissionScenario(true));
test("extra time after the countdown reloads the exam with its unsaved answer", () => runSubmissionScenario(true, true));
