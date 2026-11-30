// The corrected mark only matters when the appeal is upheld, so the field stays hidden until then.
// Without this script the field is always shown, and the server ignores it for a rejection.
const form = document.querySelector(".appeal-decision");
const field = document.getElementById("corrected-mark");

if (form && field) {
    const update = () => {
        field.hidden = form.querySelector('input[name="Input.Upheld"]:checked')?.value !== "true";
    };

    form.addEventListener("change", update);
    update();
}
