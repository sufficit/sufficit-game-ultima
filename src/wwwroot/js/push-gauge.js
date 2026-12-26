(function (root) {
    'use strict';

    // Drawing only: the engine (WorldDragSession.Gauge) decides every place, share and direction.
    const width = 176, height = 144;
    let shape;

    function outline(ctx, gauge, from, place) {
        ctx.beginPath();
        for (let i = 0; i < 8; i += 2) ctx.lineTo(...place(gauge[from + i], gauge[from + i + 1]));
        ctx.closePath();
    }

    function arrow(ctx, x, y, dx, dy) {
        const length = Math.hypot(dx, dy);
        if (length < 3) return;
        const ux = dx / length, uy = dy / length, tipX = x + dx, tipY = y + dy;
        ctx.beginPath();
        ctx.moveTo(x, y); ctx.lineTo(tipX, tipY);
        ctx.moveTo(tipX - 5 * ux - 3.5 * uy, tipY - 5 * uy + 3.5 * ux);
        ctx.lineTo(tipX, tipY);
        ctx.lineTo(tipX - 5 * ux + 3.5 * uy, tipY - 5 * uy - 3.5 * ux);
        ctx.stroke();
    }

    function dot(ctx, [x, y], size, fill) {
        ctx.beginPath();
        ctx.arc(x, y, size, 0, Math.PI * 2);
        if (fill) ctx.fill(); else ctx.stroke();
    }

    root.UltimaPushGauge = { draw(gauge) {
        const element = document.getElementById('push-gauge');
        if (!element) return;
        element.hidden = !gauge.length;
        if (!gauge.length) return;
        if (shape?.element !== element) {
            shape = { element, ctx: element.querySelector('canvas').getContext('2d'), caption: element.querySelector('figcaption') };
        }
        const { ctx } = shape;
        if (!ctx) return;
        const scale = 46 / Math.max(.1, Math.hypot(gauge[30], gauge[31]));
        const place = (x, y) => [width / 2 + x * scale, height / 2 - y * scale];
        const pushX = gauge[18], pushY = -gauge[19];
        ctx.setTransform(2, 0, 0, 2, 0, 0);
        ctx.clearRect(0, 0, width, height);
        ctx.lineWidth = 1.4;

        outline(ctx, gauge, 0, place);
        ctx.fillStyle = '#6f8f6a55';
        ctx.fill();
        ctx.strokeStyle = '#a9c4a4';
        ctx.stroke();
        outline(ctx, gauge, 8, place);
        ctx.setLineDash([4, 3]);
        ctx.strokeStyle = '#f2cd83';
        ctx.stroke();
        ctx.setLineDash([]);

        // Each arrow is as long as that point of the load advances; the hands' arrow is the push itself.
        ctx.font = '600 10px system-ui, sans-serif';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        for (const [x, y, share] of [[gauge[28], gauge[29], gauge[22]], [0, 0, gauge[23]], [gauge[30], gauge[31], gauge[24]]]) {
            const [left, top] = place(x, y);
            ctx.strokeStyle = share < 0 ? '#ff9f7d' : '#8fe0a8';
            arrow(ctx, left, top, pushX * share * 26, pushY * share * 26);
            if (!x && !y) continue;
            const label = `${Math.round(share * 100)}%`.replace('-', '\u2212');
            const out = Math.hypot(x, y) * scale;
            ctx.fillStyle = ctx.strokeStyle;
            ctx.fillText(label, left + x * scale / out * 20, top - y * scale / out * 12);
        }
        ctx.fillStyle = '#edf9ef';
        dot(ctx, place(0, 0), 3, true);
        if (Number.isFinite(gauge[20])) {
            ctx.strokeStyle = '#f2cd83';
            dot(ctx, place(gauge[20], gauge[21]), 5, false);
        }
        const [handX, handY] = place(gauge[16], gauge[17]);
        ctx.lineWidth = 2.4;
        ctx.strokeStyle = ctx.fillStyle = '#7cc7ff';
        arrow(ctx, handX - (gauge[26] ? 0 : pushX * 24), handY - (gauge[26] ? 0 : pushY * 24), pushX * 24, pushY * 24);
        dot(ctx, [handX, handY], 3.4, true);

        const text = gauge[27] ? 'Pesado demais neste ponto: tente uma ponta'
            : !gauge[25] ? (gauge[26] ? 'Vem reto' : 'Vai reto')
                : gauge[25] > 0 ? 'Gira para a direita' : 'Gira para a esquerda';
        if (shape.caption.textContent !== text) shape.caption.textContent = text;
    } };
})(window);
