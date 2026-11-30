// On narrow screens the sidebar becomes a slide-out menu. Without this script the sidebar stays in the page flow.
const sidebar = document.getElementById("sidebar");
const openButton = document.querySelector(".topbar__menu");
const closeButton = document.querySelector(".sidebar__close");
const backdrop = document.querySelector(".sidebar-backdrop");
const narrow = window.matchMedia("(max-width: 60rem)");

function setOpen(open) {
    document.body.classList.toggle("sidebar-open", open);
    openButton?.setAttribute("aria-expanded", String(open));
    if (backdrop) {
        backdrop.hidden = !open;
    }
    if (open) {
        sidebar?.querySelector("a, button")?.focus();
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
    if (!collapsible) {
        setOpen(false);
    }
}

if (sidebar && openButton) {
    openButton.addEventListener("click", () => setOpen(true));
    closeButton?.addEventListener("click", () => {
        setOpen(false);
        openButton.focus();
    });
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
    if (event.key !== "Escape") {
        return;
    }
    if (userMenu?.open) {
        userMenu.open = false;
        userMenu.querySelector("summary")?.focus();
    }
    if (document.body.classList.contains("sidebar-open")) {
        setOpen(false);
        openButton?.focus();
    }
});

// Print buttons. Kept here so pages need no inline script.
for (const button of document.querySelectorAll("[data-print]")) {
    button.addEventListener("click", () => window.print());
}
