using Microsoft.JSInterop;

namespace Ultima.Browser;

/// <summary>
/// What the Sufficit.Graphics scene reports to the game page (js/graphics-game.js with a host): readiness, the
/// player's pose, the periodic tick and the interaction keys, handed to the same callbacks the Babylon.js game calls.
/// </summary>
public sealed class GraphicsHost(GameInterop game)
{
    private bool _near, _wandererNear;

    [JSInvokable] public void Ready() => game.OnEngineReady("Sufficit.Graphics (WebGPU)");

    [JSInvokable] public Task Pose(double x, double z, double yaw) => game.OnLivePose(x, z, yaw);

    [JSInvokable]
    public void Tick(double x, double y, double z, double fps, bool near, bool wandererNear)
    {
        game.OnMoveTick(x, y, z, fps);
        if (near != _near) game.OnNearChanged(_near = near);
        if (wandererNear != _wandererNear) game.OnWandererNear(_wandererNear = wandererNear);
    }

    [JSInvokable] public Task WorldCommand(System.Text.Json.JsonElement operation) => game.OnWorldCommand(operation);

    [JSInvokable] public void BackpackStatus(string message) => game.OnBackpackStatus(message);

    [JSInvokable] public void AnimationMarker(string name, string payload, System.Text.Json.JsonElement target) => game.OnAnimationMarker(name, payload, target);

    [JSInvokable] public void Interact() => game.OnInteract(null);

    [JSInvokable] public void Close() => game.OnClose();
}
