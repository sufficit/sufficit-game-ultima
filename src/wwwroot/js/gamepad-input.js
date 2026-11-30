// Polls the first connected gamepad on the main thread and forwards it through the
// engine bridge. The engine maps the standard buttons to game actions
// (PlayerGamepadButtons in C#); this module only reads the Gamepad API.
// Axes and the button mask are sent only when they change.
const CLOSE_BUTTONS = (1 << 1) | (1 << 9);

export function attachGamepad({ deliver, editable, inactive }) {
    const padValues = [0, 0, 0, 0, 0, 0];
    let padIndex = null, buttonMask = 0;

    function samplePad(x, y, lookX, lookY, dpadX, dpadY) {
        if (x === padValues[0] && y === padValues[1] && lookX === padValues[2] &&
            lookY === padValues[3] && dpadX === padValues[4] && dpadY === padValues[5]) { return; }
        padValues[0] = x;
        padValues[1] = y;
        padValues[2] = lookX;
        padValues[3] = lookY;
        padValues[4] = dpadX;
        padValues[5] = dpadY;
        deliver('pad', padValues);
    }

    function sendButtons(mask) {
        if (mask === buttonMask) { return; }
        buttonMask = mask;
        deliver('padButtons', [mask]);
    }

    function pollPad() {
        window.requestAnimationFrame(pollPad);
        let pad;
        try {
            const pads = navigator.getGamepads?.();
            if (pads) {
                for (const candidate of pads) {
                    if (candidate?.connected) { pad = candidate; break; }
                }
            }
        } catch { /* Gamepad API unavailable */ }
        const nextIndex = pad?.index ?? null;
        if (nextIndex !== padIndex) {
            if (padIndex !== null) {
                samplePad(0, 0, 0, 0, 0, 0);
                sendButtons(0);
                deliver('padDisconnected', []);
            }
            padIndex = nextIndex;
        }
        if (!pad) { return; }
        const buttons = pad.buttons;
        let mask = 0;
        for (let i = 0; i < Math.min(buttons.length, 16); i++) {
            if (buttons[i]?.pressed) { mask |= 1 << i; }
        }
        if (inactive()) { sendButtons(0); return; }
        if (editable(document.activeElement)) { sendButtons(mask & CLOSE_BUTTONS); return; }
        samplePad(pad.axes[0] || 0, pad.axes[1] || 0, pad.axes[2] || 0, pad.axes[3] || 0,
            Number(!!buttons[15]?.pressed) - Number(!!buttons[14]?.pressed),
            Number(!!buttons[12]?.pressed) - Number(!!buttons[13]?.pressed));
        sendButtons(mask);
    }
    window.requestAnimationFrame(pollPad);

    return {
        // Forget the last axes and buttons so the next poll re-sends them after the bridge clears input.
        reset() { padValues.fill(0); buttonMask = 0; }
    };
}
