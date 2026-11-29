// Keeps the essay total next to the rubric up to date while the lecturer types each criterion score.
const form = document.querySelector(".grading-form");
const totalElement = document.getElementById("grading-total");

if (form && totalElement) {
    const inputs = [...form.querySelectorAll(".grading-score")];

    const updateTotal = () => {
        const total = inputs.reduce((sum, input) => {
            const value = Number.parseFloat(input.value);
            return Number.isFinite(value) ? sum + value : sum;
        }, 0);
        totalElement.textContent = String(Math.round(total * 100) / 100);
    };

    form.addEventListener("input", updateTotal);
    updateTotal();
    inputs[0]?.focus();
}
