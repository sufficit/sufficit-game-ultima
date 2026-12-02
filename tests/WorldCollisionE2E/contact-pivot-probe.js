// Injected into an isolated browser page by ContactPivot. Keep the garden assets,
// input loop, movement, rendered skin and collision code from the release under test.
const pivotReplay = G.pivotReplay = {
    frames: 0, draws: [], movement: [], palmMax: 0, palmSamples: 0, contacts: 0,
    cpu: [], simulation: [], prepare: [], submit: [], gpu: [], sizes: new Set(), pending: [],
    enableGpu() {
        this.gl = engine._gl;
        this.timer = this.gl?.getExtension('EXT_disjoint_timer_query_webgl2');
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
        if (this.timer) {
            this.drainGpu();
            this.query = this.gl.createQuery();
            this.gl.beginQuery(this.timer.TIME_ELAPSED_EXT, this.query);
        }
        this.submitted = performance.now();
    },
    afterDraw() {
        if (!this.active) return;
        this.submit.push(performance.now() - this.submitted);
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
    run(key, frames) {
        this.lastDraw = null;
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
    sample() {
        return { yaw: this.load.rotation.y, x: this.load.position.x, z: this.load.position.z,
            px: player.position.x, pz: player.position.z, collisions: obstacles.has(this.load),
            dragging: !!gardenCarry.status()?.dragging, palmMax: this.palmMax, palmSamples: this.palmSamples,
            render: { adapter: engine.getGlInfo().renderer, sizes: [...this.sizes] },
            cpu: this.cpu, simulation: this.simulation, prepare: this.prepare, submit: this.submit, gpu: this.gpu,
            contacts: this.contacts, movement: this.movement, draws: this.draws };
    }
};
