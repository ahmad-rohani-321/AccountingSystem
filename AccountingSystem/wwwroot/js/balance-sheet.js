$(document).ready(function() {
    var sections = { assets: "شتمنۍ", liabilities: "پورونه", equity: "د مالکانو حقوق", liabilitiesAndEquity: "پورونه او د مالکانو حقوق" };
    var number = new Intl.NumberFormat(undefined, { maximumFractionDigits: 3 });
    var request, report, reportFilters;
    new TomSelect("#balancePeriod", { create: false, controlInput: null, allowEmptyOption: false });
    var currencySelect = new TomSelect("#balanceCurrency", { create: false, controlInput: null, allowEmptyOption: false });
    var chart = new ApexCharts(document.querySelector("#balanceChart"), {
        chart: { type: "bar", height: 340, fontFamily: "inherit", toolbar: { show: false } },
        colors: ["#4299e1", "#2fb344"],
        dataLabels: { enabled: false },
        theme: { mode: document.documentElement.dataset.bsTheme || "light" },
        series: [],
        xaxis: { categories: [] },
        yaxis: { labels: { formatter: function(value) { return number.format(value); } } }
    });
    var chartReady;

    flatpickr("#balanceFrom, #balanceTo", { locale: "fa-AF", dateFormat: "Y-m-d", defaultDate: new Date(), disableMobile: true });
    $("#balanceFilters").on("submit", function(event) { event.preventDefault(); });
    $("#balanceFilters select, #balanceFrom, #balanceTo").on("change", loadReport);
    $("#balancePrint").on("click", function() {
        var closed = $("#balanceDetails details:not([open])").attr("open", "");
        window.print();
        closed.removeAttr("open");
    });
    $("#balanceExcel").on("click", exportExcel);
    loadReport();

    function gregorian(value) {
        var date = moment(value, "jYYYY-jMM-jDD", true);
        return date.isValid() ? date.locale("en").format("YYYY-MM-DD") : "";
    }

    function localDate(value) {
        return moment(value.slice(0, 10), "YYYY-MM-DD").locale("en").format("jYYYY-jMM-jDD");
    }

    function loadReport() {
        if (request) request.abort();
        report = null;
        $("#balanceResults").addClass("d-none");
        $("#balancePrint, #balanceExcel").prop("disabled", true);
        var period = $("#balancePeriod").val();
        var range = period === "custom";
        var dated = range || period === "date";
        $("#balanceFromField").toggleClass("d-none", !range);
        $("#balanceToField").toggleClass("d-none", !dated);
        var data = { period: period };
        if ($("#balanceCurrency").val()) data.currencyId = $("#balanceCurrency").val();
        if (range) data.startDate = gregorian($("#balanceFrom").val());
        if (dated) data.endDate = gregorian($("#balanceTo").val());
        if ((dated && !data.endDate) || (range && (!data.startDate || data.startDate > data.endDate))) {
            $("#balanceStatus").text("د راپور لپاره سمه نېټه وټاکئ.");
            return;
        }
        $("#balanceStatus").text("راپور چمتو کېږي…");
        var url = $("#balanceFilters").data("url") || "/api/Reports/GetBalanceSheet";
        request = $.ajax({
            url: url,
            type: "GET",
            data: data,
            success: function(result) {
                report = result;
                reportFilters = data;
                renderReport(result);
                $("#balanceStatus").empty();
                $("#balancePrint, #balanceExcel").prop("disabled", false);
            },
            error: function(response, status) {
                if (status === "abort") return;
                $("#balanceStatus").text(response.status === 400 && !response.responseJSON
                    ? response.responseText : "بیلانس شیټ ترلاسه نه سو.");
            }
        });
    }

    function groupRows(rows, section) {
        var groups = new Map();
        rows.filter(function(row) { return row.section === section; }).forEach(function(row) {
            if (!groups.has(row.group)) groups.set(row.group, []);
            groups.get(row.group).push(row);
        });
        return groups;
    }

    function sum(rows) {
        return rows.reduce(function(total, row) { return total + row.amount; }, 0);
    }

    function renderReport(result) {
        var close = result.closing;
        var open = result.opening;
        currencySelect.clear(true);
        currencySelect.clearOptions();
        currencySelect.addOptions(result.currencies.map(function(item) {
            return { value: String(item.id), text: item.currencyName };
        }));
        currencySelect.setValue(String(result.currency.id), true);
        $("#balanceSnapshotDates").text((open ? "پیل " + localDate(open.date) + " · " : "") +
            "پای " + localDate(close.date) + " · " + result.currency.currencyName);

        var warnings = $("#balanceWarnings").empty();
        close.warnings.forEach(function(value) { $("<li>").text("پای: " + value).appendTo(warnings); });
        if (open) open.warnings.forEach(function(value) { $("<li>").text("پیل: " + value).appendTo(warnings); });
        warnings.toggleClass("d-none", !warnings.children().length);

        var equation = $("#balanceEquation").removeClass("alert-danger alert-success alert-warning").empty();
        [close, open].filter(Boolean).forEach(function(snapshot) {
            $("<div>").text(localDate(snapshot.date) + " | " + number.format(snapshot.assets) + " = " +
                number.format(snapshot.liabilities) + " + " + number.format(snapshot.equity) +
                " | توپیر " + number.format(snapshot.difference)).appendTo(equation);
        });
        equation.addClass(close.difference !== 0 || (open && open.difference !== 0) ? "alert-danger" :
            warnings.children().length ? "alert-warning" : "alert-success");
        var summary = $("#balanceSummary").empty();
        var details = $("#balanceDetails").empty();
        Object.entries(sections).forEach(function(pair) {
            var key = pair[0], title = pair[1];
            var card = $("<div>").addClass("card card-body h-100");
            $("<div>").addClass("subheader").text(title).appendTo(card);
            $("<div>").addClass("h2 mb-0").text(number.format(close[key])).appendTo(card);
            if (open) $("<small>").addClass("text-secondary")
                    .text("پیل " + number.format(open[key]) + " · بدلون " + number.format(close[key] - open[key])).appendTo(card);
            $("<div>").addClass("col-6 col-xl-3").append(card).appendTo(summary);
            if (key !== "liabilitiesAndEquity") renderSection(details, key, title, close, open);
        });
        $("#balanceResults").removeClass("d-none");
        var chartLabels = [], closing = [], opening = [];
        Object.keys(sections).slice(0, 3).forEach(function(section) {
            var endGroups = groupRows(close.rows, section);
            var startGroups = groupRows(open ? open.rows : [], section);
            var labels = new Set([...endGroups.keys(), ...startGroups.keys()]);
            labels.forEach(function(group) {
                chartLabels.push(sections[section] + " · " + group);
                closing.push(sum(endGroups.get(group) || []));
                opening.push(sum(startGroups.get(group) || []));
            });
        });
        var series = [{ name: "پای", data: closing }];
        if (open) {
            series.unshift({ name: "پیل", data: opening });
        }
        chartReady = chartReady || chart.render();
        chartReady.then(function() {
            if (report !== result) return;
            chart.updateOptions({
                chart: { height: Math.max(290, chartLabels.length * 34 + 65) },
                plotOptions: { bar: { horizontal: true } },
                theme: { mode: document.documentElement.dataset.bsTheme || "light" },
                xaxis: { categories: chartLabels },
                series: series
            });
        });
    }

    function renderSection(parent, key, title, close, open) {
        var card = $("<div>").addClass("card");
        $("<div>").addClass("card-header").append($("<h3>").addClass("card-title").text(title)).appendTo(card);
        var body = $("<div>").addClass("card-body").appendTo(card);
        var closingGroups = groupRows(close.rows, key);
        var openingGroups = groupRows(open ? open.rows : [], key);
        var groups = new Set([...closingGroups.keys(), ...openingGroups.keys()]);
        if (!groups.size) $("<div>").addClass("text-secondary").text("معلومات نشته").appendTo(body);
        groups.forEach(function(group) {
            var closing = closingGroups.get(group) || [];
            var opening = openingGroups.get(group) || [];
            var detail = $("<details>").addClass("border-bottom py-2").appendTo(body);
            $("<summary>").addClass("fw-semibold").text(group + " · " + number.format(sum(closing))).appendTo(detail);
            var table = $("<table>").addClass("table table-sm table-vcenter mt-2 mb-0");
            $("<div>").addClass("table-responsive").append(table).appendTo(detail);
            var head = $("<tr>").append($("<th>").text("حساب"));
            if (open) head.append($("<th>").text("پیل"));
            head.append($("<th>").text("پای"));
            if (open) head.append($("<th>").text("بدلون"));
            $("<thead>").append(head).appendTo(table);
            var rows = $("<tbody>").appendTo(table);
            var accounts = new Map();
            [opening, closing].forEach(function(entries, index) {
                entries.forEach(function(row) {
                    var id = JSON.stringify([row.code, row.name]);
                    var account = accounts.get(id) || { name: [row.code, row.name].filter(Boolean).join(" · "), amounts: [0, 0] };
                    account.amounts[index] += row.amount;
                    accounts.set(id, account);
                });
            });
            accounts.forEach(function(account) { appendRow(account.name, account.amounts[0], account.amounts[1]); });
            appendRow("فرعي مجموعه", sum(opening), sum(closing)).addClass("fw-bold");

            function appendRow(name, start, end) {
                var tr = $("<tr>").append($("<td>").text(name)).appendTo(rows);
                if (open) tr.append($("<td>").text(number.format(start)));
                tr.append($("<td>").text(number.format(end)));
                if (open) tr.append($("<td>").text(number.format(end - start)));
                return tr;
            }
        });
        $("<div>").addClass("fw-bold pt-3").text("مجموعه · " + number.format(close[key])).appendTo(body);
        $("<div>").addClass("col-12 col-xl-4").append(card).appendTo(parent);
    }

    function exportExcel() {
        if (!report) return;
        var filters = $.extend({}, reportFilters, { currencyId: report.currency.id, excel: true });
        var url = $("#balanceFilters").data("url") || "/api/Reports/GetBalanceSheet";
        var link = $("<a>").attr("href", url + "?" + $.param(filters)).appendTo(document.body);
        link[0].click();
        link.remove();
    }
});
