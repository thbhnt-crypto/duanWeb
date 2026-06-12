document.querySelectorAll("form[data-confirm]").forEach((form) => {
    form.addEventListener("submit", (event) => {
        if (!window.confirm(form.dataset.confirm || "Bạn có chắc chắn?")) {
            event.preventDefault();
        }
    });
});
