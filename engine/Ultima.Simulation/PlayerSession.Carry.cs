namespace Ultima.Terrain;

// What one player may lift, hold and put down.
internal sealed partial class PlayerSession
{
    internal bool CanHandleCarry => !Posture.Airborne &&
        Posture.Target is PlayerPosture.Kind.Standing or PlayerPosture.Kind.Crouching;

    /// <summary>
    /// Whether the carry button does anything: the situation lets objects be carried, the player is free, no action is
    /// playing and no build tool is selected.
    /// </summary>
    internal bool CarryReady(PlayerSimulation body, string? mode) =>
        !body.Frozen && WorldMechanics.Current.Carry && !Action.Active && mode == "off";

    /// <summary>What the carry button does now. A dragged object can be let go in any posture.</summary>
    internal PlayerCarryAction CarryAction => Drag.Active ? PlayerCarryAction.Release
        : !CanHandleCarry ? PlayerCarryAction.NoFooting
        : Carry.Active ? PlayerCarryAction.PutDown : PlayerCarryAction.Grab;

    /// <summary>What a click does now: only free hands take an object, and only a free player moves the grip of a drag.</summary>
    internal PlayerCarryClick CarryClick(PlayerSimulation body) => Drag.Active && !body.Frozen ? PlayerCarryClick.Aim
        : Drag.Active || Carry.Active ? PlayerCarryClick.Nothing : PlayerCarryClick.Grab;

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

    /// <summary>
    /// Starts lifting an object from its measures. A plant already out of the ground (<paramref name="loose"/>) is lifted
    /// like any loose object. Returns the effort, or -1 when this player cannot lift it.
    /// </summary>
    internal double BeginLift(int kind, bool loose, double mass, double reach, double halfX, double halfZ, double height)
        => BeginCarry(loose ? 1 : kind, mass, WorldCarry.GripRadius(kind, reach, Math.Min(halfX, halfZ)),
            2 * Math.Max(halfX, halfZ), height);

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

    /// <summary>
    /// Puts the held object down in front of the player and frees the hands. False, with the object still held, when it
    /// does not fit there. <paramref name="solids"/> lists the solid objects touching a rectangle.
    /// </summary>
    internal bool PutDown(PlayerCarry held, WorldGround ground, PlayerSimulation body, double knee, SolidsNear solids)
    {
        var site = WorldCarry.DropSite(body.X, body.Z, body.Yaw, held.HalfX, held.HalfZ);
        if (!PutDown(held, ground, site, body.HeightOnGround(ground), knee, solids(site[0], site[1], site[3], site[4]).ToArray()))
            return false;
        EndCarry();
        return true;
    }

    // Puts the held object down on the ground or tunnel floor under the site, when it fits there.
    internal static bool PutDown(PlayerCarry held, WorldGround ground, double[] site, double feet, double knee, double[] obstacles)
        => held.PutDown(site, feet, (x, z) => ground.FloorHeight(x, z, feet, knee), obstacles);
}
