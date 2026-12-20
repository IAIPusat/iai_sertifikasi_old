(function (window, document) {
    'use strict';

    window.startDoubleLoginWarning = function (sessionKey) {
        var storageKey = 'double-login-warning-' + sessionKey;
        var lastEventId = parseInt(window.sessionStorage.getItem(storageKey) || '0', 10) || 0;
        var inFlight = false;
        var banner = null;

        function showWarning(detection) {
            if (!banner) {
                banner = document.createElement('div');
                banner.setAttribute('role', 'alert');
                banner.setAttribute('aria-live', 'assertive');
                banner.style.cssText = 'position:fixed;top:12px;left:50%;transform:translateX(-50%);z-index:2147483647;width:min(760px,calc(100vw - 24px));padding:22px 28px;background:#c62828;color:#fff;border:5px solid #fff;box-shadow:0 0 0 5px #b71c1c,0 8px 28px rgba(0,0,0,.65);text-align:center;font-family:Arial,sans-serif;pointer-events:none';
                var title = document.createElement('div');
                title.textContent = '⚠ LOGIN GANDA TERDETEKSI';
                title.style.cssText = 'font-size:clamp(24px,4vw,42px);font-weight:900;line-height:1.15';
                var message = document.createElement('div');
                message.textContent = 'Sesi ujian ini terdeteksi aktif di perangkat lain. Pengawas telah diberi tahu.';
                message.style.cssText = 'font-size:clamp(16px,2.4vw,24px);font-weight:bold;margin-top:10px';
                banner.appendChild(title);
                banner.appendChild(message);
                document.body.appendChild(banner);
            }
            banner.setAttribute('data-detected-at', detection.detectedAt || '');
        }

        function clearWarning() {
            if (banner && banner.parentNode) {
                banner.parentNode.removeChild(banner);
            }
            banner = null;
        }

        function check() {
            if (inFlight) return;
            inFlight = true;
            var token = document.querySelector('input[name="__RequestVerificationToken"]');
            var body = token ? '__RequestVerificationToken=' + encodeURIComponent(token.value) : '';
            var request = new XMLHttpRequest();
            request.open('POST', '/Exam/GetDoubleLoginWarning', true);
            request.setRequestHeader('Content-Type', 'application/x-www-form-urlencoded; charset=UTF-8');
            request.timeout = 8000;
            request.onload = function () {
                try {
                    if (request.status < 200 || request.status >= 300) throw new Error('Request failed');
                    var envelope = JSON.parse(request.responseText);
                    var result = JSON.parse(envelope.message);
                    var onIntroPage = window.location.pathname.replace(/\/+$/, '').toLowerCase() === '/exam/intro';
                    if (result.transferPending && result.transferId && !onIntroPage) {
                        window.location.replace('/Exam/Intro');
                        return;
                    }
                    if (result.exitPreviousDevice && result.transferId && !onIntroPage) {
                        window.alert('Perpindahan device disetujui. SEB pada device lama akan ditutup.');
                        window.location.href = '/Exam/ExitTransferDevice?loginExamId=' + encodeURIComponent(result.transferId);
                        return;
                    }
                    if (result.detected && result.eventId) {
                        showWarning(result);
                        if (result.eventId > lastEventId) {
                            lastEventId = result.eventId;
                            window.sessionStorage.setItem(storageKey, String(lastEventId));
                        }
                    } else {
                        clearWarning();
                    }
                } catch (error) {
                    // Continue checking after transient connection failures.
                }
                inFlight = false;
            };
            request.onerror = request.ontimeout = function () { inFlight = false; };
            request.send(body);
        }

        window.setTimeout(function heartbeat() {
            check();
            window.setTimeout(heartbeat, 5000);
        }, 5000);
    };
}(window, document));
