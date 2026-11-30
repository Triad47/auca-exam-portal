// Filters a list or table as you type. Any input with data-filter-target (the list), data-filter-items (its rows)
// and optionally data-filter-empty (a "nothing matches" message) works this way. Without JavaScript every row shows.
for (const input of document.querySelectorAll("input[data-filter-target]")) {
    const list = document.querySelector(input.dataset.filterTarget);
    const empty = input.dataset.filterEmpty ? document.querySelector(input.dataset.filterEmpty) : null;
    if (!list) {
        continue;
    }

    const items = [...list.querySelectorAll(input.dataset.filterItems || "tbody tr")];
    const textOf = (item) => (item.dataset.filterText || item.textContent || "").toLowerCase();

    input.addEventListener("input", () => {
        const words = input.value.toLowerCase().split(/\s+/).filter(Boolean);
        let shown = 0;
        for (const item of items) {
            const text = textOf(item);
            const match = words.every((word) => text.includes(word));
            item.hidden = !match;
            if (match) {
                shown++;
            }
        }
        if (empty) {
            empty.hidden = shown > 0;
        }
    });
}
