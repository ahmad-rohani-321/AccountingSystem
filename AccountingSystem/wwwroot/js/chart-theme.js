function getApplicationChartTheme() {
    var html = document.documentElement;
    var styles = getComputedStyle(html);
    var tokens = ["--tblr-primary", "--app-chart-secondary", "--app-chart-tertiary", "--app-chart-quaternary", "--app-chart-quinary"];

    return {
        colors: tokens.map(function(token) {
            return styles.getPropertyValue(token).trim();
        }),
        theme: { mode: html.dataset.bsTheme === "dark" ? "dark" : "light" },
        grid: { borderColor: styles.getPropertyValue("--tblr-border-color").trim() }
    };
}

function renderApplicationChart(chart) {
    return chart.render().then(function() {
        document.addEventListener("applicationThemeChanged", function() {
            chart.updateOptions(getApplicationChartTheme(), false, false);
        });
    });
}
