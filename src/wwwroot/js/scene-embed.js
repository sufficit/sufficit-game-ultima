// Lets a page that embeds the game in a frame hand it the scene's cast. The embedding page owns the data
// and its credentials; the game only draws what it is given and sends nothing back but "ready".
(function () {
    'use strict';
    // The iframe can receive a roster before Blazor has initialized the scene and avatar models.
    let deliver;
    let pending;
    window.createCastInbox = function (draw) {
        let ready = false;
        const inbox = {
            set(cast) {
                if (ready) draw(cast);
                else pending = cast;
            },
            activate() {
                ready = true;
                if (pending !== undefined) draw(pending);
                pending = undefined;
            }
        };
        deliver = inbox.set;
        return inbox;
    };
    if (window.parent === window) return;
    window.addEventListener('message', event => {
        if (event.source !== window.parent || event.data?.type !== 'ultima.cast') return;
        if (deliver) deliver(event.data.cast);
        else pending = event.data.cast;
    });
    window.parent.postMessage({ type: 'ultima.ready' }, '*');
})();
