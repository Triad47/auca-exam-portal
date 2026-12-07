// On narrow screens the sidebar becomes a slide-out menu. Without this script the sidebar stays in the page flow.
const sidebar = document.getElementById("sidebar");
const openButton = document.querySelector(".topbar__menu");
const closeButton = document.querySelector(".sidebar__close");
const backdrop = document.querySelector(".sidebar-backdrop");
const page = document.querySelector(".app__main");
const skipLink = document.querySelector(".skip-link");
const narrow = window.matchMedia("(max-width: 60rem)");

function setOpen(open) {
    const wasOpen = document.body.classList.contains("sidebar-open");
    document.body.classList.toggle("sidebar-open", open);
    openButton?.setAttribute("aria-expanded", String(open));
    if (backdrop) {
        backdrop.hidden = !open;
    }
    if (sidebar) {
        sidebar.inert = narrow.matches && !open;
        if (open) {
            sidebar.setAttribute("role", "dialog");
            sidebar.setAttribute("aria-modal", "true");
        } else {
            sidebar.removeAttribute("role");
            sidebar.removeAttribute("aria-modal");
        }
    }
    if (page) {
        page.inert = open;
    }
    if (skipLink) {
        skipLink.inert = open;
    }
    if (open && !wasOpen) {
        closeButton?.focus();
    } else if (!open && wasOpen && narrow.matches) {
        openButton?.focus();
    }
}

function syncMode() {
    const collapsible = narrow.matches;
    document.body.classList.toggle("sidebar-collapsible", collapsible);
    if (openButton) {
        openButton.hidden = !collapsible;
    }
    if (closeButton) {
        closeButton.hidden = !collapsible;
    }
    setOpen(collapsible && document.body.classList.contains("sidebar-open"));
}

if (sidebar && openButton) {
    openButton.addEventListener("click", () => setOpen(true));
    closeButton?.addEventListener("click", () => setOpen(false));
    backdrop?.addEventListener("click", () => setOpen(false));
    narrow.addEventListener("change", syncMode);
    syncMode();
}

// The user menu closes on Escape or a click anywhere else.
const userMenu = document.querySelector(".usermenu");

document.addEventListener("click", (event) => {
    if (userMenu?.open && !userMenu.contains(event.target)) {
        userMenu.open = false;
    }
});

document.addEventListener("keydown", (event) => {
    if (sidebar && document.body.classList.contains("sidebar-open")) {
        if (event.key === "Escape") {
            setOpen(false);
        } else if (event.key === "Tab") {
            const controls = sidebar.querySelectorAll("a[href], button:not([hidden]):not([disabled])");
            const first = controls[0];
            const last = controls[controls.length - 1];
            if (event.shiftKey ? document.activeElement === first : document.activeElement === last) {
                event.preventDefault();
                (event.shiftKey ? last : first)?.focus();
            }
        }
        return;
    }
    if (event.key !== "Escape") {
        return;
    }
    if (userMenu?.open) {
        userMenu.open = false;
        userMenu.querySelector("summary")?.focus();
    }
});

// Print buttons. Kept here so pages need no inline script.
for (const button of document.querySelectorAll("[data-print]")) {
    button.addEventListener("click", () => window.print());
}
