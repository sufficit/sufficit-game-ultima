(function () {
    'use strict';

    const retryParameter = '_ultimaBoot';
    const retrying = new URL(window.location.href).searchParams.has(retryParameter);
    let failed = false;

    function freshPage() {
        const fresh = new URL(window.location.href);
        fresh.searchParams.set(retryParameter, String(Date.now()));
        return fresh.href;
    }

    function recover(error) {
        if (failed) return;
        failed = true;

        // An older Pages document can reference framework files removed by a deployment.
        // A new document URL bypasses its cached response and gets the current import map.
        if (!retrying) {
            window.location.replace(freshPage());
            return;
        }

        console.error('Ultima startup failed after reloading the document.', error);
        const message = document.getElementById('blazor-error-ui');
        const reload = message.querySelector('.reload');
        reload.href = freshPage();
        reload.addEventListener('click', () => { reload.href = freshPage(); });
        message.style.display = 'block';
    }

    function platformFailure(event) {
        // Blazor WebAssembly can reject its inner platform task without settling start().
        if (!event.reason?.message?.startsWith('Failed to start platform.')) return;
        event.preventDefault();
        recover(event.reason);
    }

    async function start() {
        window.addEventListener('unhandledrejection', platformFailure);
        try {
            await window.Blazor.start();
        } catch (error) {
            recover(error);
            return;
        } finally {
            window.removeEventListener('unhandledrejection', platformFailure);
        }

        if (retrying && !failed) {
            const clean = new URL(window.location.href);
            clean.searchParams.delete(retryParameter);
            window.history.replaceState(window.history.state, '', clean.href);
        }
    }

    void start();
})();
