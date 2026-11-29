using System.Diagnostics;
using System.Text.Json;
using Microsoft.Playwright;

namespace Ultima.Tools;

internal static partial class VoiceAgent
{
    internal static async Task<int> RunAsync(Options options, CancellationToken cancellation)
    {
        var site = new Uri(options.Require("site").TrimEnd('/') + "/");
        var api = new Uri(options.Require("api").TrimEnd('/') + "/");
        var room = options.Get("room", options.Get("sala", "jardim"));
        var name = options.Get("name", options.Get("nome", "Agente de Voz"));
        var seconds = options.Int("seconds", options.Int("duracao", 30));
        var say = options.Get("say", options.Get("fala", "Olá! Sou o agente de voz do Ultima."));
        var x = options.Double("x", 3);
        var z = options.Double("z", 5);
        var environment = options.Get("environment", "garden");
        options.Validate();
        if (seconds <= 0 || !double.IsFinite(x) || !double.IsFinite(z))
            throw new ArgumentException("Use a positive duration and finite coordinates.");

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new()
        {
            ExecutablePath = Environment.GetEnvironmentVariable("ULTIMA_CHROMIUM"),
            Args = ["--autoplay-policy=no-user-gesture-required"]
        });
        var page = await browser.NewPageAsync();
        page.PageError += (_, error) => Console.Error.WriteLine(error);
        using var http = new HttpClient { BaseAddress = api, Timeout = TimeSpan.FromSeconds(25) };
        using var signaling = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        var address = new Uri(site, "__ultima_voice_agent?api=" +
            Uri.EscapeDataString(site.GetLeftPart(UriPartial.Authority)) + "&sala=" + Uri.EscapeDataString(room));
        var joined = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await page.RouteAsync(new Uri(site, "/v1/net/**").AbsoluteUri,
            route => ForwardSignalAsync(route, http, joined, signaling.Token));
        await page.RouteAsync("**/__ultima_voice_agent?*", route => route.FulfillAsync(new()
        {
            ContentType = "text/html",
            Body = "<!doctype html><title>Ultima voice agent</title>"
        }));
        await page.GotoAsync(address.AbsoluteUri);
        cancellation.ThrowIfCancellationRequested();
        await page.EvaluateAsync("""
            () => {
                window.ultimaVoicePeers = [];
                window.ultimaVoiceChat = [];
                const Peer = window.RTCPeerConnection;
                window.RTCPeerConnection = class extends Peer {
                    constructor(config) { super(config); ultimaVoicePeers.push(this); }
                };
                const uuid = crypto.randomUUID();
                window.game = {
                    buildStamp: () => 'voice-agent', live: {}, player: { uuid: () => uuid },
                    addRemote() {}, removeRemote() {}, updateRemote() {}, renameRemote() {}
                };
            }
            """);
        await page.AddScriptTagAsync(new() { Url = new Uri(site, "js/net.js").AbsoluteUri });
        await page.EvaluateAsync("""
            async ({ name, environment }) => {
                localStorage.setItem('ultima-nome', name);
                const context = new AudioContext({ sampleRate: 48000 });
                await context.resume();
                const output = context.createMediaStreamDestination();
                const tone = context.createOscillator();
                tone.frequency.value = 440;
                const gain = context.createGain();
                gain.gain.value = .12;
                tone.connect(gain).connect(output);
                tone.start();
                game.net.attachStream(output.stream);
                await game.net.init({ invokeMethodAsync(event, ...args) {
                    if (event === 'OnChat') ultimaVoiceChat.push(args);
                } }, environment);
            }
            """, new { name, environment });
        var identity = await page.EvaluateAsync<JsonElement>("() => game.net.info()");
        var peer = identity.GetProperty("id").GetString();
        var joinedRoom = identity.GetProperty("room").GetString();
        try
        {
            await joined.Task.WaitAsync(TimeSpan.FromSeconds(20), cancellation);
            Console.WriteLine($"[voice] {name} ({peer}) joined {joinedRoom}.");
            var clock = Stopwatch.StartNew();
            var announced = false;
            while (clock.Elapsed.TotalSeconds < seconds)
            {
                cancellation.ThrowIfCancellationRequested();
                var payload = await page.EvaluateAsync<string>("""
                    async ({ x, z, say, announced }) => {
                        game.net.sendPos(x, z, 0);
                        const peers = game.net.debug().peers;
                        const channels = peers.filter(peer => peer.channel === 'open').length;
                        const sent = !announced && !!say && peers.some(peer => peer.channel === 'open' && peer.name);
                        if (sent) game.net.sendChat(say);
                        let packets = 0, peak = 0;
                        for (const peer of ultimaVoicePeers.filter(peer => peer.connectionState === 'connected')) {
                            for (const stat of (await peer.getStats()).values()) {
                                if (stat.type !== 'inbound-rtp' || stat.kind !== 'audio') continue;
                                packets += stat.packetsReceived || 0;
                                peak = Math.max(peak, stat.audioLevel || 0);
                            }
                        }
                        return JSON.stringify({ channels, sent, packets, peak, chat: ultimaVoiceChat.splice(0),
                            connections: peers.map(peer => peer.pc) });
                    }
                    """, new { x, z, say, announced });
                using var state = JsonDocument.Parse(payload);
                announced |= state.RootElement.GetProperty("sent").GetBoolean();
                Console.WriteLine(payload);
                await Task.Delay(500, cancellation);
            }
        }
        finally
        {
            await signaling.CancelAsync();
            await page.CloseAsync();
            using var cleanup = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            using var content = GameJson.Body(new { peer });
            using var response = await http.PostAsync($"v1/net/{joinedRoom}/leave", content, cleanup.Token);
            response.EnsureSuccessStatusCode();
        }
        return 0;
    }
}
