// Characters an authored scene receives from outside data (the scene's "cast"): who is there, what each is
// doing and which of them have an open exchange. Each one is drawn as an engine avatar with its name and,
// under it, its task. The engine (WorldSceneCast) decides where each stands and walks them there.
(function (scope) {
    'use strict';

    const TONES = { working: '#3fb37f', waiting: '#e0a73a', queued: '#6f9fd8', idle: '#9aa5b1', paused: '#6b7580', failed: '#e0605a', away: '#6b7580' };
    const MAXIMUM = 48, WIDTH = 640, HEIGHT = 92;

    scope.createSceneCast = function (B, { getEngine, getScene, authored, remotes, addRemote, renameRemote, removeRemote, loadSkin }) {
        const members = new Map();
        const links = new Map();
        const skins = scope.createCastSkins(B, getScene, loadSkin);

        function syncLinks(exchanges, place) {
            const active = new Set();
            for (const { from, to, title } of exchanges) {
                if (from === to || !place.has(from) || !place.has(to)) continue;
                const key = JSON.stringify([from, to]);
                active.add(key);
                if (!links.has(key)) {
                    const points = [B.Vector3.Zero(), B.Vector3.Zero()];
                    const mesh = B.MeshBuilder.CreateLines('cast-exchange', { points, updatable: true }, getScene());
                    mesh.color = new B.Color3(.42, .76, .75);
                    mesh.isPickable = false;
                    const detail = caption(remotes.get('cast:' + from), 'exchange');
                    detail.plane.parent = null;
                    detail.plane.billboardMode = B.Mesh.BILLBOARDMODE_ALL;
                    links.set(key, { from, to, points, mesh, detail });
                }
                write(links.get(key).detail, { state: 'waiting', task: { title } });
                links.get(key).hasTitle = !!title;
            }
            for (const [key, link] of links) {
                if (active.has(key)) continue;
                for (const part of [link.mesh, link.detail.plane, link.detail.material, link.detail.texture]) part.dispose();
                links.delete(key);
            }
        }

        // At office distance the authored hair stays cheap. Limit deforming
        // geometry to the four closest visible heads and sample weather once.
        const detailed = new Set();
        const cover = authored?.boxes.filter(box=>box.y-box.height/2>1.78 && box.width>1 && box.depth>1) ?? [];
        let hairAt = -Infinity;
        function moveHair(camera, now, epoch, weather) {
            if (!members.size || now-hairAt<38) return;
            const delta=Math.min(.5,(now-hairAt)/1000), time=epoch/1000;
            if (!Number.isFinite(hairAt)) getEngine().SetWeather(weather,true);
            hairAt=now;
            const candidates=[];
            for (const key of members.keys()) {
                const entry=remotes.get(key), surface=entry.rig.castSurface;
                if (!entry.visible || !surface?.groom) continue;
                const p=entry.avatar.position;
                const distance=(camera.x-p.x)**2+(camera.y-p.y-1.55)**2+(camera.z-p.z)**2;
                if (distance < (surface.strands ? 4.5 : 3.8)**2) candidates.push({entry,surface,distance});
            }
            const closest=candidates.sort((a,b)=>a.distance-b.distance).slice(0,4);
            const current=new Set(closest.map(item=>item.surface));
            for (const surface of detailed) {
                if (current.has(surface)) continue;
                surface.strands?.mesh.dispose();
                surface.strands=null;
                surface.groom?.source.setEnabled(true);
                detailed.delete(surface);
            }
            if (!closest.length) return;
            const weatherFrame=getEngine().AdvanceLighting(now,epoch,delta*1000,0,0);
            const [east,north]=getEngine().SampleWind(camera.x,camera.z,time,weatherFrame[22]);
            let built=false;
            for(const {entry,surface} of closest) {
                if(!surface.strands) {
                    if (built) continue;
                    built=true;
                    surface.strands=surface.groom.build();
                    if (!surface.strands) {
                        surface.groom=null;
                        continue;
                    }
                    surface.groom.source.setEnabled(false);
                    detailed.add(surface);
                }
                const p=entry.avatar.position;
                const sheltered=cover.some(b=>b.y>p.y+1.65 && Math.abs(b.x-p.x)<b.width/2 && Math.abs(b.z-p.z)<b.depth/2);
                const speedX=entry.hairPosition ? (p.x-entry.hairPosition.x)/delta : 0;
                const speedZ=entry.hairPosition ? (p.z-entry.hairPosition.z)/delta : 0;
                (entry.hairPosition ??= p.clone()).copyFrom(p);
                const limit=value=>Math.max(-1,Math.min(1,value));
                const exposure=sheltered ? .045 : .15;
                const x=limit(east*exposure-speedX*.33), z=limit(north*exposure-speedZ*.33);
                const yaw=entry.avatar.rotation.y, c=Math.cos(yaw), s=Math.sin(yaw);
                surface.strands.move(now/1000,delta,c*x-s*z,-s*x-c*z,sheltered ? 0 : Math.min(1,weatherFrame[21]));
            }
        }

        function drawLinks(player, camera, now, epoch, weather) {
            if (camera) moveHair(camera, now, epoch, weather);
            for (const { from, to, mesh, points, detail, hasTitle } of links.values()) {
                const a = remotes.get('cast:' + from).avatar.position, b = remotes.get('cast:' + to).avatar.position;
                points[0].set(a.x, a.y + 1.1, a.z);
                points[1].set(b.x, b.y + 1.1, b.z);
                B.MeshBuilder.CreateLines(null, { points, instance: mesh });
                const label = detail.plane;
                label.position.set((a.x + b.x) / 2, (a.y + b.y) / 2 + 2.25, (a.z + b.z) / 2);
                label.setEnabled(hasTitle && Math.min(B.Vector3.DistanceSquared(player, a), B.Vector3.DistanceSquared(player, b)) < 9);
            }
        }

        function assign(roster) {
            const cast = authored.cast, flat = seat => [seat.x, seat.z, seat.yaw];
            let lounge = 0;
            const host = cast.reception ? roster.findIndex(character => character.station === 'reception') : -1;
            const homes = roster.map((character, i) => {
                const entry = remotes.get('cast:' + character.id);
                const index = Number.isInteger(character.desk) && character.desk >= 0 ? character.desk : i;
                const assigned = Number.isInteger(character.spot);
                let seat = cast.seats[index], slide = seat?.slide ?? 0;
                if (i === host) {
                    seat = cast.reception;
                    slide = 0;
                } else if (assigned && character.station === 'visitor' && cast.reception) {
                    const counter = cast.reception;
                    seat = { x: counter.x + (character.spot % 3 - 1) * .8, z: counter.z + 1.65 + Math.floor(character.spot / 3) * .8, yaw: Math.PI };
                    slide = 0;
                } else if (assigned && character.station === 'meeting' && cast.meetings?.[character.spot >> 1]) {
                    seat = cast.meetings[character.spot >> 1][character.spot % 2 ? 'b' : 'a'];
                    slide = 0;
                } else if (assigned && character.station === 'lounge' && cast.lounge?.[character.spot]) {
                    seat = cast.lounge[character.spot];
                    slide = seat.slide ?? 0;
                } else if (!assigned && ['idle', 'paused'].includes(character.state) && cast.lounge?.[lounge]) {
                    seat = cast.lounge[lounge++];
                    slide = seat.slide ?? 0;
                } else if (character.state !== 'working') slide = 0;
                entry.castSeat = seat && slide ? { ...seat, slide } : null;
                if (seat) return seat;
                const last = cast.seats[cast.seats.length - 1], offset = (index - cast.seats.length + 1) * .9;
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
                detailed.delete(remotes.get(key).rig.castSurface);
                member.badgeMesh?.dispose();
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
                    skins.attach(remotes.get(key).rig, getEngine().SceneCastColors(character.id));
                    members.set(key, { ...caption(remotes.get(key), key), name: character.name });
                }
                const member = members.get(key);
                if (member.name !== character.name) renameRemote(key, member.name = character.name);
                const entry = remotes.get(key);
                entry.rig.refreshPortrait ??= () => scope.applyCastPortrait(B, member, entry, entry.rig.castProfile, key.slice(5));
                scope.applyCastPortrait(B, member, entry, character.profile, key.slice(5));
                write(member, character);
            }
            const host = assign(roster);
            const place = new Map(roster.map((character, index) => [character.id, index]));
            syncLinks(snapshot?.exchanges ?? [], place);
            const pairs = (snapshot?.exchanges ?? []).filter(exchange => place.has(exchange.from) && place.has(exchange.to))
                .flatMap(exchange => [place.get(exchange.from), place.get(exchange.to)]);
            getEngine().PlanSceneCastWithHost(roster.map(character => remotes.get('cast:' + character.id).serial), roster.every(c => Number.isInteger(c.spot)) ? [] : pairs, host);
            return true;
        }

        return { set, pose, drawLinks, count: () => members.size, status: () => Array.from(members.keys(), key => {
            const { avatar, rig } = remotes.get(key);
            const hair = rig.castSurface;
            return { id: key.slice(5), skinned: !!rig.castSkin, glasses: !!hair?.frame, styledHair: !!hair?.sweep,
                hairColor: hair?.resolvedHairColor, hairStrands: hair?.strands?.count ?? 0,
                portrait: !!members.get(key).badgeMesh, face: !!rig.castFace, x: avatar.position.x, z: avatar.position.z,
                yaw: avatar.rotation.y, seated: !!remotes.get(key).seated, caption: members.get(key).shown };
        }) };
    };
})(globalThis);
