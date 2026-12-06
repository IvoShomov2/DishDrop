document.addEventListener("DOMContentLoaded", function () {
    var summary = document.querySelector(".validation-summary-errors");
    if (!summary) {
        return;
    }

    summary.querySelectorAll("li").forEach(function (item) {
        document.querySelectorAll(".field-validation-error[data-valmsg-for]").forEach(function (error) {
            var field = document.getElementById(error.getAttribute("data-valmsg-for").replace(/\./g, "_"));
            if (field && item.textContent.trim() === error.textContent.trim()) {
                var link = document.createElement("a");
                link.href = "#" + field.id;
                link.textContent = item.textContent;
                link.addEventListener("click", function () { field.focus(); });
                item.replaceChildren(link);
            }
        });
    });
    summary.focus();
});
