using System.Diagnostics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // What the game page needs from the scene besides the picture: the freeze during a conversation and a periodic
    // tick with the player's position, the frame rate and who is within talking distance (WorldInteraction).
    private readonly Stopwatch _tickClock = Stopwatch.StartNew();
    private int _tickFrames;
    private bool _frozen;

    /// <summary>Freezes the player's movement (a conversation or a window is open); JSON true or false.</summary>
    internal void SetFrozen(string json) => _frozen = json.Trim() == "true";

    /// <summary>[x, y, z, frames per second, near the Guardian (0 or 1), near the companion (0 or 1)] since the last tick.</summary>
    internal double[] Tick()
    {
        var seconds = _tickClock.Elapsed.TotalSeconds;
        var fps = seconds > 0 ? _tickFrames / seconds : 0;
        _tickFrames = 0;
        _tickClock.Restart();
        var feet = double.IsFinite(_feet) ? _feet : BrowserExports.Height(_x, _z) + StandGap;
        return
        [
            _x, feet, _z, fps,
            _guardian is not null && BrowserExports.IsNear(_x, _z, GuideX, GuideZ) ? 1 : 0,
            _wanderer is not null && BrowserExports.IsNear(_x, _z, _wandererX, _wandererZ) ? 1 : 0,
        ];
    }
}
