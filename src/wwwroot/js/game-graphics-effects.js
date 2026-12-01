// Babylon bindings for the levels validated and persisted by the graphics panel.
(function (root) {
    'use strict';

    const level = (value, fallback) => value == null || value < 0 ? fallback : value;

    function create(B, scene, camera, perspective, shadows, options) {
        const { cinematic, software, economy, defaultPipeline } = options;
        const engine = scene.getEngine();
        const views = [camera, perspective];
        const hardware = !software && (engine.isWebGPU || engine.webGLVersion >= 2);
        const defaults = shadows && {
            size: shadows.mapSize, filter: shadows.filteringQuality,
            cascades: shadows.numCascades, distance: shadows.shadowMaxZ
        };
        let ao, pipeline, fxaa = [], aoActive = false, perspectiveEffects = false;
        const status = { ssao: false, depthOfField: false };

        function initContact() {
            if (!hardware || !B.SSAO2RenderingPipeline?.IsSupported) return;
            // Put contact shadows before colour effects when they are first enabled at runtime.
            pipeline?.removeCamera(camera);
            if (perspectiveEffects) pipeline.removeCamera(perspective);
            try {
                ao = new B.SSAO2RenderingPipeline('contact-ao', scene, { ssaoRatio: .5, blurRatio: .5 }, views);
                ao.radius = .8;
                aoActive = true;
            } catch (error) {
                console.warn('[graphics] SSAO unavailable', error);
            } finally {
                pipeline?.addCamera(camera);
                if (perspectiveEffects) pipeline.addCamera(perspective);
            }
        }

        function applyContact(strength, samples) {
            if (!ao && strength > 0) initContact();
            if (!ao) return;
            if (strength > 0) {
                ao.totalStrength = .4 * strength / 100;
                if (ao.samples !== samples) ao.samples = samples;
            }
            const enabled = strength > 0;
            if (aoActive !== enabled) {
                const manager = scene.postProcessRenderPipelineManager;
                const update = enabled ? manager.enableEffectInPipeline : manager.disableEffectInPipeline;
                for (const effect of [ao.SSAOOriginalSceneColorEffect, ao.SSAORenderEffect, ao.SSAOBlurHRenderEffect,
                    ao.SSAOBlurVRenderEffect, ao.SSAOCombineRenderEffect]) {
                    update.call(manager, 'contact-ao', effect, views);
                }
                scene.prePassRenderer?.markAsDirty();
                aoActive = enabled;
            }
            status.ssao = aoActive;
        }

        function applyProjected(strength, settings) {
            scene.shadowsEnabled = !!shadows && strength > 0;
            if (!shadows) return;
            const maxTexture = engine.getCaps().maxTextureSize;
            const mapSize = settings.shadowMap ? Math.min(maxTexture, 256 * 2 ** settings.shadowMap) : defaults.size;
            if (shadows.mapSize !== mapSize) shadows.mapSize = mapSize;
            const filters = [defaults.filter, B.ShadowGenerator.QUALITY_LOW, B.ShadowGenerator.QUALITY_MEDIUM,
                B.ShadowGenerator.QUALITY_HIGH];
            const filter = filters[settings.shadowFilter ?? 0];
            if (shadows.filteringQuality !== filter) shadows.filteringQuality = filter;
            shadows.darkness = 1 - strength / 100;
            if (defaults.cascades != null) {
                const cascades = settings.cascades > 1 ? settings.cascades : defaults.cascades;
                if (shadows.numCascades !== cascades) shadows.numCascades = cascades;
                shadows.shadowMaxZ = settings.shadowDistance || defaults.distance;
            }
        }

        function initPipeline() {
            pipeline = new B.DefaultRenderingPipeline('pipe', true, scene, [camera]);
            pipeline.imageProcessingEnabled = defaultPipeline;
            pipeline.bloomThreshold = .85;
            pipeline.bloomKernel = 48;
            pipeline.bloomScale = .5;
            pipeline.depthOfFieldBlurLevel = B.DepthOfFieldEffectBlurLevel.Low;
            pipeline.depthOfField.focalLength = 45;
            scene.onBeforeRenderObservable.add(() => {
                if (pipeline.depthOfFieldEnabled) pipeline.depthOfField.focusDistance = Math.max(400, camera.radius * 1000);
            });
        }

        function applyPipeline(settings, builtInFxaa) {
            if (software) {
                if (defaultPipeline && !pipeline) initPipeline();
                return;
            }
            const bloom = level(settings.bloom, defaultPipeline ? 100 : 0);
            const sharpness = level(settings.sharpness, defaultPipeline ? 100 : 0);
            const depthOfField = level(settings.depthOfField, cinematic ? 60 : 0);
            const requestedSamples = settings.msaa ? 2 ** (settings.msaa - 1) : defaultPipeline && !cinematic && !economy ? 4 : 1;
            const samples = Math.min(engine.getCaps().maxMSAASamples || 1, requestedSamples);
            const custom = settings.bloom >= 0 || settings.sharpness >= 0 || settings.depthOfField >= 0 || settings.msaa > 0;
            if (!pipeline && !(defaultPipeline || bloom || sharpness || depthOfField || samples > 1 || builtInFxaa)) return;
            if (!pipeline) initPipeline();
            // An intermediate colour pass is needed for offscreen MSAA on the light profile.
            const processing = defaultPipeline || samples > 1;
            if (pipeline.imageProcessingEnabled !== processing) pipeline.imageProcessingEnabled = processing;
            if (pipeline.samples !== samples) pipeline.samples = samples;
            if (pipeline.fxaaEnabled !== builtInFxaa) pipeline.fxaaEnabled = builtInFxaa;
            if (pipeline.bloomEnabled !== (bloom > 0)) pipeline.bloomEnabled = bloom > 0;
            if (bloom > 0) pipeline.bloomWeight = .22 * bloom / 100;
            if (pipeline.sharpenEnabled !== (sharpness > 0)) pipeline.sharpenEnabled = sharpness > 0;
            if (sharpness > 0) pipeline.sharpen.edgeAmount = .22 * sharpness / 100;
            if (pipeline.depthOfFieldEnabled !== (depthOfField > 0)) pipeline.depthOfFieldEnabled = depthOfField > 0;
            if (depthOfField > 0) pipeline.depthOfField.fStop = 12.2 - .11 * depthOfField;
            if (perspectiveEffects !== custom) {
                if (custom) pipeline.addCamera(perspective);
                else pipeline.removeCamera(perspective);
                perspectiveEffects = custom;
            }
            status.depthOfField = pipeline.depthOfFieldEnabled;
        }

        return {
            apply(settings, previousShadows, previousFxaa) {
                const projected = settings.shadowStrength ?? (previousShadows ? 50 : 0);
                applyProjected(projected, settings);
                applyContact(level(settings.ssao, cinematic && previousShadows ? 100 : 0), settings.ssaoSamples || 8);
                const extraFxaa = !software && (settings.fxaa ?? (previousFxaa ? 1 : -1)) === 1;
                applyPipeline(settings, cinematic && !extraFxaa && (settings.fxaa ?? -1) !== 0);
                if (extraFxaa && !fxaa.length)
                    fxaa = views.map(view => [new B.FxaaPostProcess('graphics-menu-fxaa', 1, view), view]);
                else if (!extraFxaa && fxaa.length) {
                    for (const [effect, view] of fxaa) effect.dispose(view);
                    fxaa = [];
                }
            },
            status
        };
    }

    root.UltimaGraphicsEffects = { create };
})(globalThis);
