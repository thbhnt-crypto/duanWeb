(function () {
    const root = document.querySelector("[data-request-payment-url]");
    if (!root) {
        return;
    }

    const button = document.getElementById("requestPaymentButton");
    const status = document.getElementById("paymentStatus");

    if (!button) {
        return;
    }

    button.addEventListener("click", async () => {
        button.disabled = true;
        status.textContent = "Dang gui yeu cau thanh toan...";
        status.className = "small text-muted";

        try {
            const response = await fetch(`${root.dataset.requestPaymentUrl}?sessionId=${root.dataset.sessionId}`, {
                method: "POST"
            });
            const result = await response.json();

            if (!response.ok || !result.success) {
                status.textContent = result.message || "Gui yeu cau thanh toan that bai.";
                status.className = "small text-danger";
                button.disabled = false;
                return;
            }

            status.textContent = `${result.message} ${result.requestedAt}`;
            status.className = "small text-success";
        } catch {
            status.textContent = "Khong gui duoc yeu cau thanh toan.";
            status.className = "small text-danger";
            button.disabled = false;
        }
    });
})();
