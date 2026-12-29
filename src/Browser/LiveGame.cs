using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Http;
using Microsoft.JSInterop;

namespace Ultima.Browser;

public sealed partial class LiveGame(HttpClient http, IJSRuntime js, Ultima.Rules.MapRevisionGate maps, AssetSignal assets)
{
    private string _api = "";
    private string? _token;
    private string? _id;
    private long _since;
    private CancellationToken _lifetime;
    private bool _refreshingMap;
    private bool _pendingMap;
    private bool _rejoin;
    private long _lastMapAt;
    private long _lastPoseAt;
    private (double X, double Z)? _lastPose;
    public event Action<string>? Status;
    public event Action<string, string>? Chat;
    public event Action<bool>? VolumeTunnelsChanged;
    public bool HasVolumeTunnels { get; private set; }

    /// <summary>Where the shared world is drawn; the Babylon.js game unless a page sets another view.</summary>
    internal IWorldView View { get => _view ??= new JsWorldView(js); set => _view = value; }

    private IWorldView? _view;

    public async Task RunAsync(CancellationToken token)
    {
        _lifetime = token;
        try
        {
            var context = await js.InvokeAsync<Context>("game.live.context", token);
            if (!context.Enabled) return;
            _api = context.Api;
            if (!string.IsNullOrEmpty(context.Token))
            {
                _token = context.Token;
                try
                {
                    var state = await SendAsync<Session>("GET", "/v1/game/state", null, 8);
                    if (state?.Me?.Id is { } id && (state.PlayerUuid is null || state.PlayerUuid == context.PlayerUuid))
                    {
                        _id = id;
                        _since = state.EventsFrom;
                        await ApplyCharactersAsync(state.Characters);
                        await ApplyMapAsync(state.Map);
                        await js.InvokeVoidAsync("game.live.setSession", token, (object?)_token);
                    }
                    else { await ClearSessionAsync(); }
                }
                catch (Exception) when (!token.IsCancellationRequested) { await ClearSessionAsync(); }
            }

            while (!token.IsCancellationRequested)
            {
                if (_rejoin) await ClearSessionAsync();
                if (_token is null && !await JoinAsync()) return;
                try
                {
                    var events = await SendAsync<EventBatch>("GET", $"/v1/game/events?since={_since}&wait=15", null, 22);
                    if (_rejoin) continue;
                    foreach (var message in events?.Events ?? [])
                    {
                        await ApplyEventAsync(message);
                        _since = Math.Max(_since, message.Seq);
                    }
                }
                catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized) { _rejoin = true; }
                catch (Exception) when (!token.IsCancellationRequested) { await Task.Delay(3000, token); }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (JSException) when (!token.IsCancellationRequested) { Status?.Invoke("Servidor do jogo inacessível"); }
    }

    private async Task<bool> JoinAsync()
    {
        var name = await js.InvokeAsync<string?>("game.net.getName", _lifetime);
        for (var attempt = 1; attempt <= 5; attempt++)
        {
            try
            {
                var context = await js.InvokeAsync<Context>("game.live.context", _lifetime);
                var session = await SendAsync<Session>("POST", "/v1/game/sessions",
                    new { Name = name ?? "Jogador", context.ProfileKey, context.PlayerUuid }, 10);
                if (string.IsNullOrEmpty(session?.Token)) throw new InvalidDataException("Sessão sem token.");
                _id = session.Character?.Id;
                _since = session.EventsFrom;
                _token = session.Token;
                if (session.ProfileKey is { } profileKey)
                    await js.InvokeVoidAsync("game.live.setProfileKey", _lifetime, profileKey);
                await js.InvokeVoidAsync("game.live.setSession", _lifetime, (object?)_token);
                _ = RefreshMapAsync();
                return true;
            }
            catch (Exception) when (!_lifetime.IsCancellationRequested)
            {
                await ClearSessionAsync();
                await Task.Delay(1500 * attempt, _lifetime);
            }
        }
        Status?.Invoke("Servidor do jogo inacessível");
        return false;
    }

    private async Task ClearSessionAsync()
    {
        _token = _id = null;
        _rejoin = false;
        _lastPose = null;
        maps.Reset();
        await js.InvokeVoidAsync("game.live.setSession", _lifetime, (object?)null);
    }

    public Task PoseAsync(double x, double z, double yaw)
    {
        if (_token is null || _rejoin || !double.IsFinite(x) || !double.IsFinite(z) || !double.IsFinite(yaw))
            return Task.CompletedTask;
        var now = Now();
        if (_lastPose is { } last && now - _lastPoseAt < 400 && Math.Abs(x - last.X) + Math.Abs(z - last.Z) <= 2)
            return Task.CompletedTask;
        _lastPoseAt = now;
        _lastPose = (x, z);
        return CommandAsync(new { Action = "pose", X = x, Z = z, Yaw = yaw }, 8);
    }

    public Task SayAsync(string text)
    {
        if (text.Length == 0) return Task.CompletedTask;
        return CommandAsync(new { Action = "say", Text = text[..Math.Min(text.Length, 300)] }, 10);
    }

    public async Task<bool> ToggleLanternAsync(string uid) =>
        await CommandAsync(new { Action = "interact", Uid = uid }, 8) is not null;

    private async Task<JsonElement?> CommandAsync(object command, int seconds)
    {
        if (_token is null || _rejoin || _lifetime.IsCancellationRequested) return null;
        var sessionToken = _token;
        try { return await SendAsync<JsonElement>("POST", "/v1/game/command", command, seconds); }
        catch (HttpRequestException ex) when (ex.StatusCode == HttpStatusCode.Unauthorized)
        { if (sessionToken == _token) _rejoin = true; }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException) { }
        return null;
    }

