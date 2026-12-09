function destroyApplicationSelects(container) {
    container.querySelectorAll("select").forEach(function(select) {
        if (select.tomselect) {
            select.tomselect.destroy();
        }
    });
}

document.addEventListener("scroll", function(event) {
    if (event.target instanceof HTMLElement && event.target.classList.contains("app-editor-table")) {
        event.target.querySelectorAll("select").forEach(function(select) {
            if (select.tomselect?.isOpen) {
                select.tomselect.positionDropdown();
            }
        });
    }
}, true);
