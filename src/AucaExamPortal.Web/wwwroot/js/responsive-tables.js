// Tables written without per-cell labels get them from their column headers, so on a phone each row
// becomes a labelled block (see .table--stack in site.css). Without this script those tables scroll sideways instead.
for (const table of document.querySelectorAll(".table-wrap > table.table:not(.table--stack)")) {
    const headers = [...table.querySelectorAll("thead th")].map((th) => th.textContent.trim());
    if (headers.length === 0) {
        continue;
    }

    for (const row of table.querySelectorAll("tbody tr")) {
        [...row.children].forEach((cell, index) => {
            if (!cell.hasAttribute("data-label")) {
                cell.setAttribute("data-label", headers[index] ?? "");
            }
        });
    }

    table.classList.add("table--stack");
}
