using System.Numerics;

namespace Ultima.Terrain;

internal sealed partial class PlayerAuthoredLayers
{
    // Actor-space bind rotation of each skin joint, in PlayerAuthoredPoses.Joints order.
    private readonly Quaternion?[] _bind = new Quaternion?[18];

    /// <summary>
    /// Stores the skin's actor-space bind rotations: (x, y, z, w) per joint in
    /// <see cref="PlayerAuthoredPoses.Joints"/> order, with NaN for a joint the skin lacks.
    /// The renderer decomposes them from its bind matrices once per loaded skin.
    /// </summary>
    internal void SetBind(ReadOnlySpan<double> values)
    {
        for (var joint = 0; joint < _bind.Length; joint++)
        {
            var o = joint * 4;
            _bind[joint] = o + 3 < values.Length && double.IsFinite(values[o + 3])
                ? Quaternion.Normalize(new((float)values[o], (float)values[o + 1], (float)values[o + 2], (float)values[o + 3]))
                : null;
        }
    }

    // Replaces each joint's delta with the bind rotation followed by the delta, the rotation the
    // skin bone should reach in actor space. Joints without a bind keep the delta.
    private void ComposeWithBind()
    {
        if (Frame[0] <= 0 && Frame[2] <= 0) return;
        for (var joint = 0; joint < _bind.Length; joint++)
        {
            if (_bind[joint] is not { } bind) continue;
            var o = Header + joint * 4;
            var delta = new Quaternion((float)Frame[o], (float)Frame[o + 1], (float)Frame[o + 2], (float)Frame[o + 3]);
            // Row-vector convention, as in the renderer: apply the bind, then the delta.
            var posed = Quaternion.Normalize(Quaternion.Concatenate(bind, delta));
            (Frame[o], Frame[o + 1], Frame[o + 2], Frame[o + 3]) = (posed.X, posed.Y, posed.Z, posed.W);
        }
    }
}
