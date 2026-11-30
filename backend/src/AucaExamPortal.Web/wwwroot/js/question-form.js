const form = document.querySelector('[data-question-form]');
if (form) {
    const type = form.querySelector('[data-question-type]');
    const refresh = () => {
        for (const section of form.querySelectorAll('[data-question-types]')) {
            section.hidden = !section.dataset.questionTypes.split(',').includes(type.value);
            for (const input of section.querySelectorAll('input, select, textarea, button')) {
                input.disabled = section.hidden;
            }
        }
        for (const button of form.querySelectorAll('[data-add-row]')) {
            const list = form.querySelector(`[data-repeat-list="${button.dataset.addRow}"]`);
            button.disabled = list.closest('[data-question-types]').hidden || list.querySelectorAll('[data-repeat-row]').length >= 20;
        }
    };
    type.addEventListener('change', refresh);
    refresh();
    for (const button of form.querySelectorAll('[data-add-row]')) {
        const name = button.dataset.addRow;
        const list = form.querySelector(`[data-repeat-list="${name}"]`);
        button.addEventListener('click', () => {
            const rows = list.querySelectorAll('[data-repeat-row]');
            if (rows.length >= 20) return;
            const row = rows[rows.length - 1].cloneNode(true);
            for (const element of row.querySelectorAll('input, label')) {
                for (const attribute of ['name', 'id', 'for']) {
                    if (element.hasAttribute(attribute)) {
                        element.setAttribute(attribute, element.getAttribute(attribute)
                            .replaceAll(`[${rows.length - 1}]`, `[${rows.length}]`)
                            .replaceAll(`_${rows.length - 1}__`, `_${rows.length}__`));
                    }
                }
                if (element.tagName === 'INPUT') {
                    element.checked = false;
                    if (element.type !== 'checkbox' && element.type !== 'hidden') element.value = '';
                }
            }
            row.querySelector('label').textContent = `${name === 'Options' ? 'Option' : 'Criterion'} ${rows.length + 1}`;
            list.append(row);
            button.disabled = list.querySelectorAll('[data-repeat-row]').length >= 20;
            row.querySelector('input').focus();
        });
    }
}
