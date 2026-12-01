import { contextualize, memoryCommand } from './guardian-memory.mjs';
export { useMemoryPlugin } from './guardian-memory.mjs';

let database;
const attempts = new Map();
const sessions = 'sessions';

function open() {
    return database ??= new Promise((resolve, reject) => {
        const request = indexedDB.open('ultima-genius', 1);
        request.onupgradeneeded = () => request.result.createObjectStore(sessions);
        request.onerror = () => reject(request.error);
        request.onsuccess = () => {
            const db = request.result;
            db.onversionchange = () => { db.close(); database = null; };
            resolve(db);
        };
    }).catch(error => { database = null; throw error; });
}

export function npcConversationId(npc) {
    return JSON.stringify(['player', game.player.uuid(), npc]);
}

export function guardianConversationId() { return npcConversationId('guardia'); }

export async function load(id) {
    const db = await open();
    return new Promise((resolve, reject) => {
        const transaction = db.transaction(sessions, 'readwrite');
        const store = transaction.objectStore(sessions);
        const request = store.get(id);
        let snapshot = null;
        transaction.oncomplete = () => resolve(snapshot?.json ?? null);
        transaction.onabort = () => reject(transaction.error);
        request.onsuccess = () => {
            snapshot = request.result ?? null;
            if (snapshot || typeof id !== 'string') return;
            const [version, player, npc] = JSON.parse(id);
            if (version !== 'player') return;
            const peers = new Set([player, game.net.info().id]);
            try {
                const legacyPlayer = localStorage.getItem('ultima-id');
                if (/^[0-9a-f]{8}$/.test(legacyPlayer ?? '')) peers.add(legacyPlayer);
            } catch { /* The current peer remains available. */ }
            const scan = store.openCursor();
            scan.onsuccess = () => {
                const cursor = scan.result;
                if (!cursor) {
                    if (snapshot) store.put(snapshot, id);
                    return;
                }
                // Adopt the most developed matching legacy Genius conversation without rewriting other records.
                let key;
                try { key = JSON.parse(cursor.key); } catch { key = null; }
                const matches = Array.isArray(key) && (key.length === 4 && peers.has(key[2]) && key[3] === npc ||
                    key.length === 3 && key[0] === 'player' && peers.has(key[1]) && key[2] === npc);
                if (matches && cursor.value.revision > (snapshot?.revision ?? 0))
                    snapshot = cursor.value;
                cursor.continue();
            };
        };
    });
}

// Reconciliation must not run the legacy migration performed by load.
export async function loadSaved(id) {
    const db = await open();
    return new Promise((resolve, reject) => {
        const tx = db.transaction(sessions, 'readonly');
        const read = tx.objectStore(sessions).get(id);
        tx.oncomplete = () => resolve(read.result?.json ?? null);
        tx.onabort = () => reject(tx.error || new Error('A leitura do diálogo foi interrompida.'));
    });
}

export async function save(id, revision, json, metadata = null) {
    const db = await open();
    return new Promise((resolve, reject) => {
        const tx = db.transaction(sessions, 'readwrite');
        const store = tx.objectStore(sessions);
        const read = store.get(id);
        let saved = false;
        read.onsuccess = () => {
            if ((read.result?.revision ?? 0) !== revision - 1) return;
            const record = read.result;
            const retained = new Set(JSON.parse(json).turns.map(turn => turn.id));
            const recovery = (record?.recovery ?? []).filter(entry => retained.has(entry.turnId));
            if (metadata !== null) {
                const next = JSON.parse(metadata);
                for (const entry of recovery)
                    if (entry.scope === next.scope && entry.state === 'pending') entry.state = 'dismissed';
                recovery.push(next);
            }
            store.put({ revision, json, recovery }, id);
            saved = true;
        };
        tx.oncomplete = () => resolve(saved);
        tx.onabort = () => reject(tx.error || new Error('A gravação do diálogo foi interrompida.'));
    });
}

// State updates share the same IndexedDB transaction boundary as commits.
async function recoveryEntry(id, scope, turnId, update) {
    const db = await open();
    return new Promise((resolve, reject) => {
        const tx = db.transaction(sessions, update ? 'readwrite' : 'readonly');
        const store = tx.objectStore(sessions);
        const request = store.get(id);
        let result = null;
        request.onsuccess = () => {
            const record = request.result;
            const matches = (record?.recovery ?? []).filter(entry => entry.scope === scope);
            const entry = turnId === null ? matches.at(-1) : matches.find(entry => entry.turnId === turnId);
            if (!entry) return;
            if (update) {
                if (entry.state !== update.from) return;
                entry.state = update.to;
                store.put(record, id);
            }
            result = JSON.stringify(entry);
        };
        tx.oncomplete = () => resolve(result);
        tx.onabort = () => reject(tx.error);
    });
}

export function readRecovery(scope, turnId) {
    return recoveryEntry(guardianConversationId(), scope, turnId, null);
}

export function changeRecovery(scope, turnId, from, to) {
    return recoveryEntry(guardianConversationId(), scope, turnId, { from, to });
}

// Optional notes use the existing plugin scope and are independent of conversation turns.
function guardianMemoryScope() {
    const { api, room, id } = game.net.info();
    return JSON.stringify([api, room, id, 'guardia']);
}

export function handleMemoryCommand(command, text) {
    return memoryCommand(guardianMemoryScope(), command, text);
}

export async function generate(id, engine, json, maxTokens, toolsJson = null, includeFinish = false) {
    const { instructions, history, user } = JSON.parse(json);
    const model = engine === 'gpu' ? game.ai : game.aiCpu;
    const controller = new AbortController();
    attempts.set(id, controller);
    try {
        const message = await contextualize(guardianMemoryScope(), user);
        controller.signal.throwIfAborted();
        const reply = await model.garden(instructions, message, maxTokens, history, controller.signal,
            toolsJson === null ? undefined : JSON.parse(toolsJson), includeFinish);
        if (!includeFinish) return reply;
        return {
            text: typeof reply === 'string' ? reply : reply?.text ?? null,
            finishReason: reply?.finishReason ?? null,
        };
    } finally {
        attempts.delete(id);
    }
}

export function cancel(id) { attempts.get(id)?.abort(); }
