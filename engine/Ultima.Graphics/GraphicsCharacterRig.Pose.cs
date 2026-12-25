namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCharacterRig
{
    /// <summary>
    /// Poses the body from an engine character frame (AnimateCharacter layout) and returns the feet height the frame
    /// solved. It runs every frame for each body and must not allocate.
    /// </summary>
    internal double Pose(double[] frame, bool player, bool skinned = false)
    {
        (Phase, Weight, Clock, Speech) = (frame[0], frame[1], frame[12], frame[13]);
        if (HasAnatomy) SolveLegs(frame, 17);
        else Legs(frame.AsSpan(18, 6));
        Upper(frame[2], player ? frame[45] : 0, frame[3], frame[4], frame[5], frame[6], frame[7], frame[8], frame[9], frame[10], frame[11]);
        // With the dressed avatar the frame also carries the skinned gait (pelvis, chest, clavicles, elbows, wrists).
        if (player && skinned) SkinGait(frame, 46);
        return frame[17];
    }
}
