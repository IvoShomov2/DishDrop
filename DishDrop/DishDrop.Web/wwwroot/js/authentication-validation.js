"use strict";
(function () {
    function initialize() {
        document.querySelectorAll(".auth-shell form").forEach(function (form) {
            const inputs = form.querySelectorAll("[data-trim]");
            inputs.forEach(function (input) {
                input.addEventListener("blur", function () { input.value = input.value.trim(); });
                if (window.jQuery && window.jQuery.validator) {
                    window.jQuery(input).rules("add", { normalizer: function (value) { return value.trim(); } });
                }
            });
            form.addEventListener("submit", function () {
                inputs.forEach(function (input) { input.value = input.value.trim(); });
            });
        });
    }
    if (window.jQuery) {
        window.jQuery(initialize);
    } else if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", initialize);
    } else {
        initialize();
    }
}());
