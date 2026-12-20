$(function() {
    var badges = $("[data-chat-unread]");
    var request;
    if (!badges.length) {
        return;
    }

    function refreshUnreadCount() {
        if (request) {
            request.abort();
        }
        request = $.ajax({
            url: "/api/Chat/UnreadCount",
            type: "GET",
            success: function(response) {
                badges.find("[data-chat-count]").text(response.count);
                badges.toggleClass("d-none", response.count === 0).toggleClass("d-inline-flex", response.count > 0);
            }
        });
    }

    $(document).on("chatUnreadChanged", refreshUnreadCount);
    $(document).on("visibilitychange", function() {
        if (!document.hidden) {
            refreshUnreadCount();
        }
    });
    refreshUnreadCount();
    setInterval(function() {
        if (!document.hidden) {
            refreshUnreadCount();
        }
    }, 4000);
});