namespace Ultima.Terrain;

// What one player may lift, hold and put down.
internal sealed partial class PlayerSession
{
    internal bool CanHandleCarry => !Posture.Airborne &&
        Posture.Target is PlayerPosture.Kind.Standing or PlayerPosture.Kind.Crouching;

    internal double CarryCapacity =>
        WorldCarry.Capacity(Body.Mass, (Body.UpperArmScale + Body.ForearmScale) * .5, Posture.JumpVigor);

    // The effort of the lift, or -1 when this player cannot lift the object.
    internal double BeginCarry(int kind, double mass, double grip, double span, double height)
    {
        if (Drag.Active || !WorldCarry.LiftableSize(span, height) || !Carry.TryBegin(kind, mass, CarryCapacity, grip)) return -1;
        AuthoredLayers.Gestures.Reset();
        Movement.CarryEffort = Carry.Effort;
        Posture.JumpLoadScale = WorldCarry.JumpScale(Carry.Effort);
        return Carry.Effort;
    }

    internal void EndCarry()
    {
        EndDrag();
        Carry.End();
        Movement.CarryEffort = 0;
        Posture.JumpLoadScale = 1;
    }

    internal void EndDrag()
    {
        if (Drag.End()) Movement.Stop();
    }

    // Puts the held object down on the ground or tunnel floor under the site, when it fits there.
    internal static bool PutDown(PlayerCarry held, WorldGround ground, double[] site, double feet, double knee, double[] obstacles)
        => held.PutDown(site, feet, (x, z) => ground.FloorHeight(x, z, feet, knee), obstacles);
}
