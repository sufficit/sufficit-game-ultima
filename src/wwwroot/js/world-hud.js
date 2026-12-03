(function (root) {
    'use strict';

    // Drawing only: the engine (WorldHud) decides the radar range, bearings, compass points and colour bands.
    const units = 144, center = units / 2, radius = 66;
    const points = ['N', 'NE', 'L', 'SE', 'S', 'SO', 'O', 'NO'];
    const windColours = ['#a4eee7', '#f2e48d', '#ffae77'];
    const radians = 180 / Math.PI;
    let state;

    function create(element) {
        const canvas = element.querySelector('canvas');
        const ctx = canvas.getContext('2d');
        const tile = document.createElement('canvas');
        tile.width = tile.height = 25;
        const readings = Object.fromEntries(Array.from(element.querySelectorAll('[data-hud]'), node => [node.dataset.hud, node]));
        return { element, ctx, tile, readings, grid: null, clock: null, zone: null };
    }

    // The radar entry is [grid x, grid z, RGBA tile] from WorldHud.RadarTile.
    function drawTerrain(state, radar) {
        state.grid = radar.slice(0, 2);
        const bitmap = new ImageData(new Uint8ClampedArray(radar[2]), 25, 25);
        state.tile.getContext('2d').putImageData(bitmap, 0, 0);
    }

    // Arrows from WorldHud.WindArrows: [x, z, unit east, unit north, length, band]. Screen Y points south.
    function drawWind(ctx, arrows, px, py) {
        ctx.lineCap = 'round';
        ctx.lineWidth = 1.15;
        for (let i = 0; i < arrows.length; i += 6) {
            const x = px(arrows[i]), y = py(arrows[i + 1]);
            const east = arrows[i + 2], up = -arrows[i + 3], length = arrows[i + 4];
            const headX = x + east * length / 2, headY = y + up * length / 2;
            ctx.strokeStyle = windColours[arrows[i + 5]];
            ctx.beginPath();
            ctx.moveTo(x - east * length / 2, y - up * length / 2);
            ctx.lineTo(headX, headY);
            ctx.moveTo(headX - east * 3 - up * 2, headY - up * 3 + east * 2);
            ctx.lineTo(headX, headY);
            ctx.lineTo(headX - east * 3 + up * 2, headY - up * 3 - east * 2);
            ctx.stroke();
        }
    }

    function drawRadar(state, sample, solarBearing, solarElevation) {
        const { ctx } = state;
        const { x, z, yaw, room } = sample;
        const range = sample.readings[0];
        const scale = radius / range;
        const px = value => center + (value - x) * scale;
        const py = value => center - (value - z) * scale;
        ctx.setTransform(2, 0, 0, 2, 0, 0);
        ctx.clearRect(0, 0, units, units);
        ctx.save();
        ctx.beginPath();
        ctx.arc(center, center, radius, 0, Math.PI * 2);
        ctx.clip();
        ctx.fillStyle = '#14251e';
        ctx.fillRect(0, 0, units, units);

        if (room) {
            ctx.fillStyle = '#30413c';
            ctx.strokeStyle = '#8b9d88';
            const bounds = [px(room.minX), py(room.maxZ), (room.maxX - room.minX) * scale, (room.maxZ - room.minZ) * scale];
            ctx.fillRect(...bounds);
            ctx.strokeRect(...bounds);
        } else if (state.grid) {
            ctx.drawImage(state.tile, px(state.grid[0] - 50), py(state.grid[1] + 50), 100 * scale, 100 * scale);
        }

        ctx.strokeStyle = '#b7e1c144';
        ctx.lineWidth = .65;
        ctx.beginPath();
        ctx.arc(center, center, radius / 2, 0, Math.PI * 2);
        ctx.moveTo(center - radius, center); ctx.lineTo(center + radius, center);
        ctx.moveTo(center, center - radius); ctx.lineTo(center, center + radius);
        ctx.stroke();

        if (sample.windRadar) drawWind(ctx, sample.windRadar, px, py);
        state.readings['wind-key'].hidden = !sample.windRadar;

        for (const [mx, mz, kind] of sample.markers) {
            if (Math.hypot(mx - x, mz - z) > range) continue;
            ctx.fillStyle = kind ? '#a9dbff' : '#f2cd83';
            ctx.strokeStyle = '#13221a';
            ctx.lineWidth = 1.2;
            ctx.beginPath();
            ctx.arc(px(mx), py(mz), 3.2, 0, Math.PI * 2);
            ctx.fill();
            ctx.stroke();
        }

        if (solarElevation >= 0) {
            ctx.fillStyle = '#ffcf74';
            ctx.beginPath();
            ctx.arc(center + Math.sin(solarBearing / radians) * (radius - 4),
                center - Math.cos(solarBearing / radians) * (radius - 4), 2.6, 0, Math.PI * 2);
            ctx.fill();
        }

        ctx.translate(center, center);
        ctx.rotate(yaw);
        ctx.beginPath();
        ctx.moveTo(0, -8); ctx.lineTo(5.5, 6); ctx.lineTo(0, 3); ctx.lineTo(-5.5, 6); ctx.closePath();
        ctx.fillStyle = '#edf9ef';
        ctx.strokeStyle = '#15211c';
        ctx.lineWidth = 1.6;
        ctx.fill();
        ctx.stroke();
        ctx.restore();
        state.readings.range.textContent = `↔ ${Math.round(range * 2)} m`;
    }

    function updateClock(state, epoch) {
        const saved = root.game?.browser?.read('ultima.fuso') ?? 'auto';
        if (!state.clock || saved !== state.zone) {
            const options = { hour: '2-digit', minute: '2-digit', hourCycle: 'h23' };
            try { state.clock = new Intl.DateTimeFormat('pt-BR', { ...options, timeZone: saved === 'auto' ? undefined : saved }); }
            catch (error) {
                if (!(error instanceof RangeError)) throw error;
                state.clock = new Intl.DateTimeFormat('pt-BR', options);
            }
            state.zone = saved;
        }
        const time = state.readings.time;
        time.dateTime = new Date(epoch).toISOString();
        time.textContent = state.clock.format(epoch);
    }

    root.UltimaWorldHud = { draw(sample) {
        const element = document.getElementById('world-hud');
        if (!element) return;
        if (state?.element !== element) state = create(element);
        if (!state.ctx) return;
        if (sample.radar) drawTerrain(state, sample.radar);
        // [range, sun bearing, sun elevation, sun point, wind bearing, wind speed, wind point, wind arrow].
        const [, direction, elevation, sunPoint, windBearing, windSpeed, windPoint, windArrow] = sample.readings;
        const hasSun = sunPoint >= 0, hasWind = Number.isFinite(windBearing);
        drawRadar(state, sample, direction, elevation);
        updateClock(state, sample.epoch);
        const { readings } = state;
        readings['wind-arrow'].hidden = !windArrow;
        if (hasWind) {
            readings['wind-arrow'].style.setProperty('--wind-bearing', `${windBearing}deg`);
            readings.wind.textContent = windPoint < 0 ? 'Calmo' : `${windSpeed.toFixed(1).replace('.', ',')} m/s ${points[windPoint]}`;
            readings.wind.title = 'Direção para onde o vento sopra';
        } else {
            readings.wind.textContent = 'Abrigo';
            readings.wind.removeAttribute('title');
        }
        readings.light.textContent = sample.room ? 'Interna' : `${Math.round(sample.light * 100)}%`;
        readings['solar-row'].hidden = !hasSun;
        if (hasSun) readings.sun.textContent = `${points[sunPoint]} ${elevation > 0 ? '+' : ''}${elevation}°`;
        element.hidden = false;
    }};
})(window);
