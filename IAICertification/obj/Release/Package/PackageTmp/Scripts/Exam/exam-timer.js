(function (window, document) {
    "use strict";

    window.startExamCountdown = function (options) {
        var deadlineMono = null;
        var inFlight = false;
        var expired = false;
        var retryDelay = 60000;
        var syncTimer = null;
        var tickTimer = null;

        function format(seconds) {
            seconds = Math.max(0, Math.ceil(seconds));
            var h = Math.floor(seconds / 3600);
            var m = Math.floor((seconds % 3600) / 60);
            var s = seconds % 60;
            return (h < 10 ? "0" : "") + h + ":" + (m < 10 ? "0" : "") + m + ":" + (s < 10 ? "0" : "") + s;
        }

        function render() {
            if (deadlineMono === null) return;
            var remaining = Math.max(0, (deadlineMono - window.performance.now()) / 1000);
            var text = format(remaining);
            if (options.exam && remaining <= 300) text += "<br />Waktu anda yang tersisa adalah " + format(remaining);
            if (options.exam) document.querySelector(options.selector).innerHTML = text;
            else window.jQuery(options.selector).text("Ujian anda akan dimulai dalam: " + text);

            if (options.exam && remaining <= 0 && !expired) {
                expired = true;
                options.onExpired();
            }
        }

        function scheduleSync(delay) {
            window.clearTimeout(syncTimer);
            syncTimer = window.setTimeout(sync, delay);
        }

        function sync() {
            if (inFlight) return;
            inFlight = true;
            var started = window.performance.now();
            var form = new FormData();
            form.append("detailId", options.detailId);
            var token = document.querySelector('input[name="__RequestVerificationToken"]');
            if (token) form.append("__RequestVerificationToken", token.value);
            var request = new XMLHttpRequest();
            request.open("POST", options.url, true);
            request.timeout = 10000;
            request.onload = function () {
                if (request.status < 200 || request.status >= 300) return;
                try {
                    var envelope = JSON.parse(request.responseText);
                    var snapshot = JSON.parse(envelope.message);
                    var roundTrip = window.performance.now() - started;
                    var remainingMs = Math.max(0, (snapshot.exam_end_time - snapshot.server_time) - roundTrip / 2);
                    deadlineMono = window.performance.now() + remainingMs;
                    retryDelay = 60000;
                    if (remainingMs > 0) expired = false;
                    render();
                } catch (ignore) { }
            };
            request.onloadend = function () {
                inFlight = false;
                var delay = retryDelay + Math.floor(Math.random() * 10001);
                if (retryDelay < 60000) retryDelay = Math.min(60000, retryDelay * 2);
                scheduleSync(delay);
            };
            request.onerror = request.ontimeout = function () {
                retryDelay = Math.min(60000, Math.max(15000, retryDelay));
            };
            request.send(form);
        }

        tickTimer = window.setInterval(render, 1000);
        window.addEventListener("online", sync);
        window.addEventListener("pageshow", sync);
        sync();

        return function () {
            window.clearInterval(tickTimer);
            window.clearTimeout(syncTimer);
            window.removeEventListener("online", sync);
            window.removeEventListener("pageshow", sync);
        };
    };
}(window, document));
