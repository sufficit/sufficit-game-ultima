// Injected into an isolated browser page by ContactPivot. Keep the garden assets,
// input loop, movement, rendered skin and collision code from the release under test.
const pivotReplay = G.pivotReplay = {
    frames: 0, draws: [], movement: [], palmMax: 0, palmSamples: 0, contacts: 0,
    cpu: [], simulation: [], prepare: [], submit: [], gpu: [], sizes: new Set(), pending: [],
    stages: { meshes: [], callbacks: [], dispatch: [] },
    rafIntervals: [], rafDelay: [], submissionIntervals: [],
    enableProfile({ measureStages, captureGpu }) {
        const originalFrame = engine._processFrame;
        const replay = this;
        engine._processFrame = function(timestamp) {
            replay.rafTimestamp = timestamp;
            return originalFrame.call(this, timestamp);
        };
        if (!measureStages) return;
        // Time outer render stages on the CPU. Subtract nested measured calls.
        const wrap = (owner, method, stage) => {
            const original = owner[method];
            if (typeof original !== 'function') throw Error('Missing Babylon method ' + method);
            const replay = this;
            owner[method] = function (...args) {
                if (!replay.stageTimes) return original.apply(this, args);
                const start = performance.now();
                const parent = replay.currentStage;
                replay.currentStage = stage;
                try { return original.apply(this, args); }
                finally {
                    const elapsed = performance.now() - start;
                    replay.stageTimes[stage] += elapsed;
                    if (parent) replay.stageTimes[parent] -= elapsed;
                    replay.currentStage = parent;
                }
            };
        };
        wrap(scene, '_evaluateActiveMeshes', 'meshes');
        for (const observable of [scene.onBeforeRenderObservable, scene.onAfterRenderObservable])
            wrap(observable, 'notifyObservers', 'callbacks');
        wrap(scene._renderingManager, 'render', 'dispatch');
        for (const [name, system] of Object.entries({ grass: gardenGrass, canopy: gardenCanopy, path: pathEffects, water: gardenWater })) {
            this.stages[name] = [];
            wrap(system, 'update', name);
        }
        this.gl = engine._gl;
        this.timer = captureGpu && this.gl?.getExtension('EXT_disjoint_timer_query_webgl2');
    },
    drainGpu() {
        if (!this.pending.length) return true;
        const gl = this.gl;
        const disjoint = gl.getParameter(this.timer.GPU_DISJOINT_EXT);
        this.pending = this.pending.filter(query => {
            if (!disjoint && !gl.getQueryParameter(query, gl.QUERY_RESULT_AVAILABLE)) return true;
            if (!disjoint) this.gpu.push(gl.getQueryParameter(query, gl.QUERY_RESULT) / 1e6);
            gl.deleteQuery(query);
            return false;
        });
        return !this.pending.length;
    },
    begin(start) {
        this.active = this.frames > 0;
        this.start = start;
    },
    prepared() {
        if (this.active) this.prepare.push(performance.now() - this.moved);
    },
    beforeDraw() {
        if (!this.active) return;
        this.sizes.add(engine.getRenderWidth() + 'x' + engine.getRenderHeight());
        if (this.lastDraw !== null) this.draws.push(this.start - this.lastDraw);
        this.lastDraw = this.start;
        if (Number.isFinite(this.rafTimestamp)) {
            if (this.lastDrawTimestamp !== null) this.rafIntervals.push(this.rafTimestamp - this.lastDrawTimestamp);
            this.lastDrawTimestamp = this.rafTimestamp;
            this.rafDelay.push(this.start - this.rafTimestamp);
        }
        if (this.timer) {
            this.drainGpu();
            this.query = this.gl.createQuery();
            this.gl.beginQuery(this.timer.TIME_ELAPSED_EXT, this.query);
        }
        if (this.gl) this.stageTimes = { meshes: 0, callbacks: 0, dispatch: 0, grass: 0, canopy: 0, path: 0, water: 0 };
        this.submitted = performance.now();
        if (this.lastSubmission !== null) this.submissionIntervals.push(this.submitted - this.lastSubmission);
        this.lastSubmission = this.submitted;
    },
    afterDraw() {
        if (!this.active) return;
        this.submit.push(performance.now() - this.submitted);
        if (this.stageTimes) {
            for (const key of Object.keys(this.stages)) this.stages[key].push(this.stageTimes[key]);
            this.stageTimes = null;
        }
        if (this.query) {
            this.gl.endQuery(this.timer.TIME_ELAPSED_EXT);
            this.pending.push(this.query);
            this.query = null;
        }
    },
    end() {
        if (this.active) this.cpu.push(performance.now() - this.start);
    },
    ready() { return [...gatherableMeshes.values()].some(item => item.asset === 'prop.log'); },
    pinNativeResolution() {
        terrain.SetManualRenderScale(100);
        applySize(...viewportMetrics);
    },
    stage(side) {
        const x = -20, z = -.5;
        for (const [mesh, item] of gatherableMeshes) {
            if (item.asset !== 'prop.log' || !obstacles.has(mesh)) continue;
            const box = mesh.sourceMesh.getBoundingInfo().boundingBox;
            const dims = box.extendSize.asArray().map((n, i) => 2 * n * mesh.scaling.asArray()[i]);
            const mass = terrain.CarryMass(item.asset, ...dims);
            if (mass < 48 || mass > 75) continue;
            const hx = dims[2] / 2, hz = dims[0] / 2;
            for (const other of [...obstacles.keys()]) {
                if (other !== mesh && Math.hypot(other.position.x-x, other.position.z-z) < 3) {
                    obstacles.delete(other);
                    other.setEnabled(false);
                    collidersDirty = stepSurfacesDirty = true;
                }
            }
            for (const other of gatherableMeshes.keys()) {
                if (other !== mesh && Math.hypot(other.position.x-x, other.position.z-z) < 2.5) other.setEnabled(false);
            }
            const ground = Math.max(terrain.Height(x,z), ...[-hx,hx].flatMap(dx =>
                [-hz,hz].map(dz => terrain.Height(x+dx,z+dz))));
            mesh.position.set(x, ground-box.minimum.y*mesh.scaling.y, z);
            mesh.rotation.y = Math.PI/2;
            const obs = obstacles.get(mesh);
            trackObstacle(mesh, obs.proto, obs.label, obs.fixedRadius, obs.footprint);
            resetPlayerGait();
            placePlayer(x, z-hz-.48);
            player.rotation.y = 0;
            const blocker = BABYLON.MeshBuilder.CreateBox('pivot-fixture',
                {width: side ? .10 : 2*hx+.4, height: .70, depth: .16}, scene);
            blocker.position.set(x + side*hx*.98, mesh.position.y+.30, z+hz+.18);
            trackObstacle(blocker, blocker, 'fixture', 0);
            this.load = mesh;
            return mass;
        }
        throw Error('No heavy release log in the garden');
    },
    afterNextDraw() {
        return new Promise(resolve => scene.onAfterRenderObservable.addOnce(() => resolve()));
    },
    async offsetGrip(side) {
        const box = this.load.getBoundingInfo().boundingBox;
        const x = box.centerWorld.x + side * .72 * box.extendSizeWorld.x;
        placePlayer(x, box.minimumWorld.z - .32);
        player.rotation.y = 0;
        await this.afterNextDraw();
        return x;
    },
    async gripPixel(x) {
        // Project with the view that has been drawn after moving the player or sliding the grip.
        await this.afterNextDraw();
        const box = this.load.getBoundingInfo().boundingBox;
        const ray = new BABYLON.Ray(new BABYLON.Vector3(x, box.maximumWorld.y + 1, box.centerWorld.z),
            BABYLON.Vector3.Down());
        const hit = ray.intersectsMesh(this.load);
        if (!hit.hit) throw Error('No surface at test grip');
        const p = BABYLON.Vector3.Project(hit.pickedPoint, BABYLON.Matrix.Identity(), scene.getTransformMatrix(),
            scene.activeCamera.viewport.toGlobal(engine.getRenderWidth(), engine.getRenderHeight()));
        return [p.x / engine.getRenderWidth(), p.y / engine.getRenderHeight()];
    },
    run(key, frames) {
        this.lastDraw = this.lastDrawTimestamp = this.lastSubmission = null;
        this.key = key;
        this.frames = frames;
        G.ultimaFixedStep = 1/60;
        if (key) input.key(key, true);
    },
    afterMove(ms) {
        if (!this.frames) return;
        this.moved = performance.now();
        this.simulation.push(this.moved - this.start);
        this.movement.push(ms);
        if (terrain.GardenDragImpact()[0]) this.contacts++;
        if (--this.frames === 0) {
            if (this.key) input.key(this.key, false);
            G.ultimaFixedStep = 0;
        }
    },
    stopDrawing() { engine.stopRenderLoop(renderFrame); },
    lawnReady() {
        const failure = glbStatus.errors.find(message => message.startsWith('flora.lawn-strip:'));
        if (failure) throw Error(failure);
        return scene.meshes.some(mesh => mesh.name.startsWith('lawn-tile:'));
    },
    verifyGrassGeometry() {
        const hidden = scene.meshes.filter(mesh => !mesh.isVisible && mesh.metadata?.grassResource);
        const candidates = scene.getActiveMeshCandidates();
        const drawing = new Set(candidates.data.slice(0, candidates.length));
        if (!hidden.length || hidden.some(mesh => drawing.has(mesh) || !gatherableMeshes.has(mesh)))
            throw Error('Hidden grass must be collectible and excluded from drawing');
        const x = -3, z = 0, size = 8, divisions = 9;
        const samples = Float64Array.from(terrain.BuildGrassTile(x, z, divisions, WORLD_HALF, size));
        if (!samples.length) throw Error('Grass comparison tile is empty');
        if (!this.lawnReady()) throw Error('Rendered garden is missing authored lawn strips');
        for (const [tier, template] of [['compact', -1], ['full', -1], ['far', -1], ['full', 0]]) {
            const expected = template < 0 ? terrain.BuildGrassClumps(samples, tier, true) : terrain.BuildLawnTile(template, samples);
            const actual = terrain.BuildGardenGrassGeometry(x, z, divisions, WORLD_HALF, size, tier, template, true);
            if (!expected.length || expected.length !== actual.length || !actual.every((v, i) => v === expected[i]))
                throw Error('Grass vertex or index data changed: ' + tier + '/' + template);
        }
        return true;
    },
    sample() {
        return { yaw: this.load.rotation.y, x: this.load.position.x, z: this.load.position.z,
            palmX: scene.meshes.filter(m => m.name === 'Contato da palma').map(m => m.position.x),
            palmError: palmContact.errors(),
            px: player.position.x, pz: player.position.z, collisions: obstacles.has(this.load),
            dragging: !!gardenCarry.status()?.dragging, palmMax: this.palmMax, palmSamples: this.palmSamples,
            render: { adapter: engine.getGlInfo().renderer, alpha: engine._gl?.getContextAttributes()?.alpha, sizes: [...this.sizes], maxFps: engine.maxFPS ?? null },
            cpu: this.cpu, simulation: this.simulation, prepare: this.prepare, submit: this.submit, gpu: this.gpu,
            submissionIntervals: this.submissionIntervals, rafIntervals: this.rafIntervals, rafDelay: this.rafDelay, stages: this.stages, contacts: this.contacts, movement: this.movement, draws: this.draws };
    }
};
