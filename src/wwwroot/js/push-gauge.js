(function (root) {
    'use strict';

    // Drawing and sound only: the engine (WorldDragSession.Gauge, WorldDragFeel) decides every place, share and event.
    // A see-through wheel around the player: the readings live on the ring and the middle stays open.
    const size = 360, middle = size / 2, ring = 128, blocks = 48, turn = Math.PI * 2, closing = .28;
    const colors = { good: '#7df0a2', warn: '#ffd166', bad: '#ff6b5e', hand: '#6fd0ff', pivot: '#ffd166', text: '#f3fbf4' };
    let view;

    const calm = () => !!root.matchMedia?.('(prefers-reduced-motion: reduce)').matches;
    const effortColor = share => share < .55 ? colors.good : share < .82 ? colors.warn : colors.bad;
    const backOut = k => 1 + 2.70158 * (k - 1) ** 3 + 1.70158 * (k - 1) ** 2;

    function dot(ctx, x, y, size, fill = true) {
        ctx.beginPath();
        ctx.arc(x, y, size, 0, Math.PI * 2);
        if (fill) ctx.fill(); else ctx.stroke();
    }

    function outline(ctx, gauge, from, place) {
        ctx.beginPath();
        for (let i = 0; i < 8; i += 2) ctx.lineTo(...place(gauge[from + i], gauge[from + i + 1]));
        ctx.closePath();
    }

    // Chevrons that run along the way a point of the load advances; longer and faster where it advances more.
    function flow(ctx, x, y, dx, dy, color, clock) {
        const length = Math.hypot(dx, dy);
        if (length < 4) return;
        const ux = dx / length, uy = dy / length, count = Math.max(1, Math.round(length / 8));
        ctx.strokeStyle = color;
        ctx.lineWidth = 2.2;
        for (let i = 0; i < count; i++) {
            const along = (i / count + clock) % 1, tipX = x + ux * (along * length + 4), tipY = y + uy * (along * length + 4);
            ctx.globalAlpha = Math.sin(Math.PI * Math.min(1, along + .15)) * .9 + .1;
            ctx.beginPath();
            ctx.moveTo(tipX - 4 * ux - 4 * uy, tipY - 4 * uy + 4 * ux);
            ctx.lineTo(tipX, tipY);
            ctx.lineTo(tipX - 4 * ux + 4 * uy, tipY - 4 * uy - 4 * ux);
            ctx.stroke();
        }
        ctx.globalAlpha = 1;
    }

    function pop(text, color) { view.pop = { text, color, age: 0 }; }

    function sparks(x, y, count, color, speed) {
        for (let i = 0; i < count; i++) {
            const angle = Math.random() * Math.PI * 2, fast = speed * (.4 + Math.random() * .6);
            view.sparks.push({ x, y, dx: Math.cos(angle) * fast, dy: Math.sin(angle) * fast, age: 0, life: .3 + Math.random() * .35, color });
        }
        if (view.sparks.length > 60) view.sparks.splice(0, view.sparks.length - 60);
    }

    // Sound is optional: a browser that refuses it leaves the gauge silent.
    function audio() {
        if (view.audio !== undefined) return view.audio;
        if (!root.AudioContext || !root.navigator?.userActivation?.hasBeenActive) return null;
        try {
            const context = new root.AudioContext(), noise = context.createBuffer(1, context.sampleRate, context.sampleRate);
            const data = noise.getChannelData(0);
            for (let i = 0, last = 0; i < data.length; i++) data[i] = last += (Math.random() * 2 - 1 - last) * .35;
            const source = context.createBufferSource(), filter = context.createBiquadFilter(), scrape = context.createGain();
            source.buffer = noise; source.loop = true;
            filter.type = 'bandpass'; filter.frequency.value = 260; filter.Q.value = .7;
            scrape.gain.value = 0;
            source.connect(filter).connect(scrape).connect(context.destination);
            source.start();
            view.audio = { context, noise, filter, scrape };
        } catch { view.audio = null; }
        return view.audio;
    }

    function scrape(speed) {
        const sound = speed > 0 ? audio() : view.audio;
        if (!sound) return;
        if (speed > 0 && sound.context.state === 'suspended') sound.context.resume().catch(() => {});
        const now = sound.context.currentTime;
        sound.scrape.gain.setTargetAtTime(Math.min(.16, speed * .28), now, .06);
        sound.filter.frequency.setTargetAtTime(200 + 260 * Math.min(1, speed), now, .1);
    }

    function thud(strength) {
        const sound = audio();
        if (!sound) return;
        const { context, noise } = sound, now = context.currentTime;
        const tone = context.createOscillator(), body = context.createGain(), crack = context.createBufferSource(), edge = context.createGain();
        tone.frequency.setValueAtTime(120, now);
        tone.frequency.exponentialRampToValueAtTime(42, now + .16);
        body.gain.setValueAtTime(.34 * strength, now);
        body.gain.exponentialRampToValueAtTime(.001, now + .24);
        crack.buffer = noise;
        edge.gain.setValueAtTime(.22 * strength, now);
        edge.gain.exponentialRampToValueAtTime(.001, now + .08);
        tone.connect(body).connect(context.destination);
        crack.connect(edge).connect(context.destination);
        tone.start(now); tone.stop(now + .25);
        crack.start(now, Math.random() * .8, .1);
    }

    // Compares two readings of the engine and fires each effect once.
    function react(before, now, place) {
        const effects = now[39] > 0, slide = grip(now) - grip(before);
        // A load that turns past the vertical swaps its ends on the screen; that jump is not a step.
        if (Math.abs(slide) > .01 && Math.abs(slide) < .3) view.side = Math.sign(slide);
        if (now[36] > before[36]) {
            const [x, y] = place(now[16] + now[18] * .3, now[17] + now[19] * .3);
            view.shock = now[37];
            view.waves.push({ age: 0, color: colors.bad });
            pop(now[37] > .7 ? 'BAM!' : 'TOC!', colors.bad);
            sparks(x, y, 10 + Math.round(12 * now[37]), colors.warn, 110);
            if (effects) { thud(now[37]); root.navigator?.vibrate?.(Math.round(20 + 40 * now[37])); }
        } else if (now[27] > before[27]) pop('TRAVOU!', colors.bad);
        else if (now[38] > before[38]) {
            pop('ARRANCOU!', colors.good);
            view.squash = 1;
            view.waves.push({ age: 0, color: colors.good });
            if (effects) root.navigator?.vibrate?.(12);
        } else if (now[33] >= 1.5 && before[33] < 1.5) {
            const [x, y] = place(now[16], now[17]);
            pop('ALAVANCA!', colors.hand);
            view.waves.push({ age: 0, color: colors.hand });
            sparks(x, y, 12, colors.hand, 70);
        }
    }

    function arc(ctx, radius, from, to, color, thick, alpha) {
        ctx.globalAlpha = alpha;
        ctx.strokeStyle = color;
        ctx.lineWidth = thick;
        ctx.beginPath();
        ctx.arc(middle, middle, radius, from, to);
        ctx.stroke();
    }

    // Text over the bare scene: a dark edge keeps it readable on grass and on sky.
    function label(ctx, text, x, y, font, color, alpha) {
        ctx.globalAlpha = alpha;
        ctx.font = `800 ${font}px system-ui, sans-serif`;
        ctx.lineWidth = 3;
        ctx.strokeStyle = '#07100bcc';
        ctx.strokeText(text, x, y);
        ctx.fillStyle = color;
        ctx.fillText(text, x, y);
    }

    // What the player can do now, each on its side of the wheel; the one in use lights up and swells.
    function commands(ctx, gauge) {
        const keys = !root.matchMedia?.('(pointer: coarse)').matches, pulling = gauge[26] > 0;
        const moving = Math.min(1, gauge[34] * 4), stuck = gauge[27] > 0;
        for (const [name, key, x, y, glow] of [
            ['EMPURRA', 'W', 0, -1, pulling ? 0 : moving], ['PUXA', 'S', 0, 1, pulling ? moving : 0],
            ['APOIO', 'A', -1, 0, Math.max(0, -view.side)], ['APOIO', 'D', 1, 0, Math.max(0, view.side)],
            ['SOLTA', 'R', .72, .72, 0]]) {
            const color = glow > .1 ? stuck ? colors.bad : colors.hand : colors.text;
            const out = 157 + (view.still ? 0 : 4 * glow), left = middle + x * out, top = middle + y * out;
            label(ctx, name, left, top + (keys ? 8 : 0), 9, color, .5 + .45 * glow);
            if (keys) label(ctx, key, left, top - 5, 14 + 3 * glow, color, .55 + .45 * glow);
        }
    }

    function wheel(ctx, gauge, effort, run) {
        const color = effortColor(effort), beat = view.still ? 0 : Math.sin(view.clock * (4 + 10 * effort));
        arc(ctx, ring, 0, turn, '#07100b', 13, .2);
        // Strength in use climbs both sides of the ring, from the bottom to the top.
        for (let i = 0; i < blocks; i++) {
            const at = (Math.floor(i / 2) + .5) / (blocks / 2), side = i % 2 ? 1 : -1, lit = at <= effort;
            const angle = Math.PI / 2 + side * at * Math.PI, half = Math.PI / blocks * .62;
            const mark = Math.abs(at - view.peak) < 1 / blocks && view.peak > .04;
            arc(ctx, ring + (lit ? beat * 1.2 : 0), angle - half, angle + half,
                mark ? colors.text : lit ? effortColor(at) : colors.text, lit ? 7 : 4, mark ? .8 : lit ? .62 : .13);
        }
        // Two thin crowns turn against each other.
        for (let i = 0; i < 3; i++) arc(ctx, ring + 12, run * .5 + i * turn / 3, run * .5 + i * turn / 3 + 1.1, colors.text, 1.2, .3);
        for (let i = 0; i < 24; i++) arc(ctx, ring - 13, -run * .35 + i * turn / 24, -run * .35 + i * turn / 24 + .05, color, 4, .32);
        // Comets run the way the load turns.
        if (gauge[25]) for (let i = 0; i < 2; i++) {
            const head = gauge[25] * run * 2.2 + i * Math.PI;
            for (let tail = 0; tail < 9; tail++) {
                const from = head - gauge[25] * tail * .075;
                arc(ctx, ring - 23, from - .034, from + .034, colors.pivot, 4 - tail * .3, .6 * (1 - tail / 9));
            }
        }
        // The arrow on the ring points where the load is going.
        const way = Math.atan2(-gauge[19], gauge[18]);
        ctx.save();
        ctx.translate(middle, middle);
        ctx.rotate(way);
        ctx.fillStyle = colors.hand;
        for (let i = 0; i < 3; i++) {
            const along = view.still ? i / 3 : (i / 3 + run * .8) % 1, x = ring - 52 + along * 34;
            ctx.globalAlpha = .7 * Math.sin(Math.PI * along + .25 * (1 - along));
            ctx.beginPath();
            ctx.moveTo(x + 9, 0);
            ctx.lineTo(x - 3, -11);
            ctx.lineTo(x + 1, 0);
            ctx.lineTo(x - 3, 11);
            ctx.fill();
        }
        ctx.restore();
    }

    // The load from above, as thin lines only: the player and the real load show through.
    function plan(ctx, gauge, effort, run) {
        const place = placer(gauge), pushX = gauge[18], pushY = -gauge[19];
        ctx.globalAlpha = .4;
        outline(ctx, gauge, 8, place);
        ctx.setLineDash([5, 5]);
        ctx.lineDashOffset = -run * 9;
        ctx.lineWidth = 1.3;
        ctx.strokeStyle = colors.pivot;
        ctx.stroke();
        ctx.setLineDash([]);
        outline(ctx, gauge, 0, place);
        ctx.globalAlpha = .06 + .3 * view.shock;
        ctx.fillStyle = view.shock > 0 ? colors.bad : effortColor(effort);
        ctx.fill();
        ctx.globalAlpha = .5;
        ctx.lineWidth = 1.6;
        ctx.strokeStyle = effortColor(effort);
        ctx.stroke();
        for (const [x, y, share] of [[gauge[28], gauge[29], gauge[22]], [gauge[30], gauge[31], gauge[24]]]) {
            const [left, top] = place(x, y);
            flow(ctx, left, top, pushX * share * 30, pushY * share * 30, share < 0 ? colors.bad : colors.good, run % 1);
        }
        if (Number.isFinite(gauge[20])) {
            const [x, y] = place(gauge[20], gauge[21]), start = run * 4 * gauge[25];
            ctx.globalAlpha = .6;
            ctx.strokeStyle = colors.pivot;
            ctx.lineWidth = 2;
            ctx.beginPath();
            ctx.arc(x, y, 7, start, start + 4.2);
            ctx.stroke();
        }
        const [handX, handY] = place(gauge[16], gauge[17]), ripple = view.still ? .4 : view.clock * 1.4 % 1;
        ctx.strokeStyle = ctx.fillStyle = colors.hand;
        ctx.lineWidth = 1.5;
        ctx.globalAlpha = .6 * (1 - ripple);
        dot(ctx, handX, handY, 4 + 12 * ripple, false);
        ctx.globalAlpha = .75;
        dot(ctx, handX, handY, 3.4);
    }

    function paint(delta) {
        const { ctx, shown: gauge, still } = view;
        view.clock += delta;
        view.age += delta;
        view.peak = Math.max(Math.min(1, gauge[32]), view.peak - delta * .5);
        view.shock = Math.max(0, view.shock - delta * 2.8);
        view.squash = Math.max(0, view.squash - delta * 5);
        view.side *= Math.exp(-5 * delta);
        const effort = Math.min(1, Math.max(0, gauge[32])), jolt = still ? 0 : view.shock * view.shock * 9;
        const run = still ? 0 : view.run += delta * (.5 + 1.8 * Math.min(1, gauge[34]) + .6 * effort);
        // It snaps in around the player and flies outwards when the load is let go.
        const open = Math.min(1, view.age / .3), left = view.leaving === null ? 1 : Math.max(0, 1 - view.leaving / closing);
        const grow = still ? 1 : (1.45 - .45 * backOut(open)) * (1 + .18 * (1 - left)) * (1 + .05 * Math.sin(view.squash * Math.PI) + .04 * view.shock);
        view.element.style.opacity = open * left;
        ctx.setTransform(2, 0, 0, 2, 0, 0);
        ctx.globalAlpha = 1;
        ctx.clearRect(0, 0, size, size);
        ctx.lineCap = 'butt';
        ctx.lineJoin = 'round';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        ctx.save();
        ctx.translate(middle + jolt * Math.sin(view.clock * 71), middle + jolt * Math.sin(view.clock * 97));
        ctx.scale(grow, grow);
        ctx.translate(-middle, -middle);
        wheel(ctx, gauge, effort, run);
        plan(ctx, gauge, effort, run);
        commands(ctx, gauge);
        const lever = gauge[33], leverColor = lever >= 1.5 ? colors.hand : lever >= 1.15 ? colors.good : colors.text;
        label(ctx, `×${lever.toFixed(1).replace('.', ',')}`, 62, 58, 17, leverColor, .8);
        label(ctx, 'ALAVANCA', 62, 73, 8, leverColor, .65);
        label(ctx, `${gauge[35].toFixed(1).replace('.', ',')} m`, size - 62, 58, 17, colors.text, .8);
        label(ctx, 'PERCURSO', size - 62, 73, 8, colors.text, .65);
        label(ctx, `${Math.round(effort * 100)}%`, 66, size - 64, 17, effortColor(effort), .8);
        label(ctx, 'FORÇA', 66, size - 49, 8, effortColor(effort), .65);

        for (const wave of view.waves) {
            wave.age += delta;
            const along = Math.min(1, wave.age / .55);
            if (!still) arc(ctx, 24 + 130 * (1 - (1 - along) ** 3), 0, turn, wave.color, 1 + 7 * (1 - along), .55 * (1 - along));
        }
        view.waves = view.waves.filter(wave => wave.age < .55);
        for (const spark of view.sparks) {
            spark.age += delta;
            spark.x += spark.dx * delta;
            spark.y += spark.dy * delta;
            spark.dy += 90 * delta;
            ctx.globalAlpha = Math.max(0, 1 - spark.age / spark.life) * .85;
            ctx.fillStyle = spark.color;
            dot(ctx, spark.x, spark.y, 2);
        }
        view.sparks = view.sparks.filter(spark => spark.age < spark.life);
        ctx.restore();

        if (!view.pop) return;
        view.pop.age += delta;
        const { text, color, age } = view.pop;
        if (age >= .9) { view.pop = null; return; }
        const swell = still ? 1 : 1.9 - .9 * backOut(Math.min(1, age / .18));
        ctx.save();
        ctx.translate(middle, 92 - (still ? 0 : age * 12));
        ctx.rotate(still ? 0 : -.06);
        ctx.scale(swell, swell);
        label(ctx, text, 0, 0, 27, color, .85 * Math.min(1, (.9 - age) / .3));
        ctx.restore();
        ctx.globalAlpha = 1;
    }

    function placer(gauge) {
        const scale = 46 / Math.max(.1, Math.hypot(gauge[30], gauge[31]));
        return (x, y) => [middle + x * scale, middle + 34 - y * scale];
    }

    // Where the hands are along the load, -1 to 1, counted towards the right of the screen.
    function grip(gauge) {
        const x = gauge[30], y = gauge[31];
        return (gauge[16] * x + gauge[17] * y) / Math.max(.01, x * x + y * y) * (x < 0 ? -1 : 1);
    }

    // The engine answers 20 times a second; the frames between glide towards its last answer.
    function frame(time) {
        if (!view?.target && view?.leaving == null) return;
        const delta = Math.min(.05, Math.max(0, (time - (view.time ?? time)) / 1000)), near = 1 - Math.exp(-18 * delta);
        view.time = time;
        if (view.leaving !== null && (view.leaving += delta) >= closing) {
            view.leaving = null;
            view.element.hidden = true;
            return;
        }
        for (let i = 0; view.target && i < view.shown.length; i++) {
            const goal = view.target[i], from = view.shown[i];
            view.shown[i] = i === 25 || i === 26 || !Number.isFinite(goal) || !Number.isFinite(from) ? goal : from + (goal - from) * near;
        }
        paint(delta);
        view.queued = root.requestAnimationFrame(frame);
    }

    root.UltimaPushGauge = { draw(gauge) {
        const element = document.getElementById('push-gauge');
        if (!element) return;
        if (!gauge.length) {
            if (view?.target && view.element === element) view.leaving = 0;
            else if (view?.leaving == null) element.hidden = true;
            if (view) { view.target = null; scrape(0); }
            return;
        }
        if (view?.element !== element) {
            if (view) { view.target = null; scrape(0); root.cancelAnimationFrame?.(view.queued); }
            const ctx = element.querySelector('canvas').getContext('2d');
            view = { element, ctx, caption: element.querySelector('figcaption'), target: null, audio: view?.audio };
        }
        if (!view.ctx) return;
        element.hidden = false;
        const before = view.target;
        view.target = gauge;
        view.still = calm();
        if (!before) {
            Object.assign(view, { shown: [...gauge], sparks: [], waves: [], pop: null, leaving: null, shock: 0, squash: 0, side: 0, peak: 0, clock: 0, run: 0, age: 0, time: undefined });
            // A frame still queued from the previous load would run the loop twice.
            root.cancelAnimationFrame?.(view.queued);
            view.queued = root.requestAnimationFrame(frame);
        } else react(before, gauge, placer(gauge));
        scrape(gauge[39] ? gauge[34] : 0);

        const text = gauge[27] ? 'Pesado demais aqui: tente uma ponta'
            : !gauge[25] ? (gauge[26] ? 'Vem reto' : 'Vai reto')
                : gauge[25] > 0 ? 'Gira para a direita ↻' : 'Gira para a esquerda ↺';
        if (view.caption.textContent !== text) view.caption.textContent = text;
    } };
})(window);
