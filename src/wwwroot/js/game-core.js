// UltimaCore — motor do Ultima (cena Babylon.js: terreno procedural, fila de modelos
// com orçamento por frame, assets GLB CC0, NPCs visuais) SEM dependência de DOM:
// roda na main thread (fallback) ou em Web Worker com OffscreenCanvas (game-worker.js).
// host = { canvas, mode: 'main'|'worker', build, global, dom, postEvent, sendPose, onInputMode }.
(function () {
    'use strict';
    const ROOT = (typeof window !== 'undefined') ? window : self;   // main × worker
    ROOT.UltimaCore = {
        create: function (host) {

    const authored = host.authoredScene;
    const preview = authored && !authored.walk;
    const { halfSize: WORLD_HALF, guide: NPC_POSITION, wanderer: WANDERER_HOME } = host.terrainSettings ?? {};
    const defaultSpawn = authored?.walk
        ? { x: authored.walk.x, z: authored.walk.z, ry: authored.walk.yaw }
        : authored ? host.spawn : host.terrainSettings.spawn;
    const initialCamera = authored
        ? { alpha: preview ? authored.camera.alpha : -Math.PI / 2 - authored.walk.yaw,
            beta: authored.camera.beta, radius: authored.camera.radius }
        : { alpha: -Math.PI / 2, beta: 1.12, radius: 7.5 };
    // Escala realista: personagem com ~1,75 m; os olhos ficam a ~1,62 m do chão.
    const PLAYER_HEIGHT = 1.75;
    const FOOT_GAP = 0.03;
    const HIP_HEIGHT = PLAYER_HEIGHT * 0.44;
    let playerBody, playerAnatomy;
    // Alvo da câmera fica na altura do peito (o root do personagem agora é os pés).
    const CAM_UP = new BABYLON.Vector3(0, PLAYER_HEIGHT / 2, 0);
    // Zona morta radial dos sticks virtuais de toque (o gamepad usa a mesma em PlayerMovement.Stick, C#).
    // Orçamento de CPU por frame para subir modelos (texturas, malhas, scatter). Referência:
    // lineage-rust amortiza a entrada de personagens com 4 ms/frame (CHARACTER_BUDGET_MS).
    const MODEL_BUDGET_MS = 4.0;
    const MODEL_SCATTER_BATCH = 24; // instâncias por passo de espalhamento
    // Estilo do cenário (PLAN-PLAYER-ASSETS fase 5): 'procedural' (DLLs C#, padrão) ou
    // 'lowpoly' (GLBs CC0 alternativos substituem árvores/pedras/grama). Vem do host no
    // boot (a preferência mora no localStorage da página); a troca pede recarga.
    const sceneryStyle = host.scenery === 'lowpoly' ? 'lowpoly' : 'procedural';
    // F7b: 'padrao' (StandardMaterial convertido, iluminação atual) ou 'pbr' (materiais
    // glTF originais + IBL de um env procedural). Padrão = padrao; troca pede recarga.
    const graphicsStyle = host.graphics || 'padrao';
    const economy = graphicsStyle === 'economico';
    // Draw pacing and adaptive resolution live in the engine (WorldFramePacing), configured at boot.
    let standardProfile = false;
    let graphicsLevels = JSON.parse(host.liveGraphics?.[4] || '{}');
    const usePbr = graphicsLevels.materials >= 0 ? graphicsLevels.materials === 1
        : graphicsStyle === 'pbr' || graphicsStyle === 'cinema';
    const graphicsEffects = { csm: false };
    // id do modelo procedural -> id do asset GLB que o substitui no estilo lowpoly
    const SCENERY_ALT = { 'tree.pine': 'flora.pine', 'rock.boulder': 'rock.boulder2', 'scenery.grass': 'scenery.grass2' };

    let engine = null;
    let pageVisible = host.pageVisible !== false;
    let softwareRenderer = false, lastDrawAt = -Infinity, lastFrameAt = null;
    let activeDrawUntil = 0, drawnFps = 0, drawDeltaMs = 0;
    let viewportMetrics = null;
    let resizeForBudget = false;
    const cappedRendering = () => softwareRenderer || economy;
    let scene = null;
    let liveGraphicsEffects;
    let manualGraphicsScale;
    let lastShrubLod;
    let environmentLight = .65;
    let sceneShadows = null;
    let authoredGeometry = null;
    let weatherMode = host.weather || 'clear';
    let groundLight = null;
    let rainLevel = 0, daylight = 1, windLevel = 0.06, localWind = [0, 0, .06], localBearing = 0, naturalLight = 0;
    let skySample = null;
    let worldTimeAnchor = null, radarX = NaN, radarZ = NaN, nextRadar = 0, windDebug = false;
    // HUD sampling from the engine (WorldHud): tick interval and radar marker range, read once the engine is up.
    let hudTickMs = Infinity, hudMarkerRange = 0;
    let rainParticles = null, gardenCanopy, gardenGrass, pathEffects;
    let dustSettings = host.dustSettings;
    let player = null;
    let dialoguePartner = null;
    let camera = null;
    let perspectiveCamera = null;
    let cameraView = 0;
    const PLAYER_LAYER = 0x08000000;
    const G = host.global;
    const dom = !!host.dom;
    const camPending = { dx: 0, dy: 0, wheel: 0 };
    let cameraFrame = null;
    let cameraFloor = 0;
    let playerPosture = null;
    let cameraGeometryRevision = 0;
    let cameraObstaclesDirty = true;
    let zoomTarget = initialCamera.radius;    // zoom escolhido pelo jogador, independente do recuo por colisão
    let inputFrame = null;
    let inputDirty = true;
    // Eventos para fora (UI C#, rede) saem todos por aqui — idêntico nos dois modos.
    const dotnet = { invokeMethodAsync: function (name) { host.postEvent(name, Array.prototype.slice.call(arguments, 1)); } };
    // No worker, caminhos relativos resolveriam contra /js/ (URL do script do worker):
    // os fetch do jogo são sempre relativos à página.
    const assetUrl = function (path) { return new URL(path, host.baseUrl).href; };
    let near = false;
    let nearWanderer = false;
    let guardianRoot = null;
    let wandererRoot = null;
    let wanderT = Math.random() * Math.PI * 2;
    let frozen = false;
    let lastTick = 0;
    let remoteSerial = 0;
    const remotes = new Map();
    const remoteSlots = new Map();
    const REMOTE_FRAME_STRIDE = 18; // PlayerRemoteAvatars.Stride
    const REMOTE_POSE_READY = 1;
    const REMOTE_NEAR_PLAYER = 2;
    const remoteViewProjection = new BABYLON.Matrix();
    const remoteFrustum = Array.from({ length: 6 }, () => new BABYLON.Plane(0, 0, 0, 0));

    function remoteInView(x, y, z, wasVisible) {
        // Esfera conservadora envolvendo o corpo e o rótulo, com margem de saída.
        const radius = wasVisible ? 2.5 : 2;
        for (const { normal, d } of remoteFrustum) {
            if (normal.x * x + normal.y * (y + 1) + normal.z * z + d < -radius) { return false; }
        }
        return true;
    }
    // The engine (WorldInteraction) decides when the action button inspects.
    function interact() {
        const lantern = !frozen && player ? nearbyLantern(player.position) : null;
        if (terrain.InteractionInspects(frozen, lantern !== null, near || nearWanderer, !!nearbyObject)) { playCharacterAction('inspect'); }
        if (dotnet) { dotnet.invokeMethodAsync('OnInteract', lantern); }
    }


    // ---------- Ruído de Perlin 2D (valor/gradiente) ----------
    const lerp = (a, b, t) => a + (b - a) * t;

    let terrain;
    function terrainHeight(x, z) { return terrain.Height(x, z); }

    // ---------- Cena ----------
    function skyDome() {
        const sky = BABYLON.MeshBuilder.CreateSphere('sky', { diameter: 180, segments: 12, sideOrientation: BABYLON.Mesh.BACKSIDE }, scene);
        sky.infiniteDistance = true;
        sky.isPickable = false;
        const texture = new BABYLON.DynamicTexture('skyTex', { width: 64, height: 512 }, scene, false);
        const ctx = texture.getContext();
        const grad = ctx.createLinearGradient(0, 0, 0, 512);
        grad.addColorStop(0, '#31619e');
        grad.addColorStop(0.45, '#7aa3cc');
        grad.addColorStop(0.72, '#b6c9dc');
        grad.addColorStop(1, '#d5dfe8');
        ctx.fillStyle = grad;
        ctx.fillRect(0, 0, 64, 512);
        // Nuvens translúcidas distribuídas na faixa do horizonte.
        for (let i = 0; i < 46; i++) {
            const cx = Math.random() * 64;
            const cy = 60 + Math.random() * 230;
            const s = 5 + Math.random() * 13;
            ctx.fillStyle = 'rgba(255,255,255,' + (0.10 + Math.random() * 0.22).toFixed(2) + ')';
            ctx.beginPath();
            ctx.ellipse(cx, cy, s, s * 0.42, 0, 0, Math.PI * 2);
            ctx.fill();
        }
        texture.update(false);
        const mat = new BABYLON.StandardMaterial('skyMat', scene);
        mat.disableLighting = true;
        mat.emissiveTexture = texture;
        mat.diffuseColor = new BABYLON.Color3(0, 0, 0);
        mat.specularColor = new BABYLON.Color3(0, 0, 0);
        mat.fogEnabled = false;
        sky.material = mat;
        return mat;
    }

    // ---------- Texturas procedurais com cache OPFS (game.assets) ----------
    // A geração (loops de pixels) é o custo real de CPU; o artefato pronto (RGBA e,
    // quando existe, o heightmap _h) é cacheado por SHA-256 de {build, nome, tamanho}:
    // a primeira visita gera e grava, as seguintes carregam prontas (warm no init).
    // Sem OPFS — ou com cache corrompido — gera como antes: o cache é pura otimização.
    const texCache = new Map();   // nome -> { size, rgba, h }
    const texWarm = { bark: 128, foliage: 128, rock: 128, grass: 128 };

    function applyTextureData(name, size, data) {
        const tex = new BABYLON.DynamicTexture(name, { width: size, height: size }, scene, true);
        tex.getContext().putImageData(new ImageData(data.rgba, size, size), 0, 0);
        tex.update(true);
        if (data.h) { tex._h = data.h; }
        return tex;
    }

    function proceduralTexture(name, size, generate) {
        let data = texCache.get(name);
        if (!data) {
            data = generate(size);
            texCache.set(name, data);
            if (G.game && G.game.assets) { G.game.assets.saveTex(name, size, data.rgba, data.h); }
        }
        return applyTextureData(name, size, data);
    }

    async function warmTextures() {
        if (!(G.game && G.game.assets && G.game.assets.report().opfs)) { return; }
        for (const name of Object.keys(texWarm)) {
            if (texCache.has(name)) { continue; }
            const hit = await game.assets.loadTex(name, texWarm[name]);
            if (hit && hit.rgba.length === texWarm[name] * texWarm[name] * 4) {
                texCache.set(name, { size: hit.size, rgba: hit.rgba, h: hit.h });
            }
        }
    }

    // ---------- Terreno em chunks (F2) + edição de superfície (F4) ----------
    // Mundo dividido em chunks de 32 m (malha própria, criada na fila com orçamento por
    // frame): rebuilds locais ao editar, costura invisível (alturas e normais amostradas
    // do MESMO gerador nas coordenadas de mundo — anel extra cobre as normais de borda)
    // e cache OPFS por chunk do TERRENO BASE. As ops sculpt/paint do servidor (journal)
    // são reaplicadas em memória a cada visita, depois do mapa chegar.
    const CHUNK = 32, CHUNK_SUB = 64;
    const CHUNK_VIEW = 2;                  // janela 5×5 ao redor do jogador (streaming F3)
    const chunkMap = new Map();            // "cx,cz" -> { mesh, cx, cz }
    let hasSoilCuts = false;
    let editsAppliedRev = -1;              // revisão do servidor já refletida no terreno

    // The engine (WorldEditJournal) keeps the surface edits (sculpts, paints, carves, tunnels), applies them to the
    // surface and reports the dirtied brushes; this file rebuilds the chunks they touch. Cached flags avoid a call per
    // frame: worldHasGeometry (sculpts, carves or tunnels) and worldHasTunnels.
    let worldHasGeometry = false, worldHasTunnels = false;
    let paletteDirty = false;
    const SOIL_RADIUS = 1;
    const collectedIds = new Set();
    function surfaceResourceId(kind, op) { return kind + ':' + (op.rev ?? [op.x, op.z, op.r].join(',')); }

    // After the engine applied geometry edits: the camera geometry changed and the cached flags follow the journal.
    function syncTerrainEdits() {
        cameraGeometryRevision++;
        [worldHasGeometry, worldHasTunnels] = Array.from(terrain.WorldEditState(), Boolean);
    }

    function syncPalette() {
        if (!paletteDirty) { return; }
        terrain.SyncWorldPaints(Array.from(collectedIds));
        paletteDirty = false;
    }

    function chunkKey(cx, cz) { return cx + ',' + cz; }

    const BASE_MESH_VERTICES = (CHUNK_SUB + 1) ** 2;
    const BASE_MESH_INDICES = CHUNK_SUB * CHUNK_SUB * 6;
    const BASE_MESH_BYTES = (3 + BASE_MESH_VERTICES * 8 + BASE_MESH_INDICES) * 4;
    const CHUNK_CACHE_WAIT_MS = 250;

    function usesBaseMesh() {
        return !hasSoilCuts && !worldHasGeometry;
    }

    async function loadBaseMesh(cx, cz) {
        const key = await assetsReal.digest(['terrain-mesh-v1', cx, cz]);
        const cached = await assetsReal.load(key, false);
        const part = cached?.parts[0];
        if (cached?.meta.kind !== 'terrain-mesh' || cached.meta.cx !== cx || cached.meta.cz !== cz ||
            cached.parts.length !== 1 || part?.byteLength !== BASE_MESH_BYTES) return null;
        const [vertices, indices, cells] = new Uint32Array(part, 0, 3);
        if (vertices !== BASE_MESH_VERTICES || indices !== BASE_MESH_INDICES || cells !== 0) return null;
        const bytes = new Uint8Array(part);
        return await sha256Hex(bytes) === cached.meta.sha256 ? bytes : null;
    }

    async function saveBaseMesh(cx, cz, bytes) {
        const key = await assetsReal.digest(['terrain-mesh-v1', cx, cz]);
        const sha256 = await sha256Hex(bytes);
        await assetsReal.save(key, { kind: 'terrain-mesh', cx, cz, sha256, parts: [bytes.byteLength] }, [bytes]);
    }

    const CHUNK_TEX = 128;   // 0,25 m por texel útil
    const DETAIL_TEX = 512;
    const PALETTE_GUTTER = 4;
    const DETAIL_GUTTER = PALETTE_GUTTER * DETAIL_TEX / CHUNK_TEX;
    const MATERIAL_TILE = DETAIL_TEX / 8;   // uma repetição a cada 4 m, alinhada entre chunks
    let groundMaterials = [], lawnSurface, dirtSurface;
    async function loadGroundMaterials() {
        lawnSurface = new BABYLON.Texture(assetUrl('terrain/lawn.webp?v=' + encodeURIComponent(host.build)), scene);
        dirtSurface = new BABYLON.Texture(assetUrl('terrain/path-stony.webp?v=' + encodeURIComponent(host.build)), scene);
        lawnSurface.anisotropicFilteringLevel = dirtSurface.anisotropicFilteringLevel = 8;
        try {
            const tiles = await Promise.all(['grass', 'dirt'].map(async name => {
                const url = assetUrl('terrain/' + name + '.webp?v=' + encodeURIComponent(host.build));
                const response = await fetch(url);
                if (!response.ok) { throw new Error(name + ': HTTP ' + response.status); }
                return createImageBitmap(await response.blob(), {
                    resizeWidth: MATERIAL_TILE, resizeHeight: MATERIAL_TILE, resizeQuality: 'high'
                });
            }));
            const size = DETAIL_TEX + 2 * DETAIL_GUTTER;
            const blend = engine.createCanvas(size, size).getContext('2d');
            const patterns = tiles.map(tile => blend.createPattern(tile, 'repeat'));
            const paletteSize = CHUNK_TEX + 2 * PALETTE_GUTTER;
            const palette = engine.createCanvas(paletteSize, paletteSize).getContext('2d');
            if (!palette || patterns.some(pattern => !pattern)) { throw new Error('canvas de composição indisponível'); }
            terrainBlend = blend;
            terrainPalette = palette;
            groundMaterials = patterns;

            // Quem já apareceu recebe o acabamento pela mesma fila dos chunks novos.
            for (const ch of chunkMap.values()) {
                const id = 'textura ' + chunkKey(ch.cx, ch.cz);
                modelQueue.push({
                    timing: { id, queuedAt: Math.round(performance.now()), cpuMs: 0, steps: 0, maxStepMs: 0 },
                    work: (function* () {
                        yield { label: id, run: () => {
                            if (!ch.mesh.isDisposed()) { updateChunkTexture(ch.mesh.material, ch.cx, ch.cz); }
                        } };
                    })()
                });
            }
        } catch (error) {
            console.warn('[terreno] mantendo a textura procedural:', error.message);
        }
    }

    let terrainBlend = null, terrainPalette = null;

    // A resolução da imagem é independente da amostragem de paleta e relevo.
    function paintChunkTexture(tex, mat, cx, cz) {
        const ctx = tex.getContext();
        // As bordas usam texels dos dois lados da divisa, na mesma grade mundial.
        const samples = CHUNK_TEX + 2 * PALETTE_GUTTER;
        const detailed = groundMaterials.length > 0;
        syncPalette();
        const pixels = terrain.RasterizePalette(cx, cz, CHUNK_TEX, PALETTE_GUTTER, detailed);
        const planeSize = samples * samples * 4;
        const image = plane => new ImageData(
            new Uint8ClampedArray(pixels.buffer, pixels.byteOffset + plane * planeSize, planeSize), samples, samples);
        const img = image(0);
        if (detailed) {
            G.UltimaGroundLawn.paint(BABYLON, scene, mat, lawnSurface, dirtSurface, pixels.subarray(planeSize, planeSize * 2),
                pixels.subarray(planeSize * 2), samples, gardenGrass.footprints);
            const palette = terrainPalette.canvas;
            const size = terrainBlend.canvas.width;
            terrainPalette.putImageData(img, 0, 0);
            ctx.drawImage(palette, 0, 0, size, size);
            for (let i = 0; i < groundMaterials.length; i++) {
                terrainBlend.globalCompositeOperation = 'copy';
                terrainBlend.fillStyle = groundMaterials[i];
                terrainBlend.fillRect(0, 0, size, size);
                terrainPalette.putImageData(image(i + 1), 0, 0);
                terrainBlend.globalCompositeOperation = 'destination-in';
                terrainBlend.drawImage(palette, 0, 0, size, size);
                ctx.drawImage(terrainBlend.canvas, 0, 0);
            }
        } else {
            ctx.putImageData(img, 0, 0);
        }
        tex.update(false);
    }

    function updateChunkTexture(mat, cx, cz) {
        const center = groundMaterials.length ? DETAIL_TEX : CHUNK_TEX;
        const gutter = groundMaterials.length ? DETAIL_GUTTER : PALETTE_GUTTER;
        const size = center + 2 * gutter;
        const previous = mat.diffuseTexture;
        if (previous && previous.getSize().width === size) {
            paintChunkTexture(previous, mat, cx, cz);
            return;
        }
        const tex = new BABYLON.DynamicTexture('chunkTex-' + chunkKey(cx, cz), { width: size, height: size }, scene, true);
        tex.wrapU = tex.wrapV = BABYLON.Texture.CLAMP_ADDRESSMODE;
        tex.uScale = tex.vScale = center / size;
        tex.uOffset = tex.vOffset = gutter / size;
        tex.anisotropicFilteringLevel = 8;
        paintChunkTexture(tex, mat, cx, cz);
        mat.diffuseTexture = tex;
        if (previous) { previous.dispose(); }
    }

    // The engine (WorldLighting) chooses the ground emissive colour and the wet glint.
    function applyGroundLight(mat) {
        const g = groundLight ??= Array.from(terrain.GroundLight());
        mat.emissiveColor.set(g[0], g[1], g[2]);
        mat.specularColor.set(g[3], g[3], g[3]);
    }

    function chunkMaterial(cx, cz) {
        const mat = new BABYLON.StandardMaterial('groundMat-' + chunkKey(cx, cz), scene);
        mat.diffuseColor.set(0.57, 0.57, 0.57);
        mat.specularPower = 48;
        applyGroundLight(mat);
        updateChunkTexture(mat, cx, cz);
        return mat;
    }

    // O módulo C# entrega a malha em um bloco binário. O Babylon consome
    // as vistas tipadas no próprio contexto que executa o renderizador.
    let rebuildExcavation;
    function buildChunkMesh(cx, cz, mesh = null, cached = null) {
        const newChunk = mesh === null;
        mesh ??= new BABYLON.Mesh('ground-' + chunkKey(cx, cz), scene);
        cameraGeometryRevision++;
        const base = usesBaseMesh();
        const fromCache = base && cached;
        const bytes = fromCache || terrain.Build(cx, cz);
        // Build registers its own mesh; a cached mesh is registered so the engine knows the drawn ground.
        if (fromCache) terrain.RememberChunkMesh(cx, cz, bytes);
        const words = new Uint32Array(bytes.buffer, bytes.byteOffset, bytes.byteLength / 4);
        const values = new Float32Array(bytes.buffer, bytes.byteOffset, words.length);
        const [vertices, count, cellCount] = words;
        const indexStart = 3 + vertices * 8;
        const vd = new BABYLON.VertexData();
        vd.positions = values.subarray(3, 3 + vertices * 3);
        vd.normals = values.subarray(3 + vertices * 3, 3 + vertices * 6);
        vd.uvs = values.subarray(3 + vertices * 6, indexStart);
        const indices = words.subarray(indexStart, indexStart + count);
        vd.indices = vertices > 65535 ? indices : Uint16Array.from(indices);
        const volume = worldHasTunnels && terrain.HasVolume(cx, cz);
        mesh.metadata = { volume, terrainPositions: vd.positions, terrainIndices: cellCount ? indices : null,
            terrainCells: cellCount ? words.subarray(indexStart + count) : null,
            meshSource: fromCache ? 'opfs' : 'generated' };
        vd.applyToMesh(mesh, true);
        rebuildExcavation ??= G.createGardenExcavation(BABYLON, scene, trackGatherable);
        rebuildExcavation(mesh, base ? [] : terrain.ExcavationFeatures(cx, cz));
        mesh.refreshBoundingInfo();
        if (newChunk && base && !fromCache && assetsReal?.report().opfs) {
            void saveBaseMesh(cx, cz, bytes).catch(() => {});
        }
        return mesh;
    }

    // Terreno em streaming (F3): janela de chunks ao redor do jogador na fila orçada;
    // chunks distantes são descartados (o cache OPFS devolve os conhecidos na volta).
    let lastEnsureKey = '';
    const queuedChunks = new Set();
    let chunkCenterX = 0, chunkCenterZ = 0;
    function enqueueChunkBuild(cx, cz) {
        const key = chunkKey(cx, cz);
        if (queuedChunks.has(key)) { return; }
        queuedChunks.add(key);
        if (!usesBaseMesh() || !assetsReal?.report().opfs) {
            queueChunkBuild(cx, cz, key);
            return;
        }
        // O prazo começa após o trabalho síncrono da cena. Uma leitura que
        // terminar enquanto o chunk ainda está na fila também pode ser usada.
        queueMicrotask(() => {
            let cached = null;
            let enqueued = false;
            const fallback = setTimeout(enqueue, CHUNK_CACHE_WAIT_MS);
            function enqueue() {
                if (enqueued) return;
                enqueued = true;
                clearTimeout(fallback);
                queueChunkBuild(cx, cz, key, () => cached);
            }
            loadBaseMesh(cx, cz).then(bytes => {
                cached = bytes;
                enqueue();
            }, enqueue);
        });
    }

    function queueChunkBuild(cx, cz, key, cachedMesh) {
        const label = 'chunk ' + key;
        modelQueue.push({
            terrainChunk: true,
            timing: { id: label, queuedAt: Math.round(performance.now()), cpuMs: 0, steps: 0, maxStepMs: 0 },
            work: (function* () {
                yield {
                    label: label,
                    run: function () {
                        queuedChunks.delete(key);
                        if (Math.abs(cx - chunkCenterX) > CHUNK_VIEW || Math.abs(cz - chunkCenterZ) > CHUNK_VIEW) { return; }
                        const mesh = buildChunkMesh(cx, cz, undefined, cachedMesh?.());
                        mesh.material = chunkMaterial(cx, cz);
                        mesh.receiveShadows = true;
                        mesh.isPickable = true;
                        chunkMap.set(key, { mesh: mesh, cx: cx, cz: cz });
                        gardenGrass?.invalidate(cx, cz, CHUNK);
                    }
                };
            })()
        });
        modelStatus.queue = modelQueue.length;
    }

    function ensureChunksAround(px, pz) {
        if (!scene) { return; }
        const ccx = Math.floor(px / CHUNK + 0.5), ccz = Math.floor(pz / CHUNK + 0.5);
        const key = ccx + ',' + ccz;
        if (key === lastEnsureKey) { return; }
        lastEnsureKey = key;
        chunkCenterX = ccx;
        chunkCenterZ = ccz;
        for (let dx = -CHUNK_VIEW; dx <= CHUNK_VIEW; dx++) for (let dz = -CHUNK_VIEW; dz <= CHUNK_VIEW; dz++) {
            if (!chunkMap.has(chunkKey(ccx + dx, ccz + dz))) { enqueueChunkBuild(ccx + dx, ccz + dz); }
        }
        for (const [k, ch] of Array.from(chunkMap)) {
            if (Math.abs(ch.cx - ccx) > CHUNK_VIEW + 1 || Math.abs(ch.cz - ccz) > CHUNK_VIEW + 1) {
                ch.mesh.dispose(false, true);
                chunkMap.delete(k);
                terrain.ForgetChunkMesh(ch.cx, ch.cz);
                cameraGeometryRevision++;
            }
        }
    }

    // (A paleta e o grão do chão vivem na textura de cada chunk — paintChunkTexture.)

    // ---------- Aplicação de edições e objetos plantados (F4/F6) ----------
    function applySurfaceEdit(op) {
        const brush = terrain.ApplyWorldEdit(JSON.stringify(op));
        if (!brush.length) { return false; }
        const geometry = brush[3] > 0;
        if (geometry) { syncTerrainEdits(); } else { paletteDirty = true; }
        refreshTouchedChunks(brush);
        if (op.mat === 'water' || geometry) { syncWaterDiscs(); }
        if (op.kind === 'sculpt' || op.kind === 'carve') { syncCarveRoofs(); }
        if (op.kind === 'carve') { syncCarveScenery(); }
        return true;
    }

    // Brushes come from the engine as [x, z, r, changes geometry] each; WorldEditJournal.TouchesChunk keeps the margin for
    // the texture filtering band and the slope sampling.
    function refreshTouchedChunks(brushes) {
        for (const ch of chunkMap.values()) {
            let touched = false, geometry = false;
            for (let i = 0; i < brushes.length; i += 4) {
                if (!terrain.WorldEditTouchesChunk(ch.cx, ch.cz, brushes[i], brushes[i + 1], brushes[i + 2])) continue;
                touched = true;
                geometry ||= brushes[i + 3] > 0;
            }
            if (touched) { refreshChunk(ch, geometry); }
        }
    }

    const queuedVolumeRefreshes = new Map();

    function refreshChunk(ch, geometryChanged) {
        if (geometryChanged && (ch.mesh.metadata?.volume ||
            (worldHasTunnels && terrain.HasVolume(ch.cx, ch.cz)))) {
            const key = chunkKey(ch.cx, ch.cz);
            if (queuedVolumeRefreshes.has(key)) return;
            queuedVolumeRefreshes.set(key, ch);
            const label = 'volume ' + key;
            modelQueue.push({
                terrainChunk: true,
                timing: { id: label, queuedAt: Math.round(performance.now()), cpuMs: 0, steps: 0, maxStepMs: 0 },
                work: (function* () {
                    yield { label, run: () => {
                        queuedVolumeRefreshes.delete(key);
                        if (chunkMap.get(key) === ch) rebuildChunk(ch, true);
                    } };
                })()
            });
            modelStatus.queue = modelQueue.length;
            return;
        }
        rebuildChunk(ch, geometryChanged);
    }

    function rebuildChunk({ mesh, cx, cz }, geometryChanged) {
        if (geometryChanged) {
            buildChunkMesh(cx, cz, mesh);
            clearGroundPreview();
        }
        gardenGrass?.invalidate(cx, cz, CHUNK);
        updateChunkTexture(mesh.material, cx, cz);
    }

    let gardenWater;
    function syncWaterDiscs() { gardenWater?.sync(JSON.parse(terrain.WorldWaterPaints())); }

    const updateDistantWind = G.UltimaCanopy.createLegacyWind(
        () => [], () => glbRegistry);

    // A malha do terreno forma o poço. Só salas abaixo de todo o entorno recebem teto.
    const carveRoofs = [];
    let carveRock = null;
    function syncCarveRoofs() {
        cameraGeometryRevision++;
        cameraObstaclesDirty = true;
        for (const roof of carveRoofs.splice(0)) { roof.dispose(); }
        for (const op of JSON.parse(terrain.WorldCarves())) {
            const segments = 24;
            if (!terrain.CanCoverCarve(op.x, op.z, op.r, op.y1)) { continue; }
            if (!carveRock) {
                carveRock = new BABYLON.StandardMaterial('carve-rock', scene);
                carveRock.disableLighting = true;
                carveRock.emissiveTexture = modelTextures.rock || (modelTextures.rock = makeRockTexture());
            }
            const roof = BABYLON.MeshBuilder.CreateCylinder('carve-ceil', { height: 0.5, diameter: op.r * 2, tessellation: segments }, scene);
            roof.position.set(op.x, op.y1 + 0.25, op.z);
            roof.material = carveRock;
            roof.isPickable = false;
            trackGatherable(roof, surfaceResourceId('roof', op), 'material.rock', false);
            carveRoofs.push(roof);
        }
    }

    // A base sólida acompanha a instância, inclusive quando uma escavação a oculta.
    const obstacles = new Map();
    let collidersDirty = false, stepSurfacesDirty = true;
    let colliderLabels = [];

    function syncColliders() {
        if (!collidersDirty) { return; }
        const values = [];
        colliderLabels = [];
        for (const [mesh, obstacle] of obstacles) {
            if (!mesh.isEnabled()) { continue; }
            const labelIndex = colliderLabels.push(obstacle.label) - 1;
            for (const { x, z, radius } of obstacle.circles) {
                values.push(x, z, radius, obstacle.minY, obstacle.maxY, labelIndex);
            }
        }
        terrain.SetColliders(new Float64Array(values));
        collidersDirty = false;
        cameraGeometryRevision++;
        cameraObstaclesDirty = true;
    }
    // The engine (WorldObstacleRules) decides what blocks and turns the measured mesh into collision circles.
    function trackObstacle(mesh, proto, label, fixedRadius, footprint) {
        const bounds = proto.getBoundingInfo().boundingBox;
        const halfX = footprint?.x ?? bounds.extendSize.x * Math.abs(mesh.scaling.x);
        const halfZ = footprint?.z ?? bounds.extendSize.z * Math.abs(mesh.scaling.z);
        const minY = mesh.position.y + bounds.minimum.y * mesh.scaling.y;
        const maxY = mesh.position.y + bounds.maximum.y * mesh.scaling.y;
        const values = terrain.ObstacleCircles(mesh.position.x, mesh.position.z, mesh.rotation.y, halfX, halfZ, minY, maxY, fixedRadius || 0);
        if (!values.length) { return; }
        const circles = [];
        for (let i = 0; i < values.length; i += 3) circles.push({ x: values[i], z: values[i + 1], radius: values[i + 2] });
        mesh.computeWorldMatrix(true);
        const { minimumWorld, maximumWorld } = mesh.getBoundingInfo().boundingBox;
        const tracked = obstacles.has(mesh);
        obstacles.set(mesh, { circles, minY, maxY, minimumWorld, maximumWorld, label, proto, fixedRadius, footprint });
        collidersDirty = stepSurfacesDirty = true;
        if (!tracked) mesh.onDisposeObservable.addOnce(() => {
            obstacles.delete(mesh);
            collidersDirty = stepSurfacesDirty = true;
        });
    }

    function trackGlbObstacle(mesh, proto, id, planted = false) {
        const label = terrain.ObstacleLabel(id, planted);
        if (!label) { return; }
        const trunkScale = terrain.ObstacleTrunkScale(id);
        const trunk = trunkScale > 0 ? { x: trunkScale * Math.abs(mesh.scaling.x), z: trunkScale * Math.abs(mesh.scaling.z) } : null;
        trackObstacle(mesh, proto, label, 0, trunk);
    }

    const cameraRay = new BABYLON.Ray(BABYLON.Vector3.Zero(), BABYLON.Vector3.Zero());
    const orbitEye = BABYLON.Vector3.Zero();
    let cameraClearance = 0.28; // Replaced by the engine's PlayerCameraTrace.Clearance at startup.
    // Colisores são estáticos entre edições, construção/remoção de chunks e trocas de visibilidade.
    const cameraTrace = { from: BABYLON.Vector3.Zero(), to: BABYLON.Vector3.Zero(), revision: -1, limit: 0 };

    function playerFloor(x, z) {
        return worldHasTunnels && player
            ? terrain.VolumeFloor(x, z, player.position.y, playerBody.kneeHeight)
            : terrainHeight(x, z);
    }

    const cameraMeshes = [];
    const cameraSectorSize = 8;
    const cameraSector = { x: NaN, z: NaN, reach: 0, candidates: [] };
    function syncCameraObstacles() {
        cameraMeshes.length = 0;
        const bounds = [];
        function add(mesh) {
            if (!mesh.isEnabled()) { return; }
            const { minimumWorld: min, maximumWorld: max } = mesh.getBoundingInfo().boundingBox;
            cameraMeshes.push({ mesh, min, max });
            bounds.push(min.x, min.z, max.x, max.z);
        }
        for (const mesh of obstacles.keys()) { add(mesh); }
        for (const mesh of carveRoofs) {
            mesh.computeWorldMatrix(true);
            add(mesh);
        }
        terrain.SetCameraObstacles(new Float64Array(bounds), cameraClearance);
        cameraObstaclesDirty = false;
        cameraSector.x = NaN;
    }

    function cameraCandidates(from, length) {
        const x = Math.floor(from.x / cameraSectorSize + 0.5) * cameraSectorSize;
        const z = Math.floor(from.z / cameraSectorSize + 0.5) * cameraSectorSize;
        if (x !== cameraSector.x || z !== cameraSector.z || length > cameraSector.reach) {
            const reach = Math.ceil(length / cameraSectorSize) * cameraSectorSize;
            const margin = cameraSectorSize / 2 + reach;
            cameraSector.x = x;
            cameraSector.z = z;
            cameraSector.reach = reach;
            cameraSector.candidates = terrain.QueryCameraObstacles(x - margin, z - margin, x + margin, z + margin);
        }
        return cameraSector.candidates;
    }

    function traceWorld(from, to) {
        if (cameraTrace.revision === cameraGeometryRevision && cameraTrace.from.equals(from) && cameraTrace.to.equals(to)) {
            return cameraTrace.limit;
        }
        const direction = cameraRay.direction;
        to.subtractToRef(from, direction);
        const length = direction.length();
        direction.scaleInPlace(1 / length);
        cameraRay.origin.copyFrom(from);
        // Detect surfaces within clearance of the desired eye before the eye crosses them.
        const probeLength = length + cameraClearance;
        cameraRay.length = probeLength;

        if (cameraObstaclesDirty) { syncCameraObstacles(); }
        if (cameraMeshes.length) {
            for (const index of cameraCandidates(from, probeLength)) {
                const { mesh, min, max } = cameraMeshes[index];
                if (!cameraRay.intersectsBoxMinMax(min, max, cameraClearance)) { continue; }
                const hit = cameraRay.intersectsMesh(mesh);
                if (hit.hit && hit.distance < cameraRay.length) { cameraRay.length = hit.distance; }
            }
        }

        let distance = cameraRay.length;
        // The engine (PlayerCameraTrace) marches the drawn ground and tunnels from the nearest mesh hit.
        const limit = terrain.TraceCameraGround(from.x, from.y, from.z, direction.x, direction.y, direction.z,
            probeLength, distance, worldHasTunnels, player ? player.position.y : NaN);
        cameraTrace.from.copyFrom(from);
        cameraTrace.to.copyFrom(to);
        cameraTrace.revision = cameraGeometryRevision;
        cameraTrace.limit = Math.min(length, limit);
        return cameraTrace.limit;
    }

    function advanceCamera(delta, pad) {
        const lookX = frozen ? 0 : pad[4];
        const lookY = frozen ? 0 : pad[5];
        const { dx, dy, wheel } = camPending;
        const support = cameraFloor + (playerPosture?.[9] ?? 0);
        if (cameraFrame?.[7] && cameraFrame[8] === support && !lookX && !lookY && !dx && !dy && !wheel &&
            camera.alpha === cameraFrame[0] && camera.beta === cameraFrame[1] && camera.radius === cameraFrame[6]) {
            return;
        }
        cameraFrame = terrain.AdvanceCamera(camera.alpha, camera.beta, camera.radius, camera.upperRadiusLimit,
            delta, frozen, lookX, lookY, dx, dy, wheel, support);
        camera.alpha = cameraFrame[0];
        camera.beta = cameraFrame[1];
        zoomTarget = cameraFrame[2];
        camPending.dx = camPending.dy = camPending.wheel = 0;
    }

    const viewTarget = new BABYLON.Vector3();

    function applyCameraView(position) {
        camera.target.set(position.x, preview ? authored.camera.targetY : cameraFrame[8] + CAM_UP.y, position.z);
        if (cameraView === 0) {
            orbitEye.set(camera.target.x + cameraFrame[3], camera.target.y + cameraFrame[4], camera.target.z + cameraFrame[5]);
            camera.radius = preview ? cameraFrame[6] : Math.min(traceWorld(camera.target, orbitEye), cameraFrame[6]);
            return;
        }

        if (cameraView === 1) {
            const [eye, yaw] = terrain.FirstPersonView(position.y, camera.alpha, playerPosture?.[3] ?? 0, playerPosture?.[4] ?? 0);
            perspectiveCamera.position.set(position.x, eye, position.z);
            perspectiveCamera.rotation.set(cameraFrame[9], yaw, 0);
            return;
        }

        viewTarget.set(position.x, cameraFrame[8] + cameraFrame[11], position.z);
        orbitEye.set(viewTarget.x + cameraFrame[3], viewTarget.y + cameraFrame[4], viewTarget.z + cameraFrame[5]);
        const distance = BABYLON.Vector3.Distance(viewTarget, orbitEye);
        const fraction = Math.min(1, traceWorld(viewTarget, orbitEye) / Math.max(distance, .001));
        BABYLON.Vector3.LerpToRef(viewTarget, orbitEye, fraction, perspectiveCamera.position);
        perspectiveCamera.setTarget(viewTarget);
        perspectiveCamera.layerMask = terrain.HidesPlayerBody(distance * fraction) ? camera.layerMask & ~PLAYER_LAYER : camera.layerMask;
    }

    // The engine answers support queries from the uploaded obstacle triangles (PlayerStepSurfaces).
    function stepSurfaceAt(x, z, ground, yaw) {
        if (stepSurfacesDirty) syncStepSurfaces();
        return terrain.StepSurfaceAt(x, z, ground, yaw ?? NaN);
    }

    const stepPoint = new BABYLON.Vector3();
    function syncStepSurfaces() {
        const values = [];
        for (const [mesh, obstacle] of obstacles) {
            // Trees and other tall solids cannot be stepped on and would only add triangles.
            if (!mesh.isEnabled() || obstacle.maxY - obstacle.minY > 1.5) continue;
            const positions = mesh.getVerticesData(BABYLON.VertexBuffer.PositionKind), indices = mesh.getIndices();
            if (!positions || !indices) continue;
            const { minimumWorld: min, maximumWorld: max } = obstacle;
            values.push(min.x, max.x, min.z, max.z, obstacle.minY, obstacle.maxY, indices.length / 3);
            const world = mesh.computeWorldMatrix(true);
            for (const index of indices) {
                BABYLON.Vector3.TransformCoordinatesFromFloatsToRef(positions[index * 3], positions[index * 3 + 1],
                    positions[index * 3 + 2], world, stepPoint);
                values.push(stepPoint.x, stepPoint.y, stepPoint.z);
            }
        }
        terrain.SetStepSurfaces(new Float64Array(values));
        stepSurfacesDirty = false;
    }

    let nearbyObject = null, lanternInReach = false;
    function updateNearbyObject() {
        const { x, y, z } = player.position;
        const lantern = nearbyLantern(player.position) !== null;
        const label = lantern ? 'Luminária' : colliderLabels[terrain.NearbyObstacle(x, y, z)] ?? null;
        if (label !== nearbyObject || lantern !== lanternInReach) {
            nearbyObject = label;
            lanternInReach = lantern;
            dotnet.invokeMethodAsync('OnObjectNear', label, lantern);
        }
    }

    const gatherableMeshes = new Map();
    const palmContact = globalThis.createGardenPalmContact(BABYLON, () => terrain, () => gardenCarry.contactPoint());
    const gardenCarry = globalThis.createGardenCarry(BABYLON, {
        getEngine: () => terrain, getPlayer: () => player, getFloor: playerFloor, obstacles,
        slidePalms: frame => palmContact.slide(frame),
        suspendObstacle(mesh) {
            const obstacle = obstacles.get(mesh);
            if (obstacle) {
                obstacles.delete(mesh);
                collidersDirty = stepSurfacesDirty = true;
            }
            return obstacle;
        },
        restoreObstacle(mesh, obstacle) {
            if (!obstacle) return;
            // The original disposal callback still owns this mesh.
            obstacles.set(mesh, obstacle);
            trackObstacle(mesh, obstacle.proto, obstacle.label, obstacle.fixedRadius, obstacle.footprint);
        },
        notice: message => dotnet.invokeMethodAsync('OnBackpackStatus', message),
        getWorldTime: () => worldTimeAnchor ? worldTimeAnchor.epoch + performance.now() - worldTimeAnchor.monotonic : Date.now(),
        share: op => { if (typeof host.worldOp === 'function') host.worldOp(op); }
    });
    // The engine (WorldResourceLabels) names the item each garden object gives.
    function trackGatherable(mesh, id, asset, scattered, brush) {
        const resource = { id, asset, item: terrain.ResourceLabel(asset), scattered, brush };
        gatherableMeshes.set(mesh, resource);
        mesh.onDisposeObservable.addOnce(() => gatherableMeshes.delete(mesh));
        updateGatherableVisibility(mesh, resource);
        gardenCarry.register(mesh, resource);
    }

    function updateGatherableVisibility(mesh, resource) {
        const { x, z } = mesh.position;
        const cut = resource.scattered && !resource.carrying && !resource.detached && worldHasGeometry && terrain.WorldCutsScenery(x, z);
        const enabled = !cut && !collectedIds.has(resource.id);
        if (mesh.isEnabled(false) !== enabled) {
            mesh.setEnabled(enabled);
            if (obstacles.has(mesh)) { collidersDirty = stepSurfacesDirty = true; }
            if (carveRoofs.includes(mesh)) {
                cameraGeometryRevision++;
                cameraObstaclesDirty = true;
            }
        }
    }

    function syncCarveScenery() {
        for (const [mesh, resource] of gatherableMeshes) { updateGatherableVisibility(mesh, resource); }
    }

    function setCollectedResources(entries) {
        const newCuts = [];
        for (const entry of entries) {
            if (collectedIds.has(entry.id)) { continue; }
            collectedIds.add(entry.id);
            if (entry.id?.startsWith('water:')) { paletteDirty = true; }
            if (entry.kind === 'soil') {
                const cut = { x: entry.x, z: entry.z, r: SOIL_RADIUS, geometryChanged: true };
                terrain.AddDig(cut.x, cut.z);
                hasSoilCuts = true;
                cameraGeometryRevision++;
                newCuts.push(cut);
            } else if (entry.brush) {
                newCuts.push(entry.brush);
            }
        }
        syncCarveScenery();
        if (newCuts.length) {
            syncWaterDiscs();
            refreshTouchedChunks(newCuts.flatMap(cut => [cut.x, cut.z, cut.r, cut.geometryChanged ? 1 : 0]));
        }
    }

    function collectionTarget(sx, sy) {
        const hit = scene.pick(sx, sy, mesh => mesh.isEnabled() && (mesh.isVisible || mesh.metadata?.grassResource) &&
            ((gatherableMeshes.has(mesh) && !gatherableMeshes.get(mesh).carrying) || mesh.name.startsWith('ground-')));
        if (!hit?.hit || !hit.pickedPoint) { return null; }

        const point = hit.pickedPoint, origin = player.position;
        return {
            point,
            object: gatherableMeshes.get(hit.pickedMesh),
            reachable: terrain.CanCollect(point.x - origin.x, point.y - origin.y - CAM_UP.y, point.z - origin.z)
        };
    }

    function collectAt(sx, sy) {
        const hit = collectionTarget(sx, sy);
        if (!hit) { return; }
        const { point: p, object: target } = hit;
        let resource;
        if (target) {
            resource = { id: target.id, item: target.item, kind: 'object', brush: target.brush };
        } else {
            syncPalette();
            resource = { item: terrain.SoilItem(p.x, p.y, p.z), kind: 'soil', x: p.x, z: p.z };
        }
        // The engine (WorldInteraction) decides whether the click may collect.
        const refusal = terrain.CollectionRefusal(hit.reachable, collectedIds.has(resource.id));
        if (refusal) {
            dotnet.invokeMethodAsync('OnBackpackStatus', refusal);
            return;
        }
        const point = { x: p.x, z: p.z };
        playCharacterAction(target ? 'gather' : 'dig', point, { resource, point });
    }

    let collectionPointer = null;
    let nextPreviewAt = 0;
    let previewResourceId = null;
    let previewPoint = null;
    const previewObjects = [];
    const previewRings = [];
    const previewMaterials = new Map();

    function collectionGlow(opacityTexture, ground = false) {
        const key = ground ? 'terrain' : opacityTexture;
        if (previewMaterials.has(key)) { return previewMaterials.get(key); }
        const material = new BABYLON.StandardMaterial('collect-glow', scene);
        material.disableLighting = true;
        material.emissiveColor.set(0.95, 0.75, 0.20);
        material.alpha = ground ? 0.9 : 0.45;
        material.opacityTexture = opacityTexture;
        material.disableDepthWrite = true;
        material.zOffset = -2;
        material.zOffsetUnits = -2;
        material.backFaceCulling = !ground;
        previewMaterials.set(key, material);
        return material;
    }

    function clearObjectPreview() {
        for (const overlay of previewObjects) {
            const material = overlay.material;
            overlay.dispose();
            if (material instanceof BABYLON.MultiMaterial) { material.dispose(); }
        }
        previewObjects.length = 0;
        previewResourceId = null;
    }

    function highlightCollectionObject(id) {
        if (previewResourceId === id && previewObjects.every(mesh => !mesh.isDisposed())) { return; }
        clearObjectPreview();
        previewResourceId = id;
        const glowFor = original => collectionGlow(original?.opacityTexture ||
            (original?.diffuseTexture?.hasAlpha ? original.diffuseTexture : null) ||
            (original?.albedoTexture?.hasAlpha ? original.albedoTexture : null));
        for (const [mesh, resource] of gatherableMeshes) {
            if (resource.id !== id || !mesh.isEnabled() || !(mesh.isVisible || mesh.metadata?.grassResource)) { continue; }
            // Um Mesh independente compartilha o geometry buffer, mas só ilumina
            // a instância apontada, inclusive em árvores com várias partes.
            const source = mesh.sourceMesh || mesh;
            const overlay = source.clone('collect-preview:' + mesh.name, mesh, true);
            overlay.position.setAll(0);
            overlay.rotationQuaternion = null;
            overlay.rotation.setAll(0);
            overlay.scaling.setAll(1);
            overlay.isVisible = true;
            overlay.isPickable = false;
            const original = mesh.material;
            if (original instanceof BABYLON.MultiMaterial) {
                const multi = new BABYLON.MultiMaterial('collect-glow-parts', scene);
                multi.subMaterials = original.subMaterials.map(glowFor);
                overlay.material = multi;
            } else {
                overlay.material = glowFor(original);
            }
            previewObjects.push(overlay);
        }
    }

    // The engine (TerrainVisibleGround) interpolates the drawn chunk triangles.
    function visibleGroundHeight(x, z, exterior = false) {
        return terrain.VisibleGroundHeight(x, z, exterior, worldHasTunnels && player ? player.position.y : NaN);
    }

    function highlightCollectionGround(point) {
        if (previewPoint && BABYLON.Vector3.DistanceSquared(previewPoint, point) < 0.000025) { return; }
        previewPoint = point;
        function ringPath(radius) {
            return Array.from({ length: 64 }, (_, i) => {
                const angle = i * Math.PI / 32;
                const x = point.x + radius * Math.cos(angle);
                const z = point.z + radius * Math.sin(angle);
                return new BABYLON.Vector3(x, visibleGroundHeight(x, z) + 0.025, z);
            });
        }
        [SOIL_RADIUS, 0.10].forEach((radius, i) => {
            const pathArray = [ringPath(radius - 0.035), ringPath(radius)];
            if (!previewRings[i]) {
                const ring = BABYLON.MeshBuilder.CreateRibbon('collect-ring-' + i,
                    { pathArray, closePath: true, updatable: true }, scene);
                ring.material = collectionGlow(null, true);
                ring.isPickable = false;
                ring.alwaysSelectAsActiveMesh = true;
                previewRings[i] = ring;
            } else {
                BABYLON.MeshBuilder.CreateRibbon(null, { pathArray, closePath: true, instance: previewRings[i] }, scene);
                previewRings[i].setEnabled(true);
            }
        });
    }

    function clearGroundPreview() {
        if (!previewPoint) { return; }
        previewPoint = null;
        for (const ring of previewRings) { ring.setEnabled(false); }
    }

    function updateCollectionPreview(now) {
        if (!collectionPointer || now < nextPreviewAt) { return; }
        nextPreviewAt = now + 35;
        const hit = collectionTarget(...collectionPointer);
        if (!hit?.reachable) {
            clearGroundPreview();
            clearObjectPreview();
            return;
        }
        if (hit.object) {
            clearGroundPreview();
            highlightCollectionObject(hit.object.id);
        } else {
            clearObjectPreview();
            highlightCollectionGround(hit.point);
        }
    }

    function setCollectionPointer(point) {
        collectionPointer = buildMode === 'collect' ? point : null;
        if (!collectionPointer) {
            clearGroundPreview();
            clearObjectPreview();
        }
    }

    // Reaplica o journal e atualiza uma vez cada chunk tocado pelo estado anterior ou novo.
    function setWorldEdits(edits, revision) {
        if (revision !== undefined && revision === editsAppliedRev) { return; }
        if (revision !== undefined) { editsAppliedRev = revision; }
        const dirty = terrain.ReplaceWorldEdits(JSON.stringify(edits || []));
        paletteDirty = true;
        syncTerrainEdits();
        refreshTouchedChunks(dirty);
        syncWaterDiscs();
        syncCarveRoofs();
        syncCarveScenery();
        gardenCarry.setRelocations(edits);
    }

    const { applyPlacementOp, setPlacements, updateGardenLights, flushPendingPlacements, nearbyLantern } =
        globalThis.createWorldPlacements({
            getScene: () => scene, lookupAsset: asset => glbRegistry.get(asset),
            getAvatarPositions: () => [player.position, ...Array.from(remotes.values(), entry => entry.avatar.position)],
            getShadows: () => sceneShadows, terrainHeight, trackGlbObstacle, trackGatherable, getEngine: () => terrain
        });

    function applyWorldOp(op) {
        if (!op) return false;
        if (op.kind === 'place' || op.kind === 'remove' || op.kind === 'customize') return applyPlacementOp(op);
        if (op.rev !== undefined) { editsAppliedRev = op.rev; }
        if (op.kind === 'relocate') return gardenCarry.relocate(op);
        return applySurfaceEdit(op);
    }

    // ---------- Modo construção: cliques no terreno viram ops (F4/F6) ----------
    // The engine (WorldBuildTool) keeps the mode, its settings and the pending clicks; buildMode mirrors its mode.
    let buildMode = 'off';

    let tunnelGuide = null;
    function clearTunnelGuide() {
        tunnelGuide?.dispose();
        tunnelGuide = null;
    }

    function drawTunnelGuide(points) {
        clearTunnelGuide();
        if (!points.length) return;
        const path = points.map(p => new BABYLON.Vector3(p.x, p.y + 0.2, p.z));
        if (path.length === 1) path.push(path[0].add(new BABYLON.Vector3(0, 0.35, 0)));
        tunnelGuide = BABYLON.MeshBuilder.CreateLines('tunnel-guide', { points: path }, scene);
        tunnelGuide.color.set(1, 0.8, 0.33);
        tunnelGuide.isPickable = false;
    }

    function terrainClickImpl(sx, sy) {
        if (buildMode === 'off') {
            if (!player || frozen || preview || authored || characterRigs.get(player)?.action) return;
            const held = gardenCarry.groundLoad();
            if (gardenCarry.active() && !held) return;
            const hit = scene.pick(sx, sy, mesh => mesh.isEnabled() && mesh.isVisible && (mesh.isPickable || mesh === held) &&
                mesh.layerMask !== PLAYER_LAYER && (gardenCarry.canPick(mesh) || obstacles.has(mesh) || mesh.name.startsWith('ground-')));
            if (held) {
                if (hit?.pickedPoint && hit.pickedMesh === held)
                    terrain.AimGardenGrip(hit.pickedPoint.x - held.position.x, hit.pickedPoint.z - held.position.z, held.rotation.y);
                return;
            }
            if (hit?.pickedPoint && gardenCarry.canPick(hit.pickedMesh)) gardenCarry.toggle(hit);
            return;
        }
        if (!scene || typeof host.worldOp !== 'function') return;
        if (buildMode === 'collect') { collectAt(sx, sy); return; }
        const cid = 'c' + Math.random().toString(36).slice(2, 8);
        if (buildMode === 'remove') {
            const pick = scene.pick(sx, sy, function (m) { return !!(m && m.name && m.name.indexOf('place-') === 0); });
            const uid = pick && pick.hit ? pick.pickedMesh.name.slice(6) : null;
            if (uid) { host.worldOp({ action: 'remove', uid: uid, cid: cid }); }
            return;
        }
        const pick = scene.pick(sx, sy, function (m) { return !!(m && m.name && m.name.indexOf('ground-') === 0); });
        if (!pick || !pick.hit) { return; }
        const p = pick.pickedPoint;
        const answer = terrain.BuildClick(p.x, p.y, p.z);
        if (!answer) { return; }
        const { op, buildMode: label, guide } = JSON.parse(answer);
        if (guide) drawTunnelGuide(guide);
        if (op) host.worldOp({ ...op, cid });
        if (label && host.onBuildMode) host.onBuildMode(label);
    }

    function texturePixels(pixels, size, hasHeight = false) {
        const bytes = size * size * 4;
        return {
            rgba: new Uint8ClampedArray(pixels.buffer, pixels.byteOffset, bytes),
            h: hasHeight ? new Float32Array(pixels.buffer, pixels.byteOffset + bytes, size * size) : null
        };
    }

    function makeBumpTexture(srcTex, size, strength) {
        const key = size + ':' + strength;
        const normals = srcTex._normalPixels ??= new Map();
        let pixels = normals.get(key);
        if (!pixels) {
            const height = srcTex._h;
            const bytes = new Uint8Array(height.buffer, height.byteOffset, height.byteLength);
            pixels = texturePixels(terrain.RasterizeBump(bytes, size, strength), size);
            normals.set(key, pixels);
        }
        return applyTextureData('bump-' + srcTex.name, size, pixels);
    }

    const meshEffects = { jitter: 0, flute: 1, ao: 2 };
    function applyMeshEffects(mesh, modifiers) {
        const effects = [];
        let movesVertices = false;
        for (const mod of modifiers) {
            const effect = meshEffects[mod.kind];
            if (effect === undefined) { continue; }
            effects.push(effect, mod.amount, mod.seed);
            movesVertices ||= effect !== 2;
        }
        if (!effects.length) { return; }
        const raw = mesh.getVerticesData(BABYLON.VertexBuffer.PositionKind);
        if (!raw?.length) { return; }
        const positions = raw instanceof Float32Array ? raw : Float32Array.from(raw);
        const bytes = new Uint8Array(positions.buffer, positions.byteOffset, positions.byteLength);
        const result = terrain.PrepareMesh(bytes, new Float64Array(effects));
        if (movesVertices) {
            mesh.updateVerticesData(BABYLON.VertexBuffer.PositionKind,
                new Float32Array(result.buffer, result.byteOffset, positions.length));
        }
        if (result.byteLength > positions.byteLength) {
            mesh.setVerticesData(BABYLON.VertexBuffer.ColorKind,
                new Float32Array(result.buffer, result.byteOffset + positions.byteLength, positions.length / 3 * 4));
        }
    }

    function makeBarkTexture() {
        return proceduralTexture('bark', 128, size => texturePixels(terrain.RasterizeBark(size), size, true));
    }

    function makeFoliageTexture() {
        return proceduralTexture('foliage', 128, size => texturePixels(terrain.RasterizeFoliage(size), size));
    }

    function makeRockTexture() {
        return proceduralTexture('rock', 128, size => texturePixels(terrain.RasterizeRock(size), size, true));
    }

    function makeGrassTexture() {
        const tex = proceduralTexture('grass', 128, function (N) {
            const canvas = (typeof OffscreenCanvas !== 'undefined') ? new OffscreenCanvas(N, N) : document.createElement('canvas');
            canvas.width = N; canvas.height = N;
            const ctx = canvas.getContext('2d');
            ctx.clearRect(0, 0, N, N);
            const rand = mulberry32(1751);
            const tips = ['#9ab359', '#788d41', '#afb968', '#879749'];
            for (let i = 0; i < 23; i++) {
                const x = 24 + rand() * (N - 48);
                const height = 34 + rand() * 63;
                const bend = (rand() - 0.5) * 46;
                const width = 3 + rand() * 4;
                const tint = ctx.createLinearGradient(0, N, 0, N - height);
                tint.addColorStop(0, '#39451d');
                tint.addColorStop(0.42, '#667a38');
                tint.addColorStop(1, tips[i % tips.length]);
                ctx.fillStyle = tint;
                ctx.beginPath();
                ctx.moveTo(x - width / 2, N);
                ctx.quadraticCurveTo(x + bend * 0.18, N - height * 0.62, x + bend, N - height);
                ctx.quadraticCurveTo(x + bend * 0.60, N - height * 0.55, x + width / 2, N);
                ctx.fill();
            }
            return { rgba: ctx.getImageData(0, 0, N, N).data, h: null };
        });
        tex.hasAlpha = true;
        return tex;
    }

    // Tufo de grama: dois planos cruzados com lâminas desenhadas (transparência).
    function buildGrassPatch() {
        const quad = BABYLON.MeshBuilder.CreatePlane('grassQuad', { width: 0.8, height: 0.45 }, scene);
        const mat = new BABYLON.StandardMaterial('grassMat', scene);
        mat.diffuseTexture = makeGrassTexture();
        mat.useAlphaFromDiffuseTexture = true;
        mat.specularColor = new BABYLON.Color3(0, 0, 0);
        mat.backFaceCulling = false;
        quad.material = mat;
        quad.position.y = 0.225;
        const q2 = quad.clone('grassQuad2');
        q2.rotation.y = Math.PI / 2;
        const merged = BABYLON.Mesh.MergeMeshes([quad, q2], true, true, undefined, false, true);
        merged.isVisible = false;
        merged.isPickable = false;
        return merged;
    }

    // Árvores: espalha instâncias de um modelo carregado (descritor C#). Todas as partes do
    // modelo têm origem no ponto de apoio (chão) e recebem a mesma escala, então o encaixe
    // entre tronco e copa garantido pelo Ultima.Models.Core se mantém em qualquer tamanho.
    // Resumível: cada chamada coloca até "n" árvores e devolve true ao terminar, para a fila
    // de modelos espalhar em lotes sem estourar o orçamento do frame.
    // The engine (TerrainScatterPlan) sets the seed, budget and limits; opts fields left out become NaN (unset).
    function scatterPlan(kind, seedId, count, opts = {}) {
        const n = value => (value === undefined || value === null ? NaN : Number(value));
        return Array.from(terrain.ScatterPlan(kind, seedId, n(count), n(opts.minR), n(opts.maxAlt), n(opts.maxSlope),
            n(opts.minScale), n(opts.maxScale), n(opts.sink)));
    }

    function makeScatterPlacer(plan, place) {
        const [seed, total, budget, minR, maxAlt, maxSlope, minScale, maxScale, sink, tree, workshop] = plan;
        let state = seed, remaining = budget, placed = 0;
        return function (batch) {
            const values = terrain.ScatterBatch(state, Math.min(batch, total - placed), remaining, tree === 1, workshop === 1,
                NPC_POSITION.x, NPC_POSITION.z, minR, maxAlt, maxSlope, minScale, maxScale, sink);
            state = values[0];
            remaining = values[1];
            const last = 3 + values[2] * 6;
            for (let i = 3; i < last; i += 6) {
                place(values, i, placed++);
            }
            return placed >= total || remaining <= 0;
        };
    }

    function applyScatterTransform(instance, values, i) {
        instance.position.set(values[i], values[i + 1], values[i + 2]);
        instance.scaling.set(values[i + 3], values[i + 4], values[i + 3]);
        instance.rotation.y = values[i + 5];
    }

    function makeTreePlacer(protos, sink, count, radius) {
        for (const proto of protos) gardenCanopy?.register(proto);
        return makeScatterPlacer(scatterPlan('tree', 'tree.pine', count, { sink }),
            (values, i, placed) => {
                for (const proto of protos) {
                    const inst = proto.createInstance(proto.name.replace('model-', 'tree-') + '-' + placed);
                    applyScatterTransform(inst, values, i);
                    trackGatherable(inst, 'pine:' + placed, 'tree.pine', true);
                    if (proto === protos[0]) { trackObstacle(inst, proto, 'Pinheiro', radius * values[i + 3]); }
                }
            });
    }

    // ---------- Renderizador genérico de modelos (descritores do Ultima.Models.Core) ----------
    const modelTextures = {};
    const textureMakers = { bark: makeBarkTexture, foliage: makeFoliageTexture, rock: makeRockTexture, grass: makeGrassTexture };

    function modelMaterial(def, texture, bump) {
        const mat = new BABYLON.StandardMaterial('mat-' + def.id + '-' + Math.random().toString(36).slice(2, 6), scene);
        if (texture) {
            mat.diffuseTexture = texture;
            if (bump) { mat.bumpTexture = bump; bump.level = 1.1; }
            if (def.uScale && def.uScale !== 1) { mat.diffuseTexture.uScale = def.uScale; }
            if (def.texture === 'grass') { mat.useAlphaFromDiffuseTexture = true; mat.backFaceCulling = false; }  // lâminas com alfa nos dois lados
        }
        mat.diffuseColor = new BABYLON.Color3(def.color[0], def.color[1], def.color[2]);
        mat.emissiveColor = new BABYLON.Color3(def.emissive[0], def.emissive[1], def.emissive[2]);
        if (def.texture === 'foliage' || def.texture === 'grass') {
            // Preenchimento discreto para manter as lâminas e agulhas legíveis na sombra.
            mat.emissiveColor.addInPlace(new BABYLON.Color3(0.035, 0.065, 0.025));
        }
        mat.specularColor = new BABYLON.Color3(def.specular, def.specular, def.specular);
        return mat;
    }

    // Cria um protótipo invisível de UM grupo do descritor (origem = chão do modelo).
    // Um grupo por passo: a fila de modelos corta o trabalho pelo orçamento do frame.
    function buildModelGroup(desc, g, mats) {
        const meshes = g.parts.map((p) => {
            let mesh;
            if (p.shape === 'cylinder') { mesh = BABYLON.MeshBuilder.CreateCylinder(p.id, { diameterBottom: p.diameterBottom, diameterTop: p.diameterTop, height: p.height, tessellation: p.tessellation }, scene); }
            else if (p.shape === 'capsule') { mesh = BABYLON.MeshBuilder.CreateCapsule(p.id, { height: p.height, radius: (p.diameterBottom || p.diameter || 0) / 2, subdivisions: p.subdivisions || 4, tessellation: p.crowdSides }, scene); }
            else if (p.shape === 'icosphere') { mesh = BABYLON.MeshBuilder.CreateIcoSphere(p.id, { radius: p.diameter / 2, subdivisions: p.subdivisions }, scene); }
            else if (p.shape === 'sphere') { mesh = BABYLON.MeshBuilder.CreateSphere(p.id, { diameter: p.diameter, segments: p.tessellation }, scene); }
            else if (p.shape === 'plane') {
                // Plano vertical (vegetação com alfa); depth > width marca o plano cruzado a 90°.
                mesh = BABYLON.MeshBuilder.CreatePlane(p.id, { width: Math.max(p.width || 1, p.depth || 0), height: p.height }, scene);
                if (p.depth > p.width) { mesh.rotation.y = Math.PI / 2; mesh.bakeCurrentTransformIntoVertices(); }
            }
            else { mesh = BABYLON.MeshBuilder.CreateBox(p.id, { width: p.width || 1, height: p.height, depth: p.depth || 1 }, scene); }
            // Escala não uniforme (ex.: sapatos achatados): embutida nos vértices em
            // torno do centro, então a base efetiva desce scaleY·altura/2 abaixo dele.
            const sy = p.scaleY || 1;
            mesh.position.set(p.x, p.baseY + p.height / 2 * sy, p.z);   // descritor posiciona pela base
            if (p.scaleX || p.scaleY || p.scaleZ) {
                mesh.scaling.set(p.scaleX || 1, sy, p.scaleZ || 1);
                mesh.bakeCurrentTransformIntoVertices();
            }
            return mesh;
        });
        const merged = meshes.length === 1 ? meshes[0] : BABYLON.Mesh.MergeMeshes(meshes, true, true, undefined, false, true);
        if (meshes.length === 1) { merged.bakeCurrentTransformIntoVertices(); }
        merged.name = 'model-' + desc.id + '-' + g.id;
        applyMeshEffects(merged, g.modifiers);
        merged.material = mats[g.material];
        merged.isVisible = false;
        if (g.castShadow && sceneShadows) { sceneShadows.addShadowCaster(merged); }
        return merged;
    }

    const modelRegistry = new Map();
    const crowdCount = Math.floor(Math.max(0, Math.min(300, Number(new URL(host.pageBase).searchParams.get('crowd')) || 0)));
    let crowd = null, crowdError = null;

    function buildCrowdGroup(desc, name, material) {
        const group = desc.groups.find(group => group.id === name);
        const parts = group.parts.map(part => ({ ...part, subdivisions: 1, tessellation: 4, crowdSides: 6 }));
        return buildModelGroup(desc, { ...group, parts, castShadow: false }, { [group.material]: material });
    }

    function updateCrowd(delta) {
        if (!crowd && !crowdError) {
            const entries = ['character.villager', 'character.wanderer'].map(id => modelRegistry.get(id));
            if (!entries.every(entry => entry?.desc.crowdWalk?.version === 1)) { return; }
            try {
                crowd = G.UltimaCrowd.create(scene, crowdCount, entries, buildCrowdGroup, terrain);
            } catch (error) {
                crowdError = String(error.message || error);
                console.warn('[multidão]', crowdError);
                return;
            }
        }
        crowd?.update(camera, delta);
    }
    const modelStatus = { loaded: [], placeholders: [], errors: [], log: [], queue: 0, timings: [] };
    // Entidades (jogador, Guardiã, remotos) que esperam um modelo chegar do carregador C#.
    const modelAwaiters = new Map();   // id do modelo -> [{ make, apply, fallback }]
    const characterRigs = new Map();
    let rigRenderer;

    // Instancia um modelo registrado como root único (TransformNode) com origem nos pés:
    // cada grupo vira clone visível filho do root. Se o modelo ainda não chegou, entra na
    // fila e usa o fallback JS imediatamente; quando o modelo chega, o fallback é
    // substituído. makeFallback deve devolver uma malha já posicionada (centro na origem).
    function spawnFromModel(modelId, name, groundPos, rotationY, makeFallback, castsShadow = true, anatomy = null, body = null) {
        const root = new BABYLON.TransformNode(name, scene);
        root.position.copyFrom(groundPos);
        root.rotation.y = rotationY || 0;
        const rig = rigRenderer.create(root, modelId === 'character.guardian', castsShadow, anatomy, body);
        characterRigs.set(root, rig);
        const entry = { root, rig, onFallback: null };
        root.onDisposeObservable.addOnce(() => {
            characterRigs.delete(root);
            disposeCharacterFallback(entry);
            setCharacterShadows(rig, false);
            for (const material of rig.fallbackLegMaterials) { material.dispose(); }
        });
        if (modelRegistry.has(modelId) && !modelRegistry.get(modelId).placeholder) {
            attachCharacterModel(modelId, entry);
        } else {
            const fallback = makeFallback();   // malha centrada, y local já definido
            fallback.parent = rig.legs.length ? rig.upper : root;
            if (rig.legs.length) { fallback.position.y -= body?.hipHeight ?? HIP_HEIGHT; }
            entry.onFallback = fallback;
            trackCharacterShadow(rig, fallback);
            if (!modelRegistry.has(modelId)) {
                const list = modelAwaiters.get(modelId) || [];
                list.push({ entry });
                modelAwaiters.set(modelId, list);
            }
        }
        return root;
    }

    function trackCharacterShadow(rig, mesh) {
        rig.shadowMeshes.push(mesh);
        if (rig.root.name === 'player') mesh.layerMask = PLAYER_LAYER;
        if (rig.skinPreview || rig.castSkin) { mesh.visibility = 0; }
        else if (rig.castsShadow) { sceneShadows?.addShadowCaster(mesh); }
    }

    function setCharacterShadows(rig, enabled) {
        if (rig.castsShadow === enabled) { return; }
        rig.castsShadow = enabled;
        for (const mesh of rig.shadowMeshes) {
            if (enabled) { sceneShadows?.addShadowCaster(mesh); }
            else { sceneShadows?.removeShadowCaster(mesh); }
        }
    }

    function disposeCharacterFallback(entry) {
        if (!entry.onFallback) { return; }
        const { rig, onFallback } = entry;
        if (rig.castsShadow) { sceneShadows?.removeShadowCaster(onFallback); }
        rig.shadowMeshes.splice(rig.shadowMeshes.indexOf(onFallback), 1);
        entry.onFallback.dispose(false, true);
        entry.onFallback = null;
    }

    // Troca o fallback JS pelas malhas do modelo C# (clones dos protótipos do descritor).
    function attachCharacterModel(modelId, entry) {
        const reg = modelRegistry.get(modelId);
        if (!reg || reg.placeholder || entry.root.isDisposed()) { return; }
        disposeCharacterFallback(entry);
        rigRenderer.mount(entry.rig, modelId, reg.protos);
        entry.root.metadata = { modelId, category: reg.desc.category };
    }

    // ---------- Fila de entrada de modelos com orçamento por frame ----------
    // O registro de uma DLL (texturas procedurais, malhas, modificadores e espalhamento)
    // entra numa fila drenada pelo loop de render: no máximo MODEL_BUDGET_MS de CPU por
    // frame, sempre executando ao menos um passo (padrão do lineage-rust: entrada
    // amortizada, sem travar o frame). Um passo que falha derruba só o modelo dele.

    const modelQueue = [];

    // O que fazer no mundo quando cada modelo chega do carregador C#: geradores de passos
    // de espalhamento em lotes.
    const modelPlacements = {
        'tree.pine': function* (protos, desc) {
            yield* batchedSteps('árvores', makeTreePlacer(protos, desc.groundSink || 0, terrain.SceneryScatter('tree.pine')[0], desc.collisionRadius || 0.3));
        },
        // Pedras: mesmas regras do protótipo antigo (26 por grupo, escala 0,6–2,2,
        // centro afundado 0,25 m no terreno).
        'rock.boulder': function* (protos, desc) {
            for (const proto of protos) {
                const [count, minScale, maxScale, maxAlt, maxSlope, sink, minR] = terrain.SceneryScatter('rock.boulder');
                yield* batchedSteps('pedras', makeInstancePlacer(proto, count, { minScale, maxScale, maxAlt, maxSlope, sink, minR, radius: desc.collisionRadius, label: 'Pedra' }));
                yield* batchedSteps('pedras soltas', makeInstancePlacer(proto, 0, { looseStones: true }));
            }
        },
        // Tufos de grama: mesmas 420 posições/regras do protótipo antigo (vale, solo de grama).
        'scenery.grass': function* (protos) {
            const [count, minScale, maxScale, maxAlt, maxSlope, sink, minR] = terrain.SceneryScatter('scenery.grass');
            yield* batchedSteps('grama', makeInstancePlacer(protos[0], count, { minScale, maxScale, maxAlt, maxSlope, sink, minR }));
        }
    };

    // Embrulha um colocador resumível em passos de lote para a fila de modelos.
    function* batchedSteps(label, placer) {
        let done = false;
        while (!done) {
            yield { label: label, run: function () { done = placer(MODEL_SCATTER_BATCH); } };
        }
    }

    // Trabalho em passos: textura, relevo, material, grupo, registro e espalhamento em lotes.
    function* modelWork(desc, placeholder) {
        const mats = {};
        const protos = [];
        let registered = false;
        for (const m of desc.materials) {
            const maker = textureMakers[m.texture];
            if (maker && !modelTextures[m.texture]) {
                yield { label: desc.id + ':textura ' + m.texture, run: () => { modelTextures[m.texture] = maker(); } };
            }
            const texture = modelTextures[m.texture];
            let bump = null;
            if (m.bumpStrength > 0 && texture?._h) {
                yield { label: desc.id + ':relevo ' + m.id, run: () => { bump = makeBumpTexture(texture, 128, m.bumpStrength); } };
            }
            yield { label: desc.id + ':material ' + m.id, run: () => { mats[m.id] = modelMaterial(m, texture, bump); } };
        }
        for (const g of desc.groups) {
            yield { label: desc.id + ':grupo ' + g.id, run: function () { protos.push(buildModelGroup(desc, g, mats)); } };
        }
        yield {
            label: desc.id + ':registrar',
            run: function () {
                if (modelRegistry.has(desc.id)) { return; }   // placeholder perdeu a corrida para o modelo real
                modelRegistry.set(desc.id, { desc: desc, protos: protos, placeholder: !!placeholder });
                (placeholder ? modelStatus.placeholders : modelStatus.loaded).push(desc.id + ' v' + desc.version);
                // Personagens (jogador, Guardiã, remotos) trocam o fallback pelas malhas do modelo.
                const waiting = modelAwaiters.get(desc.id);
                if (waiting) {
                    for (const w of waiting) { attachCharacterModel(desc.id, w.entry); }
                    modelAwaiters.delete(desc.id);
                }
                registered = true;
            }
        };
        if (registered) {
            const place = modelPlacements[desc.id];
            // No estilo lowpoly a versão GLB alternativa assume o espalhamento (fase 5).
            if (place && !(sceneryStyle === 'lowpoly' && SCENERY_ALT[desc.id])) { yield* place(protos, desc); }
        }
    }

    function enqueueModel(desc, placeholder) {
        modelQueue.push({
            timing: { id: desc.id, queuedAt: Math.round(performance.now()), cpuMs: 0, steps: 0, maxStepMs: 0 },
            work: modelWork(desc, placeholder)
        });
        modelStatus.queue = modelQueue.length;
    }

    // Descarta as malhas e instâncias de um modelo registrado (variação paramétrica troca
    // o cenário: o descritor antigo sai de cena inteiro antes do novo entrar na fila).
    function disposeModel(id) {
        const reg = modelRegistry.get(id);
        if (!reg) { return; }
        modelRegistry.delete(id);
        for (const p of reg.protos) {
            if (sceneShadows) { try { sceneShadows.removeShadowCaster(p); } catch (e) { /* já fora */ } }
            for (const inst of (p.instances || []).slice()) { inst.dispose(); }
            p.dispose();
        }
    }

    // Troca um modelo em cena pelo descritor JSON dado (mesmo id): descarta o antigo e
    // enfileira a reconstrução — texturas/malhas/espalhamento seguem o orçamento normal.
    function replaceModel(json) {
        try {
            const desc = JSON.parse(json);
            if (!scene) { throw new Error('cena ainda não criada'); }
            disposeModel(desc.id);
            enqueueModel(desc, false);
            return true;
        } catch (e) {
            modelStatus.errors.push('replace: ' + (e && e.message || e));
            console.warn('[modelos] falha ao trocar modelo', e);
            return false;
        }
    }

    // Drena a fila até o orçamento do frame; o primeiro passo do item da frente sempre roda.
    function drainModelQueue(frameStart) {
        let terrainChunkBuilt = false;
        while (modelQueue.length) {
            if (modelQueue[0].timing.steps > 0 && performance.now() - frameStart >= MODEL_BUDGET_MS) { break; }
            const item = modelQueue[0];
            if (item.terrainChunk && item.timing.steps === 0 && terrainChunkBuilt) { break; }
            let step;
            try { step = item.work.next(); }
            catch (e) { modelQueue.shift(); modelFailed(item, e); continue; }
            if (step.done) {
                modelQueue.shift();
                item.timing.doneAt = Math.round(performance.now());
                modelStatus.timings.push(item.timing);
                continue;
            }
            const s0 = performance.now();
            try { step.value.run(); }
            catch (e) { modelQueue.shift(); modelFailed(item, e); continue; }
            terrainChunkBuilt ||= item.terrainChunk === true;
            const stepMs = performance.now() - s0;
            item.timing.cpuMs = Math.round((item.timing.cpuMs + stepMs) * 100) / 100;
            item.timing.steps += 1;
            item.timing.maxStepMs = Math.round(Math.max(item.timing.maxStepMs, stepMs) * 100) / 100;
        }
        modelStatus.queue = modelQueue.length;
    }

    function modelFailed(item, e) {
        item.timing.error = String(e && e.message || e);
        item.timing.doneAt = Math.round(performance.now());
        modelStatus.errors.push(item.timing.id + ': ' + item.timing.error);
        modelStatus.timings.push(item.timing);
        modelStatus.queue = modelQueue.length;
        console.warn('[modelos] falha ao processar', item.timing.id, e);
    }

    // Monitor de custo de CPU do loop de render (evidência da carga sem travadas).
    const perfCpu = [];
    let perfCpuMax = 0;
    function framePerf(cpuMs) {
        perfCpu.push(Math.round(cpuMs * 100) / 100);
        if (perfCpu.length > 600) { perfCpu.shift(); }
        if (cpuMs > perfCpuMax) { perfCpuMax = cpuMs; }
    }

    // Espalha instâncias de um protótipo com filtros de altitude/inclinação (resumível,
    // em lotes, para o orçamento por frame da fila de modelos).
    function makeInstancePlacer(proto, count, opts) {
        gardenCanopy?.register(proto);
        const asset = proto.name.startsWith('glb-') ? proto.name.slice(4)
            : proto.name.startsWith('model-rock.boulder-') ? 'rock.boulder' : 'scenery.grass';
        const solid = opts.radius > 0 || terrain.IsSolidAsset(asset);
        const box = opts.looseStones ? proto.getBoundingInfo().boundingBox : null;
        const seed = box ? proto.name + '-loose' : proto.name;
        const plan = box ? terrain.LooseStoneScatterPlan(seed, 2 * Math.max(box.extendSize.x, box.extendSize.y, box.extendSize.z))
            : scatterPlan('instances', seed, count, opts);
        return makeScatterPlacer(plan, (values, i, placed) => {
            const inst = proto.createInstance(seed + '-i' + placed);
            if (asset === "scenery.grass" || asset === "scenery.grass2") {
                // Keep the existing resource ID and pick shape for collection mode.
                inst.metadata = { grassResource: true };
                inst.isVisible = false;
            }
            applyScatterTransform(inst, values, i);
            if (box) inst.position.y -= box.minimum.y * inst.scaling.y;
            trackGatherable(inst, 'scenery:' + seed + ':' + placed, asset, true);
            if (box) { trackObstacle(inst, proto, terrain.ResourceLabel(asset), 0); }
            else if (opts.radius) { trackObstacle(inst, proto, opts.label, opts.radius * values[i + 3]); }
            else if (solid) { trackGlbObstacle(inst, proto, asset); }
        });
    }

    // ---------- Assets GLB CC0 (catálogo assets/assets.json assinado por SHA-256) ----------
    // Pipeline paralelo ao das DLLs de modelos: os GLBs curados (assets/glb, CC0 do
    // Quaternius — proveniência em assets/LICENSE.md) são dados, não código. O download
    // confere o SHA-256 do catálogo antes de usar (bytes divergentes são recusados), os
    // bytes validados vão ao cache OPFS do game.assets (chave endereçada por conteúdo)
    // e o espalhamento roda na fila de modelos, respeitando o orçamento por frame.
    // game.glb.register(id, bytes) é a costura para produtores futuros (IA interna/API).
    const GLB_LOADERS = {
        src: 'js/vendor/babylonjs.loaders-9.36.0.min.js',   // vendorizado e pinado (assets/LICENSE.md)
        integrity: 'sha384-OXd9U4rMASknPaxNfNxZEGFw9NDqAW2RISOw9OBdTcMureZGhfxRzaKspEgn8D+L'
    };
    const glbStatus = { loaded: [], errors: [], queued: 0, loaders: 'pending' };
    const glbRegistry = new Map();   // id -> { proto, entry }
    let glbLoadersPromise = null;

    // Loader glTF oficial injetado sob demanda: o primeiro asset GLB paga o custo, o
    // primeiro paint do jogo não muda. SRI fecha o arquivo vendorizado no hash do git.
    function ensureGlbLoaders() {
        if (BABYLON.GLTF2 || BABYLON.GLTFFileLoader) { glbStatus.loaders = 'ready'; return Promise.resolve(); }
        if (!glbLoadersPromise) { glbLoadersPromise = dom ? ensureGlbLoadersScript() : ensureGlbLoadersVerified(); }
        return glbLoadersPromise;
    }

    // Main thread: <script> com SRI (o navegador confere o SHA-384 do arquivo vendorizado).
    function ensureGlbLoadersScript() {
        return new Promise(function (resolve, reject) {
            const s = document.createElement('script');
            s.src = GLB_LOADERS.src;
            s.integrity = GLB_LOADERS.integrity;
            s.crossOrigin = 'anonymous';
            s.onload = function () { glbStatus.loaders = 'ready'; resolve(); };
            s.onerror = function () {
                glbStatus.loaders = 'failed';
                glbLoadersPromise = null;
                reject(new Error('loader glTF não carregou: ' + GLB_LOADERS.src));
            };
            document.head.appendChild(s);
        });
    }

    // Worker não tem <script>: baixa o loader, confere o MESMO SHA-384 do SRI via
    // crypto.subtle e importa por blob URL — a garantia de integridade se mantém.
    async function ensureGlbLoadersVerified() {
        try {
            const res = await fetch(assetUrl(GLB_LOADERS.src));
            if (!res.ok) { throw new Error('HTTP ' + res.status); }
            const bytes = await res.arrayBuffer();
            const digest = new Uint8Array(await crypto.subtle.digest('SHA-384', bytes));
            let b64 = '';
            for (let i = 0; i < digest.length; i++) { b64 += String.fromCharCode(digest[i]); }
            if ('sha384-' + btoa(b64) !== GLB_LOADERS.integrity) { throw new Error('SHA-384 do loader glTF divergente'); }
            importScripts(URL.createObjectURL(new Blob([bytes], { type: 'text/javascript' })));
            glbStatus.loaders = 'ready';
        } catch (e) {
            glbStatus.loaders = 'failed';
            glbLoadersPromise = null;
            throw e;
        }
    }

    async function sha256Hex(buf) {
        const digest = await crypto.subtle.digest('SHA-256', buf);
        return Array.from(new Uint8Array(digest), function (b) { return b.toString(16).padStart(2, '0'); }).join('');
    }

    // Chave de cache endereçada por conteúdo (id+sha do arquivo): um asset igual
    // continua válido entre builds, diferente das texturas (chave inclui o build).
    async function glbCacheKey(entry) {
        const data = new TextEncoder().encode(JSON.stringify(['glb-v1', entry.id, entry.sha256]));
        return sha256Hex(data);
    }

    // Download verificado (com cache OPFS dos bytes já validados). Falha de rede ou de
    // hash derruba só este asset — o mundo segue com os modelos DLL e os demais GLBs.
    async function fetchVerifiedGlb(entry) {
        const hasCache = !!(G.game && G.game.assets && G.game.assets.report().opfs);
        const key = hasCache ? await glbCacheKey(entry) : null;
        if (key) {
            const hit = await G.game.assets.load(key);
            if (hit && hit.parts[0] && hit.parts[0].byteLength > 0) { return hit.parts[0]; }
        }
        const res = await fetch(assetUrl(entry.file) + '?h=' + entry.sha256);
        if (!res.ok) { throw new Error('HTTP ' + res.status + ' em ' + entry.file); }
        const buf = await res.arrayBuffer();
        const sha = await sha256Hex(buf);
        if (sha !== entry.sha256) { throw new Error('SHA-256 divergente (' + sha.slice(0, 12) + '… ≠ catálogo)'); }
        if (key) {
            G.game.assets.save(key, { v: 1, kind: 'glb', id: entry.id, sha256: entry.sha256, parts: [buf.byteLength] }, [buf])
                .catch(function () { /* cache é só otimização */ });
        }
        return buf;
    }

    function loadPlayerSkinPreview(rig) {
        const skin = G.UltimaCharacterSkinPreview;
        const requested = new URL(host.pageBase).searchParams.get('outfit');
        const variant = requested === 'hoodie' || requested === 'long-sleeve' ? requested : 'shirt';
        const outfit = Array.from(terrain.ChoosePlayerOutfit(host.playerUuid ?? ''));
        if (variant === 'hoodie') outfit[3] = 0;
        modelStatus.outfit = outfit;
        modelStatus.outfitVariant = variant;
        const bind = skin.prepare(BABYLON, rig, (...args) => terrain.SolvePlayerSkinLegs(...args), outfit, variant, terrain.AuthoredPoseJoints(),
            values => terrain.SetSkinBindRotations(values), terrain.CorrectPlayerArmClearance,
            { joints: terrain.RestFitJoints(), segments: terrain.RestFitSegments(), solve: input => terrain.SolveRestFit(input) },
            (...args) => terrain.PlaceSkin(...args));
        const entry = variant === 'shirt' ? skin.shirtAsset : {
            id: 'character.innerscene-long-sleeve', file: 'assets/characters/innerscene-long-sleeve.glb',
            sha256: '49a6fb66768f7c7739f097f4dfc224a829c3e0f1f3966e7afa6a7a8f18dc8b3c'
        };
        modelStatus.skinPreview = 'loading';
        // A complexion other than the one in the avatar file comes as its own verified image.
        const complexion = G.UltimaCharacterAppearance.chooseSkin(rig.body.skin);
        const image = complexion.file ? fetchVerifiedGlb(complexion).catch(() => null) : null;
        modelStatus.skinImage = complexion.id;
        Promise.all([ensureGlbLoaders(), fetchVerifiedGlb(entry), image])
            .then(([, bytes, pixels]) => {
                rig.skinImage = pixels ? { id: complexion.id, tone: complexion.tone, bytes: pixels } : null;
                return skin.load(BABYLON, scene, bytes, container => bind(container, sceneShadows, PLAYER_LAYER));
            })
            .then(update => {
                terrain.UseNaturalGait();
                rig.skinMotion = { yaw: 0, roll: 0, sway: 0, fingerAngles: new Float64Array(6) };
                rig.skinPreview = update;
                // The imported head already contains its own facial geometry.
                rig.face.setEnabled(false);
                rig.eyes.setEnabled(false);
                modelStatus.skinPreview = 'ready';
            })
            .catch(error => { modelStatus.skinPreview = 'error'; modelStatus.errors.push(entry.id + ': ' + error.message); });
    }

    // glTF traz materiais PBR; o resto do jogo usa StandardMaterial com a iluminação
    // hemisférica+sol calibrada para ele. Converte cor/textura albedo — a aparência fica
    // coerente com árvores/pedras/grama e mais leve de renderizar que PBR por instância.
    function glbMaterialToStandard(mat, leafDetail = false) {
        if (!mat || !BABYLON.PBRMaterial || !(mat instanceof BABYLON.PBRMaterial)) { return mat; }
        const std = new BABYLON.StandardMaterial(mat.name + '-std', scene);
        std.diffuseColor = mat.albedoColor ? mat.albedoColor.clone() : new BABYLON.Color3(0.8, 0.8, 0.8);
        if (mat.albedoTexture) {
            std.diffuseTexture = mat.albedoTexture;
            if (mat.albedoTexture.hasAlpha) { std.useAlphaFromDiffuseTexture = true; }
        }
        std.emissiveColor = mat.emissiveColor ? mat.emissiveColor.clone() : new BABYLON.Color3(0, 0, 0);
        if (leafDetail && mat.bumpTexture) {
            std.bumpTexture = mat.bumpTexture;
            std.bumpTexture.level = .42;
            std.invertNormalMapX = mat.invertNormalMapX;
            std.invertNormalMapY = mat.invertNormalMapY;
        }
        std.specularColor = new BABYLON.Color3(0.06, 0.06, 0.06);
        if (typeof mat.alpha === 'number' && mat.alpha < 1) { std.alpha = mat.alpha; }
        return std;
    }

    // Importa os bytes pelo SceneLoader com URL de Blob + extensão explícita do plugin
    // glTF ('.glb'): o core decodifica o binário e alimenta o plugin — sem arquivo
    // temporário e sem segunda ida à rede. Devolve o protótipo invisível com origem no
    // chão (mesma convenção dos descritores DLL) e a maior dimensão = scaleM metros.
    async function importGlbProto(id, bytes, scaleM) {
        await ensureGlbLoaders();
        const url = URL.createObjectURL(new Blob([bytes], { type: 'model/gltf-binary' }));
        let result;
        try {
            result = await BABYLON.SceneLoader.ImportMeshAsync('', url, '', scene, undefined, '.glb');
        } finally {
            URL.revokeObjectURL(url);
        }
        for (const g of result.animationGroups || []) { g.stop(); }   // cenário é estático
        const meshes = (result.meshes || []).filter(function (m) {
            return m && m instanceof BABYLON.Mesh && !m.isAnInstance && m.getTotalVertices() > 0;
        });
        if (!meshes.length) { throw new Error('nenhuma malha utilizável no GLB'); }
        for (const m of meshes) {
            m.setParent(null);   // preserva a transformada mundial nos valores locais
            if (scaleM !== null && (!usePbr || !envOk)) { m.material = glbMaterialToStandard(m.material, id === 'scenery.bush'); }
        }
        const merged = meshes.length === 1 ? meshes[0] : BABYLON.Mesh.MergeMeshes(meshes, true, true, undefined, false, true);
        if (!merged) { throw new Error('falha ao mesclar malhas'); }
        // MergeMeshes já incorpora as transformações importadas. Uma malha única
        // também precisa incorporá-las antes de substituir sua escala.
        if (meshes.length === 1) { merged.bakeCurrentTransformIntoVertices(true, true); }
        // Normaliza: escala uniforme até a maior dimensão = scaleM metros e origem no
        // centro da base (min.y = 0) — o colocador só posiciona/rotaciona/escala.
        merged.refreshBoundingInfo();
        if (scaleM === null) { merged.setEnabled(false); return merged; }
        const { minimum: min, maximum: max } = merged.getBoundingInfo().boundingBox;
        const [k, offsetX, offsetY, offsetZ] = terrain.NormalizeAsset(scaleM, min.x, min.y, min.z, max.x, max.y, max.z);
        merged.scaling.setAll(k);
        merged.position.set(offsetX, offsetY, offsetZ);
        merged.bakeCurrentTransformIntoVertices();
        // A leftover quaternion from the glTF root makes instances ignore rotation.y (placement yaw).
        merged.rotationQuaternion = null;
        merged.rotation.setAll(0);
        merged.refreshBoundingInfo();
        merged.name = 'glb-' + id;
        merged.isVisible = false;
        merged.isPickable = false;
        return merged;
    }

    // Como cada asset entra no mundo: sombra e espalhamento (a escala canônica vem do motor, WorldAssetCanon),
    // reusando os colocadores resumíveis (mesmos filtros de trilha/altitude/inclinação).
    // The engine (WorldSceneryPlan) holds how many copies of each asset the garden scatters and within which limits.
    const scatterInstances = label => proto => {
        const [count, minScale, maxScale, maxAlt, maxSlope, sink, minR] = terrain.SceneryScatter(proto.name.slice(4));
        return batchedSteps(label, makeInstancePlacer(proto, count, { minScale, maxScale, maxAlt, maxSlope, sink, minR }));
    };
    const glbPlacements = {
        'scenery.bush': { shadows: true, place: scatterInstances('arbustos') },
        'flora.flowers': { shadows: false, place: scatterInstances('flores') },
        'flora.mushroom': { shadows: false, place: scatterInstances('cogumelos') },
        'flora.fern': { shadows: false, place: scatterInstances('samambaias') },
        'prop.log': { shadows: true, place: scatterInstances('troncos') },
        'prop.stump': { shadows: true, place: scatterInstances('tocos') }
    };

    // Alternativas low-poly (fase 5): assumem o espalhamento com as mesmas regras e
    // contagens dos modelos procedurais que substituem — o mundo fica igual em forma.
    const glbAltPlacements = {
        'flora.pine': { shadows: true, place: (p) => batchedSteps('árvores low-poly', makeTreePlacer([p], 0.12, 64, 0.28)) },
        'rock.boulder2': { shadows: true, *place(p) {
            yield* scatterInstances('pedras low-poly')(p);
            yield* batchedSteps('pedras soltas', makeInstancePlacer(p, 0, { looseStones: true }));
        } },
        'scenery.grass2': { shadows: false, place: scatterInstances('grama low-poly') }
    };

    // Um asset do catálogo: rede/hash fora da fila (I/O), o espalhamento (CPU real:
    // terreno/ruído por instância) entra na fila de modelos com o orçamento por frame.
    // No estilo lowpoly, os assets alternativos (glbAltPlacements) assumem o lugar dos
    // procedurais; no estilo padrão eles carregam sem espalhar (ficam de reserva).
    async function loadGlbAsset(entry) {
        const cfg = glbPlacements[entry.id];
        const alt = glbAltPlacements[entry.id];
        const bytes = await fetchVerifiedGlb(entry);
        if (entry.id === 'flora.lawn-strip') {
            const mesh = await importGlbProto(entry.id, bytes, null);
            try { gardenGrass.registerLawn(G.UltimaLawn.template(BABYLON, mesh, terrain)); }
            finally { mesh.dispose(); }
            glbStatus.loaded.push(entry.id);
            return;
        }
        // The engine (WorldAssetCanon) holds each asset's canonical size.
        const proto = await importGlbProto(entry.id, bytes, terrain.AssetCanonicalSize(entry.id));
        const shrub = entry.id === 'scenery.bush' || entry.id === 'scenery.bush-lod2';
        if (shrub) G.UltimaCanopy.prepareShrub(BABYLON, proto, entry.id === 'scenery.bush');
        glbRegistry.set(entry.id, { proto: proto, entry: entry });
        if (shrub) {
            const close = glbRegistry.get('scenery.bush')?.proto;
            const distant = glbRegistry.get('scenery.bush-lod2')?.proto;
            if (close && distant) applyShrubLod(close, distant);
        }
        glbStatus.loaded.push(entry.id);
        flushPendingPlacements();
        const active = (sceneryStyle === 'lowpoly' && alt) ? alt : (!alt ? cfg : null);
        if (active) {
            if (active.shadows && sceneShadows) { sceneShadows.addShadowCaster(proto); }
            modelQueue.push({
                timing: { id: entry.id, queuedAt: Math.round(performance.now()), cpuMs: 0, steps: 0, maxStepMs: 0 },
                work: active.place(proto)
            });
            modelStatus.queue = modelQueue.length;
        }
    }

    async function glbLoadAll() {
        try {
            const res = await fetch(assetUrl('assets/assets.json?v=' + Date.now()));
            if (!res.ok) { throw new Error('catálogo assets.json: HTTP ' + res.status); }
            const cat = await res.json();
            glbStatus.queued = (cat.assets || []).length;
            for (const entry of cat.assets || []) {
                loadGlbAsset(entry).catch(function (e) {
                    glbStatus.errors.push(entry.id + ': ' + (e && e.message || e));
                    console.warn('[glb] asset recusado, sigo sem ele:', entry.id, e);
                });
            }
        } catch (e) {
            glbStatus.errors.push('catálogo: ' + (e && e.message || e));
            console.warn('[glb] catálogo indisponível — sigo só com os modelos DLL:', e);
        }
    }

    // ---------- Espalhamento determinístico (ativos do mundo compartilhado, fase 4) ----------
    // Posições derivadas do hash do id do asset: todos os clientes que veem o mesmo
    // catálogo do servidor veem o mesmo mundo — sem precisar de posições no servidor.
    function mulberry32(a) {
        return function () {
            a |= 0; a = (a + 0x6D2B79F5) | 0;
            let t = Math.imul(a ^ (a >>> 15), 1 | a);
            t = (t + Math.imul(t ^ (t >>> 7), 61 | t)) ^ t;
            return ((t ^ (t >>> 14)) >>> 0) / 4294967296;
        };
    }

    function seededScatterWork(proto, plan) {
        const asset = proto.name.slice(4);
        const place = makeScatterPlacer(plan, (values, i, placed) => {
            const inst = proto.createInstance(proto.name + '-w' + placed);
            applyScatterTransform(inst, values, i);
            trackGatherable(inst, 'catalog:' + proto.name + ':' + placed, asset, true);
            trackGlbObstacle(inst, proto, asset, true);
        });
        return batchedSteps('oficina ' + proto.name, place);
    }

    // Espalha um asset já registrado em posições determinísticas (mesmas em todo cliente).
    function scatterSeeded(id, opts) {
        const g = glbRegistry.get(id);
        if (!g || !scene) { return false; }
        if (opts && opts.shadows && sceneShadows) { sceneShadows.addShadowCaster(g.proto); }
        modelQueue.push({
            timing: { id: id + ':espalhar', queuedAt: Math.round(performance.now()), cpuMs: 0, steps: 0, maxStepMs: 0 },
            work: seededScatterWork(g.proto, scatterPlan('workshop', id, opts?.count, opts ?? {}))
        });
        modelStatus.queue = modelQueue.length;
        return true;
    }

    let envOk = false;
    function setupProceduralEnv() {
        try {
            const size = 32;
            const horizon = [190, 208, 222];
            const colors = [[77, 125, 196], [64, 77, 49]];
            const faces = Array.from({ length: 6 }, (_, face) => {
                const data = new Uint8Array(size * size * 4);
                for (let y = 0; y < size; y++) for (let x = 0; x < size; x++) {
                    const u = (2 * x + 1) / size - 1, v = (2 * y + 1) / size - 1;
                    const height = (face === 2 ? 1 : face === 3 ? -1 : -v) / Math.hypot(1, u, v);
                    const rgb = colors[Number(height < 0)];
                    const offset = (y * size + x) * 4;
                    for (let channel = 0; channel < 3; channel++) {
                        data[offset + channel] = lerp(horizon[channel], rgb[channel], Math.abs(height));
                    }
                    data[offset + 3] = 255;
                }
                return data;
            });
            const tex = new BABYLON.RawCubeTexture(scene, faces, size,
                BABYLON.Constants.TEXTUREFORMAT_RGBA, BABYLON.Constants.TEXTURETYPE_UNSIGNED_BYTE,
                true, false, BABYLON.Texture.TRILINEAR_SAMPLINGMODE);
            tex.gammaSpace = true;
            tex.name = 'env-procedural';
            scene.environmentTexture = tex;
            applyEnvironmentLight();
            envOk = tex.isReady();
        } catch (e) {
            console.warn('[graficos] env procedural indisponível, PBR sem IBL:', e && e.message);
        }
    }

    function createRain(capacity) {
        const texture = new BABYLON.DynamicTexture('rain-streak', { width: 8, height: 64 }, scene, false);
        const ctx = texture.getContext();
        const fade = ctx.createLinearGradient(0, 0, 0, 64);
        fade.addColorStop(0, 'rgba(220,235,255,0)');
        fade.addColorStop(0.43, 'rgba(220,235,255,0.39)');
        fade.addColorStop(1, 'rgba(235,245,255,0.90)');
        ctx.fillStyle = fade;
        ctx.fillRect(2, 0, 4, 64);
        texture.update(false);
        texture.hasAlpha = true;

        const rain = new BABYLON.ParticleSystem('chuva', capacity, scene);
        rain.particleTexture = texture;
        rain.emitter = new BABYLON.Vector3();
        rain.minEmitBox.set(-11, 5, -11);
        rain.maxEmitBox.set(11, 9, 11);
        rain.direction1.set(-3.6, -21, -1.4);
        rain.direction2.set(-1.1, -17, -0.3);
        rain.minEmitPower = 1;
        rain.maxEmitPower = 1.25;
        rain.minLifeTime = 0.35;
        rain.maxLifeTime = 0.65;
        rain.minScaleX = 0.017;
        rain.maxScaleX = 0.038;
        rain.minScaleY = 0.28;
        rain.maxScaleY = 0.54;
        rain.minSize = rain.maxSize = 1;
        rain.color1 = new BABYLON.Color4(0.75, 0.85, 1, 0.34);
        rain.color2 = new BABYLON.Color4(0.85, 0.92, 1, 0.51);
        rain.colorDead = new BABYLON.Color4(0.75, 0.85, 1, 0.06);
        rain.billboardMode = BABYLON.ParticleSystem.BILLBOARDMODE_STRETCHED;
        rain.blendMode = BABYLON.ParticleSystem.BLENDMODE_STANDARD;
        return rain;
    }

    function celestialDisc(name, diameter, color) {
        const disc = BABYLON.MeshBuilder.CreateSphere(name, { diameter, segments: 12 }, scene);
        disc.infiniteDistance = true;
        disc.isPickable = false;
        const material = new BABYLON.StandardMaterial(name + 'Mat', scene);
        material.diffuseColor.copyFrom(color);
        material.specularColor.set(0, 0, 0);
        material.fogEnabled = false;
        disc.material = material;
        return disc;
    }

    // The engine (WorldLighting) blends the weather and derives the light; this applies its frame.
    function weatherUpdate(sun, hemi, sky, capacity) {
        const sunDisc = celestialDisc('sun-disc', 0.88, new BABYLON.Color3(1, 0.90, 0.68));
        sunDisc.material.disableLighting = true;
        sunDisc.material.emissiveColor.set(1, 0.82, 0.52);
        const moon = celestialDisc('moon', 0.96, new BABYLON.Color3(0.88, 0.91, 0.96));
        moon.material.emissiveColor.set(0.015, 0.02, 0.03);
        // A mesma direção solar ilumina a face da Lua, mesmo quando o Sol está abaixo do horizonte.
        const moonLight = new BABYLON.DirectionalLight('moon-phase-light', sun.direction.clone(), scene);
        moonLight.intensity = 1.1;
        moonLight.includedOnlyMeshes = [moon];
        sun.excludedMeshes.push(moon);
        hemi.excludedMeshes.push(moon);

        terrain.SetWeather(weatherMode, true);
        let emitting = false;
        let rainCapacity = 0;
        return function () {
            const now = performance.now();
            const epoch = worldTimeAnchor ? worldTimeAnchor.epoch + now - worldTimeAnchor.monotonic : Date.now();
            const f = terrain.AdvanceLighting(now, epoch, drawDeltaMs, localWind[0], localWind[1]);
            rainLevel = f[21];
            windLevel = f[22];
            daylight = f[23];
            if (f[1]) {
                skySample = Array.from(f.slice(31, 41));
                const [east, up, north, moonEast, moonUp, moonNorth] = skySample;
                sun.direction.set(-east, -up, -north);
                sun.position.set(east * 75, up * 75, north * 75);
                sunDisc.position.copyFrom(sun.position);
                moon.position.set(moonEast * 75, moonUp * 75, moonNorth * 75);
                moonLight.direction.copyFrom(sun.direction);
            }
            if (f[0]) {
                sun.intensity = f[2];
                sun.diffuse.set(f[3], f[4], f[5]);
                hemi.intensity = f[6];
                naturalLight = f[7];
                sun.shadowEnabled = f[8] > 0;
                environmentLight = f[9];
                applyEnvironmentLight();
                sky.emissiveTexture.level = f[10];
                sunDisc.visibility = f[11];
                moon.visibility = f[12];
                scene.fogDensity = f[13] / (CHUNK * CHUNK_VIEW);
                scene.fogColor.set(f[14], f[15], f[16]);
                scene.clearColor.set(f[14], f[15], f[16], 1);
                groundLight = [f[17], f[18], f[19], f[20]];
                for (const ch of chunkMap.values()) { applyGroundLight(ch.mesh.material); }
            }
            if (!player) { return; }
            const configuredCapacity = Math.round(capacity * (graphicsLevels.rain ?? 100) / 100);
            if (rainLevel > 0 && configuredCapacity > 0) {
                if (rainCapacity !== configuredCapacity) {
                    rainParticles?.dispose();
                    rainParticles = createRain(configuredCapacity);
                    rainCapacity = configuredCapacity;
                    emitting = false;
                }
                if (!emitting) {
                    rainParticles.start();
                    emitting = true;
                }
            } else if (emitting) {
                rainParticles.stop();
                if (configuredCapacity === 0) rainParticles.reset();
                emitting = false;
            }
            if (emitting) {
                rainParticles.emitter.copyFrom(player.position);
                rainParticles.direction1.set(f[25], f[26], f[27]);
                rainParticles.direction2.set(f[28], f[29], f[30]);
                rainParticles.emitRate = Math.round(rainCapacity * f[24]);
            }
        };
    }

    function buildScene(canvas) {
        scene = new BABYLON.Scene(engine);
        // The shared browser input bridge owns pointer gestures on the canvas.
        scene.preventDefaultOnPointerDown = false;
        rigRenderer = globalThis.UltimaCharacterRig.createRenderer(BABYLON, scene, trackCharacterShadow,
            (input, count) => terrain.LegRotations(input, count), (pose, angles) => terrain.BlendPosture(pose, angles));
        const horizon = new BABYLON.Color3(0.60, 0.69, 0.78);   // mais escuro que o céu baixo
        scene.clearColor = new BABYLON.Color4(horizon.r, horizon.g, horizon.b, 1);
        scene.fogMode = BABYLON.Scene.FOGMODE_EXP2;
        scene.fogColor = horizon.clone();
        scene.fogDensity = 0.46 / (CHUNK * CHUNK_VIEW);
        scene.ambientColor = new BABYLON.Color3(0.18, 0.20, 0.22);

        // Tone mapping ACES: realça luz e sombra sem estourar os claros.
        if (authored) {
            scene.clearColor = BABYLON.Color4.FromHexString(authored.background + 'FF');
            scene.fogMode = BABYLON.Scene.FOGMODE_NONE;
        }
        const proc = scene.imageProcessingConfiguration;
        proc.toneMappingEnabled = !authored;
        proc.toneMappingType = BABYLON.ImageProcessingConfiguration.TONEMAPPING_ACES;
        proc.exposure = 0.95;   // exposto demais lavava o terreno p/ branco (F7c)
        proc.contrast = authored ? 1.08 : 1.16;
        proc.vignetteEnabled = !authored;
        proc.vignetteWeight = 0.8;

        const hemi = new BABYLON.HemisphericLight('hemi', new BABYLON.Vector3(0.2, 1, 0.1), scene);
        hemi.intensity = 0.5;
        hemi.diffuse = new BABYLON.Color3(0.65, 0.72, 0.85);      // luz fria do céu
        hemi.groundColor = new BABYLON.Color3(0.38, 0.42, 0.30);  // ricochete do chão

        const sun = new BABYLON.DirectionalLight('sun', new BABYLON.Vector3(-0.7, -0.8, -0.3).normalize(), scene);
        sun.position = new BABYLON.Vector3(60, 70, 25);
        sun.intensity = 0.95;
        sun.diffuse = new BABYLON.Color3(1.0, 0.95, 0.85);        // sol da tarde
        sun.specular = new BABYLON.Color3(1.0, 0.97, 0.9);

        // Qualidade adaptativa (F7e): renderizador de software (SwiftShader/llvmpipe,
        // típico de GPU bloqueada) não aguenta MSAA 4x + bloom + sharpen + sombras 2048
        // — sem isso, 2-7 fps. Detecta e degrada com dignidade.
        try {
            const glInfo = engine.getGlInfo && engine.getGlInfo();
            const r = (glInfo && (glInfo.renderer || glInfo.vendor)) || '';
            softwareRenderer = /swiftshader|llvmpipe|softpipe|software|lavapipe/i.test(r);
        } catch (e) { /* info indisponível */ }
        if (softwareRenderer) scene.shadowsEnabled = false;
        if (authored) {
            hemi.intensity = .72;
            hemi.diffuse.set(1, 1, 1);
            hemi.groundColor.set(.26, .31, .36);
            sun.direction.set(.4, -1, -.6);
            sun.intensity = .27;
            sun.diffuse.set(.8, .88, 1);
        }
        camera = new BABYLON.ArcRotateCamera('camera', initialCamera.alpha, initialCamera.beta, initialCamera.radius, CAM_UP.clone(), scene);
        camera.lowerRadiusLimit = 0.12;
        camera.upperRadiusLimit = authored ? Math.max(3.8, initialCamera.radius * 1.5) : 40;
        camera.upperBetaLimit = Math.PI / 2.08;
        camera.minZ = 0.06;
        camera.fov = 0.85;
        perspectiveCamera = new BABYLON.UniversalCamera('perspective-camera', BABYLON.Vector3.Zero(), scene);
        perspectiveCamera.minZ = .04;
        perspectiveCamera.fov = camera.fov;
        scene.activeCamera = camera;

        const advancedGraphics = graphicsStyle === 'cinema' && !softwareRenderer &&
            (engine.isWebGPU || engine.webGLVersion >= 2);
        let shadows;
        if (advancedGraphics && BABYLON.CascadedShadowGenerator?.IsSupported) {
            try {
                shadows = new BABYLON.CascadedShadowGenerator(1024, sun, true);
                shadows.numCascades = 3;
                shadows.shadowMaxZ = CHUNK;
                shadows.stabilizeCascades = true;
                shadows.cascadeBlendPercentage = 0.05;
                graphicsEffects.csm = true;
            } catch (error) { console.warn('[gráficos] CSM indisponível', error); }
        }
        if (!softwareRenderer) {
            shadows ??= new BABYLON.ShadowGenerator(economy ? 512 : 2048, sun);
            shadows.usePercentageCloserFiltering = true;
            shadows.filteringQuality = economy ? BABYLON.ShadowGenerator.QUALITY_LOW : BABYLON.ShadowGenerator.QUALITY_MEDIUM;
            shadows.bias = 0.0006;
            shadows.normalBias = 0.02;
            shadows.darkness = 0.5;
        }

        let spawn = host.spawn ?? defaultSpawn;
        if (authored) {
            const boxes = [];
            authoredGeometry = globalThis.UltimaEnvironmentGeometry.build(BABYLON, scene, authored, host.baseUrl);
            authoredGeometry.selectStation(authored.stations[0]?.id);
            for (const mesh of authoredGeometry.solids) {
                const { minimumWorld: min, maximumWorld: max } = mesh.getBoundingInfo().boundingBox;
                boxes.push(min.x, max.x, min.y, max.y, min.z, max.z);
                obstacles.set(mesh, { circles: [], minY: min.y, maxY: max.y, minimumWorld: min, maximumWorld: max });
            }
            stepSurfacesDirty = true;
            const stepSurfaceCount = boxes.length / 6;
            // Collision-only boxes reserve space independently of the decorative meshes.
            for (const { x, y, z, width, height, depth } of authored.colliders ?? []) {
                boxes.push(x - width / 2, x + width / 2, y - height / 2, y + height / 2, z - depth / 2, z + depth / 2);
            }
            const walk = authored.walk;
            const bounds = walk ? [walk.minX, walk.maxX, walk.minZ, walk.maxZ] : [];
            terrain.ConfigureAuthoredScene(new Float64Array(bounds), new Float64Array(boxes), initialCamera.radius, stepSurfaceCount);
            if (walk && !terrain.CanOccupyAuthoredSpawn(spawn.x, spawn.z)) spawn = defaultSpawn;
        } else {
            const sky = skyDome();
            if (usePbr) { setupProceduralEnv(); }
            ensureChunksAround(spawn.x, spawn.z);
            void loadGroundMaterials();
            const updateWeather = weatherUpdate(sun, hemi, sky, cappedRendering() ? 240 : 520);
            const vegetationView = G.UltimaVegetationView.create(BABYLON, scene);
            gardenCanopy = G.UltimaCanopy.create(BABYLON, scene, terrain, terrain.VisionDetailRanges(playerBody.species, cappedRendering())[2], vegetationView);
            gardenWater = G.UltimaWater.create(BABYLON, scene, terrain, surfaceResourceId, trackGatherable);
            const groundAt = (x, z) => visibleGroundHeight(x, z, true);
            pathEffects = G.UltimaPathEffects.create(BABYLON, scene, terrain, groundAt, cappedRendering(), dustSettings);
            const grassQuality = grassQualityFor(host.liveGraphics?.[1] ?? host.grassDensity ?? '');
            gardenGrass = G.UltimaGrass.create(BABYLON, scene, terrain, WORLD_HALF, grassQuality, syncPalette, groundAt, pathEffects.touch, vegetationView);
            scene.registerBeforeRender(function () {
                gardenWater.update(drawDeltaMs / 1000);
                updateWeather();
                const now = performance.now();
                const seconds = now * .001;
                const epoch = worldTimeAnchor ? worldTimeAnchor.epoch + now - worldTimeAnchor.monotonic : Date.now();
                pathEffects.update(seconds, epoch / 1000, rainLevel, windLevel, daylight);
                updateDistantWind(player, localWind[2], seconds, localBearing);
                vegetationView.update(scene.activeCamera);
                gardenCanopy.update(scene.activeCamera, rainLevel, seconds, characterRigs.keys());
                gardenGrass.update(scene.activeCamera.globalPosition, rainLevel, seconds, daylight, player, characterRigs);
            });
        }

        // Árvores: chegam como modelos C# carregados em runtime (game.models.register).
        sceneShadows = shadows;

        // Pedras: chegam como modelos C# carregados em runtime (game.models.register).

        // Tufos de grama no vale: chegam como modelo C# (scenery.grass) carregado em runtime.

        // Jogador: humanoide de 1,75 m — modelo C# (character.villager) carregado em runtime;
        // enquanto a DLL não chega, o protótipo JS serve de fallback. Origem do root = pés.
        player = spawnFromModel('character.villager', 'player',
            new BABYLON.Vector3(spawn.x, terrainHeight(spawn.x, spawn.z) + FOOT_GAP, spawn.z), spawn.ry,
            () => {
                const rgb = color => new BABYLON.Color3(color.red, color.green, color.blue);
                const mesh = buildHumanoid('player-js', {
                    body: playerBody, shirt: new BABYLON.Color3(.20, .50, .92),
                    skin: rgb(playerBody.skin), hair: rgb(playerBody.hair), eyes: rgb(playerBody.eyes)
                });
                mesh.position.y = playerBody.height / 2;
                return mesh;
            }, true, playerAnatomy, playerBody);

        // Guardiã: figura encapuzada dourada (1,7 m) com anel de destaque no chão —
        // modelo C# (character.guardian) carregado em runtime, fallback JS centrado.
        for (const mesh of player.getChildMeshes()) mesh.layerMask = PLAYER_LAYER;
        if (preview) player.setEnabled(false);
        else if (new URL(host.pageBase).searchParams.get('avatar') !== 'procedural') {
            loadPlayerSkinPreview(characterRigs.get(player));
        }
        if (!authored) {
            guardianRoot = spawnFromModel('character.guardian', 'npc',
                new BABYLON.Vector3(NPC_POSITION.x, terrainHeight(NPC_POSITION.x, NPC_POSITION.z) + 0.03, NPC_POSITION.z), 0,
                () => { const m = buildGuardian('npc-js'); m.position.y = 0.85; return m; });

            // Andarilho: segundo NPC (character.wanderer) na clareira inicial, circulando
            // devagar — o cérebro dele (WandererBrain) vive em C#; aqui é só o corpo.
            wandererRoot = spawnFromModel('character.wanderer', 'wanderer',
                new BABYLON.Vector3(WANDERER_HOME.x + Math.sin(wanderT) * 1.4, terrainHeight(WANDERER_HOME.x, WANDERER_HOME.z) + FOOT_GAP,
                    WANDERER_HOME.z + Math.cos(wanderT) * 1.4), Math.PI / 2 + wanderT,
                () => { const m = buildHumanoid('wanderer-js', { shirt:new BABYLON.Color3(0.26,0.58,0.44), skin:new BABYLON.Color3(0.86,0.67,0.50) }); m.position.y = PLAYER_HEIGHT / 2; return m; });

            const marker = BABYLON.MeshBuilder.CreateTorus('npcMarker', { diameter: 1.5, thickness: 0.08, tessellation: 32 }, scene);
            marker.position = new BABYLON.Vector3(NPC_POSITION.x, terrainHeight(NPC_POSITION.x, NPC_POSITION.z) + 0.06, NPC_POSITION.z);
            const markerMat = new BABYLON.StandardMaterial('markerMat', scene);
            markerMat.emissiveColor = new BABYLON.Color3(0.95, 0.75, 0.2);
            marker.material = markerMat;
            scene.registerBeforeRender(() => { marker.rotation.y += 0.02; });

            terrain.SetCharacterPositions(spawn.x, player.position.y, spawn.z,
                guardianRoot.position.x, guardianRoot.position.y, guardianRoot.position.z,
                wandererRoot.position.x, wandererRoot.position.y, wandererRoot.position.z);
        }
        placePlayer(spawn.x, spawn.z);
        camera.target.copyFrom(player.position).addInPlace(CAM_UP);
        liveGraphicsEffects = G.UltimaGraphicsEffects.create(BABYLON, scene, camera, perspectiveCamera, sceneShadows, {
            cinematic: advancedGraphics, software: softwareRenderer, economy, defaultPipeline: !economy && !standardProfile
        });
        if (!host.liveGraphics) liveGraphicsEffects.apply(graphicsLevels, true, false);

        if (authored) return;

        // v3: poeira/pólen em suspensão ao redor do jogador (textura de disco suave desenhada em canvas).
        try {
            const dot = new BABYLON.DynamicTexture('moteTex', { width: 64, height: 64 }, scene, false);
            const dctx = dot.getContext(), grad = dctx.createRadialGradient(32, 32, 0, 32, 32, 32);
            grad.addColorStop(0, 'rgba(255,248,210,1)'); grad.addColorStop(0.4, 'rgba(255,240,180,0.45)'); grad.addColorStop(1, 'rgba(255,240,180,0)');
            dctx.fillStyle = grad; dctx.fillRect(0, 0, 64, 64); dot.update(); dot.hasAlpha = true;
            const motes = new BABYLON.ParticleSystem('motes', 260, scene);
            motes.particleTexture = dot;
            motes.emitter = player.position.clone();
            motes.minEmitBox = new BABYLON.Vector3(-22, 0.2, -22); motes.maxEmitBox = new BABYLON.Vector3(22, 6, 22);
            motes.color1 = new BABYLON.Color4(1, 0.95, 0.7, 0.55); motes.color2 = new BABYLON.Color4(0.9, 1, 0.8, 0.35);
            motes.colorDead = new BABYLON.Color4(1, 1, 0.8, 0);
            motes.minSize = 0.05; motes.maxSize = 0.14; motes.minLifeTime = 6; motes.maxLifeTime = 11; motes.emitRate = 34;
            motes.direction1 = new BABYLON.Vector3(-0.15, 0.06, -0.15); motes.direction2 = new BABYLON.Vector3(0.15, 0.2, 0.15);
            motes.minEmitPower = 0.2; motes.maxEmitPower = 0.5; motes.gravity = new BABYLON.Vector3(0, 0, 0);
            motes.blendMode = BABYLON.ParticleSystem.BLENDMODE_ADD;
            motes.start();
            scene.registerBeforeRender(() => { if (player) { motes.emitter.copyFrom(player.position); } });
        } catch (e) { console.warn('Partículas indisponíveis:', e); }
    }

    // Dispositivo ativo mais recente: a dica de controles na tela acompanha (body[data-input]).
    let activeInput = 'keyboard';
    function setActiveInput(kind) {
        if (kind === activeInput) { return; }
        activeInput = kind;
        if (host.onInputMode) { host.onInputMode(kind); }
    }
    function movePlayer(delta, pad) {
        if (frozen || preview || !player) { return 0; }
        const [ix, iz, analogX, analogZ] = pad;
        const { x, y, z } = player.position;
        // The engine replaces this direction with the aim yaw in the close view.
        const { x: fx, z: fz } = ix || iz || analogX || analogZ ? camera.getForwardRay().direction : { x: 0, z: 0 };
        const dragged = gardenCarry.moveDrag(player, delta, fx, fz, ix + analogX, iz + analogZ, worldHasTunnels);
        if (dragged !== null) return dragged;
        const [nextX, nextZ, yaw, travelled] = terrain.MovePlayer(x, y, z, player.rotation.y, fx, fz, ix, iz, analogX, analogZ,
            !!pad[6], delta, worldHasTunnels);
        player.position.x = nextX;
        player.position.z = nextZ;
        player.rotation.y = yaw;
        return travelled;
    }

    function turnCharacter(root, yaw, delta, rate) {
        root.rotation.y = terrain.TurnCharacterYaw(root.rotation.y, yaw, delta, rate);
    }

    // The engine resolves the clip, including the fallback table and authored durations (PlayerActions).
    function playCharacterAction(name, point, target = null) {
        const rig = characterRigs.get(player);
        if (!rig || frozen || gardenCarry.active()) return;
        const model = modelRegistry.get('character.villager')?.desc.actions?.[name];
        const json = terrain.BeginPlayerAction(name, model ? JSON.stringify(model) : '', !!rig.skinPreview);
        if (!json) return;
        const clip = JSON.parse(json);
        rig.action = { ...clip, times: new Float64Array(clip.markers.map(marker => marker.time)), elapsed: 0, point, target };
    }

    function updateCharacterPose(root, delta, distance, patrol = false) {
        const rig = characterRigs.get(root);
        if (!rig) { return; }
        if (root === player) palmContact.restore();
        const listening = frozen && dialoguePartner !== null && (root === player || root === dialoguePartner);
        const action = rig.action;
        // The engine (PlayerFacing) turns the character towards its partner or its action point.
        const other = listening ? (root === player ? dialoguePartner : player) : null;
        root.rotation.y = terrain.CharacterFacingYaw(root.rotation.y, root.position.x, root.position.z, listening,
            other ? other.position.x : NaN, other ? other.position.z : NaN,
            action?.point ? action.point.x : NaN, action?.point ? action.point.z : NaN, distance, delta);
        const { x, y, z } = root.position;
        let frame;
        if (patrol) {
            frame = terrain.AnimateCompanion(x, y, z, root.rotation.y,
                rig.gaitPhase, rig.gaitWeight, rig.clock, rig.speaking, delta, root.name.length,
                WANDERER_HOME.x, WANDERER_HOME.z, wanderT);
            root.position.x = frame[24];
            root.position.z = frame[25];
            root.rotation.y = frame[26];
            wanderT = frame[27];
            distance = frame[28];
        } else {
            frame = terrain.AnimateCharacter(x, y, z, root.rotation.y,
                rig.gaitPhase, rig.gaitWeight, rig.clock, rig.speaking, action?.elapsed ?? 0, action?.duration ?? 0,
                distance, delta, root.name.length, listening, frozen, action?.bend ?? 0, action?.reach ?? 0,
                rig.legs.length > 0, root === player, worldHasTunnels);
        }
        const [phase, weight] = frame;
        const clock = frame[12], speech = frame[13], elapsed = frame[14], previous = frame[15], progress = frame[16];
        rig.gaitPhase = phase;
        rig.gaitWeight = weight;
        rig.clock = clock;
        rig.speaking = speech;
        if (rig.legs.length) { applyCharacterLegs(rig, frame, delta); }

        if (action) {
            action.elapsed = elapsed;
            if (action.target && action.times.length > 0 && progress > previous) {
                const crossed = terrain.CrossedAnimationMarks(previous, progress, false, action.times);
                for (const index of crossed) {
                    const mark = action.markers[index];
                    dotnet.invokeMethodAsync('OnAnimationMarker', mark.name, mark.payload, action.target);
                }
            }
            if (progress >= 1) { rig.action = null; }
        }
        rigRenderer.applyUpperBody(rig, frame, root === player);
        if (root === player && playerPosture) rigRenderer.applyPosture(rig, playerPosture);
        if (root === player && gardenCarry.applyPose(rig, delta)) activeDrawUntil = performance.now() + 180;
    }

    function checkNear() {
        // The engine (WorldInteraction) owns the talking distance.
        const nowNear = terrain.IsNear(player.position.x, player.position.z, NPC_POSITION.x, NPC_POSITION.z);
        if (nowNear !== near) {
            near = nowNear;
            if (dotnet) { dotnet.invokeMethodAsync('OnNearChanged', nowNear); }
        }
        // Andarilho acompanha a posição viva do root (ele circula pela clareira).
        const wx = wandererRoot ? wandererRoot.position.x : WANDERER_HOME.x;
        const wz = wandererRoot ? wandererRoot.position.z : WANDERER_HOME.z;
        const nowWanderer = terrain.IsNear(player.position.x, player.position.z, wx, wz);
        if (nowWanderer !== nearWanderer) {
            nearWanderer = nowWanderer;
            if (dotnet) { dotnet.invokeMethodAsync('OnWandererNear', nowWanderer); }
        }
    }

    function applyCharacterLegs(rig, frame, delta) {
        const { root } = rig;
        let angles = frame;
        let i = 17;
        if (root === player) {
            const ground = frame[24];
            const leftFloor = frame[27], rightFloor = frame[32];
            if (stepSurfacesDirty) syncStepSurfaces();
            // The engine picks each sole's support and the camera floor (SolvePlayerSupport).
            const [leftSupport, rightSupport, floor] = terrain.SolvePlayerSupport(frame, root.rotation.y, FOOT_GAP);
            cameraFloor = floor;
            playerPosture = rig.skinPreview
                ? terrain.AdvancePlayerPosture(root.position.x, root.position.z, cameraFloor, delta, frame[0], frame[1], worldHasTunnels)
                : null;
            if (leftSupport > leftFloor || rightSupport > rightFloor || playerPosture?.[2] > 0) {
                angles = terrain.SolveSupportedLegs(ground, root.position.y, delta,
                    frame[28], frame[29], leftFloor, leftSupport, frame[33], frame[34], rightFloor, rightSupport,
                    frame[35], frame[36], frame[41], frame[42], playerPosture?.[2] ?? 0);
                i = 0;
            }
        }
        rigRenderer.applyLegs(rig, frame, angles, i, root === player);
        if (root === player && playerPosture) root.position.y += playerPosture[1];
    }

    // Tronco provisório enquanto o pacote de malhas do personagem é carregado.
    function buildHumanoid(name, colors) {
        const body = colors.body;
        const H=body?.height ?? PLAYER_HEIGHT, legH=body?.hipHeight ?? H*0.44, torsoH=H*.82-legH, armH=H*0.36, headR=H*0.07;
        const torsoR=body?.torsoRadius ?? H*0.088, armR=body?.armRadius ?? H*0.026, feet=-H/2;
        const faceWidth = body?.faceWidth ?? 1;
        const mat=(label,c)=>{const m=new BABYLON.StandardMaterial(name+'-'+label,scene);m.diffuseColor=c;m.specularColor=new BABYLON.Color3(0.08,0.08,0.08);return m;};
        const shirt=mat('shirt',colors.shirt), skin=mat('skin',colors.skin), parts=[];
        for(const sx of [-1,1]){
            const arm=BABYLON.MeshBuilder.CreateCapsule(name+'-arm',{height:armH,radius:armR,subdivisions:2},scene);
            arm.position.set(sx*(torsoR+armR*1.3),feet+legH+torsoH-H*0.20,0);arm.material=shirt;parts.push(arm);
        }
        const torso=BABYLON.MeshBuilder.CreateCapsule(name+'-torso',{height:torsoH,radius:torsoR,subdivisions:5},scene);
        torso.position.y=feet+legH+torsoH/2;torso.material=shirt;parts.push(torso);
        const head=BABYLON.MeshBuilder.CreateSphere(name+'-head',{diameter:headR*2,segments:8},scene);
        head.position.y=H/2-headR;head.scaling.x=faceWidth;head.material=skin;parts.push(head);
        // v3: sapatos, mãos, cabelo e olhos para leitura de silhueta e rosto.
        const hairMat=mat('hair',colors.hair||new BABYLON.Color3(0.20,0.13,0.08)), eyeMat=mat('eye',colors.eyes ?? new BABYLON.Color3(0.05,0.05,0.06));
        for(const sx of [-1,1]){
            const hand=BABYLON.MeshBuilder.CreateSphere(name+'-hand',{diameter:armR*2.6,segments:8},scene);
            hand.position.set(sx*(torsoR+armR*1.3),feet+legH+torsoH-H*0.20-armH/2,0);hand.material=skin;parts.push(hand);
            const eye=BABYLON.MeshBuilder.CreateSphere(name+'-eye',{diameter:headR*0.22,segments:6},scene);
            eye.position.set(sx*headR*0.36*faceWidth,H/2-headR+headR*0.1,headR*0.9);eye.material=eyeMat;parts.push(eye);
        }
        const neck=BABYLON.MeshBuilder.CreateCylinder(name+'-neck',{diameter:headR*0.9,height:headR*0.7,tessellation:10},scene);
        neck.position.y=H/2-headR*2+headR*0.1;neck.material=skin;parts.push(neck);
        const hair=BABYLON.MeshBuilder.CreateSphere(name+'-hair',{diameter:headR*2.18,segments:10},scene);
        hair.scaling.set(faceWidth,0.82,1.02);hair.position.set(0,H/2-headR+headR*0.28,-headR*0.14);hair.material=hairMat;parts.push(hair);
        const mesh=BABYLON.Mesh.MergeMeshes(parts,true,true,undefined,true,true);mesh.name=name;return mesh;
    }

    // Guardiã com manto, túnica, rosto e capuz em escala de 1,7 m.
    function buildGuardian(name) {
        const H=1.7, robeH=H*0.52, torsoH=H*0.30, headR=H*0.075, feet=-H/2;
        const mat=(label,c,e)=>{const m=new BABYLON.StandardMaterial(name+'-'+label,scene);m.diffuseColor=c;m.emissiveColor=e||new BABYLON.Color3(0,0,0);return m;};
        const gold=mat('gold',new BABYLON.Color3(0.85,0.64,0.20),new BABYLON.Color3(0.10,0.06,0.01));
        const dark=mat('dark',new BABYLON.Color3(0.66,0.48,0.14),new BABYLON.Color3(0.08,0.05,0.01));
        const skin=mat('skin',new BABYLON.Color3(0.92,0.76,0.60)), hood=mat('hood',new BABYLON.Color3(0.52,0.36,0.10),new BABYLON.Color3(0.06,0.035,0.008));
        const parts=[];
        const robe=BABYLON.MeshBuilder.CreateCylinder(name+'-robe',{diameterTop:0.30,diameterBottom:0.66,height:robeH,tessellation:12},scene);
        robe.position.y=feet+robeH/2;robe.material=gold;parts.push(robe);
        const torso=BABYLON.MeshBuilder.CreateCapsule(name+'-torso',{height:torsoH,radius:H*0.085,subdivisions:3},scene);
        torso.position.y=feet+robeH+torsoH/2;torso.material=dark;parts.push(torso);
        const head=BABYLON.MeshBuilder.CreateSphere(name+'-head',{diameter:headR*2,segments:8},scene);
        head.position.y=H/2-headR;head.material=skin;parts.push(head);
        const cap=BABYLON.MeshBuilder.CreateCylinder(name+'-hood',{diameterTop:0,diameterBottom:0.34,height:0.30,tessellation:10},scene);
        cap.position.y=H/2+0.09;cap.material=hood;parts.push(cap);
        const body=BABYLON.Mesh.MergeMeshes(parts,true,true,undefined,true,true);body.name=name;return body;
    }

    function drawRemoteLabel(texture, name) {
        texture.clear();
        texture.drawText(String(name || 'Jogador').slice(0, 28), 12, 70, 'bold 42px sans-serif', '#ffffff', 'transparent', true);
    }

    function addRemote(id, name) {
        if (remotes.has(id) || !scene) { return; }
        const serial = remoteSerial++;
        // The engine (WorldRemoteSpawn) places avatars that have not sent a pose yet.
        const [spawnX, spawnZ] = terrain.RemoteSpawnSlot(serial);
        const avatar = spawnFromModel('character.wanderer', 'remote-' + id,
            new BABYLON.Vector3(spawnX, terrainHeight(spawnX, spawnZ) + 0.03, spawnZ), 0,
            () => { const m = buildHumanoid('remote-js-' + id, { shirt:new BABYLON.Color3(0.66,0.30,0.82), skin:new BABYLON.Color3(0.88,0.70,0.56) }); m.position.y = PLAYER_HEIGHT / 2; return m; }, false);

        const label = BABYLON.MeshBuilder.CreatePlane('remote-label-' + id, { width: 1.8, height: 0.36 }, scene);
        label.position = avatar.position.add(new BABYLON.Vector3(0, 1.925, 0));
        label.billboardMode = BABYLON.Mesh.BILLBOARDMODE_ALL;
        const texture = new BABYLON.DynamicTexture('remote-name-' + id, { width: 512, height: 100 }, scene, false);
        texture.hasAlpha = true;
        drawRemoteLabel(texture, name);
        const labelMat = new BABYLON.StandardMaterial('remote-label-mat-' + id, scene);
        labelMat.diffuseTexture = texture;
        labelMat.emissiveColor = new BABYLON.Color3(1, 1, 1);
        labelMat.opacityTexture = texture;
        label.material = labelMat;
        const entry = { serial, avatar, rig: characterRigs.get(avatar), label, texture, labelMat, visible: true };
        remotes.set(id, entry);
        remoteSlots.set(serial, entry);
        const { x, y, z } = avatar.position;
        terrain.AddRemoteAvatar(serial, avatar.name.length, x, y, z, avatar.rotation.y);
        if (dotnet && !id.startsWith('cast:')) dotnet.invokeMethodAsync('OnRemoteCount', remotes.size - sceneCast.count());
    }
    function renameRemote(id, name) { const p = remotes.get(id); if (p) drawRemoteLabel(p.texture, name); }
    const sceneCast = globalThis.createSceneCast(BABYLON, { getEngine: () => terrain, getScene: () => scene, authored, remotes, addRemote, renameRemote, removeRemote,
        loadSkin: async () => { await ensureGlbLoaders(); return fetchVerifiedGlb(G.UltimaCharacterSkinPreview.shirtAsset); } });

    function updateRemote(id, x, z, ry) {
        const p = remotes.get(id);
        if (!p || !Number.isFinite(x) || !Number.isFinite(z) || !Number.isFinite(ry)) { return; }
        // Outdoors the engine keeps targets within the world half size; authored rooms use their scene bounds.
        terrain.SetRemoteAvatarTarget(p.serial, x, z, ry, authored ? NaN : WORLD_HALF);
    }

    let actorHitboxes = new Float64Array(512);
    let hadHitboxes = false;
    const hitboxCenter = new BABYLON.Vector3();

    const limbHitboxes = new Float64Array(42);

    function writeHitbox(values, count, id, root, mesh) {
        const matrix = mesh.computeWorldMatrix(true);
        const { center, extendSize } = mesh.getBoundingInfo().boundingBox;
        BABYLON.Vector3.TransformCoordinatesToRef(center, matrix, hitboxCenter);
        const m = matrix.m, { x, y, z } = root.position;
        values[count++] = id;
        values[count++] = hitboxCenter.x - x;
        values[count++] = hitboxCenter.y - y;
        values[count++] = hitboxCenter.z - z;
        values[count++] = m[0] * extendSize.x;
        values[count++] = m[1] * extendSize.x;
        values[count++] = m[2] * extendSize.x;
        values[count++] = m[4] * extendSize.y;
        values[count++] = m[5] * extendSize.y;
        values[count++] = m[6] * extendSize.y;
        values[count++] = m[8] * extendSize.z;
        values[count++] = m[9] * extendSize.z;
        values[count++] = m[10] * extendSize.z;
        values[count++] = mesh.metadata?.contactLimb ?? 0;
        return count;
    }

    function tryLimbPose(id, rig, limb) {
        let count = 0;
        for (const mesh of rig.limbMeshes[limb]) {
            if (mesh.isEnabled() && mesh.isVisible) count = writeHitbox(limbHitboxes, count, id, rig.root, mesh);
        }
        return count > 0 && terrain.TryCharacterLimbPose(id, limb, limbHitboxes.subarray(0, count), count);
    }

    // The engine (PlayerLimbRetraction) chooses each attempt; this applies it and tests the meshes.
    function poseArm(shoulder, elbow, attempt) {
        shoulder.rotation.x = attempt[0];
        shoulder.rotation.z = attempt[1];
        elbow.rotation.x = attempt[2];
    }

    function retractArm(id, rig, limb) {
        const shoulder = rig.shoulders[limb - 1], elbow = rig.elbows[limb - 1];
        const { x, z } = shoulder.rotation, bend = elbow.rotation.x;
        for (let attempt = 0, pose; (pose = terrain.RetractArmAttempt(attempt, limb, x, z)).length; attempt++) {
            poseArm(shoulder, elbow, pose);
            if (tryLimbPose(id, rig, limb)) return true;
        }
        shoulder.rotation.x = x;
        shoulder.rotation.z = z;
        elbow.rotation.x = bend;
        return false;
    }

    function retractArmsTogether(contacts, resample) {
        const arms = [];
        for (let i = 0; i < contacts.length; i += 2) {
            const limb = contacts[i + 1], rig = characterRigs.get(characterFromContact(contacts[i]));
            if (!limb || limb > 2 || !rig?.limbMeshes[limb]?.length) continue;
            const shoulder = rig.shoulders[limb - 1], elbow = rig.elbows[limb - 1];
            arms.push({ shoulder, elbow, limb, x: shoulder.rotation.x, z: shoulder.rotation.z, bend: elbow.rotation.x });
        }
        if (arms.length < 2) return contacts;
        // Dois braços estendidos precisam ceder no mesmo quadro quando nenhum consegue
        // liberar sozinho o espaço ocupado pelos dois.
        for (let attempt = 0; terrain.RetractArmPairAttempt(attempt, 1).length; attempt++) {
            for (const arm of arms) poseArm(arm.shoulder, arm.elbow, terrain.RetractArmPairAttempt(attempt, arm.limb));
            const remaining = resample();
            let clear = true;
            for (let i = 1; i < remaining.length; i += 2) {
                if (remaining[i] === 1 || remaining[i] === 2) { clear = false; break; }
            }
            if (clear) return remaining;
        }
        for (const arm of arms) {
            arm.shoulder.rotation.x = arm.x;
            arm.shoulder.rotation.z = arm.z;
            arm.elbow.rotation.x = arm.bend;
        }
        return resample();
    }

    // The engine (PlayerLimbRetraction) places and solves each shorter step; this applies it.
    function shortenStep(rig, limb) {
        const leg = rig.legs[limb - 3], [forward, lateral, lift, pitch, yaw, swivel] = leg.stride;
        if (stepSurfacesDirty) syncStepSurfaces();
        const { x, y, z } = player.position;
        const step = attempt => terrain.ShortenedStepAttempt(attempt, leg.side, x, y, z, player.rotation.y,
            forward, lateral, lift, pitch, yaw, worldHasTunnels);
        if (!step(0).length) return;
        const hip = leg.hip.rotationQuaternion.clone(), knee = leg.knee.rotation.x, roll = leg.hipRoll.rotation.z;
        const ankle = leg.ankle.rotationQuaternion.clone();
        for (let attempt = 0, angles; (angles = step(attempt)).length; attempt++) {
            rigRenderer.applyLeg(leg, angles, 0, angles[3], yaw, swivel);
            if (tryLimbPose(-1, rig, limb)) {
                terrain.OnFootContact(angles[4]);
                return;
            }
        }
        leg.hip.rotationQuaternion.copyFrom(hip);
        leg.knee.rotation.x = knee;
        leg.hipRoll.rotation.z = roll;
        leg.ankle.rotationQuaternion.copyFrom(ankle);
    }

    function characterFromContact(id) {
        return id === -1 ? player : id === -3 ? wandererRoot : id === -2 ? guardianRoot : remoteSlots.get(id)?.avatar;
    }

    function syncCharacterHitboxes() {
        let count = 0;
        const p = player.position;
        function add(id, root) {
            for (const mesh of characterRigs.get(root).shadowMeshes) {
                if (!mesh.isEnabled() || !mesh.isVisible) continue;
                if (count + 14 > actorHitboxes.length) {
                    const grown = new Float64Array(actorHitboxes.length * 2);
                    grown.set(actorHitboxes);
                    actorHitboxes = grown;
                }
                count = writeHitbox(actorHitboxes, count, id, root, mesh);
            }
        }
        function addIfNear(id, root) {
            // The engine (PlayerCharacterSpace) sets the contact range.
            if (root && terrain.InContactRange(p.x, p.z, root.position.x, root.position.z)) add(id, root);
        }
        function gather() {
            count = 0;
            addIfNear(-2, guardianRoot);
            addIfNear(-3, wandererRoot);
            for (const { serial, avatar } of remoteSlots.values()) addIfNear(serial, avatar);
            if (count) add(-1, player);
        }
        function resample() {
            gather();
            return terrain.SetCharacterHitboxes(actorHitboxes.subarray(0, count), count);
        }
        gather();
        if (count || hadHitboxes) {
            let contacts = terrain.SetCharacterHitboxes(actorHitboxes.subarray(0, count), count);
            let retryArms = false;
            for (let i = 0; i < contacts.length; i += 2) {
                const id = contacts[i], limb = contacts[i + 1];
                if (!limb) continue;
                const rig = characterRigs.get(characterFromContact(id));
                if (!rig?.limbMeshes[limb]?.length || tryLimbPose(id, rig, limb)) continue;
                if (limb <= 2) {
                    if (!retractArm(id, rig, limb)) retryArms = true;
                } else if (id === -1) shortenStep(rig, limb);
            }
            if (retryArms) contacts = retractArmsTogether(contacts, resample);
            const corrections = contacts.length ? terrain.ResolveCharacterContacts() : [];
            for (let i = 0; i < corrections.length; i += 3) {
                const id = corrections[i], x = corrections[i + 1], z = corrections[i + 2];
                const root = characterFromContact(id), entry = remoteSlots.get(id);
                if (root) {
                    root.position.x = x;
                    root.position.z = z;
                }
                if (entry) {
                    entry.label.position.x = x;
                    entry.label.position.z = z;
                }
            }
        }
        hadHitboxes = count > 0;
    }
    function updateOtherCharacters(delta) {
        if (wandererRoot) updateCharacterPose(wandererRoot, delta, 0, dialoguePartner !== wandererRoot);
        if (guardianRoot) updateCharacterPose(guardianRoot, delta, 0);
        if (!remoteSlots.size) { return; }

        const frame = terrain.UpdateRemoteAvatars(delta, player.position.x, player.position.z);
        let hasFrustum = false;
        for (let i = 0; i < frame.length; i += REMOTE_FRAME_STRIDE) {
            const entry = remoteSlots.get(frame[i]);
            const { avatar, rig, label } = entry;
            const x = frame[i + 1], y = frame[i + 2], z = frame[i + 3], yaw = frame[i + 4];
            const position = avatar.position;
            if (x !== position.x || y !== position.y || z !== position.z) {
                position.set(x, y, z);
                label.position.set(x, y + 1.925, z);
            }
            if (yaw !== avatar.rotation.y) { avatar.rotation.y = yaw; }
            const flags = frame[i + 5];
            const nearPlayer = (flags & REMOTE_NEAR_PLAYER) !== 0;
            setCharacterShadows(rig, nearPlayer);
            if (!nearPlayer && !hasFrustum) {
                const view = scene.activeCamera;
                view.getViewMatrix().multiplyToRef(view.getProjectionMatrix(), remoteViewProjection);
                BABYLON.Frustum.GetPlanesToRef(remoteViewProjection, remoteFrustum);
                hasFrustum = true;
            }
            const visible = nearPlayer || remoteInView(x, y, z, entry.visible);
            if (visible !== entry.visible) {
                entry.visible = visible;
                avatar.setEnabled(visible);
                label.setEnabled(visible);
            }
            if (!(flags & REMOTE_POSE_READY)) { continue; }

            rig.upper.rotation.x = frame[i + 6];
            rig.upper.rotation.z = frame[i + 7];
            rig.head.rotation.x = frame[i + 8];
            rig.eyes.scaling.y = frame[i + 9];
            rig.elbows[0].rotation.x = rig.elbows[1].rotation.x = 0;
            rig.shoulders[0].rotation.x = frame[i + 10];
            rig.shoulders[1].rotation.x = frame[i + 11];
            const [left, right] = rig.legs;
            left.hip.rotation.x = frame[i + 12];
            left.knee.rotation.x = frame[i + 13];
            left.ankle.rotation.x = frame[i + 14];
            right.hip.rotation.x = frame[i + 15];
            right.knee.rotation.x = frame[i + 16];
            right.ankle.rotation.x = frame[i + 17];
            sceneCast.pose(entry);
            if (visible) entry.rig.castSkin?.(entry.seated ? entry.castSeat : null);
        }
    }

    function removeRemote(id) {
        const p = remotes.get(id);
        if (!p) { return; }
        terrain.RemoveRemoteAvatar(p.serial);
        remoteSlots.delete(p.serial);
        remotes.delete(id);
        p.avatar.dispose(); p.label.dispose(); p.texture.dispose(); p.labelMat.dispose();
        if (dotnet && !id.startsWith('cast:')) dotnet.invokeMethodAsync('OnRemoteCount', remotes.size - sceneCast.count());
    }

    // --- Mapa editável persistido (servidor autoritativo): tiles + jobs ---
    const mapTileMeshes = new Map(); // "cx,cz" -> mesh
    const mapJobMeshes = new Map();  // job.id -> { ring, label, texture, mat }

    // The cell size comes from app/Terrain/TerrainMapGrid.cs, shared with the server.
    function cellWorld(cx, cz) { const [x, z] = terrain.MapCellCenter(cx, cz); return { x, z }; }

    const MAP_TILE_STYLES = {
        pit: { color: [0.22, 0.15, 0.10], alpha: 0.92 },   // terra escavada
        path: { color: [0.78, 0.68, 0.48], alpha: 0.90 },  // caminho de terra batida
        water: { color: [0.16, 0.42, 0.72], alpha: 0.80 }, // água
        rock: { color: [0.45, 0.45, 0.48], alpha: 1.0 }    // rocha
    };

    function setMapTiles(tiles) {
        if (!scene) { return; }
        const seen = new Set();
        for (const key of Object.keys(tiles || {})) {
            const t = tiles[key] || {};
            const type = Object.hasOwn(MAP_TILE_STYLES, t.type) ? t.type : null;
            const [cx, cz] = key.split(',').map(Number);
            if (!type || !Number.isFinite(cx) || !Number.isFinite(cz)) continue;
            seen.add(key);
            const existing = mapTileMeshes.get(key);
            if (existing?.metadata.type === type) continue;
            // Each tile owns its material, including when its type changes.
            existing?.dispose(false, true);
            const w = cellWorld(cx, cz);
            const style = MAP_TILE_STYLES[type];
            const disc = BABYLON.MeshBuilder.CreateDisc('tile-' + type + '-' + key, { radius: 1.9, tessellation: 24 }, scene);
            disc.rotation.x = Math.PI / 2;
            disc.position.set(w.x, terrainHeight(w.x, w.z) + 0.05, w.z);
            const mat = new BABYLON.StandardMaterial('tile-' + type + '-mat-' + key, scene);
            mat.diffuseColor = new BABYLON.Color3(style.color[0], style.color[1], style.color[2]);
            mat.specularColor = new BABYLON.Color3(0, 0, 0);
            mat.alpha = style.alpha;
            disc.material = mat;
            disc.metadata = { type: type };
            mapTileMeshes.set(key, disc);
        }
        for (const key of Array.from(mapTileMeshes.keys())) {
            if (!seen.has(key)) {
                mapTileMeshes.get(key).dispose(false, true);
                mapTileMeshes.delete(key);
            }
        }
    }

    function setMapJobs(jobs) {
        if (!scene) { return; }
        const seen = new Set();
        for (const job of (jobs || [])) {
            if (!job || !job.id) { continue; }
            seen.add(job.id);
            const w = cellWorld(Number(job.cx), Number(job.cz));
            const y = terrainHeight(w.x, w.z);
            let entry = mapJobMeshes.get(job.id);
            if (!entry) {
                const ring = BABYLON.MeshBuilder.CreateTorus('job-' + job.id, { diameter: 3.2, thickness: 0.2, tessellation: 24 }, scene);
                ring.position.set(w.x, y + 0.3, w.z);
                const rmat = new BABYLON.StandardMaterial('job-mat-' + job.id, scene);
                rmat.emissiveColor = new BABYLON.Color3(0.95, 0.62, 0.12);
                rmat.diffuseColor = new BABYLON.Color3(0, 0, 0);
                ring.material = rmat;
                const label = BABYLON.MeshBuilder.CreatePlane('job-label-' + job.id, { width: 2.6, height: 0.55 }, scene);
                label.position.set(w.x, y + 1.7, w.z);
                label.billboardMode = BABYLON.Mesh.BILLBOARDMODE_ALL;
                const texture = new BABYLON.DynamicTexture('job-tex-' + job.id, { width: 512, height: 110 }, scene, false);
                texture.hasAlpha = true;
                const lmat = new BABYLON.StandardMaterial('job-lmat-' + job.id, scene);
                lmat.diffuseTexture = texture;
                lmat.opacityTexture = texture;
                lmat.emissiveColor = new BABYLON.Color3(1, 1, 1);
                label.material = lmat;
                entry = { ring: ring, label: label, texture: texture, mat: lmat };
                mapJobMeshes.set(job.id, entry);
            }
            const pct = Math.round(Math.max(0, Math.min(1, Number(job.progress) || 0)) * 100);
            entry.texture.clear();
            entry.texture.drawText((job.ownerName || '?') + ' — ' + pct + '%', 10, 74,
                'bold 44px sans-serif', '#ffd27d', 'transparent', true, true);
        }
        for (const id of Array.from(mapJobMeshes.keys())) {
            if (!seen.has(id)) {
                const entry = mapJobMeshes.get(id);
                entry.ring.dispose(); entry.label.dispose(); entry.texture.dispose(); entry.mat.dispose();
                mapJobMeshes.delete(id);
            }
        }
    }

    function tick(nowMs) {
        if (nowMs - lastTick < hudTickMs) { return; }
        lastTick = nowMs;
        if (dotnet && player) {
            const fin = (v) => (Number.isFinite(v) ? v : 0);
            dotnet.invokeMethodAsync('OnMoveTick', fin(player.position.x), fin(player.position.y), fin(player.position.z), fin(cappedRendering() ? drawnFps : engine.getFps()));
        }
        if (player) {
            if (!authored) updateGardenLights();
            const { x, z } = player.position, yaw = player.rotation.y;
            const epoch = worldTimeAnchor ? worldTimeAnchor.epoch + nowMs - worldTimeAnchor.monotonic : Date.now();
            const markers = Array.from(remotes.values(), ({ avatar, visible }) => visible && Math.hypot(avatar.position.x - x, avatar.position.z - z) <= hudMarkerRange ? [avatar.position.x, avatar.position.z, 1] : null).filter(Boolean);
            let radar = null, windRadar = null;
            if (!authored) {
                localWind = terrain.SampleWind(x, z, epoch / 1000, windLevel);
                localBearing = Math.atan2(localWind[0], localWind[1]);
                gardenCanopy.sampleWind(epoch / 1000, windLevel, nowMs * .001);
                gardenGrass.sampleWind(epoch / 1000, windLevel, localWind);
                if (windDebug) windRadar = terrain.SampleWindRadar(x, z, epoch / 1000, windLevel);
                for (const npc of [guardianRoot, wandererRoot]) if (npc) markers.push([npc.position.x, npc.position.z, 0]);
                const refresh = terrain.RadarRefresh(x, z, radarX, radarZ, nowMs, nextRadar);
                if (!Number.isNaN(refresh[0])) {
                    [radarX, radarZ, nextRadar] = refresh;
                    radar = [radarX, radarZ, terrain.SampleRadarTile(radarX, radarZ)];
                }
            }
            // The engine (WorldHud) decides the range, bearings, compass points and colour bands; the HUD only draws.
            const room = authored?.walk ?? null, sun = authored ? null : skySample, wind = authored ? null : localWind;
            const readings = Array.from(terrain.HudReadings(sun?.[0] ?? NaN, sun?.[1] ?? NaN, sun?.[2] ?? NaN,
                wind?.[0] ?? NaN, wind?.[1] ?? NaN, wind?.[2] ?? NaN,
                room ? Math.max(room.maxX - room.minX, room.maxZ - room.minZ) : NaN));
            host.postEvent('WorldHud', [{ x, z, yaw, epoch, markers, radar, windRadar, room, readings, light: naturalLight }]);
            host.sendPose(x, z, yaw);
        }
    }

    // Boot do motor: cache local (OPFS) aquece antes da cena; GLB do catálogo assinado
    // entra em fire-and-forget; ouvintes de DOM só na main thread (no worker, o input
    // chega pela ponte de mensagens via api.input).
    async function boot() {
        const initStart = performance.now();
        try {
            if (dom) {
                const runtime = G.getDotnetRuntime(0);
                const exports = await runtime.getAssemblyExports(runtime.getConfig().mainAssemblyName);
                terrain = exports.Ultima.Terrain.BrowserExports;
            } else {
                terrain = await host.terrainRuntime;
            }
            terrain.Reset(!!authored);
            standardProfile = terrain.ConfigureFramePacing(graphicsStyle);
            [hudTickMs, hudMarkerRange] = terrain.HudSampling();
            const { body, anatomy } = JSON.parse(terrain.ConfigurePlayer(JSON.stringify(host.bodyProfile ?? null)));
            playerBody = body;
            cameraClearance = terrain.CameraClearance();
            playerAnatomy = anatomy;
            CAM_UP.y = body.height / 2;
            if (G.game && G.game.assets) {
                await G.game.assets.init(host.build);
                if (!authored) await warmTextures();
            }
            // No worker o OffscreenCanvas não tem layout nem devicePixelRatio: o shell
            // mede (CSS × densidade) e o tamanho é aplicado daqui; sem isso o canvas
            // ficaria no 300×150 padrão esticado pela tela (regressão da migração).
            // F7d-2: um canvas aceita UM tipo de contexto — se a tentativa WebGPU tocar o
            // canvas e falhar, o WebGL nunca mais sobe nele ("experimental-webgl is not a
            // valid enum"). Por isso: (1) sondamos o ADAPTADOR sem tocar o canvas e só
            // criamos o motor WebGPU quando ele responde; (2) se mesmo assim o motor
            // falhar, o canvas está queimado — erro fatal limpo e o shell recarrega em
            // main com gpu=0 (canvas novo, direto WebGL).
            // The garden's instanced materials need nine vertex-buffer bindings.
            const requiredVertexBuffers = 9;
            let adapter = null;
            if (!host.gpuOff && typeof navigator !== 'undefined' && navigator.gpu && BABYLON.WebGPUEngine) {
                try { adapter = await navigator.gpu.requestAdapter(); }
                catch (e) { adapter = null; }
            }
            const antialias = !economy && (!standardProfile || (!!authored?.cast && graphicsLevels.msaa !== 1));
            const adaptToDeviceRatio = false;
            if (adapter?.limits.maxVertexBuffers >= requiredVertexBuffers) {
                const gpu = new BABYLON.WebGPUEngine(host.canvas, {
                    adaptToDeviceRatio, antialias, stencil: false,
                    deviceDescriptor: { requiredLimits: { maxVertexBuffers: requiredVertexBuffers } }
                });
                await gpu.initAsync();   // falha aqui = canvas queimado: propaga pro fatal
                engine = gpu;
            } else {
                engine = new BABYLON.Engine(host.canvas, antialias, { adaptToDeviceRatio, stencil: false });
            }
            if (host.windowFrames) engine.customAnimationFrameRequester = host.windowFrames;
            buildScene(host.canvas);
            if (host.liveGraphics) applyGraphicsSettings(host.liveGraphics);
            else applySize(dom ? host.canvas.clientWidth : host.size?.width, dom ? host.canvas.clientHeight : host.size?.height,
                dom ? globalThis.devicePixelRatio : host.size?.dpr);
            // Cena pronta: o shell só resolve o game.init DAQUI para frente — o C# passa
            // a registrar modelos com a cena garantida (antes: "cena ainda não criada").
            if (host.onCoreReady) { host.onCoreReady(); }
            if (!authored) void glbLoadAll();   // assets GLB CC0 do catálogo assinado (fire-and-forget)
            if (pageVisible) engine.runRenderLoop(renderFrame);

            scene.executeWhenReady(() => {
                let rendererName = 'WebGL';
                try {
                    const glInfo = engine.getGlInfo();
                    if (glInfo && (glInfo.renderer || glInfo.vendor)) { rendererName = glInfo.renderer || glInfo.vendor; }
                } catch (e) { /* identificação não suportada */ }
                dotnet.invokeMethodAsync('OnEngineReady', String(rendererName));
                if (dom && host.canvas.focus) { host.canvas.focus(); }
            });
            if (dom) { window.__initMs = Math.round(performance.now() - initStart); }
        } catch (e) {
            console.error('[motor] falha no boot:', e);
            if (host.onCoreError) { host.onCoreError(String(e && e.message || e)); }
        }
    }

    function renderFrame() {
        const frameStart = performance.now();
        // WebGPU submits after the render callback returns. Resize before encoding the next frame.
        if (resizeForBudget) applySize(...viewportMetrics);
        drainModelQueue(frameStart);
        // Browser tests set ultimaFixedStep (seconds) to measure motion independently of the frame rate.
        const delta = lastFrameAt === null ? 0 : G.ultimaFixedStep || Math.min(.05, (frameStart - lastFrameAt) / 1000);
        G.ultimaFrameStep = delta;
        lastFrameAt = frameStart;
        if (inputDirty) {
            inputFrame = terrain.ReadPlayerInput();
            inputDirty = false;
        }
        if (cappedRendering()) {
            const [x, z, moveX, moveZ, lookX, lookY] = inputFrame;
            if ((!frozen && (x || z || moveX || moveZ || lookX || lookY)) ||
                camPending.dx || camPending.dy || camPending.wheel) activeDrawUntil = frameStart + 180;
        }
        syncColliders();
        if (cameraView === 2) advanceCamera(delta, inputFrame);
        const previousX = player.position.x, previousZ = player.position.z;
        const travelled = movePlayer(delta, inputFrame);
        if (player) {
            const { x, z } = player.position;
            updateCharacterPose(player, delta, travelled);
            if (!authored) ensureChunksAround(x, z);
        }
        if (cameraView !== 2) advanceCamera(delta, inputFrame);
        const p = player.position;
        updateOtherCharacters(delta);
        sceneCast.drawLinks(player.position, scene.activeCamera?.globalPosition, frameStart, worldTimeAnchor ? worldTimeAnchor.epoch + frameStart - worldTimeAnchor.monotonic : Date.now(), weatherMode);
        if (authored) terrain.SetPlayerPosition(p.x, p.y, p.z);
        else {
            const g = guardianRoot.position, w = wandererRoot.position;
            terrain.SetCharacterPositions(p.x, p.y, p.z, g.x, g.y, g.z, w.x, w.y, w.z);
        }
        syncCharacterHitboxes();
        const playerRig = characterRigs.get(player);
        if (playerRig?.skinPreview) {
            const vx = delta > 0 ? (p.x - previousX) / delta : 0;
            const vz = delta > 0 ? (p.z - previousZ) / delta : 0;
            const cloth = terrain.AdvancePlayerOutfit(vx, vz, authored ? 0 : localWind[2], player.rotation.y, playerRig.gaitPhase ?? 0, delta, localBearing);
            const authoredPose = terrain.AdvancePlayerAuthoredPose(delta, playerRig.action ? playerRig.action.elapsed / playerRig.action.duration : -1);
            if (playerPosture?.[6] > 0 || authoredPose[0] > 0) activeDrawUntil = frameStart + 260;
            playerRig.skinPreview(cameraFloor, delta, playerPosture, cloth, cameraFloor - FOOT_GAP, authoredPose);
        }
        palmContact.update(playerRig, gardenCarry.groundLoad());
        applyCameraView(p);
        if (!authored) {
            checkNear();
            updateNearbyObject();
        }
        if (crowdCount) { updateCrowd(delta); }
        updateCollectionPreview(frameStart);
        // Pace GPU submissions without throttling the C# simulation or input sampling.
        const active = frameStart < activeDrawUntil;
        if (terrain.FrameDrawDue(frameStart, lastDrawAt, active, softwareRenderer)) {
            drawDeltaMs = Number.isFinite(lastDrawAt) ? frameStart - lastDrawAt : 0;
            if (drawDeltaMs > 0) drawnFps = 1000 / drawDeltaMs;
            lastDrawAt = frameStart;
            const submitStart = performance.now();
            scene.render();
            if (terrain.FrameAfterDraw(frameStart, drawDeltaMs, performance.now() - submitStart, active, softwareRenderer))
                resizeForBudget = true;
        }
        framePerf(performance.now() - frameStart);
        tick(performance.now());
    }

    // A ponte do navegador entrega a mesma entrada ao motor nos dois modos.
    const input = {
        key(code, down) {
            if (code === 'KeyR') {
                if (down) input.carry();
                return;
            }
            if ((!frozen || !down) && terrain?.SetPlayerInputKey(code, !!down)) { inputDirty = true; }
        },
        stick(which, x, y) {
            if ((!frozen || (!x && !y)) && terrain?.SetPlayerInputTouch(which === 'look', x, y)) { inputDirty = true; }
        },
        pad(x, y, lookX, lookY, dpadX, dpadY) {
            const state = terrain?.SetPlayerInputPad(x, y, lookX, lookY, dpadX, dpadY) ?? 0;
            if (state & 1) { inputDirty = true; }
            if (state & 2) { setActiveInput('gamepad'); }
        },
        padDisconnected() { if (activeInput === 'gamepad') { setActiveInput('keyboard'); } },
        // Flags from PlayerGamepadButtons.Events: 1 interact, 2 close, 4 camera, 8 pressed, 16 keys changed, 32 carry.
        padButtons(mask) {
            const events = terrain?.SetPlayerInputButtons(mask) ?? 0;
            if (events & 16) { inputDirty = true; }
            if (events & 8) { setActiveInput('gamepad'); }
            if (events & 1) { interact(); }
            if (events & 4) { input.cycleCameraView(false); }
            if (events & 2) { dotnet.invokeMethodAsync('OnClose'); }
            if (events & 32) { input.carry(); }
        },
        camera(dx, dy, wheel, deltaMode) { camPending.dx += dx || 0; camPending.dy += dy || 0; camPending.wheel += (wheel || 0) * (deltaMode === 1 ? 40 : 1); },
        cycleCameraView(capture = true) {
            if (!camera || !perspectiveCamera || frozen || preview) return;
            cameraView = terrain.CycleCameraView(player.rotation.y);
            host.onCameraView?.(cameraView, capture);
            cameraFrame = null;
            perspectiveCamera.layerMask = cameraView === 1 ? camera.layerMask & ~PLAYER_LAYER : camera.layerMask;
            scene.activeCamera = cameraView === 0 ? camera : perspectiveCamera;
            sceneShadows?.splitFrustum?.();
        },
        action() { interact(); },
        carry() {
            if (!player || frozen || preview || authored || buildMode !== 'off' || characterRigs.get(player)?.action) return;
            gardenCarry.toggle();
        },
        terrainClick(sx, sy) { terrainClickImpl(sx, sy); },
        terrainHover(point) { setCollectionPointer(point); },
        cancel() { dotnet.invokeMethodAsync('OnClose'); },
        clear() {
            terrain?.StopPlayer();
            terrain?.ClearPlayerInput(false);
            camPending.dx = camPending.dy = camPending.wheel = 0;
            inputDirty = true;
        },
        resize(w, h, dpr) {
            if (!engine) { return; }
            terrain?.ResetFramePacing();
            applySize(w, h, dpr || (dom ? globalThis.devicePixelRatio : host.size?.dpr) || 1);
        },
        inputMode(kind) { setActiveInput(kind); }
    };

    // Tamanho de render no worker. Semântica do Babylon (AbstractEngine.resize/setSize):
    // setSize recebe o tamanho do buffer em pixels. A escala 1/densidade permite
    // ao Babylon converter as coordenadas CSS usadas na seleção para esse buffer,
    // como no adaptToDeviceRatio da main thread.
    function applySize(width, height, dpr) {
        if (!engine) { return; }
        resizeForBudget = false;
        width ||= 1280;
        height ||= 720;
        viewportMetrics = [width, height, dpr];
        const ratio = Math.max(authored?.cast && !economy && !manualGraphicsScale ? 2 : 0, terrain.FrameRenderRatio(width, height, dpr || 1, softwareRenderer));
        engine.setHardwareScalingLevel(1 / ratio);
        engine.setSize(Math.max(1, Math.floor(width * ratio)), Math.max(1, Math.floor(height * ratio)));
    }

    function grassQualityFor(density) {
        return terrain.GrassQuality(playerBody.species, density, cappedRendering(), graphicsStyle,
            graphicsLevels.density ?? -1, graphicsLevels.grassNear > 15 ? graphicsLevels.grassNear : 100,
            graphicsLevels.grassFar > 40 ? graphicsLevels.grassFar : 100);
    }

    function applyEnvironmentLight() {
        scene.environmentIntensity = environmentLight * (graphicsLevels.ibl ?? 100) / 100;
    }

    function applyShrubLod(close, distant) {
        const factor = graphicsLevels.vegetation > 15 ? graphicsLevels.vegetation / 100 : 1;
        const distance = (cappedRendering() ? 13 : 21) * factor;
        if (lastShrubLod === distance && close.getLODLevelAtDistance(distance) === distant) return;
        close.removeLODLevel(distant);
        close.addLODLevel(distance, distant);
        lastShrubLod = distance;
    }

    function applyGraphicsSettings([scale, density, shadows, fxaa, levels]) {
        if (!scene || !engine || !liveGraphicsEffects) return false;
        const resolution = Number(scale);
        if (resolution !== manualGraphicsScale) {
            manualGraphicsScale = resolution;
            terrain.SetManualRenderScale(resolution);
            applySize(...(viewportMetrics ?? (dom
                ? [host.canvas.clientWidth, host.canvas.clientHeight, globalThis.devicePixelRatio]
                : [host.size?.width, host.size?.height, host.size?.dpr])));
        }
        graphicsLevels = JSON.parse(levels || '{}');
        if (gardenGrass) gardenGrass.setQuality(grassQualityFor(density));
        if (gardenCanopy) {
            const factor = graphicsLevels.vegetation > 15 ? graphicsLevels.vegetation / 100 : 1;
            gardenCanopy.setDetailRange(terrain.VisionDetailRanges(playerBody.species, cappedRendering())[2] * factor);
        }
        const close = glbRegistry.get('scenery.bush')?.proto;
        const distant = glbRegistry.get('scenery.bush-lod2')?.proto;
        if (close && distant) applyShrubLod(close, distant);
        applyEnvironmentLight();
        liveGraphicsEffects.apply(graphicsLevels, shadows === '1', fxaa === '1');
        return true;
    }

    // Shared renderer identity exposed for diagnostics.
    const assetsReal = G.game && G.game.assets ? G.game.assets : null;
    const CORE_ID = 'core-' + Math.random().toString(36).slice(2, 8);

    // Mescla em G.game (assets.js/net.js/... podem ter registrado antes).
    function resetPlayerGait() {
        terrain?.StopPlayer();
        terrain?.ResetFootContacts();
        terrain?.ResetPlayerPosture();
        playerPosture = null;
        const rig = characterRigs.get(player);
        if (rig) { rig.gaitPhase = rig.gaitWeight = 0; }
    }

    function placePlayer(x, z) {
        const [clearX, clearZ] = terrain.PlacePlayer(x, terrainHeight(x, z) + FOOT_GAP, z);
        cameraFloor = terrainHeight(clearX, clearZ) + FOOT_GAP;
        player.position.set(clearX, cameraFloor, clearZ);
        cameraFrame = null;
    }

    const api = {
        setPageVisible(visible) {
            if (pageVisible === visible) return;
            pageVisible = visible;
            if (!scene) return;
            lastDrawAt = -Infinity;
            lastFrameAt = null;
            activeDrawUntil = 0;
            terrain?.ResetFramePacing();
            if (visible) engine.runRenderLoop(renderFrame);
            else { input.clear(); engine.stopRenderLoop(renderFrame); }
        },
        setFrozen(value, speaker) {
            frozen = !!value;
            dialoguePartner = !frozen || !speaker ? null : speaker === 'Andarilho' ? wandererRoot : guardianRoot;
            terrain?.StopPlayer();
            if (frozen) {
                terrain?.ClearPlayerInput(true);
                inputDirty = true;
            }
        },
        characterAction: playCharacterAction,
        characterDialogueLine(speaker, length) {
            const rig = characterRigs.get(speaker === 'Você' ? player : dialoguePartner);
            if (rig) { rig.speaking = Math.max(0.65, Math.min(3.2, length * 0.038)); }
        },
        resetPlayer() {
            gardenCarry.interrupt();
            resetPlayerGait();
            if (player) { placePlayer(defaultSpawn.x, defaultSpawn.z); player.rotation.y = defaultSpawn.ry; }
            if (camera) {
                terrain.ResetCamera(player.rotation.y);
                cameraFrame = null;
                camera.alpha = initialCamera.alpha;
                camera.beta = initialCamera.beta;
                camera.radius = zoomTarget = initialCamera.radius;
            }
        },
        teleportToGuardian() {
            if (!player || !camera) return false;
            gardenCarry.interrupt();
            resetPlayerGait();
            placePlayer(NPC_POSITION.x, NPC_POSITION.z + 2.0);
            player.rotation.y = Math.PI;
            camera.target.set(player.position.x, player.position.y + CAM_UP.y, player.position.z);
            checkNear();
            return true;
        },
        balance: {
            setProfile(profile) {
                return typeof profile === 'string' && terrain?.SetPlayerBalanceProfile(profile) === true;
            },
            impulse(lateral, forward) {
                return Number.isFinite(lateral) && Number.isFinite(forward) &&
                    terrain?.ApplyPlayerBalanceImpulse(lateral, forward) === true;
            },
            state() {
                if (!terrain) return null;
                const [profile, state, mass, x, y, z, captureX, captureZ, margin, gravity, airborne] = terrain.GetPlayerBalance();
                return { profile: ['normal', 'drunk', 'focused'][profile],
                    state: ['stable', 'swaying', 'stumbling', 'fallen'][state], mass, gravity, weight: mass * gravity, airborne: !!airborne,
                    center: { x, y, z }, capture: { x: captureX, z: captureZ }, margin };
            }
        },
        addRemote,
        renameRemote,
        updateRemote,
        removeRemote,
        setMapTiles,
        setMapJobs,
        // Edição do mundo (F4/F6): replay do boot (mapa) e ops ao vivo (eventos).
        setWorldEdits(edits, revision) { setWorldEdits(edits, revision); },
        setPlacements(list) { setPlacements(list); },
        applyWorldOp(op) { return applyWorldOp(op); },
        setCollectedResources(entries) { setCollectedResources(entries); },
        palmDebug(enabled) { return palmContact.debug(enabled); },
        palmErrors() { return palmContact.errors(); },
        carryStatus() { return gardenCarry.status(); },
        setCast(cast) { return sceneCast.set(cast); }, castStatus() { return sceneCast.status(); },
        carryBarePatches() { return gardenCarry.barePatches(); },
        windDebugMode(enabled) { return windDebug = enabled ?? windDebug; },
        setDustSettings(options) {
            dustSettings = options;
            pathEffects?.configureDust(options);
        },
        setWeather(mode) {
            weatherMode = mode;
            if (terrain) terrain.SetWeather(mode, false);
        },
        syncWorldTime(epoch) {
            if (!Number.isFinite(epoch)) return;
            worldTimeAnchor = { epoch, monotonic: performance.now() };
            terrain?.ResetSky();
        },
        skyStatus() { return skySample && Array.from(skySample); },
        // The light as drawn, for scenarios: sun and sky intensity, sun direction, moon visibility and fog density.
        lightingStatus() {
            const sun = scene.getLightByName('sun');
            return { direct: sun.intensity, ambient: scene.getLightByName('hemi').intensity, directionY: sun.direction.y,
                moon: scene.getMeshByName('moon').visibility, fog: scene.fogDensity };
        },
        weatherStatus() {
            return { mode: weatherMode, rain: rainLevel, drops: rainParticles?.getActiveCount() ?? 0,
                materials: groundMaterials.length, vegetation: updateDistantWind.count };
        },
        // Sonda de altura (debug/validação): altura efetiva com as edições aplicadas.
        selectStation(id) { authoredGeometry?.selectStation(id); },
        heightAt(x, z) { return Math.round(terrainHeight(x, z) * 100) / 100; },
        // Sonda de render: estado do material/vertex colors de um chunk (debug F7c).
        debugChunk(x, z) {
            const ccx = Math.floor(x / CHUNK), ccz = Math.floor(z / CHUNK);
            const ch = chunkMap.get(chunkKey(ccx, ccz));
            if (!ch) { return { chunk: 'ausente' }; }
            const col = ch.mesh.getVerticesData(BABYLON.VertexBuffer.ColorKind);
            const pos = ch.mesh.getVerticesData(BABYLON.VertexBuffer.PositionKind);
            const texture = ch.mesh.material?.diffuseTexture;
            return {
                chunk: chunkKey(ccx, ccz),
                useVertexColors: ch.mesh.useVertexColors,
                hasVertexAlpha: ch.mesh.hasVertexAlpha,
                colorLen: col ? col.length : 0,
                colorSample: col ? [col[0], col[1], col[2], col[3]].map(function (v) { return Math.round(v * 100) / 100; }) : null,
                matName: ch.mesh.material ? ch.mesh.material.name : null,
                hasDiffuseTex: !!(ch.mesh.material && ch.mesh.material.diffuseTexture),
                hasEmissiveTex: !!ch.mesh.material?.emissiveTexture,
                diffuseColor: ch.mesh.material ? ch.mesh.material.diffuseColor.toString() : null,
                matCount: scene.materials.length,
                subMeshes: ch.mesh.subMeshes ? ch.mesh.subMeshes.length : -1,
                matIsReady: ch.mesh.material && ch.mesh.material.isReady ? ch.mesh.material.isReady(ch.mesh, true) : null,
                activeMeshCount: scene.getActiveMeshes().length,
                totalVertices: ch.mesh.getTotalVertices(),
                terrainEngine: "csharp-wasm",
                meshSource: ch.mesh.metadata?.meshSource,
                volume: ch.mesh.metadata?.volume === true,
                indicesCount: ch.mesh.getTotalIndices ? ch.mesh.getTotalIndices() : null,
                depthFunc: ch.mesh.material && ch.mesh.material.needDepthPrePass,
                texCanvasSample: (function () {
                    try {
                        const t = texture;
                        if (!t || !t.getContext) { return 'sem textura'; }
                        const c = t.getContext();
                        const center = Math.floor(t.getSize().width / 2);
                        const d = c.getImageData(center, center, 1, 1).data;
                        return [d[0], d[1], d[2], d[3]];
                    } catch (e) { return 'erro: ' + (e && e.message); }
                })(),
                texSize: (function () {
                    const t = texture;
                    return t && t.getSize ? t.getSize().width : null;
                })(),
                verts: pos ? pos.length / 3 : 0,
            };
        },
        // Sonda do MESH: y do vértice mais próximo de (x,z) nos chunks em cena.
        probeMesh(x, z) {
            let best = null;
            for (const ch of chunkMap.values()) {
                const pos = ch.mesh.getVerticesData(BABYLON.VertexBuffer.PositionKind);
                if (!pos) { continue; }
                for (let i = 0; i < pos.length; i += 3) {
                    const d = Math.hypot(pos[i] - x, pos[i + 2] - z);
                    if (best === null || d < best.d) { best = { d: d, y: pos[i + 1] }; }
                }
            }
            return best ? { d: Math.round(best.d * 100) / 100, y: Math.round(best.y * 100) / 100 } : null;
        },
        build: {
            mode(m, opts) {
                // The engine (WorldBuildTool) validates the settings; zero or empty keeps the current value.
                const number = value => (value ? Number(value) : 0);
                const changed = terrain.SelectBuildMode(m || 'off', opts?.asset ? String(opts.asset) : '',
                    number(opts?.r), number(opts?.dh), opts?.mat ? String(opts.mat) : '');
                if (changed) clearTunnelGuide();
                buildMode = terrain.BuildMode();
                if (buildMode !== 'collect') { setCollectionPointer(null); }
                if (host.onBuildMode) { host.onBuildMode(buildMode); }
                return buildMode;
            },
            state() { const st = JSON.parse(terrain.BuildState()); st.chunks = chunkMap.size; return st; }
        },
        models: {
            // Chamado pelo ModelLoader (C#) com o descritor JSON de cada modelo. O trabalho
            // pesado entra na fila com orçamento por frame (game.perf.report() mostra o efeito).
            register(json, placeholder) {
                try {
                    const desc = JSON.parse(json);
                    if (!scene) { throw new Error('cena ainda não criada'); }
                    if (modelRegistry.has(desc.id)) { return false; }
                    enqueueModel(desc, placeholder);
                    return true;
                } catch (e) {
                    modelStatus.errors.push(String(e && e.message || e));
                    console.warn('[modelos] falha ao registrar', e);
                    return false;
                }
            },
            loaderDone(log) { modelStatus.log = Array.from(log || []); },
            status() { return JSON.parse(JSON.stringify(modelStatus)); },
            get(id) { const m = modelRegistry.get(id); return m ? m.desc : null; },
            // Variação paramétrica (PLAN-PLAYER-ASSETS fase 2): o C# (ponte do shell)
            // reconstrói o descritor com novos Seed/Detalhe e a cena troca + re-espalha.
            async vary(id, opts) {
                if (typeof host.varyModel !== 'function') { throw new Error('ponte de variação indisponível'); }
                const o = opts || {};
                const json = await host.varyModel(id, o.seed | 0, o.detail === undefined ? 1 : Number(o.detail));
                if (!json) { throw new Error('modelo ' + id + ' não carregado (DLL ausente)'); }
                return replaceModel(json);
            }
        },
        glb: {
            status() {
                const out = JSON.parse(JSON.stringify(glbStatus));
                out.instances = {};
                for (const [id, g] of glbRegistry) { out.instances[id] = g.proto.instances.length; }
                return out;
            },
            get(id) { const g = glbRegistry.get(id); return g ? g.entry : null; },
            // Costura para produtores futuros (IA interna, API, upload do jogador):
            // registra bytes GLB já confiáveis, normaliza (scaleM). Devolve true (o
            // protótipo é interno do motor — pela ponte do worker só viajam valores JSON).
            async register(id, bytes, opts) {
                if (!scene) { throw new Error('cena ainda não criada'); }
                if (glbRegistry.has(id)) { return false; }
                const proto = await importGlbProto(id, bytes, (opts && opts.scaleM) || 1);
                if (opts && opts.shadows && sceneShadows) { sceneShadows.addShadowCaster(proto); }
                glbRegistry.set(id, { proto: proto, entry: { id: id, file: 'runtime:' + id, sha256: null } });
                glbStatus.loaded.push(id + ' (runtime)');
                flushPendingPlacements();
                return true;
            },
            // Espalha um asset registrado em posições determinísticas por id (fase 4):
            // usado pela oficina em C# para os assets do mundo compartilhado.
            scatter(id, opts) { return scatterSeeded(id, opts); }
        },
        crowdStatus() { return crowd?.status() || { requested: crowdCount, error: crowdError }; },
        applyGraphicsSettings,
        graphicsStatus() {
            const pacing = terrain?.FramePacingStatus(softwareRenderer) ?? [1, NaN];
            return { style: graphicsStyle, env: envOk, pageVisible, softwareRenderer,
                resolutionScale: pacing[0], targetFps: Number.isNaN(pacing[1]) ? null : pacing[1], ...graphicsEffects, ...liveGraphicsEffects?.status };
        },
        perf: {
            // Custo de CPU do loop de render (sem incluir a espera de GPU): amostras dos
            // últimos 600 frames, medianas e máximos para validar o orçamento dos modelos.
            report() {
                const c = perfCpu.slice().sort((a, b) => a - b);
                const p = (q) => c.length ? c[Math.min(c.length - 1, Math.floor(c.length * q))] : 0;
                return {
                    budgetMs: MODEL_BUDGET_MS,
                    batch: MODEL_SCATTER_BATCH,
                    frames: perfCpu.length,
                    medianaMs: p(0.5),
                    p95Ms: p(0.95),
                    p99Ms: p(0.99),
                    maxMs: Math.round(perfCpuMax * 100) / 100,
                    over33: perfCpu.filter((v) => v > 33).length
                };
            }
        },
        input,
        assetsReport() { return assetsReal ? assetsReal.report() : null; },
        renderSize() { return engine ? { width: engine.getRenderWidth(), height: engine.getRenderHeight(), canvasW: host.canvas.width, canvasH: host.canvas.height, scaling: engine.getHardwareScalingLevel() } : null; },
        cameraState() { return camera ? { alpha: camera.alpha, beta: camera.beta, radius: camera.radius, zoom: zoomTarget, view: cameraView } : null; },
        // A world point on the view in CSS pixels: on the ground at (x, z), or at the given height (scenarios click it).
        project(x, z, height) {
            const hit = scene.pickWithRay(new BABYLON.Ray(new BABYLON.Vector3(x, 100, z), new BABYLON.Vector3(0, -1, 0)), mesh => mesh.name.startsWith('ground-'));
            if (!hit?.pickedPoint) return null;
            const viewport = scene.activeCamera.viewport.toGlobal(engine.getRenderWidth(), engine.getRenderHeight());
            const target = height == null ? hit.pickedPoint : new BABYLON.Vector3(x, height, z);
            const point = BABYLON.Vector3.Project(target, BABYLON.Matrix.Identity(), scene.getTransformMatrix(), viewport);
            const scale = engine.getHardwareScalingLevel();
            return { x: point.x * scale, y: point.y * scale, height: hit.pickedPoint.y };
        },
        // Scenarios place the player at a point and height (inside a tunnel, on a roof).
        setPlayerPose(x, y, z) { player.position.set(x, y, z); return true; },
        playerBody() { return playerBody; },
        playerState() { return player ? { x: player.position.x, y: player.position.y, z: player.position.z, ry: player.rotation.y } : null; },
        coreId() { return CORE_ID; }
    };
    G.game = G.game || {};
    Object.assign(G.game, api);
    if (assetsReal) { G.game.assets = assetsReal; }
    boot();
    return api;
        }
    };
})();
