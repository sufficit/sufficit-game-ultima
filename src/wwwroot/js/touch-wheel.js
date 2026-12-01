// Radial action wheel for touch: hold the trigger, drag toward an action and release to run it.
// Releasing in the middle cancels. A short tap keeps the wheel open so an action can be tapped instead.
// Each action sends the same key as the keyboard; the engine decides what the key does.
const DEAD_ZONE = 30, TAP_MS = 320, KEY_MS = 70;

// Slice a drag of (dx, dy) pixels points at, or -1 inside the dead zone.
// Slice 0 is at the top and the rest follow clockwise.
export function sliceAt(dx, dy, count, deadZone = DEAD_ZONE) {
    if (!(count > 0) || Math.hypot(dx, dy) < deadZone) return -1;
    const turn = Math.atan2(dx, -dy) / (2 * Math.PI);
    return ((Math.round(turn * count) % count) + count) % count;
}

// Centre of the wheel: where the finger went down, pulled in so the whole wheel stays on screen.
export function wheelCentre(x, y, reach, width, height) {
    const clamp = (value, size) => size < 2 * reach ? size / 2 : Math.min(size - reach, Math.max(reach, value));
    return [clamp(x, width), clamp(y, height)];
}

export function attachTouchWheel({ trigger, menu, deliver }) {
    if (!trigger || !menu) return;
    const slices = Array.from(menu.querySelectorAll('[data-wheel-key]'));
    const radius = () => parseFloat(getComputedStyle(menu).getPropertyValue('--wheel-radius')) || 104;
    let origin = [0, 0], selected = -1, pointer = null, openedAt = 0, latched = false;

    slices.forEach((slice, index) => {
        const angle = index / slices.length * 2 * Math.PI;
        slice.style.setProperty('--wheel-x', Math.sin(angle).toFixed(4));
        slice.style.setProperty('--wheel-y', (-Math.cos(angle)).toFixed(4));
    });

    function select(index) {
        if (index === selected) return;
        selected = index;
        slices.forEach((slice, i) => slice.classList.toggle('is-selected', i === index));
        if (index >= 0) navigator.vibrate?.(8);
    }

    function open(x, y) {
        // The drag is read from where the finger went down, so the wheel can be drawn away from a screen
        // edge without an action being picked before the finger moves.
        origin = [x, y];
        const centre = wheelCentre(x, y, radius() + 44, window.innerWidth, window.innerHeight);
        menu.style.left = centre[0] + 'px';
        menu.style.top = centre[1] + 'px';
        menu.hidden = false;
        trigger.setAttribute('aria-expanded', 'true');
        openedAt = performance.now();
        select(-1);
    }

    function close() {
        menu.hidden = true;
        menu.classList.remove('is-latched');
        trigger.setAttribute('aria-expanded', 'false');
        latched = false;
        pointer = null;
        select(-1);
    }

    function run(index) {
        const key = slices[index]?.dataset.wheelKey;
        close();
        if (!key) return;
        deliver('inputMode', ['touch']);
        deliver('key', [key, true]);
        setTimeout(() => deliver('key', [key, false]), KEY_MS);
    }

    trigger.addEventListener('pointerdown', event => {
        event.preventDefault();
        if (latched) { close(); return; }
        pointer = event.pointerId;
        try { trigger.setPointerCapture(pointer); } catch { /* synthetic pointers cannot be captured */ }
        const box = trigger.getBoundingClientRect();
        // A press without coordinates (keyboard, tests) opens over the trigger.
        const [x, y] = event.clientX || event.clientY ? [event.clientX, event.clientY] : [box.left + box.width / 2, box.top + box.height / 2];
        open(x, y);
    });
    trigger.addEventListener('pointermove', event => {
        if (event.pointerId !== pointer || latched) return;
        select(sliceAt(event.clientX - origin[0], event.clientY - origin[1], slices.length));
    });
    trigger.addEventListener('pointerup', event => {
        if (event.pointerId !== pointer) return;
        if (selected >= 0) { run(selected); return; }
        // A short tap leaves the wheel open for a second tap; a hold released in the middle cancels.
        if (performance.now() - openedAt > TAP_MS) { close(); return; }
        latched = true;
        pointer = null;
        menu.classList.add('is-latched');
    });
    trigger.addEventListener('pointercancel', close);
    slices.forEach((slice, index) => slice.addEventListener('click', event => {
        event.preventDefault();
        if (latched) run(index);
    }));
    document.addEventListener('pointerdown', event => {
        if (latched && !menu.contains(event.target) && event.target !== trigger) close();
    });
    document.addEventListener('keydown', event => { if (event.key === 'Escape' && !menu.hidden) close(); });
}
