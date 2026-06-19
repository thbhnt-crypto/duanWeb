(() => {
    const tabs = document.querySelectorAll("[data-table-filter]");
    const tiles = document.querySelectorAll("[data-table-state]");

    if (tabs.length === 0 || tiles.length === 0) {
        return;
    }

    tabs.forEach(tab => {
        tab.addEventListener("click", () => {
            const filter = tab.dataset.tableFilter || "all";
            tabs.forEach(item => item.classList.toggle("is-active", item === tab));
            tiles.forEach(tile => {
                tile.hidden = filter !== "all" && tile.dataset.tableState !== filter;
            });
        });
    });
})();
