$(document).ready(function() {
    var form = $("#bulkItemsForm");
    var modal = $("#bulkItemsModal");
    var rows = $("#bulkItemsRows");
    var fileInput = $("#bulkItemsFile");
    var errorBox = $("#bulkItemsError");
    var validator = new JustValidate("#bulkItemsForm");
    var options;
    var nextItemNumber;
    var busy = false;
    var maxRows = 500;
    var maxConversions = 5;

    function authorizationHeaders() {
        return { RequestVerificationToken: form.find("input[name='__RequestVerificationToken']").val() };
    }

    function showError(message) {
        errorBox.text(message || "").toggleClass("d-none", !message);
    }

    function setBusy(value) {
        busy = value;
        form.find(":input").prop("disabled", value);
        form.find("select").each(function() {
            if (value) {
                this.tomselect.disable();
            } else {
                this.tomselect.enable();
            }
        });
    }

    function lookupSelect(list, label, value) {
        var field = $("<select>").addClass("form-select").attr("aria-label", label).css("min-width", "9rem");
        var text = String(value || "").trim();
        var matches = list.filter(function(option) { return option.name.trim().toUpperCase() === text.toUpperCase(); });
        var match = matches.length === 1 ? matches[0] : list.find(function(option) {
            return option.name.trim() + " (" + option.id + ")" === text || String(option.id) === text;
        });
        $("<option>").val("").text(text && !match ? label + " — " + text : label).appendTo(field);
        $.each(list, function(_, option) {
            $("<option>").val(option.id).text(option.name).appendTo(field);
        });
        return field.val(match ? String(match.id) : "").data("placeholder", label);
    }

    function initializeBulkSelect(field) {
        new TomSelect(field, {
            create: false,
            dropdownParent: "body",
            dropdownClass: "ts-dropdown bulk-item-select-dropdown",
            placeholder: $(field).data("placeholder"),
            render: {
                no_results: function() {
                    return '<div class="no-results">پایله ونه موندل شوه.</div>';
                }
            }
        });
        $(field.tomselect.control_input).attr("aria-label", $(field).attr("aria-label"));
    }

    function itemInput(type, label, value) {
        var field = $("<input>").attr({ type: type, "aria-label": label }).addClass("form-control").css("min-width", "8rem").val(value);
        if (type === "number") {
            field.attr({ min: "0", step: "any" });
            if (value && field.val() === "") {
                field.attr("placeholder", value).data("invalidImport", true);
            }
            field.on("input", function() {
                field.removeData("invalidImport").removeAttr("placeholder");
            });
        }
        return field;
    }

    function addConversion(container, values) {
        if (container.children(".bulk-item-conversion").length === maxConversions) {
            showError("د هر جنس لپاره تر ۵ پورې فرعي واحدونه زیاتولای شئ.");
            return;
        }

        var conversion = $("<tr>").addClass("bulk-item-conversion").appendTo(container);
        var fields = [
            lookupSelect(options.units, "فرعي واحد", values[0]).addClass("bulk-sub-unit"),
            itemInput("number", "عمومي اندازه", values[1]).addClass("bulk-main-quantity"),
            itemInput("number", "فرعي اندازه", values[2]).addClass("bulk-sub-quantity"),
            itemInput("text", "ملاحظات", values[3]).addClass("bulk-unit-remarks")
        ];
        $.each(fields, function(_, field) {
            $("<td>").append(field).appendTo(conversion);
        });
        initializeBulkSelect(fields[0][0]);
        $("<button>").attr({ type: "button", "aria-label": "فرعي واحد لیرې کړئ", title: "فرعي واحد لیرې کړئ" })
            .addClass("btn btn-icon btn-outline-danger bulk-item-icon-button")
            .append($("<i>").addClass("fas fa-trash").attr("aria-hidden", "true")).on("click", function() {
                destroyApplicationSelects(conversion[0]);
                conversion.remove();
            }).appendTo($("<td>").appendTo(conversion));
    }

    function numberRows() {
        rows.children().each(function(index) {
            $(this).children("td").first().text(index + 1);
        });
    }

    function addNewRow() {
        if (rows.children().length === maxRows) {
            showError("تر ۵۰۰ پورې اجناس په یو ځل ثبتولای شئ.");
            return;
        }

        var codes = new Set(options.existingItems.map(function(item) { return (item.code || "").trim().toUpperCase(); }));
        rows.find(".bulk-item-code").each(function() {
            codes.add($(this).val().trim().toUpperCase());
        });

        var code;
        do {
            code = "ITM" + String(nextItemNumber++).padStart(3, "0");
        } while (codes.has(code));
        addRow(["", "", code], true);
    }

    function addRow(values, renumber) {
        if (rows.children().length === maxRows) {
            showError("تر ۵۰۰ پورې اجناس په یو ځل ثبتولای شئ.");
            return;
        }

        var row = $("<tr>").appendTo(rows);
        $("<td>").appendTo(row);
        var fields = [
            itemInput("text", "نوم", values[0]).addClass("bulk-item-name"),
            itemInput("text", "دوهم نوم", values[1]).addClass("bulk-item-second-name"),
            itemInput("text", "جنس کوډ", values[2]).addClass("bulk-item-code"),
            itemInput("text", "سیریل نمبر", values[3]).addClass("bulk-item-serial"),
            itemInput("text", "تشریح", values[4]).addClass("bulk-item-description"),
            itemInput("number", "د کمښت خبرتیا", values[5] || "0").addClass("bulk-item-minimum"),
            lookupSelect(options.categories, "کټیګوري", values[6]).addClass("bulk-item-category"),
            lookupSelect(options.units, "عمومي واحد", values[7]).addClass("bulk-item-unit")
        ];
        $.each(fields, function(_, field) {
            $("<td>").append(field).appendTo(row);
        });
        initializeBulkSelect(fields[6][0]);
        initializeBulkSelect(fields[7][0]);

        var details = $("<details>").appendTo($("<td>").appendTo(row));
        $("<summary>").addClass("text-nowrap").text("فرعي واحدونه").appendTo(details);
        var conversionTable = $("<table>").addClass("table table-sm table-bordered align-middle mt-2 mb-0")
            .attr("aria-label", "فرعي واحدونه").appendTo(details);
        var conversionHeader = $("<tr>").appendTo($("<thead>").appendTo(conversionTable));
        $.each(["فرعي واحد", "عمومي اندازه", "فرعي اندازه", "ملاحظات", "کړنې"], function(_, label) {
            $("<th>").attr("scope", "col").text(label).appendTo(conversionHeader);
        });
        var conversions = $("<tbody>").appendTo(conversionTable);
        $("<button>").attr({ type: "button", "aria-label": "فرعي واحد زیات کړئ", title: "فرعي واحد زیات کړئ" })
            .addClass("btn btn-icon btn-outline-secondary bulk-item-icon-button mt-2")
            .append($("<i>").addClass("fas fa-plus").attr("aria-hidden", "true")).on("click", function() {
                addConversion(conversions, []);
            }).appendTo(details);
        for (var column = 8; column < values.length; column += 4) {
            var conversion = values.slice(column, column + 4);
            if (conversion.some(Boolean)) {
                addConversion(conversions, conversion);
                details.prop("open", true);
            }
        }

        var image = $("<input>").attr({ type: "file", accept: ".png,.jpg,.jpeg", "aria-label": "اختیاري عکس" })
            .addClass("form-control bulk-item-image").css("min-width", "12rem").appendTo($("<td>").appendTo(row));
        validator.addField(image[0], [{
            validator: function() {
                var file = image[0].files[0];
                return !file || (/\.(png|jpe?g)$/i.test(file.name) && file.size >= 8 && file.size <= 5 * 1024 * 1024);
            },
            errorMessage: "تر ۵ مېګابایټ پورې PNG، JPG یا JPEG عکس انتخاب کړئ."
        }]);

        $("<button>").attr({ type: "button", "aria-label": "قطار لیرې کړئ", title: "قطار لیرې کړئ" })
            .addClass("btn btn-icon btn-sm btn-outline-danger bulk-item-icon-button")
            .append($("<i>").addClass("fas fa-trash").attr("aria-hidden", "true")).on("click", function() {
                removeRow(row);
                numberRows();
            }).appendTo($("<td>").appendTo(row));

        validator.addField(fields[0][0], [{ rule: "required", errorMessage: "نوم اړین دی." }]);
        validator.addField(fields[2][0], [{ rule: "required", errorMessage: "کوډ اړین دی." }]);
        validator.addField(fields[5][0], [{
            validator: function(value) {
                return !fields[5].data("invalidImport") && !fields[5][0].validity.badInput &&
                    value !== "" && Number.isFinite(Number(value)) && Number(value) >= 0;
            },
            errorMessage: "د کمښت سمه اندازه ولیکئ."
        }]);
        validator.addField(fields[6][0], [{ rule: "required", errorMessage: "کټیګوري انتخاب کړئ." }]);
        validator.addField(fields[7][0], [{ rule: "required", errorMessage: "عمومي واحد انتخاب کړئ." }]);
        if (renumber) {
            numberRows();
        }
    }

    function removeRow(row) {
        row.find(".bulk-item-name, .bulk-item-code, .bulk-item-minimum, .bulk-item-category, .bulk-item-unit, .bulk-item-image").each(function() {
            validator.removeField(this);
        });
        destroyApplicationSelects(row[0]);
        row.remove();
    }

    modal.find(".modal-body").on("scroll", function() {
        rows.find("select").each(function() {
            if (this.tomselect.isOpen) {
                this.tomselect.positionDropdown();
            }
        });
    });

    modal.on("hide.bs.modal", function() {
        rows.find("select").each(function() { this.tomselect.close(); });
    });

    function resetRows() {
        rows.children().each(function() { removeRow($(this)); });
        fileInput.val("");
        showError("");
    }

    $("#openBulkItems").on("click", function() {
        var button = $(this).prop("disabled", true);
        $.when(
            $.ajax({ url: "/api/Inventory/GetBulkItemOptions", type: "GET" }),
            $.ajax({ url: "/api/Inventory/Next-Code", type: "GET", cache: false })
        ).done(function(data, nextCode) {
            var match = /^ITM([0-9]+)$/.exec(nextCode[0]);
            if (!match) {
                showToast("warning", "د جنس نوی کوډ ترلاسه نه شو.");
                return;
            }

            options = data[0];
            nextItemNumber = Number(match[1]);
            if (!rows.children().length) {
                addNewRow();
            }
            modal.modal("show");
        }).fail(function() {
            showToast("warning", "د اجناسو د ثبت معلومات ترلاسه نه شول.");
        }).always(function() {
            button.prop("disabled", false);
        });
    });

    $("#downloadItemTemplate").on("click", function() {
        var button = $(this).prop("disabled", true);
        $.ajax({
            url: "/api/Inventory/DownloadItemTemplate",
            type: "GET",
            xhrFields: { responseType: "blob" },
            success: function(file) {
                var url = URL.createObjectURL(file);
                var link = $("<a>").attr({ href: url, download: "items-template.xlsx" }).appendTo("body");
                link[0].click();
                link.remove();
                setTimeout(function() { URL.revokeObjectURL(url); }, 1000);
            },
            error: function() {
                showToast("warning", "د اېکسل نمونه ترلاسه نه شوه.");
            },
            complete: function() {
                button.prop("disabled", false);
            }
        });
    });

    $("#addBulkItemRow").on("click", addNewRow);
    $("#selectBulkItemsFile").on("click", function() { fileInput.trigger("click"); });
    $("#resetBulkItems").on("click", function() {
        resetRows();
        addNewRow();
    });

    fileInput.on("change", function() {
        var file = this.files[0];
        if (busy || !file) {
            return;
        }
        fileInput.val("");
        if (!/\.xlsx$/i.test(file.name) || file.size === 0 || file.size > 5 * 1024 * 1024) {
            showError("تر ۵ مېګابایټ پورې د اېکسل (XLSX) فایل انتخاب کړئ.");
            return;
        }

        var data = new FormData();
        data.append("file", file);
        showError("");
        setBusy(true);
        $.ajax({
            url: "/api/Inventory/ReadItemWorkbook",
            type: "POST",
            headers: authorizationHeaders(),
            data: data,
            contentType: false,
            processData: false,
            success: function(result) {
                resetRows();
                $.each(result, function(_, values) { addRow(values, false); });
                numberRows();
            },
            error: function(xhr) {
                showError(xhr.responseJSON ? "د اېکسل فایل لوستل نه شو." : xhr.responseText || "د اېکسل فایل لوستل نه شو.");
            },
            complete: function() {
                setBusy(false);
            }
        });
    });

    validator.onSuccess(function(event) {
        event.preventDefault();
        if (busy) {
            return;
        }

        var items = [];
        var uploads = new FormData();
        var uploadSize = 0;
        var message = "";
        var names = new Set(options.existingItems.map(function(item) { return (item.name || "").trim().toUpperCase(); }));
        var codes = new Set(options.existingItems.map(function(item) { return (item.code || "").trim().toUpperCase(); }));
        var serialNumbers = new Set(options.existingItems.map(function(item) { return (item.serialNo || "").trim().toUpperCase(); }));
        rows.children().each(function(index) {
            var row = $(this);
            var item = {
                name: row.find(".bulk-item-name").val().trim(),
                secondName: row.find(".bulk-item-second-name").val().trim(),
                code: row.find(".bulk-item-code").val().trim(),
                serialNo: row.find(".bulk-item-serial").val().trim(),
                description: row.find(".bulk-item-description").val().trim(),
                minQuantity: Number(row.find(".bulk-item-minimum").val()),
                categoryId: Number(row.find(".bulk-item-category").val()),
                mainUnitId: Number(row.find(".bulk-item-unit").val()),
                unitConversions: []
            };
            var name = item.name.toUpperCase();
            var code = item.code.toUpperCase();
            var serialNo = item.serialNo.toUpperCase();
            var rowLabel = (index + 1) + " قطار: ";
            if (!name || !code) {
                message = rowLabel + "د جنس نوم او کوډ اړین دي.";
                return false;
            }
            if (names.has(name) || codes.has(code) || (serialNo && serialNumbers.has(serialNo))) {
                message = rowLabel + (names.has(name) ? "د جنس نوم تکراري دی." :
                    codes.has(code) ? "د جنس کوډ تکراري دی." : "سیریل نمبر تکراري دی.");
                return false;
            }
            names.add(name);
            codes.add(code);
            serialNumbers.add(serialNo);

            var usedUnits = new Set([item.mainUnitId]);
            row.find(".bulk-item-conversion").each(function() {
                var conversion = $(this);
                var subUnitId = Number(conversion.find(".bulk-sub-unit").val());
                var mainQuantity = Number(conversion.find(".bulk-main-quantity").val());
                var subQuantity = Number(conversion.find(".bulk-sub-quantity").val());
                if (!subUnitId || usedUnits.has(subUnitId) || !Number.isFinite(mainQuantity) || mainQuantity <= 0 ||
                    !Number.isFinite(subQuantity) || subQuantity <= 0) {
                    message = rowLabel + "فرعي واحدونه او د هغوی اندازې اصلاح کړئ.";
                    return false;
                }
                usedUnits.add(subUnitId);
                item.unitConversions.push({
                    subUnitId: subUnitId,
                    mainUnitQuantity: mainQuantity,
                    subUnitQuantity: subQuantity,
                    remarks: conversion.find(".bulk-unit-remarks").val().trim()
                });
            });
            if (message) {
                return false;
            }
            var image = row.find(".bulk-item-image")[0].files[0];
            if (image) {
                uploadSize += image.size;
                uploads.append(String(index), image);
            }
            items.push(item);
        });

        if (message || !items.length) {
            showError(message || "لږ تر لږه یو جنس ولیکئ.");
            return;
        }
        if (uploadSize > 25 * 1024 * 1024) {
            showError("د ټولو عکسونو اندازه باید تر ۲۵ مېګابایټ پورې وي.");
            return;
        }

        var data = JSON.stringify(items);
        if (uploadSize > 0) {
            uploads.append("items", data);
        }
        showError("");
        setBusy(true);
        $.ajax({
            url: "/api/Inventory/CreateItems",
            type: "POST",
            headers: authorizationHeaders(),
            data: uploadSize > 0 ? uploads : data,
            contentType: uploadSize > 0 ? false : "application/json",
            processData: false,
            success: function() {
                resetRows();
                modal.modal("hide");
                getItemsList();
                showToast("success", "اجناس ثبت شول.");
            },
            error: function(xhr) {
                showError(xhr.responseJSON ? "اجناس ثبت نه شول." : xhr.responseText || "اجناس ثبت نه شول.");
            },
            complete: function() {
                setBusy(false);
            }
        });
    });
});
