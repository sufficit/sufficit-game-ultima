// Characters an authored scene receives from outside data (the scene's "cast"): who is there, what each is
// doing and which of them have an open exchange. Each one is drawn as an engine avatar with its name and,
// under it, its task. The engine (WorldSceneCast) decides where each stands and walks them there.
(function (scope) {
    'use strict';

    const TONES = { working: '#3fb37f', waiting: '#e0a73a', queued: '#6f9fd8', idle: '#9aa5b1', paused: '#6b7580', failed: '#e0605a', away: '#6b7580' };
    const MAXIMUM = 48, WIDTH = 640, HEIGHT = 92;

    scope.createSceneCast = function (B, { getEngine, getScene, authored, remotes, addRemote, renameRemote, removeRemote }) {
        const members = new Map();
        function assign(roster) {
            const cast = authored.cast, flat = seat => [seat.x, seat.z, seat.yaw];
            let lounge = 0;
            const host = cast.reception ? roster.findIndex(character => character.station === 'reception') : -1;
            const homes = roster.map((character, i) => {
                const entry = remotes.get('cast:' + character.id);
                let seat = cast.seats[i], slide = seat?.slide ?? 0;
                if (i === host) {
                    seat = cast.reception;
                    slide = 0;
                } else if (['idle', 'paused'].includes(character.state) && cast.lounge?.[lounge]) {
                    seat = cast.lounge[lounge++];
                    slide = seat.slide ?? 0;
                } else if (character.state !== 'working') slide = 0;
                entry.castSeat = seat && slide ? { ...seat, slide } : null;
                if (seat) return seat;
                const last = cast.seats[cast.seats.length - 1], offset = (i - cast.seats.length + 1) * .9;
                return { x: last.x + Math.cos(last.yaw) * offset, z: last.z - Math.sin(last.yaw) * offset, yaw: last.yaw };
            });
            getEngine().ConfigureSceneCast(homes.flatMap(flat), (cast.meetings ?? []).flatMap(m => [...flat(m.a), ...flat(m.b)]));
            return host;
        }

        // Bend the articulated limbs only at the assigned chair. The navigation root stays on open floor.
        function pose(entry) {
            const { rig, avatar, castSeat: seat } = entry;
            const arrived = seat && Math.hypot(avatar.position.x - seat.x, avatar.position.z - seat.z) < .12 &&
                Math.cos(avatar.rotation.y - seat.yaw) > .98;
            if (!arrived && !entry.seated) return;
            entry.seated = !!arrived;
            const drop = arrived ? (seat.slide < 0 ? .12 : .23) : 0;
            for (const joint of [rig.upper, ...rig.legs.map(leg => leg.hip)]) {
                joint.metadata ??= {};
                joint.metadata.castRestY ??= joint.position.y;
                joint.position.y = joint.metadata.castRestY - drop;
                joint.position.z = arrived ? seat.slide : 0;
            }
            entry.label.position.y = avatar.position.y + 1.925 - drop;
            if (!arrived) return;
            for (const leg of rig.legs) {
                leg.hip.rotation.x = -1.48;
                leg.knee.rotation.x = 1.5;
                leg.ankle.rotation.x = 0;
            }
            for (const shoulder of rig.shoulders) shoulder.rotation.x = -.38;
            for (const elbow of rig.elbows) elbow.rotation.x = -.9;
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
            const host = assign(roster);
            const place = new Map(roster.map((character, index) => [character.id, index]));
            const pairs = (snapshot?.exchanges ?? []).filter(exchange => place.has(exchange.from) && place.has(exchange.to))
                .flatMap(exchange => [place.get(exchange.from), place.get(exchange.to)]);
            getEngine().PlanSceneCastWithHost(roster.map(character => remotes.get('cast:' + character.id).serial), pairs, host);
            return true;
        }

        return { set, pose, status: () => Array.from(members.keys(), key => {
            const { avatar } = remotes.get(key);
            return { id: key.slice(5), x: avatar.position.x, z: avatar.position.z, yaw: avatar.rotation.y, seated: !!remotes.get(key).seated, caption: members.get(key).shown };
        }) };
    };
})(globalThis);
