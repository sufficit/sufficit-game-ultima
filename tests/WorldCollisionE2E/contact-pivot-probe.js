// Injected into an isolated browser page by ContactPivot. Keep the garden assets,
// input loop, movement, rendered skin and collision code from the release under test.
const pivotReplay = G.pivotReplay = {
    frames: 0, draws: [], movement: [], palmMax: 0, palmSamples: 0, contacts: 0,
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
        this.key = key;
        this.frames = frames;
        G.ultimaFixedStep = 1/60;
        if (key) input.key(key, true);
    },
    afterMove(ms) {
        if (!this.frames) return;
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
            contacts: this.contacts, movement: this.movement, draws: this.draws };
    }
};
