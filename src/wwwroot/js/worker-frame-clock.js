// Babylon requests one frame at a time. A visible OffscreenCanvas can receive native
// ticks only once per second while its owning window still receives display ticks.
(function (root) {
    function create(scope) {
        const stallMs = 150, probeMs = 3000;
        let id = 0, callback, nativeId, watchdog, requestedAt, nextProbe = 0, useWindow = false;

        function requestWindow() {
            scope.postMessage({ type: 'requestWindowFrame', id });
        }
        function checkNative() {
            watchdog = undefined;
            if (!callback || useWindow) return;
            if (scope.performance.now() - requestedAt >= stallMs) requestWindow();
            else watchdog = scope.setTimeout(checkNative, stallMs);
        }
        function deliver(ticket, timestamp, fromWindow) {
            if (ticket !== id || !callback) return;
            if (fromWindow && nativeId !== undefined) scope.cancelAnimationFrame(nativeId);
            if (fromWindow && !useWindow) nextProbe = scope.performance.now() + probeMs;
            // The browser may coalesce the watchdog with the delayed native tick.
            // Race both clocks on the next draw in that case.
            const slowNative = !fromWindow && !useWindow && scope.performance.now() - requestedAt >= stallMs;
            useWindow = fromWindow || slowNative;
            if (slowNative) nextProbe = 0;
            const draw = callback;
            callback = nativeId = undefined;
            draw(timestamp);
        }
        return {
            requestAnimationFrame(draw) {
                const ticket = ++id;
                callback = draw;
                requestedAt = scope.performance.now();
                if (useWindow) requestWindow();
                if (!useWindow || requestedAt >= nextProbe) {
                    if (useWindow) nextProbe = requestedAt + probeMs;
                    nativeId = scope.requestAnimationFrame(t => deliver(ticket, t, false));
                }
                if (!useWindow && watchdog === undefined) watchdog = scope.setTimeout(checkNative, stallMs);
                return ticket;
            },
            cancelAnimationFrame(ticket) {
                if (ticket !== id) return;
                if (nativeId !== undefined) scope.cancelAnimationFrame(nativeId);
                if (watchdog !== undefined) scope.clearTimeout(watchdog);
                callback = nativeId = watchdog = undefined;
                useWindow = false;
            },
            windowFrame(ticket, timestamp) {
                deliver(ticket, timestamp - scope.performance.timeOrigin, true);
            }
        };
    }
    // Coalesce stalled-worker retries while a window is hidden or waiting for its display tick.
    function relay(scope, worker) {
        let queued = false, ticket;
        return id => {
            ticket = id;
            if (queued) return;
            queued = true;
            scope.requestAnimationFrame(t => {
                queued = false;
                worker.postMessage({ type: 'windowFrame', id: ticket, timestamp: scope.performance.timeOrigin + t });
            });
        };
    }
    root.UltimaWorkerFrames = { create, relay };
})(globalThis);
