using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{

    /// <summary>Returns the frame described in <see cref="PlayerAuthoredLayers"/>.</summary>
    /// <param name="actionProgress">Progress of the player's action from 0 to 1, or -1 without one.</param>
    [JSExport]
    internal static double[] AdvancePlayerAuthoredPose(double delta, double actionProgress)
        => _player.AuthoredLayers.Advance(delta, actionProgress, _player.Posture, _player.Movement.Speed);

    [JSExport]
    internal static string[] AuthoredPoseJoints() => PlayerAuthoredPoses.Joints;

    /// <summary>Receives the skin's actor-space bind rotations; see <see cref="PlayerAuthoredLayers.SetBind"/>.</summary>
    [JSExport]
    internal static void SetSkinBindRotations(double[] values) => _player.AuthoredLayers.SetBind(values);
}
