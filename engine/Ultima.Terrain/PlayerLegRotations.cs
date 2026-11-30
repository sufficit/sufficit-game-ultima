using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// Hip and ankle rotations for an articulated leg with a hip-roll joint. Angles are radians:
/// hip and knee pitch, ankle pitch, hip roll about Z, sole yaw relative to the body, and swivel
/// about the hip-to-ankle axis. Femur and tibia are segment lengths in metres. Quaternions use the
/// renderer's convention (x, y, z, w), with yaw about Y, pitch about X and roll about Z.
/// </summary>
internal static class PlayerLegRotations
{
    internal const int InputStride = 8;
    internal const int OutputStride = 8;

    /// <summary>
    /// Reads (hip, knee, ankle, roll, yaw, swivel, femur, tibia) per leg and writes the hip
    /// quaternion followed by the ankle quaternion per leg.
    /// </summary>
    internal static void Write(ReadOnlySpan<double> input, Span<double> output, int legs)
    {
        for (var leg = 0; leg < legs; leg++)
        {
            var i = input.Slice(leg * InputStride, InputStride);
            var (hip, ankle) = Solve(i[0], i[1], i[2], i[3], i[4], i[5], i[6], i[7]);
            var o = output.Slice(leg * OutputStride, OutputStride);
            (o[0], o[1], o[2], o[3]) = (hip.X, hip.Y, hip.Z, hip.W);
            (o[4], o[5], o[6], o[7]) = (ankle.X, ankle.Y, ankle.Z, ankle.W);
        }
    }

    internal static (Quaternion Hip, Quaternion Ankle) Solve(double hip, double knee, double ankle, double roll,
        double yaw, double swivel, double femur, double tibia)
    {
        var hipPitch = YawPitchRoll(0, hip, 0);
        var undoAxes = YawPitchRoll(0, 0, -roll);
        var hipRotation = hipPitch;
        if (swivel != 0 && !double.IsNaN(swivel))
        {
            // Twist about the hip-to-ankle vector so the foot stays planted.
            var axisPitch = hip + (Math.Abs(femur - tibia) < 1e-12 ? knee * .5 :
                Math.Atan2(tibia * Math.Sin(knee), femur + tibia * Math.Cos(knee)));
            var axis = new Vector3(0, (float)Math.Cos(axisPitch), (float)Math.Sin(axisPitch));
            var twist = Quaternion.CreateFromAxisAngle(axis, (float)swivel);
            hipRotation = twist * hipPitch;
            undoAxes = Quaternion.Conjugate(twist) * undoAxes;
        }
        // Cancel the leg rotation before aligning the sole with its contact heading.
        var undoLegPitch = YawPitchRoll(0, -hip - knee, 0);
        var sole = YawPitchRoll(yaw, hip + knee + ankle, 0);
        return (hipRotation, undoLegPitch * undoAxes * sole);
    }

    private static Quaternion YawPitchRoll(double yaw, double pitch, double roll) =>
        Quaternion.CreateFromYawPitchRoll((float)yaw, (float)pitch, (float)roll);
}
