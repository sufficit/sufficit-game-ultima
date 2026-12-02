// Lets a page that embeds the game in a frame hand it the scene's cast. The embedding page owns the data
// and its credentials; the game only draws what it is given and sends nothing back but "ready".
(function () {
    'use strict';
    if (window.parent === window) return;
    window.addEventListener('message', event => {
        if (event.source !== window.parent || event.data?.type !== 'ultima.cast') return;
        window.game?.setCast?.(event.data.cast);
    });
    window.parent.postMessage({ type: 'ultima.ready' }, '*');
})();
