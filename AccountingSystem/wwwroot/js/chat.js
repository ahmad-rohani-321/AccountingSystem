$(function() {
    var workspace = $("#chatWorkspace");
    var contacts = $("#chatContacts");
    var thread = $("#chatThread");
    var messages = $("#chatMessages");
    var composer = $("#chatComposer");
    var text = $("#chatText");
    var image = $("#chatImage");
    var status = $("#chatStatus");
    var earlier = $("#chatEarlier");
    var validator = new JustValidate("#chatComposer");
    var recipientSelect = new TomSelect("#newChatRecipient", {
        valueField: "id",
        labelField: "name",
        searchField: "name",
        maxItems: 20,
        placeholder: "کارنان وټاکئ",
        create: false,
        render: {
            no_results: function() { return '<div class="no-results">کارن ونه موندل شو.</div>'; }
        }
    });
    var entries = [];
    var contactsRequest;
    var recipientOptions = "";
    var currentUser;
    var active;
    var sending = false;

    function showError(xhr, fallback) {
        var contentType = xhr.getResponseHeader("Content-Type") || "";
        showToast("warning", contentType.startsWith("text/plain") ? xhr.responseText : fallback);
    }

    function renderContacts() {
        var search = $("#chatSearch").val().trim().toLowerCase();
        contacts.empty();
        entries.filter(function(entry) { return entry.label.toLowerCase().includes(search); }).forEach(function(entry) {
            var button = $("<button>").attr("type", "button")
                .addClass("list-group-item list-group-item-action text-start d-flex align-items-center gap-2")
                .toggleClass("active", !!active && active.first === entry.first && active.second === entry.second)
                .on("click", function() { selectConversation(entry); }).appendTo(contacts);
            $("<span>").addClass("avatar avatar-sm bg-primary-lt flex-shrink-0").attr("aria-hidden", "true")
                .text(entry.label.trim().charAt(0)).appendTo(button);
            $("<span>").addClass("text-truncate").toggleClass("fw-bold", entry.unreadCount > 0)
                .text(entry.label).appendTo(button);
            if (entry.unreadCount > 0) {
                $("<span>").addClass("badge bg-primary text-white ms-auto flex-shrink-0")
                    .attr("aria-label", entry.unreadCount + " نالوستي پیغامونه")
                    .text(entry.unreadCount).appendTo(button);
            }
        });
    }

    function loadContacts() {
        if (contactsRequest) {
            contactsRequest.abort();
        }
        contactsRequest = $.ajax({
            url: "/api/Chat/Conversations",
            type: "GET",
            success: function(data) {
                var options = JSON.stringify(data.contacts);
                if (options !== recipientOptions && !recipientSelect.isOpen) {
                    var selectedRecipient = recipientSelect.getValue();
                    recipientSelect.clear(true);
                    recipientSelect.clearOptions();
                    recipientSelect.addOptions(data.contacts);
                    recipientSelect.setValue(selectedRecipient, true);
                    $("#startNewChat").prop("disabled", !recipientSelect.getValue().length);
                    recipientOptions = options;
                }
                currentUser = data.currentUser;
                entries = data.conversations;
                renderContacts();
            }
        });
    }

    function selectConversation(entry) {
        if (sending) {
            return;
        }
        active = { ...entry };
        $("#chatTitle").text(entry.label);
        $("#chatEmpty").text(entry.recipients ? "پیغام به هر ټاکل شوي کارن ته جلا واستول شي." : "تر اوسه پیغام نشته.").removeClass("d-none");
        composer.toggleClass("d-none", !entry.canSend);
        text.val("");
        clearImage();
        status.empty();
        messages.empty();
        earlier.addClass("d-none").removeClass("d-block");
        renderContacts();
        loadMessages("initial");
    }

    function buildMessage(message) {
        var row = $("<div>").addClass("chat-message").toggleClass("mine", message.sender === currentUser);
        var bubble = $("<div>").addClass("chat-bubble").appendTo(row);
        var heading = $("<div>").addClass("d-flex flex-wrap gap-2 text-muted small mb-1").appendTo(bubble);
        $("<strong>").text(message.senderName).appendTo(heading);
        $("<time>").text(new Date(message.sentAt + (message.sentAt.endsWith("Z") ? "" : "Z"))
            .toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })).appendTo(heading);
        if (message.type === workspace.data("text-type")) {
            $("<div>").addClass("chat-message-text").text(message.text).appendTo(bubble);
        } else if (message.type === workspace.data("image-type")) {
            $("<img>").attr({ src: "/api/Chat/Image/" + message.id, alt: "د پیغام انځور" }).appendTo(bubble);
        }
        if (message.sender === currentUser) {
            var button = $("<button>").attr({ type: "button", title: "پیغام پاک کړئ", "aria-label": "پیغام پاک کړئ" })
                .addClass("btn btn-sm btn-icon btn-ghost-danger").appendTo(heading);
            $("<i>").addClass("fas fa-trash").attr("aria-hidden", "true").appendTo(button);
            button.on("click", function() {
                button.prop("disabled", true);
                sweetAlert("پیغام پاک کړئ؟", "پیغام به له خبرو څخه پاک شي.").then(function(result) {
                    if (!result.isConfirmed) {
                        button.prop("disabled", false);
                        return;
                    }
                    $.ajax({
                        url: "/api/Chat/Messages/" + message.id,
                        type: "DELETE",
                        headers: { RequestVerificationToken: composer.find("input[name='__RequestVerificationToken']").val() },
                        success: function() {
                            row.remove();
                            if (!messages.children().length) {
                                $("#chatEmpty").removeClass("d-none");
                            }
                            $(document).trigger("chatUnreadChanged");
                        },
                        error: function(xhr) {
                            button.prop("disabled", false);
                            showError(xhr, "پیغام پاک نه شو.");
                        }
                    });
                });
            });
        }
        return row;
    }

    function markConversationRead(selected) {
        if (document.hidden || selected.first !== currentUser || selected.markingRead ||
            !selected.lastId || selected.lastId <= (selected.readThrough || 0)) {
            return;
        }

        var throughId = selected.lastId;
        selected.markingRead = true;
        $.ajax({
            url: "/api/Chat/MarkRead",
            type: "POST",
            headers: { RequestVerificationToken: composer.find("input[name='__RequestVerificationToken']").val() },
            data: { sender: selected.second, throughId: throughId },
            success: function() {
                selected.readThrough = throughId;
                $(document).trigger("chatUnreadChanged");
            },
            complete: function() { selected.markingRead = false; }
        });
    }

    function loadMessages(mode) {
        var selected = active;
        if (!selected || selected.recipients || selected.loading) {
            return;
        }
        selected.loading = true;
        var data = { first: selected.first, second: selected.second };
        if (mode === "older") {
            data.before = selected.firstId;
        } else if (mode === "new" && selected.lastId) {
            data.after = selected.lastId;
        }
        $.ajax({
            url: "/api/Chat/Messages",
            type: "GET",
            data: data,
            success: function(result) {
                if (active !== selected) {
                    return;
                }
                var list = result.messages;
                if (mode !== "new" || !data.after) {
                    earlier.toggleClass("d-none", !result.more).toggleClass("d-block", result.more);
                }
                if (!list.length) {
                    markConversationRead(selected);
                    return;
                }
                $("#chatEmpty").addClass("d-none");
                var fragment = $(document.createDocumentFragment());
                list.forEach(function(message) { fragment.append(buildMessage(message)); });
                if (mode === "older") {
                    var height = thread[0].scrollHeight;
                    messages.prepend(fragment);
                    thread.scrollTop(thread.scrollTop() + thread[0].scrollHeight - height);
                } else {
                    var nearEnd = thread[0].scrollHeight - thread.scrollTop() - thread.innerHeight() < 80;
                    messages.append(fragment);
                    if (!data.after || nearEnd) {
                        thread.scrollTop(thread[0].scrollHeight);
                    }
                }
                selected.firstId = Math.min(selected.firstId || list[0].id, list[0].id);
                selected.lastId = Math.max(selected.lastId || 0, list[list.length - 1].id);
                markConversationRead(selected);
            },
            error: function(xhr) {
                if (mode !== "new" && active === selected) {
                    showError(xhr, "پیغامونه ترلاسه نه شول.");
                }
            },
            complete: function() { selected.loading = false; }
        });
    }

    function clearImage() {
        image.val("");
        $("#chatAttachment").addClass("d-none");
        text.prop("disabled", false);
    }

    $("#newChatRecipient").on("change", function() {
        $("#startNewChat").prop("disabled", !recipientSelect.getValue().length);
    });
    $("#startNewChat").on("click", function() {
        var recipients = recipientSelect.getValue();
        if (!recipients.length || sending) {
            return;
        }
        $("#newChatModal").modal("hide");
        if (recipients.length > 1) {
            selectConversation({
                first: currentUser,
                recipients: recipients,
                label: recipients.map(function(id) { return recipientSelect.options[id].name; }).join("، "),
                canSend: true
            });
            return;
        }
        var recipient = recipients[0];
        var entry = entries.find(function(item) {
            return item.first === currentUser && item.second === recipient && item.canSend;
        });
        var contact = recipientSelect.options[recipient];
        if (contact) {
            selectConversation(entry || { first: currentUser, second: recipient, label: contact.name, canSend: true });
        }
    });
    $("#chatSearch").on("input", renderContacts);
    text.on("keydown", function(event) {
        if (event.key !== "Enter" || event.originalEvent?.isComposing || event.which === 229) {
            return;
        }
        if (event.shiftKey || event.altKey) {
            event.preventDefault();
            if (this.value.length - (this.selectionEnd - this.selectionStart) < this.maxLength) {
                this.setRangeText("\n", this.selectionStart, this.selectionEnd, "end");
                this.dispatchEvent(new Event("input", { bubbles: true }));
            }
            return;
        }
        if (!event.ctrlKey && !event.metaKey) {
            event.preventDefault();
            if (!sending && !event.originalEvent?.repeat) {
                composer[0].requestSubmit();
            }
        }
    });
    earlier.on("click", function() { loadMessages("older"); });
    $("#chatChooseImage").on("click", function() { image.trigger("click"); });
    $("#chatRemoveImage").on("click", clearImage);
    image.on("change", function() {
        var file = this.files[0];
        status.empty();
        if (!file) {
            clearImage();
            return;
        }
        $("#chatAttachmentName").text(file.name);
        $("#chatAttachment").removeClass("d-none");
        text.prop("disabled", true);
    });

    validator.addField("#chatText", [{
        validator: function() { return !!image[0].files[0] || text.val().trim().length > 0; },
        errorMessage: "پیغام ولیکئ یا انځور غوره کړئ."
    }]);
    validator.onSuccess(async function(event) {
        event.preventDefault();
        if (sending || !active || !active.canSend) {
            return;
        }
        var file = image[0].files[0];
        var value = text.val().trim();
        if (!file && !value) {
            status.text("پیغام ولیکئ یا انځور غوره کړئ.");
            return;
        }
        var controls = composer.find(":input");
        sending = true;
        controls.prop("disabled", true);
        status.empty();
        try {
            var data = new FormData();
            if (active.recipients) {
                active.recipients.forEach(function(id) { data.append("recipients", id); });
            } else {
                data.append("recipient", active.second);
            }
            if (file) {
                if (file.size === 0 || file.size > 5 * 1024 * 1024) {
                    status.text("تر ۵ مېګابایټ پورې انځور وټاکئ.");
                    return;
                }
                var imageUrl = URL.createObjectURL(file);
                try {
                    var preview = new Image();
                    preview.src = imageUrl;
                    await preview.decode();
                } catch {
                    status.text("دغه انځور په براوزر کې نه پرانیستل کېږي.");
                    return;
                } finally {
                    URL.revokeObjectURL(imageUrl);
                }
                var extension = (file.name.split(".").pop() || "").toLowerCase();
                var mime = file.type.startsWith("image/") ? file.type : extension === "svg" ? "image/svg+xml" : "image/x-browser-image";
                data.append("image", new Blob([file], { type: mime }), file.name);
            } else {
                data.append("text", value);
            }

            await $.ajax({
                url: "/api/Chat/Send",
                type: "POST",
                headers: { RequestVerificationToken: composer.find("input[name='__RequestVerificationToken']").val() },
                contentType: false,
                processData: false,
                data: data
            });
            text.val("");
            clearImage();
            if (active.recipients) {
                showToast("success", "پیغام ټولو ټاکل شوو کارنانو ته واستول شو.");
            } else {
                loadMessages("new");
            }
            loadContacts();
        } catch (xhr) {
            showError(xhr, "پیغام ونه استول شو.");
        } finally {
            sending = false;
            controls.prop("disabled", false);
            text.prop("disabled", !!image[0].files[0]);
        }
    });

    loadContacts();
    $(document).on("chatUnreadChanged", loadContacts);
    setInterval(loadContacts, 4000);
    setInterval(function() { loadMessages("new"); }, 3500);
});
