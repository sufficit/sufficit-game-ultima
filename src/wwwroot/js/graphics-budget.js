(function (root) {
    'use strict';

    const scales = [1, .85, .70];
    const activeFrameMs = 1000 / 30;
    const idleFrameMs = 1000 / 15;
    const fluidityScales = [1, .85, .70];
    const pixelBudget = 1280 * 720;

    function create() {
        let level = 0, startedAt = null, samples = 0, late = 0, stableWindows = 0;

        function reset() {
            startedAt = null;
            samples = late = stableWindows = 0;
        }

        function sample(now, interval, submitMs) {
            startedAt ??= now;
            samples++;
            // Late frames cover GPU backpressure as well as slow rendering on the browser thread.
            if (interval > activeFrameMs * 1.35 || submitMs > activeFrameMs * .8) late++;
            if (samples < 12 || now - startedAt < 1600) return false;

            const previous = level;
            const lateShare = late / samples;
            if (lateShare >= .35) {
                level = Math.min(scales.length - 1, level + 1);
                stableWindows = 0;
            } else if (lateShare <= .08) {
                if (++stableWindows >= 5) {
                    level = Math.max(0, level - 1);
                    stableWindows = 0;
                }
            } else {
                stableWindows = 0;
            }

            startedAt = now;
            samples = late = 0;
            return previous !== level;
        }

        return { get scale() { return scales[level]; }, reset, sample };
    }

    function createFluidity() {
        let level = 0, targetFps = 60, fastStreak = 0, stableWindows = 0;
        let startedAt = null, samples = 0, late = 0, busy = 0, elapsed = 0;

        function clearWindow(now = null) {
            startedAt = now;
            samples = late = busy = elapsed = 0;
        }

        function reset() {
            targetFps = 60;
            fastStreak = stableWindows = 0;
            clearWindow();
        }

        function sample(now, interval, submitMs) {
            if (interval <= 0) return false;
            // A 60 Hz display must not be mistaken for a 90 Hz display after a few short frames.
            fastStreak = interval <= 1000 / 85 ? fastStreak + 1 : 0;
            if (targetFps === 60 && fastStreak >= 24) {
                targetFps = 90;
                stableWindows = 0;
                clearWindow();
            }

            startedAt ??= now;
            const frameMs = 1000 / targetFps;
            samples++;
            elapsed += interval;
            if (interval > frameMs * 1.15) late++;
            if (submitMs > frameMs * .65) busy++;
            if (samples < 12 || now - startedAt < 900) return false;

            const previous = level;
            const pace = frameMs * samples / elapsed;
            const lateShare = late / samples;
            // Preserve detail when short timing spikes leave the average close to the target.
            if (pace < .95 && lateShare >= .12) {
                level = Math.min(fluidityScales.length - 1, level + 1);
                stableWindows = 0;
            } else if (pace >= .98 && lateShare <= .10 && busy / samples <= .05) {
                if (++stableWindows >= 8) {
                    level = Math.max(0, level - 1);
                    stableWindows = 0;
                }
            } else {
                stableWindows = 0;
            }
            clearWindow(now);
            return previous !== level;
        }

        function ratio(width, height, dpr) {
            return Math.min(dpr, Math.sqrt(pixelBudget / (width * height))) * fluidityScales[level];
        }

        return { get scale() { return fluidityScales[level]; }, get targetFps() { return targetFps; },
            ratio, reset, sample };
    }

    root.UltimaGraphicsBudget = { create, createFluidity, activeFrameMs, idleFrameMs };
})(globalThis);
