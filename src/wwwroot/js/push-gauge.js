(function (root) {
    'use strict';

    // Drawing and sound only: the engine (WorldDragSession.Gauge, WorldDragFeel) decides every place, share and event.
    const width = 176, height = 184, middle = 92, barTop = 160, blocks = 14;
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
        const effects = now[39] > 0;
        if (now[36] > before[36]) {
            const [x, y] = place(now[16] + now[18] * .3, now[17] + now[19] * .3);
            view.shock = now[37];
            pop(now[37] > .7 ? 'BAM!' : 'TOC!', colors.bad);
            sparks(x, y, 10 + Math.round(12 * now[37]), colors.warn, 110);
            if (effects) { thud(now[37]); root.navigator?.vibrate?.(Math.round(20 + 40 * now[37])); }
        } else if (now[27] > before[27]) pop('TRAVOU!', colors.bad);
        else if (now[38] > before[38]) {
            pop('ARRANCOU!', colors.good);
            view.squash = 1;
            if (effects) root.navigator?.vibrate?.(12);
        } else if (now[33] >= 1.5 && before[33] < 1.5) {
            const [x, y] = place(now[16], now[17]);
            pop('ALAVANCA!', colors.hand);
            sparks(x, y, 12, colors.hand, 70);
        }
    }

    function hud(ctx, gauge) {
        const lever = gauge[33], effort = Math.min(1, Math.max(0, gauge[32]));
        ctx.textBaseline = 'middle';
        ctx.textAlign = 'left';
        ctx.font = '800 15px system-ui, sans-serif';
        ctx.fillStyle = lever >= 1.5 ? colors.hand : lever >= 1.15 ? colors.good : '#a9bdae';
        ctx.fillText(`×${lever.toFixed(1).replace('.', ',')}`, 6, 11);
        ctx.font = '600 8px system-ui, sans-serif';
        ctx.fillText('ALAVANCA', 6, 23);
        ctx.textAlign = 'right';
        ctx.fillStyle = colors.text;
        ctx.font = '800 15px system-ui, sans-serif';
        ctx.fillText(`${gauge[35].toFixed(1).replace('.', ',')} m`, width - 6, 11);
        ctx.font = '600 8px system-ui, sans-serif';
        ctx.fillText('PERCURSO', width - 6, 23);

        // Strength in use: lit blocks, and a mark that falls slowly from the peak.
        const span = (width - 12) / blocks;
        for (let i = 0; i < blocks; i++) {
            const at = (i + .5) / blocks;
            ctx.fillStyle = at <= effort ? effortColor(at) : '#ffffff1c';
            ctx.fillRect(6 + i * span, barTop, span - 2, 9);
        }
        ctx.fillStyle = colors.text;
        ctx.fillRect(5 + view.peak * (width - 12), barTop - 2, 2, 13);
        ctx.textAlign = 'left';
        ctx.fillText('FORÇA', 6, barTop + 17);
        ctx.textAlign = 'right';
        ctx.fillText(`${Math.round(effort * 100)}%`, width - 6, barTop + 17);
    }

    function paint(delta) {
        const { ctx, shown: gauge, still } = view;
        const place = placer(gauge);
        view.clock += delta;
        view.peak = Math.max(Math.min(1, gauge[32]), view.peak - delta * .5);
        view.shock = Math.max(0, view.shock - delta * 2.8);
        view.squash = Math.max(0, view.squash - delta * 5);
        const jolt = still ? 0 : view.shock * view.shock * 7;
        ctx.setTransform(2, 0, 0, 2, 0, 0);
        ctx.clearRect(0, 0, width, height);
        ctx.lineCap = ctx.lineJoin = 'round';
        ctx.save();
        ctx.translate(jolt * Math.sin(view.clock * 71), jolt * Math.sin(view.clock * 97));
        const grow = still ? 1 : 1 + .1 * Math.sin(view.squash * Math.PI) + .08 * view.shock;
        ctx.translate(width / 2, middle);
        ctx.scale(grow, 2 - grow);
        ctx.translate(-width / 2, -middle);

        const effort = Math.min(1, Math.max(0, gauge[32])), pushX = gauge[18], pushY = -gauge[19];
        const run = still ? 0 : view.clock * (.7 + 1.6 * Math.min(1, gauge[34]));
        // Where it goes: a ghost ahead of the load.
        outline(ctx, gauge, 8, place);
        ctx.fillStyle = '#ffd16626';
        ctx.fill();
        ctx.setLineDash([5, 4]);
        ctx.lineDashOffset = -run * 9;
        ctx.lineWidth = 1.4;
        ctx.strokeStyle = colors.pivot;
        ctx.stroke();
        ctx.setLineDash([]);
        // The load glows with the strength it takes.
        outline(ctx, gauge, 0, place);
        ctx.shadowColor = effortColor(effort);
        ctx.shadowBlur = 6 + 16 * effort;
        ctx.fillStyle = view.shock > .5 ? '#c9684f' : '#5b7f5f';
        ctx.fill();
        ctx.shadowBlur = 0;
        ctx.lineWidth = 2;
        ctx.strokeStyle = effortColor(effort);
        ctx.stroke();

        for (const [x, y, share] of [[gauge[28], gauge[29], gauge[22]], [gauge[30], gauge[31], gauge[24]]]) {
            const [left, top] = place(x, y);
            flow(ctx, left, top, pushX * share * 34, pushY * share * 34, share < 0 ? colors.bad : colors.good, run % 1);
        }
        ctx.fillStyle = colors.text;
        dot(ctx, ...place(0, 0), 2.6);
        if (Number.isFinite(gauge[20])) {
            // The turning centre: a ring whose arc runs the way the load turns.
            const [x, y] = place(gauge[20], gauge[21]), start = run * 4 * gauge[25];
            ctx.strokeStyle = colors.pivot;
            ctx.lineWidth = 2;
            ctx.beginPath();
            ctx.arc(x, y, 8, start, start + 4.2);
            ctx.stroke();
            ctx.fillStyle = colors.pivot;
            dot(ctx, x, y, 2.2);
        }
        const [handX, handY] = place(gauge[16], gauge[17]), beat = still ? 0 : Math.sin(view.clock * (5 + 9 * effort));
        const back = gauge[26] ? 0 : 26;
        flow(ctx, handX - pushX * back, handY - pushY * back, pushX * 22, pushY * 22, colors.hand, run % 1);
        ctx.fillStyle = '#6fd0ff44';
        dot(ctx, handX, handY, 8 + 1.6 * beat);
        ctx.fillStyle = colors.hand;
        dot(ctx, handX, handY, 4);

        for (const spark of view.sparks) {
            spark.age += delta;
            spark.x += spark.dx * delta;
            spark.y += spark.dy * delta;
            spark.dy += 90 * delta;
            ctx.globalAlpha = Math.max(0, 1 - spark.age / spark.life);
            ctx.fillStyle = spark.color;
            dot(ctx, spark.x, spark.y, 1.8);
        }
        ctx.globalAlpha = 1;
        view.sparks = view.sparks.filter(spark => spark.age < spark.life);
        ctx.restore();

        hud(ctx, gauge);
        if (view.pop) {
            view.pop.age += delta;
            const { text, color, age } = view.pop;
            if (age >= .9) view.pop = null;
            else {
                const size = still ? 1 : .4 + .6 * backOut(Math.min(1, age / .18));
                ctx.save();
                ctx.translate(width / 2, 40 - (still ? 0 : age * 8));
                ctx.scale(size, size);
                ctx.globalAlpha = Math.min(1, (.9 - age) / .3);
                ctx.textAlign = 'center';
                ctx.font = '900 19px system-ui, sans-serif';
                ctx.lineWidth = 4;
                ctx.strokeStyle = '#0b1510';
                ctx.strokeText(text, 0, 0);
                ctx.fillStyle = color;
                ctx.fillText(text, 0, 0);
                ctx.restore();
            }
        }
    }

    function placer(gauge) {
        const scale = 50 / Math.max(.1, Math.hypot(gauge[30], gauge[31]));
        return (x, y) => [width / 2 + x * scale, middle - y * scale];
    }

    // The engine answers 20 times a second; the frames between glide towards its last answer.
    function frame(time) {
        if (!view?.target) return;
        const delta = Math.min(.05, Math.max(0, (time - (view.time ?? time)) / 1000)), near = 1 - Math.exp(-18 * delta);
        view.time = time;
        for (let i = 0; i < view.shown.length; i++) {
            const goal = view.target[i], from = view.shown[i];
            view.shown[i] = i === 25 || i === 26 || !Number.isFinite(goal) || !Number.isFinite(from) ? goal : from + (goal - from) * near;
        }
        paint(delta);
        view.queued = root.requestAnimationFrame(frame);
    }

    root.UltimaPushGauge = { draw(gauge) {
        const element = document.getElementById('push-gauge');
        if (!element) return;
        element.hidden = !gauge.length;
        if (!gauge.length) {
            if (view) { view.target = null; scrape(0); }
            return;
        }
        if (view?.element !== element) {
            if (view) { view.target = null; scrape(0); }
            const ctx = element.querySelector('canvas').getContext('2d');
            view = { element, ctx, caption: element.querySelector('figcaption'), target: null, audio: view?.audio };
        }
        if (!view.ctx) return;
        const before = view.target;
        view.target = gauge;
        view.still = calm();
        if (!before) {
            Object.assign(view, { shown: [...gauge], sparks: [], pop: null, shock: 0, squash: 0, peak: 0, clock: 0, time: undefined });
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
