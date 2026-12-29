#!/usr/bin/env bash
# One browser scenario (tests/WorldCollisionE2E) on the Sufficit.Graphics scene of a published site, with WebGPU
# emulated by SwiftShader: it checks behaviour, not speed or a real graphics card.
# usage: test-graphics-scenario.sh <wwwroot> <scenario>
set -euo pipefail
cd "$(dirname "$0")/.."
work=$(mktemp -d)
web_pid=
api_pid=
provider_pid=
cleanup() {
    if [[ -n "$provider_pid" ]]; then
        kill "$provider_pid" 2>/dev/null || true
        wait "$provider_pid" 2>/dev/null || true
    fi
    if [[ -n "$api_pid" ]]; then
        kill "$api_pid" 2>/dev/null || true
        wait "$api_pid" 2>/dev/null || true
    fi
    if [[ -n "$web_pid" ]]; then
        kill "$web_pid" 2>/dev/null || true
        wait "$web_pid" 2>/dev/null || true
    fi
    # The browser's own log says whether its GPU process went away, which the page only sees as a lost device.
    if [[ -s "$work/chrome.log" ]]; then
        echo "== browser log (GPU trace and the browser's own lines)"
        grep -E 'gpu-trace|\[graphics\]|WebGPU' "$work/chrome.log" | cut -c1-300 | head -40 || true
        echo "== browser log (without the page console)"
        grep -v 'INFO:CONSOLE' "$work/chrome.log" | cut -c1-300 | head -150 || true
    fi
    rm -rf "$work"
}
trap cleanup EXIT
site=$(realpath "$1")
scenario=$2
test -f "$site/index.html"
# Diagnosis of the lost device: trace every WebGPU adapter and device request, and every destroy call, in the worker.
cat >"$work/trace.js" <<'JS'
{
    const log = (text) => console.error('[gpu-trace] ' + Math.round(performance.now()) + ' ' + text);
    log('worker start');
    if (globalThis.GPUDevice) {
        const destroy = GPUDevice.prototype.destroy;
        GPUDevice.prototype.destroy = function () { log('destroy ' + new Error().stack); return destroy.call(this); };
        const adapter = GPU.prototype.requestAdapter;
        GPU.prototype.requestAdapter = async function (...args) {
            log('requestAdapter');
            try {
                const found = await adapter.apply(this, args);
                log('adapter ' + (found ? 'ready' : 'null'));
                return found;
            } catch (e) { log('adapter failed ' + e); throw e; }
        };
        const request = GPUAdapter.prototype.requestDevice;
        GPUAdapter.prototype.requestDevice = async function (...args) {
            log('requestDevice');
            try {
                const device = await request.apply(this, args);
                device.lost.then((info) => log('lost ' + info.reason + ' ' + info.message));
                log('device ready');
                return device;
            } catch (e) { log('device failed ' + e); throw e; }
        };
        // The emulated browser cannot allocate the shared image behind a WebGPU canvas ("could not create backing"),
        // and loses the device with it. The scenarios read the scene, not the screen: draw into a plain texture.
        const targets = new WeakMap();
        GPUCanvasContext.prototype.configure = function (options) {
            targets.get(this)?.texture?.destroy();
            targets.set(this, { options, texture: null });
            log('canvas replaced by a texture');
        };
        GPUCanvasContext.prototype.unconfigure = function () {
            targets.get(this)?.texture?.destroy();
            targets.delete(this);
        };
        GPUCanvasContext.prototype.getCurrentTexture = function () {
            const target = targets.get(this);
            if (!target) throw new DOMException('The canvas is not configured.', 'InvalidStateError');
            const { width, height } = this.canvas;
            if (target.texture?.width !== width || target.texture?.height !== height) {
                target.texture?.destroy();
                const { device, format, usage, viewFormats } = target.options;
                target.texture = device.createTexture({ size: [width, height], format,
                    usage: usage ?? GPUTextureUsage.RENDER_ATTACHMENT, viewFormats: viewFormats ?? [] });
            }
            return target.texture;
        };
        // Shading every pixel takes the emulated GPU seconds per frame. These scenarios read the scene state, not pixels:
        // every pass keeps its draws, but only fills one pixel.
        const begin = GPUCommandEncoder.prototype.beginRenderPass;
        GPUCommandEncoder.prototype.beginRenderPass = function (...args) {
            const pass = begin.apply(this, args);
            pass.setScissorRect(0, 0, 1, 1);
            return pass;
        };
        // A canvas holds the next frame back until the screen takes the last one; a plain texture does not, so frames
        // could pile up in the emulated GPU and starve the next page. Wait for the submitted work before each frame.
        const queues = new Set();
        const submit = GPUQueue.prototype.submit;
        GPUQueue.prototype.submit = function (...args) { queues.add(this); return submit.apply(this, args); };
        const nextFrame = globalThis.requestAnimationFrame.bind(globalThis);
        const cancelFrame = globalThis.cancelAnimationFrame.bind(globalThis);
        const waiting = new Set();
        let slowest = 1000;
        globalThis.requestAnimationFrame = (callback) => {
            const id = nextFrame(async () => {
                const from = performance.now();
                const work = [...queues].map((queue) => queue.onSubmittedWorkDone().catch(() => {}));
                queues.clear();
                await Promise.all(work);
                const took = performance.now() - from;
                if (took > slowest * 1.5) { slowest = took; log('waited ' + Math.round(took) + ' ms for the GPU'); }
                if (waiting.delete(id)) callback(performance.now());
            });
            waiting.add(id);
            return id;
        };
        globalThis.cancelAnimationFrame = (id) => { waiting.delete(id); cancelFrame(id); };
    }
}
JS
cat "$work/trace.js" "$site/js/graphics-worker.js" >"$work/worker.js"
cp "$work/worker.js" "$site/js/graphics-worker.js"
# Like the 404.html of GitHub Pages, a route without a file (/environments) answers with the game page.
cat >"$work/serve.py" <<'PY'
import functools, http.server, os, sys

