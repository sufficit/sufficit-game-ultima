// Characters an authored scene receives from outside data (the scene's "cast"): who is there, what each is
// doing and which of them have an open exchange. Each one is drawn as an engine avatar with its name and,
// under it, its task. The engine (WorldSceneCast) decides where each stands and walks them there.
(function (scope) {
    'use strict';

    const TONES = { working: '#3fb37f', waiting: '#e0a73a', queued: '#6f9fd8', idle: '#9aa5b1', paused: '#6b7580', failed: '#e0605a', away: '#6b7580' };
    const MAXIMUM = 48, WIDTH = 640, HEIGHT = 92;

    scope.createSceneCast = function (B, { getEngine, getScene, authored, remotes, addRemote, renameRemote, removeRemote }) {
        const members = new Map();
        let configured = false;

        function configure() {
            const cast = authored.cast, flat = seat => [seat.x, seat.z, seat.yaw];
            getEngine().ConfigureSceneCast(cast.seats.flatMap(flat), (cast.meetings ?? []).flatMap(meeting => [...flat(meeting.a), ...flat(meeting.b)]));
            configured = true;
        }

        // A second line under the engine's name label: a dot in the state's colour and the task.
        function caption(entry, key) {
            const scene = getScene();
            const plane = B.MeshBuilder.CreatePlane('cast-task-' + key, { width: 2.3, height: 2.3 * HEIGHT / WIDTH }, scene);
            plane.parent = entry.label;
            plane.position.y = -.34;
            plane.isPickable = false;
            plane.layerMask = entry.label.layerMask;
            const texture = new B.DynamicTexture('cast-task-tex-' + key, { width: WIDTH, height: HEIGHT }, scene, false);
            texture.hasAlpha = true;
            const material = new B.StandardMaterial('cast-task-mat-' + key, scene);
            material.diffuseTexture = material.opacityTexture = texture;
            material.emissiveColor = B.Color3.White();
            material.disableLighting = true;
            plane.material = material;
            return { plane, texture, material, shown: '' };
        }

        function write(member, character) {
            const title = String(character.task?.title ?? '').trim();
            const shown = character.state + '|' + title;
            if (member.shown === shown) return;
            member.shown = shown;
            const context = member.texture.getContext();
            context.clearRect(0, 0, WIDTH, HEIGHT);
            context.font = '600 30px sans-serif';
            let text = title;
            while (text.length > 4 && context.measureText(text).width > WIDTH - 96) text = text.slice(0, -2).trimEnd() + '…';
            const width = Math.min(WIDTH, (text ? context.measureText(text).width : 0) + 80), left = (WIDTH - width) / 2;
            context.fillStyle = 'rgba(16, 21, 26, .78)';
            context.beginPath();
            context.roundRect(left, 18, width, 56, 28);
            context.fill();
            context.fillStyle = TONES[character.state] ?? TONES.idle;
            context.beginPath();
            context.arc(left + 30, 46, 11, 0, 2 * Math.PI);
            context.fill();
            context.fillStyle = '#ffffff';
            context.textBaseline = 'middle';
            context.fillText(text, left + 52, 48);
            member.texture.update();
        }

        // snapshot: { characters: [{ id, name, state, task: { title } }], exchanges: [{ from, to }] }, in roster order.
        function set(snapshot) {
            if (!authored?.cast || !getScene()) return false;
            if (!configured) configure();
            const roster = (snapshot?.characters ?? []).filter(character => character?.id).slice(0, MAXIMUM);
            const wanted = new Set(roster.map(character => 'cast:' + character.id));
            for (const [key, member] of members) {
                if (wanted.has(key)) continue;
                member.plane.dispose();
                member.texture.dispose();
                member.material.dispose();
                removeRemote(key);
                members.delete(key);
            }
            for (const character of roster) {
                const key = 'cast:' + character.id;
                if (!members.has(key)) {
                    addRemote(key, character.name);
                    members.set(key, { ...caption(remotes.get(key), key), name: character.name });
                }
                const member = members.get(key);
                if (member.name !== character.name) renameRemote(key, member.name = character.name);
                write(member, character);
            }
            const place = new Map(roster.map((character, index) => [character.id, index]));
            const pairs = (snapshot?.exchanges ?? []).filter(exchange => place.has(exchange.from) && place.has(exchange.to))
                .flatMap(exchange => [place.get(exchange.from), place.get(exchange.to)]);
            getEngine().PlanSceneCast(roster.map(character => remotes.get('cast:' + character.id).serial), pairs);
            return true;
        }

        return { set, status: () => Array.from(members.keys(), key => {
            const { avatar } = remotes.get(key);
            return { id: key.slice(5), x: avatar.position.x, z: avatar.position.z, yaw: avatar.rotation.y, caption: members.get(key).shown };
        }) };
    };
})(globalThis);
