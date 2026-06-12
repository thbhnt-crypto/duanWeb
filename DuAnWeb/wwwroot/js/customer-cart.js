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

    function money(value) {
        return `${formatter.format(value)} d`;
    }

    function renderCart() {
        const items = Array.from(cart.values());

        if (items.length === 0) {
            cartItems.className = "cart-items text-muted";
            cartItems.textContent = "Chua co mon nao.";
            cartTotal.textContent = money(0);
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
            setMessage(`${current.name} da them vao gio.`, false);
            renderCart();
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
            setMessage("Gio hang dang trong.", true);
            return;
        }

        placeOrderButton.disabled = true;
        setMessage("Dang dat mon...", false);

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
                setMessage(result.message || "Dat mon that bai.", true);
                return;
            }

            cart.clear();
            renderCart();
            setMessage(`${result.message} Order #${result.orderId}. Tong: ${money(result.total)}.`, false);

            if (orderLinks && orderHistoryLink && orderBillLink) {
                orderHistoryLink.href = result.historyUrl;
                orderBillLink.href = result.billUrl;
                orderLinks.hidden = false;
            }
        } catch {
            setMessage("Khong gui duoc order. Kiem tra server va thu lai.", true);
        } finally {
            placeOrderButton.disabled = false;
        }
    });

    renderCart();
})();