class Handler(http.server.SimpleHTTPRequestHandler):
    def send_head(self):
        route = self.path.split('?')[0].split('#')[0]
        if '.' not in route.rsplit('/', 1)[-1] and not os.path.exists(self.translate_path(self.path)):
            self.path = '/index.html'
        return super().send_head()

server = http.server.ThreadingHTTPServer(('127.0.0.1', 0), functools.partial(Handler, directory=sys.argv[1]))
print(f'Serving HTTP on 127.0.0.1 port {server.server_port}', flush=True)
server.serve_forever()
PY
python3 -u "$work/serve.py" "$site" >"$work/http.log" 2>&1 &
web_pid=$!
for attempt in {1..50}; do
    port=$(sed -n 's/^Serving HTTP on 127.0.0.1 port \([0-9]*\).*/\1/p' "$work/http.log")
    [[ -n "$port" ]] && break
    sleep .1
done
test -n "$port"
export ULTIMA_SITE="http://127.0.0.1:$port/" ULTIMA_MODE=worker ULTIMA_RENDERER=graphics
if [[ "$scenario" == shared-environment || "$scenario" == garden-mission || "$scenario" == dialog-log || "$scenario" == garden ]]; then
    ai=(NPC_LLM_KEY=)
    if [[ "$scenario" == garden ]]; then
        # The simulated AI of the server tests answers the hosted Guardian.
        dotnet build tests/ServerIntegration -c Release --nologo
        dotnet "$(ls tests/ServerIntegration/bin/Release/net10.0/*ntegration.dll | head -1)" provider >"$work/provider.log" 2>&1 &
        provider_pid=$!
        for attempt in {1..60}; do
            grep -q '^ready$' "$work/provider.log" && break
            sleep .5
        done
        grep -q '^ready$' "$work/provider.log" || { cat "$work/provider.log"; exit 1; }
        mapfile -t ai < <(grep '^NPC_' "$work/provider.log")
    fi
    dotnet build app/UltimaServer.csproj -c Release --nologo
    env ASPNETCORE_URLS=http://127.0.0.1:0 ULTIMA_DATA_DIR="$work/data" MESHY_API_KEY= "${ai[@]}" \
        dotnet app/bin/Release/net10.0/UltimaServer.dll >"$work/api.log" 2>&1 &
    api_pid=$!
    for attempt in {1..60}; do
        ULTIMA_API=$(sed -n 's/.*Now listening on: \(http:[^ ]*\).*/\1/p' "$work/api.log")
        [[ -n "$ULTIMA_API" ]] && break
        sleep .5
    done
    test -n "$ULTIMA_API"
    export ULTIMA_API ULTIMA_GARDEN_API="$ULTIMA_API"
fi
export ULTIMA_LIGHT_SCENE="${ULTIMA_LIGHT_SCENE:-1}"
export ULTIMA_WAIT_SCALE="${ULTIMA_WAIT_SCALE:-5}"
export ULTIMA_WAIT_TRIES="${ULTIMA_WAIT_TRIES:-960}"
export ULTIMA_CHROMIUM="${ULTIMA_CHROMIUM:-$(command -v google-chrome || command -v chromium)}"
export ULTIMA_CHROMIUM_ARGS="${ULTIMA_CHROMIUM_ARGS:---no-sandbox --enable-unsafe-webgpu --enable-features=Vulkan --use-vulkan=swiftshader --use-webgpu-adapter=swiftshader}"
ULTIMA_CHROMIUM_ARGS+=" ${ULTIMA_CHROMIUM_EXTRA:-} --enable-logging=stderr --vmodule=*gpu*=1,*webgpu*=1,*context_provider*=1,*dawn*=1,*shared_image*=1"
echo "browser arguments: $ULTIMA_CHROMIUM_ARGS"
"$ULTIMA_CHROMIUM" --version
# The GPU process writes to the browser's stderr, which Playwright only forwards with this debug channel.
export DEBUG=pw:browser
run=(dotnet run --project tests/WorldCollisionE2E -c Release -- "$scenario")
[[ "${ULTIMA_HEADED:-}" == 1 ]] && run=(xvfb-run -a "${run[@]}")
status=0
"${run[@]}" >"$work/run.log" 2>&1 || status=$?
grep -vE 'dbus|INFO:CONSOLE|ERR_CONNECTION_REFUSED' "$work/run.log" | cut -c1-600 | head -400
free -m; df -h /dev/shm
exit "$status"
