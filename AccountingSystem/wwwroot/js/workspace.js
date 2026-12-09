(function() {
    var navigation = document.getElementById("navbar-menu");
    var dialog = document.getElementById("workspaceSearchDialog");
    var trigger = document.getElementById("openWorkspaceSearch");
    var close = document.getElementById("closeWorkspaceSearch");
    var search = document.getElementById("workspaceSearchInput");
    var results = document.getElementById("workspaceSearchResults");
    var status = document.getElementById("workspaceSearchStatus");
    var previousFocus;

    function renderResults() {
        var query = search.value.trim().toLocaleLowerCase();
        var pages = Array.from(navigation.querySelectorAll("a[href]")).filter(function(link) {
            return !link.closest(".d-none") && link.textContent.trim().toLocaleLowerCase().includes(query);
        }).slice(0, 10);
        results.replaceChildren();
        status.hidden = pages.length > 0;
        pages.forEach(function(page) {
            var item = document.createElement("li");
            var link = document.createElement("a");
            link.href = page.href;
            link.textContent = page.textContent.trim();
            item.appendChild(link);
            results.appendChild(item);
        });
    }

    function openSearch() {
        if (dialog.open) {
            search.focus();
            return;
        }
        previousFocus = document.activeElement;
        search.value = "";
        renderResults();
        dialog.showModal();
        search.focus();
    }

    trigger.addEventListener("click", openSearch);
    close.addEventListener("click", function() { dialog.close(); });
    search.addEventListener("input", renderResults);
    dialog.addEventListener("close", function() { previousFocus?.focus(); });
    dialog.addEventListener("keydown", function(event) {
        var links = Array.from(results.querySelectorAll("a"));
        var index = links.indexOf(document.activeElement);
        if (event.key === "ArrowDown" && links.length) {
            event.preventDefault();
            links[(index + 1) % links.length].focus();
        }
        else if (event.key === "ArrowUp" && index >= 0) {
            event.preventDefault();
            (links[index - 1] || search).focus();
        }
        else if (event.key === "Enter" && event.target === search && links.length) {
            event.preventDefault();
            links[0].click();
        }
    });

    document.addEventListener("keydown", function(event) {
        var searchKey = event.code === "KeyK" || event.key.toLowerCase() === "k";
        if ((event.ctrlKey || event.metaKey) && !event.altKey && searchKey) {
            event.preventDefault();
            openSearch();
        }
    });
})();
