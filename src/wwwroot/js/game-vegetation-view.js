(function (root) {
    'use strict';

    // Use a padded camera frustum for scheduling. Babylon still decides what to draw.
    function create(B) {
        const planes = B.Frustum.GetPlanes(B.Matrix.Identity());
        let eye, transform, updateFlag, revision = 0;
        return {
            update(camera) {
                eye = camera.globalPosition;
                const next = camera.getTransformationMatrix();
                if (next === transform && next.updateFlag === updateFlag) return;
                transform = next;
                updateFlag = next.updateFlag;
                B.Frustum.GetPlanesToRef(transform, planes);
                revision++;
            },
            get revision() { return revision; },
            includes(x, y, z, radius) {
                if (!eye) return true;
                const padded = radius + 3;
                for (const { normal, d } of planes) {
                    if (normal.x * x + normal.y * y + normal.z * z + d < -padded) return false;
                }
                return true;
            },
            near(x, z, radius) {
                return !eye || (x - eye.x) ** 2 + (z - eye.z) ** 2 <= radius ** 2;
            }
        };
    }

    // The queue is sorted with the nearest tile last. Keep that order within each priority.
    function takeTile(queue, classify, background) {
        let bridge = -1;
        for (let i = queue.length - 1; i >= 0; i--) {
            const priority = classify(queue[i]);
            if (priority === 2) return queue.splice(i, 1)[0];
            if (priority === 1 && bridge < 0) bridge = i;
        }
        if (bridge >= 0) return queue.splice(bridge, 1)[0];
        if (background) return queue.pop();
    }

    root.UltimaVegetationView = { create, takeTile };
})(globalThis);
