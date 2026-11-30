// Select several rows and act on them at once. A [data-bulk] block holds a bar ([data-bulk-bar]) and rows with
// checkboxes ([data-bulk-item]). "Select all" ([data-bulk-all]) only takes rows that are visible, so a filtered
// list acts on what the person can see. Without JavaScript the checkboxes and buttons still work as a normal form.
const describe = (count) => (count === 0 ? "None selected" : `${count} selected`);

function visibleItems(block) {
    return [...block.querySelectorAll("[data-bulk-item]")].filter((item) => !item.disabled && !item.closest("[hidden]"));
}

function refresh(block) {
    const items = visibleItems(block);
    const chosen = items.filter((item) => item.checked);
    block.querySelectorAll("[data-bulk-count]").forEach((label) => {
        label.textContent = describe(chosen.length);
    });
    block.querySelectorAll("[data-bulk-action]").forEach((button) => {
        button.disabled = chosen.length === 0;
    });
    block.querySelectorAll("[data-bulk-all]").forEach((all) => {
        all.checked = items.length > 0 && chosen.length === items.length;
        all.indeterminate = chosen.length > 0 && chosen.length < items.length;
    });
    block.querySelectorAll("[data-bulk-item]").forEach((item) => item.closest("tr, li, article")?.classList.toggle("is-selected", item.checked));
    block.dispatchEvent(new CustomEvent("bulk:change", { detail: { values: chosen.map((item) => item.value) } }));
}

// A short confirmation before actions that are hard to undo, in the page's own dialog rather than the browser's.
function confirmFirst(button, count) {
    let dialog = document.getElementById("bulk-confirm");
    if (!dialog) {
        dialog = document.createElement("dialog");
        dialog.id = "bulk-confirm";
        dialog.className = "bulk-confirm";
        dialog.setAttribute("aria-labelledby", "bulk-confirm-text");
        const text = document.createElement("p");
        text.id = "bulk-confirm-text";
        const actions = document.createElement("div");
        actions.className = "form-actions";
        const yes = document.createElement("button");
        yes.type = "button";
        yes.className = "btn btn-danger";
        yes.dataset.bulkYes = "";
        const no = document.createElement("button");
        no.type = "button";
        no.className = "btn btn-link";
        no.textContent = "Cancel";
        no.addEventListener("click", () => dialog.close());
        actions.append(yes, no);
        dialog.append(text, actions);
        document.body.append(dialog);
    }

    dialog.querySelector("#bulk-confirm-text").textContent = button.dataset.bulkConfirm.replace("{count}", String(count));
    const yes = dialog.querySelector("[data-bulk-yes]");
    yes.textContent = button.textContent.trim();
    yes.onclick = () => {
        dialog.close();
        button.dataset.bulkConfirmed = "true";
        button.form.requestSubmit(button);
    };
    dialog.showModal();
}

for (const block of document.querySelectorAll("[data-bulk]")) {
    block.addEventListener("change", (event) => {
        const target = event.target;
        if (target.matches("[data-bulk-all]")) {
            visibleItems(block).forEach((item) => {
                item.checked = target.checked;
            });
        }
        if (target.matches("[data-bulk-all], [data-bulk-item]")) {
            refresh(block);
        }
    });

    block.addEventListener("click", (event) => {
        const button = event.target.closest("button");
        if (!button) {
            return;
        }

        if (button.matches("[data-bulk-clear]")) {
            block.querySelectorAll("[data-bulk-item]").forEach((item) => {
                item.checked = false;
            });
            refresh(block);
        }

        // Sets the same choice, for example Present, in every selected row. The person still saves the form.
        if (button.dataset.bulkCheck) {
            visibleItems(block).filter((item) => item.checked).forEach((item) => {
                const choice = item.closest("tr, li")?.querySelector(`input[type=radio][value="${CSS.escape(button.dataset.bulkCheck)}"]`);
                if (choice) {
                    choice.checked = true;
                }
            });
        }

        if (button.dataset.bulkConfirm && button.dataset.bulkConfirmed !== "true" && button.type === "submit") {
            event.preventDefault();
            confirmFirst(button, visibleItems(block).filter((item) => item.checked).length);
        }
    });

    // The filter hides rows as the person types; the count and "select all" follow what is visible.
    block.addEventListener("input", (event) => {
        if (event.target.matches("[data-filter-target]")) {
            requestAnimationFrame(() => refresh(block));
        }
    });

    refresh(block);
}
