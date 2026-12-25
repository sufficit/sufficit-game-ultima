using System.Numerics;

namespace Ultima.Terrain;

// How one player grips a load too heavy to lift, and where its palms rest on it.
internal sealed partial class PlayerSession
{
    private readonly double[] _palmSolve = new double[12];

    // False when the load is out of reach, too heavy, or the hands are already busy with a carried object.
    internal bool BeginDrag(double mass, double objectX, double objectZ, double objectYaw,
        double playerX, double playerZ, double playerYaw, double contactX, double contactZ)
    {
        if (Carry.Active || !Drag.TryBegin(mass, CarryCapacity, objectX, objectZ, objectYaw,
            playerX, playerZ, playerYaw, contactX, contactZ)) return false;
        Posture.CancelJumpInput();
        Movement.Stop();
        AuthoredLayers.Gestures.Reset();
        return true;
    }

    // The surface point of each palm, in the load's own space. The query holds a wanted point per hand and the scale.
    internal double[] BindPalms(double[] vertices, int[] indices, double[] query)
    {
        var result = new double[6];
        var scale = new Vector3((float)query[6], (float)query[7], (float)query[8]);
        for (var i = 0; i <= 3; i += 3)
        {
            var point = new Vector3((float)query[i], (float)query[i + 1], (float)query[i + 2]);
            var anchor = WorldPalmContact.Anchor(point * scale, vertices, indices, scale);
            (result[i], result[i + 1], result[i + 2]) = (anchor.X, anchor.Y, anchor.Z);
        }
        if (Drag.Active) Drag.HoldPalms(new(vertices, indices, scale, result));
        return result;
    }

    // Shoulder, elbow, palm, surface target and elbow pole for each arm, in world metres. The answer is reused by the
    // next call of this player.
    internal double[] SolvePalms(double[] arms)
    {
        Drag.GripAt((arms[9] + arms[24]) * .5, (arms[11] + arms[26]) * .5);
        for (var side = 0; side < 2; side++)
            PlayerSkinLegs.Solve(arms.AsSpan(side * 15, 15), _palmSolve.AsSpan(side * 6, 6));
        return _palmSolve;
    }
}
