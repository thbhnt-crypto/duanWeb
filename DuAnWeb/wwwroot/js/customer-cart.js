(function () {
    const root = document.querySelector(".customer-menu");
    if (!root) {
        return;
    }

    const cart = new Map();
    const formatter = new Intl.NumberFormat("vi-VN");
    const cartItems = document.getElementById("cartItems");
    const cartTotal = document.getElementById("cartTotal");
    const orderMessage = document.getElementById("orderMessage");
    const searchInput = document.getElementById("menuSearch");
    const categoryFilter = document.getElementById("categoryFilter");
    const placeOrderButton = document.getElementById("placeOrderButton");
    const orderLinks = document.getElementById("orderLinks");
    const orderHistoryLink = document.getElementById("orderHistoryLink");
    const orderBillLink = document.getElementById("orderBillLink");
    const selectionToast = document.createElement("div");
    let toastTimer;

    selectionToast.className = "selection-toast";
    selectionToast.setAttribute("role", "status");
    selectionToast.setAttribute("aria-live", "polite");
    document.body.appendChild(selectionToast);

    function money(value) {
        return `${formatter.format(value)} đ`;
    }

    function renderCart() {
        const items = Array.from(cart.values());

        if (items.length === 0) {
            cartItems.className = "cart-items text-muted";
            cartItems.textContent = "Chưa có món nào.";
            cartTotal.textContent = money(0);
            syncMenuSelection();
            return;
        }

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
        restartAnimation(cartTotal, "is-updating");
        syncMenuSelection();
    }

    function restartAnimation(element, className) {
        element.classList.remove(className);
        void element.offsetWidth;
        element.classList.add(className);
    }

    function syncMenuSelection() {
        document.querySelectorAll("[data-menu-card]").forEach(card => {
            const button = card.querySelector("[data-add-to-cart]");
            const badge = card.querySelector("[data-item-quantity]");
            if (!(button instanceof HTMLButtonElement) || !(badge instanceof HTMLElement)) {
                return;
            }

            const item = cart.get(Number(button.dataset.id));
            const quantity = item?.quantity || 0;
            card.classList.toggle("is-selected", quantity > 0);
            button.setAttribute("aria-pressed", quantity > 0 ? "true" : "false");
            badge.hidden = quantity === 0;
            badge.textContent = String(quantity);
        });
    }

    function showSelectionFeedback(button, item) {
        const card = button.closest("[data-menu-card]");
        if (card) {
            restartAnimation(card, "is-adding");
        }

        button.classList.add("is-confirmed");
        button.textContent = "✓";
        window.setTimeout(() => {
            button.classList.remove("is-confirmed");
            button.textContent = "+";
        }, 550);

        selectionToast.textContent = `${item.name} · ${item.quantity} món`;
        selectionToast.classList.add("is-visible");
        window.clearTimeout(toastTimer);
        toastTimer = window.setTimeout(() => {
            selectionToast.classList.remove("is-visible");
        }, 1400);
    }

    function setMessage(text, isError) {
        orderMessage.textContent = text;
        orderMessage.className = `small mt-3 ${isError ? "text-danger" : "text-success"}`;
    }

    function filterMenu() {
        const query = searchInput.value.trim().toLowerCase();
        const category = categoryFilter.value;

        document.querySelectorAll("[data-menu-card]").forEach(card => {
            const matchesQuery = !query || card.dataset.name.includes(query);
            const matchesCategory = !category || card.dataset.category === category;
            card.hidden = !matchesQuery || !matchesCategory;
        });
    }

    document.querySelectorAll("[data-add-to-cart]").forEach(button => {
        button.addEventListener("click", () => {
            const id = Number(button.dataset.id);
            const current = cart.get(id) || {
                id,
                name: button.dataset.name,
                price: Number(button.dataset.price),
                quantity: 0
            };

            current.quantity += 1;
            cart.set(id, current);
            setMessage(`${current.name} đã thêm vào giỏ.`, false);
            renderCart();
            showSelectionFeedback(button, current);
        });
    });

    cartItems.addEventListener("click", event => {
        const target = event.target;
        if (!(target instanceof HTMLElement)) {
            return;
        }

        const incId = target.dataset.inc;
        const decId = target.dataset.dec;
        const id = Number(incId || decId);

        if (!id || !cart.has(id)) {
            return;
        }

        const item = cart.get(id);
        item.quantity += incId ? 1 : -1;

        if (item.quantity <= 0) {
            cart.delete(id);
        } else {
            cart.set(id, item);
        }

        renderCart();
    });

    searchInput.addEventListener("input", filterMenu);
    categoryFilter.addEventListener("change", filterMenu);

    placeOrderButton.addEventListener("click", async () => {
        const items = Array.from(cart.values()).map(item => ({
            menuItemId: item.id,
            quantity: item.quantity
        }));

        if (items.length === 0) {
            setMessage("Giỏ hàng đang trống.", true);
            return;
        }

        placeOrderButton.disabled = true;
        setMessage("Đang đặt món...", false);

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
                setMessage(result.message || "Đặt món thất bại.", true);
                return;
            }

            cart.clear();
            renderCart();
            setMessage(`${result.message} Order #${result.orderId}. Tổng: ${money(result.total)}.`, false);

            if (orderLinks && orderHistoryLink && orderBillLink) {
                orderHistoryLink.href = result.historyUrl;
                orderBillLink.href = result.billUrl;
                orderLinks.hidden = false;
            }
        } catch {
            setMessage("Không gửi được order. Kiểm tra server và thử lại.", true);
        } finally {
            placeOrderButton.disabled = false;
        }
    });

    renderCart();
})();
