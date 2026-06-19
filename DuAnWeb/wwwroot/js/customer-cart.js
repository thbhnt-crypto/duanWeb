(function () {
    const root = document.querySelector(".customer-menu");
    if (!root) {
        return;
    }

    const qrToken = root.dataset.qrToken || "guest";
    const cartKey = `orderqr-cart:${qrToken}`;
    const formatter = new Intl.NumberFormat("vi-VN");
    const searchInput = document.getElementById("menuSearch");
    const categoryFilter = document.getElementById("categoryFilter");
    const selectionToast = document.createElement("div");
    let toastTimer;

    selectionToast.className = "selection-toast";
    selectionToast.setAttribute("role", "status");
    selectionToast.setAttribute("aria-live", "polite");
    document.body.appendChild(selectionToast);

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

    function money(value) {
        return `${formatter.format(value)} đ`;
    }

    function restartAnimation(element, className) {
        element.classList.remove(className);
        void element.offsetWidth;
        element.classList.add(className);
    }

    function syncMenuSelection() {
        const cart = new Map(readCart().map(item => [Number(item.id), item]));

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

        selectionToast.textContent = `${item.name} · ${item.quantity} món · ${money(item.price * item.quantity)}`;
        selectionToast.classList.add("is-visible");
        window.clearTimeout(toastTimer);
        toastTimer = window.setTimeout(() => {
            selectionToast.classList.remove("is-visible");
        }, 1400);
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
            const cart = readCart();
            const current = cart.find(item => Number(item.id) === id) || {
                id,
                name: button.dataset.name,
                price: Number(button.dataset.price),
                quantity: 0
            };

            current.quantity += 1;

            const nextCart = cart.filter(item => Number(item.id) !== id);
            nextCart.push(current);
            writeCart(nextCart);
            syncMenuSelection();
            showSelectionFeedback(button, current);
        });
    });

    searchInput.addEventListener("input", filterMenu);
    categoryFilter.addEventListener("change", filterMenu);
    syncMenuSelection();
})();
