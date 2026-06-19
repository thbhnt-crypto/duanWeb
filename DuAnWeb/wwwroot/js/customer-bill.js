(function () {
    const root = document.querySelector("[data-request-payment-url]");
    if (!root) {
        return;
    }

    const button = document.getElementById("requestPaymentButton");
    const status = document.getElementById("paymentStatus");
    let redirectTimer;

    async function checkPaymentStatus() {
        if (!root.dataset.paymentStatusUrl) {
            return;
        }

        try {
            const response = await fetch(root.dataset.paymentStatusUrl, {
                headers: {
                    "Accept": "application/json"
                }
            });

            if (!response.ok) {
                return;
            }

            const result = await response.json();
            if (!result.paid) {
                return;
            }

            status.textContent = `Bill đã thanh toán lúc ${result.paidAt || ""}. Đang chuyển sang trang feedback...`;
            status.className = "small text-success";
            if (button) {
                button.disabled = true;
            }

            window.clearTimeout(redirectTimer);
            redirectTimer = window.setTimeout(() => {
                window.location.href = result.completeUrl || root.dataset.completeUrl;
            }, 2500);
        } catch {
            // Trang bill sẽ tự kiểm tra lại ở lần kế tiếp.
        }
    }

    if (!button) {
        window.setInterval(checkPaymentStatus, 5000);
        checkPaymentStatus();
        return;
    }

    button.addEventListener("click", async () => {
        button.disabled = true;
        status.textContent = "Đang gửi yêu cầu thanh toán...";
        status.className = "small text-muted";

        try {
            const response = await fetch(`${root.dataset.requestPaymentUrl}?sessionId=${root.dataset.sessionId}`, {
                method: "POST"
            });
            const result = await response.json();

            if (!response.ok || !result.success) {
                status.textContent = result.message || "Gửi yêu cầu thanh toán thất bại.";
                status.className = "small text-danger";
                button.disabled = false;
                return;
            }

            status.textContent = `${result.message} ${result.requestedAt}`;
            status.className = "small text-success";
            checkPaymentStatus();
        } catch {
            status.textContent = "Không gửi được yêu cầu thanh toán.";
            status.className = "small text-danger";
            button.disabled = false;
        }
    });

    window.setInterval(checkPaymentStatus, 5000);
    checkPaymentStatus();
})();
