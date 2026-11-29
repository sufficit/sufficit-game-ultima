// Polls the first connected gamepad on the main thread and forwards it through
// the engine bridge. Axes are sent only when they change. Buttons use the
// standard mapping: A (0) interacts, B (1) or Start (9) closes a dialog,
// X (2) jumps as the Space key does, R3 (11) cycles the camera and the
// directional pad (12-15) walks.
export function attachGamepad({ deliver, close, editable, inactive }) {
    const padValues = [0, 0, 0, 0, 0, 0];
    let actionWasDown = false, cancelWasDown = false, viewWasDown = false, jumpWasDown = false;
    let padIndex = null;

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
                deliver('padDisconnected', []);
            }
            padIndex = nextIndex;
            if (jumpWasDown) { deliver('key', ['Space', false]); }
            actionWasDown = cancelWasDown = viewWasDown = jumpWasDown = false;
        }
        if (!pad) { return; }
        const buttons = pad.buttons;
        const action = !!buttons[0]?.pressed;
        const cancel = !!(buttons[1]?.pressed || buttons[9]?.pressed);
        const view = !!buttons[11]?.pressed;
        const jump = !!buttons[2]?.pressed;
        const playing = !inactive() && !editable(document.activeElement);
        if (!inactive()) {
            if (playing) {
                const axes = pad.axes;
                samplePad(axes[0] || 0, axes[1] || 0, axes[2] || 0, axes[3] || 0,
                    Number(!!buttons[15]?.pressed) - Number(!!buttons[14]?.pressed),
                    Number(!!buttons[12]?.pressed) - Number(!!buttons[13]?.pressed));
                if (view && !viewWasDown) { deliver('cycleCameraView', [false]); }
                if (action && !actionWasDown) {
                    deliver('inputMode', ['gamepad']);
                    deliver('action', []);
                }
                if (jump !== jumpWasDown) {
                    if (jump) { deliver('inputMode', ['gamepad']); }
                    deliver('key', ['Space', jump]);
                }
            }
            if (cancel && !cancelWasDown) {
                deliver('inputMode', ['gamepad']);
                close();
            }
        }
        viewWasDown = view;
        // The bridge clears every key when play stops, so a held jump is re-sent on return.
        jumpWasDown = jump && playing;
        actionWasDown = action;
        cancelWasDown = cancel;
    }
    window.requestAnimationFrame(pollPad);

    return {
        // Forget the last axes so the next poll re-sends them after the bridge clears input.
        reset() { padValues.fill(0); }
    };
}
