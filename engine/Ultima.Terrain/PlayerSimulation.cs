namespace Ultima.Terrain;

/// <summary>
/// The local player's state, independent of any renderer: a view reads it and never owns it, so every view of the
/// world (docs/PLAN-VIEW-LEVELS.md) shows the same body in the same place. Engine (left-handed) coordinates.
/// </summary>
internal sealed class PlayerSimulation
{
    /// <summary>A body's origin is at the feet; it stands on the ground with the game's 3 cm foot gap.</summary>
    internal const double StandGap = .03;

    internal double X, Z, Yaw;

    /// <summary>Height of the feet on their support, NaN until the first solved frame after a placement.</summary>
    internal double Feet = double.NaN;

    /// <summary>Standing height under both soles, foot gap included and free of the gait's own dip.</summary>
    internal double Standing = double.NaN;

    /// <summary>Jump displacement, kept apart from the ground support so it never feeds back into the solver.</summary>
    internal double JumpHeight;

    internal double VelocityX, VelocityZ;

    /// <summary>A frozen player ignores movement and look input.</summary>
    internal bool Frozen;

    /// <summary>One input frame: [x, z, analog x, analog z, look x, look y, run].</summary>
    internal readonly double[] Input = new double[7];

    /// <summary>Posture channels of the last solved frame (PlayerPosture): jump height, crouch and the rest.</summary>
    internal readonly double[] Posture = new double[PlayerPosture.ChannelCount];

    /// <summary>One movement axis of the input frame, silent while the player is frozen.</summary>
    internal double Axis(int index) => Frozen ? 0 : Input[index];

    internal bool Moving => !Frozen && (Input[0] != 0 || Input[1] != 0 || Input[2] != 0 || Input[3] != 0);

    internal double HeightOnGround(Func<double, double, double> ground) => double.IsFinite(Feet) ? Feet : ground(X, Z) + StandGap;

    /// <summary>The same height on the surface of a world, without a delegate.</summary>
    internal double HeightOnGround(WorldGround world) => double.IsFinite(Feet) ? Feet : world.Surface.Height(X, Z) + StandGap;

    internal double StandingHeight(Func<double, double, double> ground)
        => double.IsFinite(Feet) && double.IsFinite(Standing) ? Standing : HeightOnGround(ground);

    /// <summary>Puts the body somewhere else; the next solved frame finds its support again.</summary>
    internal void Place(double x, double z, double yaw) => (X, Z, Yaw, Feet) = (x, z, yaw, double.NaN);

    /// <summary>Takes one resolved movement step and derives the velocity from the distance covered.</summary>
    internal void Advance(double x, double z, double yaw, double delta)
    {
        if (delta <= 0) return;
        (VelocityX, VelocityZ) = ((x - X) / delta, (z - Z) / delta);
        (X, Z, Yaw) = (x, z, yaw);
    }
}
