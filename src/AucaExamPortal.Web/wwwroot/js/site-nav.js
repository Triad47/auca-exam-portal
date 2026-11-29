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