    private async Task ApplyEventAsync(WorldEvent message)
    {
        switch (message.Type)
        {
            case "snapshot":
                await ApplyCharactersAsync(message.Characters);
                if (maps.NeedsMap(message.MapRevision)) _ = RefreshMapAsync();
                else if (maps.Shows(message.MapRevision) && message.Jobs is { } jobs)
                    await View.SetMapJobsAsync(jobs, _lifetime);
                break;
            case "join" when message.Character?.Id is { } id && id != _id:
                await View.AddRemoteAsync(id, message.Character.Name, _lifetime);
                break;
            case "leave" when message.Character?.Id is { } id:
                await View.RemoveRemoteAsync(id, _lifetime);
                break;
            case "say" when message.From != _id:
                Chat?.Invoke(message.Name ?? "Jogador", message.Text ?? "");
                break;
            case "npc" when string.IsNullOrEmpty(message.To) || message.To == _id:
                Chat?.Invoke(message.Name ?? "Guardiã", message.Text ?? "");
                break;
            case "asset_updated":
                assets.Raise();
                break;
            case "world_edited" when message.Op is { ValueKind: JsonValueKind.Object } op &&
                op.TryGetProperty("kind", out var kind) && kind.ValueKind == JsonValueKind.String && kind.ValueEquals("customize"):
                if (!await PaintPlacementUpdateAsync(op)) _ = RefreshMapAsync();
                break;
            case "job_started" or "job_done" or "job_cancelled" or "map_edited" or "world_edited":
                _ = RefreshMapAsync();
                break;
        }
    }

    private async Task ApplyCharactersAsync(Character[]? characters)
    {
        if (characters is not { Length: > 0 }) return;
        var others = characters.Where(character => character.Id is not null && character.Id != _id).ToArray();
        if (others.Length != 0) await View.PaintCharactersAsync(others, _lifetime);
    }

    private async Task RefreshMapAsync()
    {
        if (_token is null) return;
        _pendingMap = true;
        if (_refreshingMap) return;
        _refreshingMap = true;
        try
        {
            while (_pendingMap && _token is not null && !_rejoin)
            {
                var delay = 1000 - (Now() - _lastMapAt);
                if (delay > 0) await Task.Delay(TimeSpan.FromMilliseconds(delay), _lifetime);
                _pendingMap = false;
                _lastMapAt = Now();
                var sessionToken = _token;
                var map = await SendAsync<WorldMap>("GET", "/v1/game/map", null, 10);
                if (map is not null && sessionToken == _token && !_rejoin) await ApplyMapAsync(map);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException or JSException) { }
        finally { _refreshingMap = false; }
    }

    private async Task ApplyMapAsync(WorldMap? map)
    {
        var supported = map?.VolumeTunnels == true;
        if (HasVolumeTunnels != supported)
        {
            HasVolumeTunnels = supported;
            VolumeTunnelsChanged?.Invoke(supported);
        }
        // A session without a map clears the view, as an empty map does.
        if (maps.Accept(map?.Revision)) await View.PaintMapAsync(map ?? new(null, null, null, null, null, false), _lifetime);
    }

    // A placement update applies only as the next revision (MapRevisionGate); otherwise the full map reloads.
    private async Task<bool> PaintPlacementUpdateAsync(JsonElement op)
    {
        long? revision = op.TryGetProperty("rev", out var rev) && rev.TryGetInt64(out var value) ? value : null;
        switch (maps.Reserve(revision))
        {
            case Ultima.Rules.MapUpdate.Shown:
                return true;
            case Ultima.Rules.MapUpdate.Reload:
                return false;
        }
        // A failed operation is recovered by the next full map.
        if (await View.ApplyWorldOpAsync(op, _lifetime)) return true;
        maps.Release(revision!.Value);
        return false;
    }

    private async Task<T?> SendAsync<T>(string method, string path, object? data, int seconds)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(_lifetime);
        timeout.CancelAfter(TimeSpan.FromSeconds(seconds));
        using var request = new HttpRequestMessage(new HttpMethod(method), _api + path);
        request.SetBrowserRequestCache(BrowserRequestCache.NoStore);
        if (_token is not null) request.Headers.Add("X-Game-Token", _token);
        if (data is not null) request.Content = JsonContent.Create(data);
        using var response = await http.SendAsync(request, timeout.Token);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(timeout.Token);
    }

    private static long Now() => Environment.TickCount64;
}
