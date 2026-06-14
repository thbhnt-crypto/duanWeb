(() => {
    const root = document.querySelector("[data-auto-refresh-seconds]");
    if (!root) {
        return;
    }

    const seconds = Number(root.dataset.autoRefreshSeconds) || 10;
    let isSubmitting = false;

    document.addEventListener("submit", () => {
        isSubmitting = true;
    });

    window.setInterval(() => {
        if (!isSubmitting && document.visibilityState === "visible") {
            window.location.reload();
        }
    }, seconds * 1000);
})();
