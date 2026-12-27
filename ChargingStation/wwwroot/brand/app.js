// Shahna: dark-mode button, language button, and a shared confirm dialog for delete/disable buttons.
(function () {
    var root = document.documentElement;

    function syncTheme() {
        var dark = root.getAttribute("data-bs-theme") === "dark";
        document.querySelectorAll("[data-theme-toggle]").forEach(function (b) {
            b.setAttribute("aria-pressed", dark ? "true" : "false");
            var i = b.querySelector(".bi");
            if (i) i.className = "bi " + (dark ? "bi-sun" : "bi-moon-stars");
        });
    }

    document.addEventListener("click", function (e) {
        var t = e.target.closest("[data-theme-toggle]");
        if (t) {
            var next = root.getAttribute("data-bs-theme") === "dark" ? "light" : "dark";
            root.setAttribute("data-bs-theme", next);
            try { localStorage.setItem("theme", next); } catch (err) { }
            syncTheme();
            return;
        }
        var l = e.target.closest("[data-lang]");
        if (l) {
            // Preference cookie only (not auth); the server reads it to render the language
            document.cookie = "lang=" + (l.getAttribute("data-lang") === "en" ? "en" : "ar") + "; path=/; max-age=31536000; samesite=lax";
            location.assign(location.href); // GET, not reload, so a page that came from a POST isn't resubmitted
        }
    });

    // Any form with data-confirm asks for confirmation in a Bootstrap modal before submitting
    document.addEventListener("submit", function (e) {
        var form = e.target;
        // data-match="id1,id2": two fields that must match (password and confirmation)
        var match = form.getAttribute("data-match");
        if (match) {
            var ids = match.split(",");
            var a = document.getElementById(ids[0]), b = document.getElementById(ids[1]);
            var err = form.querySelector("[data-match-error]");
            var bad = a && b && a.value !== b.value;
            if (err) err.hidden = !bad;
            if (bad) { e.preventDefault(); b.focus(); return; }
        }
        var msg = form.getAttribute("data-confirm");
        if (!msg || form.dataset.confirmed === "1") return;
        e.preventDefault();
        var modalEl = document.getElementById("confirmModal");
        if (!modalEl || !window.bootstrap) { if (window.confirm(msg)) { form.dataset.confirmed = "1"; form.submit(); } return; }
        modalEl.querySelector("[data-confirm-text]").textContent = msg;
        var ok = modalEl.querySelector("[data-confirm-ok]");
        var modal = bootstrap.Modal.getOrCreateInstance(modalEl);
        ok.onclick = function () { form.dataset.confirmed = "1"; modal.hide(); form.submit(); };
        modal.show();
    });

    // [data-elapsed="ISO date"]: elapsed-time counter for active sessions (h:m:s)
    function tick() {
        document.querySelectorAll("[data-elapsed]").forEach(function (el) {
            var start = new Date(el.getAttribute("data-elapsed")).getTime();
            if (isNaN(start)) return;
            var d = Math.max(0, Math.floor((Date.now() - start) / 1000));
            var p = function (n) { return String(n).padStart(2, "0"); };
            el.textContent = p(Math.floor(d / 3600)) + ":" + p(Math.floor(d % 3600 / 60)) + ":" + p(d % 60);
        });
    }
    if (document.querySelector("[data-elapsed]")) { tick(); setInterval(tick, 1000); }

    // data-min-from="id": a date that can't be before another date field (end date after start date)
    document.addEventListener("change", function (e) {
        if (!e.target.id) return;
        document.querySelectorAll('[data-min-from="' + e.target.id + '"]').forEach(function (el) {
            if (el.dataset.minDefault === undefined) el.dataset.minDefault = el.min;
            el.min = e.target.value || el.dataset.minDefault;
            if (el.value && el.min && el.value < el.min) el.value = "";
        });
    });

    syncTheme();
})();
