(function() {
    var splash = document.getElementById("applicationSplash");
    var key = "accountingApplicationOpened";
    var firstOpen = true;
    try {
        firstOpen = sessionStorage.getItem(key) !== "true";
        sessionStorage.setItem(key, "true");
    } catch (error) {
        // The splash also works when session storage is unavailable.
    }

    var pending = 0;
    var pageLoaded = false;
    var minimumDisplayElapsed = false;

    window.trackApplicationStartup = function(request) {
        if (splash.hidden) {
            return request;
        }
        pending++;
        return request.finally(function() {
            pending--;
            checkReady();
        });
    };

    function checkReady() {
        if (!pageLoaded || !minimumDisplayElapsed || splash.hidden) {
            return;
        }
        requestAnimationFrame(function() {
            if (pending || window.jQuery?.active) {
                return;
            }
            clearTimeout(deadline);
            hideSplash();
        });
    }

    function hideSplash() {
        window.jQuery?.(document).off("ajaxStop.applicationSplash");
        splash.hidden = true;
        document.body.removeAttribute("aria-busy");
    }

    if (firstOpen || splash.dataset.afterLogin === "true") {
        splash.hidden = false;
        document.body.setAttribute("aria-busy", "true");
        setTimeout(function() {
            minimumDisplayElapsed = true;
            checkReady();
        }, 2000);
        var deadline = setTimeout(hideSplash, 25000);

        window.addEventListener("load", function() {
            pageLoaded = true;
            if (window.jQuery) {
                jQuery(document).on("ajaxStop.applicationSplash", checkReady);
            }
            checkReady();
        }, { once: true });
    }

    window.addEventListener("pageshow", function(event) {
        if (event.persisted) {
            hideSplash();
        }
    });
})();