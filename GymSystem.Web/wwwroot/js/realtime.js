(function () {
    'use strict';

    var body = document.body;
    var hubUrl = body ? body.dataset.realtimeHub : '';
    var refreshUrl = body ? body.dataset.dashboardRefreshUrl : '';

    if (!hubUrl || typeof window.signalR === 'undefined') {
        return;
    }

    var statusEl = document.querySelector('[data-realtime-status]');
    var statusTextEl = document.querySelector('[data-realtime-status-text]');

    function setStatus(state, label) {
        if (!statusEl) {
            return;
        }

        statusEl.classList.remove(
            'realtime-status--live',
            'realtime-status--connecting',
            'realtime-status--reconnecting',
            'realtime-status--offline'
        );
        statusEl.classList.add('realtime-status--' + state);

        if (statusTextEl) {
            statusTextEl.textContent = label;
        }
    }

    var refreshTimer = null;
    var refreshInFlight = false;
    var refreshQueued = false;
    var REFRESH_DEBOUNCE_MS = 300;

    function scheduleDashboardRefresh() {
        if (!document.getElementById('dashboardContent') || !refreshUrl) {
            return;
        }

        clearTimeout(refreshTimer);
        refreshTimer = setTimeout(refreshDashboard, REFRESH_DEBOUNCE_MS);
    }

    async function refreshDashboard() {
        var container = document.getElementById('dashboardContent');
        if (!container || !refreshUrl) {
            return;
        }

        if (refreshInFlight) {
            refreshQueued = true;
            return;
        }

        refreshInFlight = true;

        try {
            var response = await fetch(refreshUrl, {
                method: 'GET',
                headers: { 'X-Requested-With': 'XMLHttpRequest' },
                credentials: 'same-origin',
                cache: 'no-store'
            });

            // If the session expired or access changed, reload so the app can redirect properly.
            if (response.redirected || response.status === 401 || response.status === 403) {
                window.location.reload();
                return;
            }

            if (!response.ok) {
                throw new Error('Dashboard refresh failed with status ' + response.status);
            }

            var html = await response.text();
            var target = document.getElementById('dashboardContent');
            if (target) {
                target.innerHTML = html;
            }
        } catch (error) {
            console.warn('[Realtime] Dashboard refresh failed', error);
        } finally {
            refreshInFlight = false;
            if (refreshQueued) {
                refreshQueued = false;
                scheduleDashboardRefresh();
            }
        }
    }

    function showToast(message, iconClass, variantClass) {
        var container = document.getElementById('realtimeToastContainer');
        if (!container || typeof window.bootstrap === 'undefined' || !window.bootstrap.Toast) {
            return;
        }

        while (container.children.length >= 4) {
            container.firstElementChild.remove();
        }

        var toastEl = document.createElement('div');
        toastEl.className = 'toast realtime-toast align-items-center border-0';
        toastEl.setAttribute('role', 'alert');
        toastEl.setAttribute('aria-live', 'assertive');
        toastEl.setAttribute('aria-atomic', 'true');

        var toastBody = document.createElement('div');
        toastBody.className = 'toast-body d-flex align-items-center gap-2 realtime-toast-body ' + (variantClass || '');

        var icon = document.createElement('i');
        icon.className = 'bi ' + iconClass + ' realtime-toast-icon';
        icon.setAttribute('aria-hidden', 'true');

        var text = document.createElement('span');
        text.className = 'realtime-toast-text';
        // Use textContent (never innerHTML) because member names are user-controlled data.
        text.textContent = message;

        toastBody.appendChild(icon);
        toastBody.appendChild(text);
        toastEl.appendChild(toastBody);
        container.appendChild(toastEl);

        var toast = new window.bootstrap.Toast(toastEl, { autohide: true, delay: 5000 });
        toastEl.addEventListener('hidden.bs.toast', function () {
            toastEl.remove();
        });
        toast.show();
    }

    var connection = new window.signalR.HubConnectionBuilder()
        .withUrl(hubUrl)
        .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
        .configureLogging(window.signalR.LogLevel.Warning)
        .build();

    connection.on('DashboardUpdated', function () {
        scheduleDashboardRefresh();
    });

    connection.on('AttendanceChanged', function (payload) {
        payload = payload || {};

        var memberName = payload.memberName || payload.MemberName || 'Member';
        var isCheckOut = payload.isCheckOut === true || payload.IsCheckOut === true;
        var rawDuration = payload.durationMinutes !== undefined
            ? payload.durationMinutes
            : payload.DurationMinutes;

        if (isCheckOut) {
            var durationNumber = Number(rawDuration);
            var durationSuffix = Number.isFinite(durationNumber) && durationNumber >= 0
                ? ' \u2022 ' + Math.round(durationNumber) + ' min'
                : '';
            showToast(memberName + ' checked out' + durationSuffix, 'bi-box-arrow-right', 'realtime-toast--out');
        } else {
            showToast(memberName + ' checked in', 'bi-box-arrow-in-right', 'realtime-toast--in');
        }

        scheduleDashboardRefresh();
    });

    var startInFlight = false;
    var startRetryTimer = null;
    var hasConnectedOnce = false;

    async function startConnection() {
        if (startInFlight) {
            return;
        }

        var state = connection.state;
        if (state === window.signalR.HubConnectionState.Connected ||
            state === window.signalR.HubConnectionState.Connecting ||
            state === window.signalR.HubConnectionState.Reconnecting) {
            return;
        }

        startInFlight = true;
        setStatus('connecting', 'Connecting...');

        try {
            await connection.start();
            clearTimeout(startRetryTimer);
            startRetryTimer = null;
            setStatus('live', 'Live');

            if (hasConnectedOnce) {
                scheduleDashboardRefresh();
            }
            hasConnectedOnce = true;
        } catch (error) {
            console.warn('[Realtime] SignalR connection failed', error);
            setStatus('offline', 'Offline');
            startRetryTimer = setTimeout(startConnection, 5000);
        } finally {
            startInFlight = false;
        }
    }

    connection.onreconnecting(function () {
        setStatus('reconnecting', 'Reconnecting...');
    });

    connection.onreconnected(function () {
        clearTimeout(startRetryTimer);
        startRetryTimer = null;
        setStatus('live', 'Live');
        scheduleDashboardRefresh();
    });

    connection.onclose(function () {
        setStatus('offline', 'Offline');
        clearTimeout(startRetryTimer);
        startRetryTimer = setTimeout(startConnection, 5000);
    });

    document.addEventListener('visibilitychange', function () {
        if (document.visibilityState !== 'visible') {
            return;
        }

        if (connection.state === window.signalR.HubConnectionState.Connected) {
            scheduleDashboardRefresh();
        } else if (connection.state === window.signalR.HubConnectionState.Disconnected && !startInFlight) {
            startConnection();
        }
    });

    startConnection();
})();
