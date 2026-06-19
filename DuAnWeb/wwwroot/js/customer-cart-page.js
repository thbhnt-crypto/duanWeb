(function () {
    const root = document.querySelector("[data-cart-page]");
    if (!root) {
        return;
    }

    const qrToken = root.dataset.qrToken || "guest";
    const cartKey = `orderqr-cart:${qrToken}`;
    const formatter = new Intl.NumberFormat("vi-VN");
    const cartItems = document.getElementById("cartItems");
    const cartTotal = document.getElementById("cartTotal");
    const orderMessage = document.getElementById("orderMessage");
    const placeOrderButton = document.getElementById("placeOrderButton");
    const orderLinks = document.getElementById("orderLinks");
    const orderHistoryLink = document.getElementById("orderHistoryLink");
    const orderBillLink = document.getElementById("orderBillLink");
    const availableIds = new Set(parseAvailableIds());

    function parseAvailableIds() {
        try {
            const parsed = JSON.parse(root.dataset.availableIds || "[]");
            return Array.isArray(parsed) ? parsed.map(Number) : [];
        } catch {
            return [];
        }
    }

    function readCart() {
        try {
            const parsed = JSON.parse(localStorage.getItem(cartKey) || "[]");
            return Array.isArray(parsed) ? parsed : [];
        } catch {
            return [];
        }
    }

    function writeCart(items) {
        localStorage.setItem(cartKey, JSON.stringify(items));
    }

    function clearCart() {
        localStorage.removeItem(cartKey);
    }

    function money(value) {
        return `${formatter.format(value)} đ`;
    }

    function setMessage(text, isError) {
        orderMessage.textContent = text;
        orderMessage.className = `small mt-3 ${isError ? "text-danger" : "text-success"}`;
    }

    function removeUnavailableItems(items) {
        if (availableIds.size === 0) {
            return items;
        }

        const filtered = items.filter(item => availableIds.has(Number(item.id)));
        if (filtered.length !== items.length) {
            writeCart(filtered);
            setMessage("Một số món đã hết hoặc ngừng bán nên đã được bỏ khỏi giỏ.", true);
        }

        return filtered;
    }

    function renderCart() {
        const items = removeUnavailableItems(readCart());

        if (items.length === 0) {
            cartItems.className = "cart-items text-muted";
            cartItems.textContent = "Chưa có món nào.";
            cartTotal.textContent = money(0);
            placeOrderButton.disabled = true;
            return;
        }

        placeOrderButton.disabled = false;
        cartItems.className = "cart-items";
        cartItems.innerHTML = items.map(item => `
            <div class="cart-row">
                <div>
                    <strong>${item.name}</strong>
                    <div class="small text-muted">${money(item.price)} x ${item.quantity}</div>
                </div>
                <div class="cart-actions">
                    <button type="button" class="btn btn-outline-secondary btn-sm" data-dec="${item.id}">-</button>
                    <span>${item.quantity}</span>
                    <button type="button" class="btn btn-outline-secondary btn-sm" data-inc="${item.id}">+</button>
                </div>
            </div>
        `).join("");

        const total = items.reduce((sum, item) => sum + item.price * item.quantity, 0);
        cartTotal.textContent = money(total);
    }

    cartItems.addEventListener("click", event => {
        const target = event.target;
        if (!(target instanceof HTMLElement)) {
            return;
        }

        const incId = target.dataset.inc;
        const decId = target.dataset.dec;
        const id = Number(incId || decId);
        if (!id) {
            return;
        }

        const cart = readCart();
        const item = cart.find(entry => Number(entry.id) === id);
        if (!item) {
            return;
        }

        item.quantity += incId ? 1 : -1;
        const nextCart = cart
            .filter(entry => Number(entry.id) !== id)
            .concat(item.quantity > 0 ? [item] : []);

        writeCart(nextCart);
        renderCart();
    });

    placeOrderButton.addEventListener("click", async () => {
        let cart = removeUnavailableItems(readCart());
        const items = cart.map(item => ({
            menuItemId: item.id,
            quantity: item.quantity
        }));

        if (items.length === 0) {
            setMessage("Giỏ hàng đang trống.", true);
            renderCart();
            return;
        }

        placeOrderButton.disabled = true;
        setMessage("Đang gửi đơn vào bếp...", false);

        try {
            const response = await fetch(root.dataset.placeOrderUrl, {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    qrToken: root.dataset.qrToken,
                    sessionId: Number(root.dataset.sessionId),
                    customerName: document.getElementById("customerName").value,
                    phoneNumber: document.getElementById("phoneNumber").value,
                    items
                })
            });

            const result = await response.json();

            if (!response.ok || !result.success) {
                setMessage(result.message || "Gửi đơn thất bại. Vui lòng kiểm tra lại giỏ.", true);
                renderCart();
                return;
            }

            clearCart();
            renderCart();
            setMessage(`${result.message} Order #${result.orderId}. Tổng: ${money(result.total)}.`, false);

            if (orderLinks && orderHistoryLink && orderBillLink) {
                orderHistoryLink.href = result.historyUrl || root.dataset.historyUrl;
                orderBillLink.href = result.billUrl || root.dataset.billUrl;
                orderLinks.hidden = false;
            }
        } catch {
            setMessage("Không gửi được order. Kiểm tra server và thử lại.", true);
        } finally {
            placeOrderButton.disabled = false;
            renderCart();
        }
    });

    renderCart();
})();
