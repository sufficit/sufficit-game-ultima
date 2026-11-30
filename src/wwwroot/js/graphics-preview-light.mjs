const positions = new WeakMap();

/** Show the direction toward the light source in camera space, in hundredths of the dial radius. */
export function update(indicator, right, down, front) {
    const previous = positions.get(indicator);
    if (previous?.right === right && previous.down === down && previous.front === front) return;
    if (previous?.right !== right || previous?.down !== down) {
        indicator.style.setProperty('--light-x', `${right * .26}px`);
        indicator.style.setProperty('--light-y', `${down * .26}px`);
        indicator.style.setProperty('--light-ray-angle', `${Math.atan2(down, right)}rad`);
        indicator.style.setProperty('--light-ray-length', `${Math.hypot(right, down) * .26}px`);
    }
    if (previous?.front !== front) {
        indicator.dataset.lightSide = front ? 'front' : 'back';
        indicator.querySelector('[data-light-depth]').textContent = front ? 'À frente do modelo' : 'Atrás do modelo';
    }
    positions.set(indicator, { right, down, front });
    indicator.hidden = false;
}
