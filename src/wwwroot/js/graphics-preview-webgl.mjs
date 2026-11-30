import { update as updateLightIndicator } from "./graphics-preview-light.mjs";
import { createWeather } from "./graphics-preview-weather.mjs?v=canopy";

const previews = new WeakMap();
let loaders;

async function loadRenderer() {
    await globalThis.game.loadBabylon();
    const B = globalThis.BABYLON;
    if (B.GLTFFileLoader || B.GLTF2) return B;
    loaders ??= new Promise((resolve, reject) => {
        const script = document.createElement('script');
        script.src = new URL('js/vendor/babylonjs.loaders-9.36.0.min.js', document.baseURI);
        script.integrity = 'sha384-OXd9U4rMASknPaxNfNxZEGFw9NDqAW2RISOw9OBdTcMureZGhfxRzaKspEgn8D+L';
        script.crossOrigin = 'anonymous';
        script.onload = resolve;
        script.onerror = () => {
            script.remove();
            reject(new Error('Unable to load the game glTF loader.'));
        };
        document.head.appendChild(script);
    }).catch(error => { loaders = null; throw error; });
    await loaders;
    return B;
}

function create(canvas, B, indicator) {
    const engine = new B.Engine(canvas, true);
    const scene = new B.Scene(engine);
    scene.clearColor = new B.Color4(.065, .075, .085, 1);
    const camera = new B.ArcRotateCamera('preview', Math.PI / 3, Math.PI / 3, 5, B.Vector3.Zero(), scene);
    camera.attachControl(canvas, true);
    camera.wheelDeltaPercentage = .04;
    const light = new B.HemisphericLight('preview-light', new B.Vector3(.3, 1, .2), scene);
    light.intensity = .92;
    const source = new B.Vector3();
    const towardCamera = new B.Vector3();
    scene.onAfterRenderObservable.add(() => {
        if (!previews.get(canvas)?.model) return;
        // The hemisphere direction points toward its bright pole.
        B.Vector3.TransformNormalToRef(light.direction, camera.getViewMatrix(), source);
        source.normalize();
        camera.position.subtractToRef(camera.target, towardCamera);
        const front = B.Vector3.Dot(light.direction, towardCamera) >= 0;
        updateLightIndicator(indicator, Math.round(source.x * 100), Math.round(-source.y * 100), front);
    });
    const resize = new ResizeObserver(() => engine.resize());
    resize.observe(canvas);
    engine.runRenderLoop(() => {
        const state = previews.get(canvas);
        state?.weather?.update(state.effects, engine.getDeltaTime() * .001);
        scene.render();
    });
    return { engine, scene, camera, resize };
}

export async function show(canvas, bytes, indicator, vegetation, wind, water, rain, shapes, contacts) {
    let state = previews.get(canvas);
    if (!state) {
        state = { request: 0 };
        previews.set(canvas, state);
    }
    state.effects = { wind, water, rain };
    const request = ++state.request;
    const B = await loadRenderer();
    if (previews.get(canvas) !== state || request !== state.request) return;

    state.view ??= create(canvas, B, indicator);
    const { scene, camera } = state.view;
    // Blazor checks the catalog digest before handing these bytes to either renderer.
    const url = URL.createObjectURL(new Blob([bytes], { type: 'model/gltf-binary' }));
    let model;
    try { model = await B.SceneLoader.LoadAssetContainerAsync('', url, scene, undefined, '.glb'); }
    finally { URL.revokeObjectURL(url); }
    if (previews.get(canvas) !== state || request !== state.request) {
        model.dispose();
        return;
    }

    state.model?.dispose();
    state.weather?.dispose();
    state.model = model;
    model.addAllToScene();
    const bounds = scene.getWorldExtends(mesh => mesh.getTotalVertices() > 0);
    const radius = Math.max(.1, B.Vector3.Distance(bounds.min, bounds.max));
    // Babylon recomputes the orbit when retargeting. Keep the angle chosen by the viewer.
    const { alpha, beta } = camera;
    camera.setTarget(bounds.min.add(bounds.max).scale(.5));
    camera.alpha = alpha;
    camera.beta = beta;
    camera.radius = radius * 1.4;
    camera.lowerRadiusLimit = radius * .55;
    camera.upperRadiusLimit = radius * 5;
    camera.minZ = radius * .01;
    state.weather = createWeather(B, scene, model, bounds, vegetation, shapes, contacts);
}

export function setEffects(canvas, wind, water, rain) {
    const state = previews.get(canvas);
    if (state) state.effects = { wind, water, rain };
}

export function dispose(canvas) {
    const state = previews.get(canvas);
    previews.delete(canvas);
    if (!state?.view) return;
    state.view.resize.disconnect();
    state.view.engine.dispose();
}
