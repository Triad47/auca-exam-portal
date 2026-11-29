// Collapses the header menu behind a button on narrow screens. Without this script the full menu stays visible.
const header = document.querySelector(".site-header");
const toggle = header?.querySelector(".site-menu-toggle");

if (header && toggle) {
    header.classList.add("site-header--collapsible");
    toggle.hidden = false;
    toggle.addEventListener("click", () => {
        const open = toggle.getAttribute("aria-expanded") !== "true";
        toggle.setAttribute("aria-expanded", String(open));
        header.classList.toggle("site-header--open", open);
    });
}

// Administrator menu groups: one open at a time, closed by Escape or a click elsewhere.
const groups = [...document.querySelectorAll(".nav-group details")];

if (groups.length > 0) {
    for (const group of groups) {
        group.addEventListener("toggle", () => {
            if (group.open) { groups.filter(g => g !== group).forEach(g => { g.open = false; }); }
        });
    }
    document.addEventListener("click", event => {
        groups.filter(g => g.open && !g.contains(event.target)).forEach(g => { g.open = false; });
    });
    document.addEventListener("keydown", event => {
        if (event.key !== "Escape") { return; }
        const open = groups.find(g => g.open);
        if (open) {
            open.open = false;
            open.querySelector("summary")?.focus();
        }
    });
}
