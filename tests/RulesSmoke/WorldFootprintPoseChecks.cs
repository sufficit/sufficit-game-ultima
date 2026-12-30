using System.Numerics;
using Ultima.Terrain;

// Where a shoe touches the ground and how its print lies there are decided with no scene, page or graphics card.
internal static class WorldFootprintPoseChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var sole = WorldFootprintPose.Sole(Matrix4x4.CreateTranslation(1, 2, 3), new(.05f, .04f, .15f));
        check("A level shoe touches the ground right below its middle",
            Near(sole[0], 1) && Near(sole[1], 1.96) && Near(sole[2], -3));
        check("A shoe that is not turned heads north", Near(sole[3], 0) && Near(sole[4], 1));

        var (translation, rotation, scale) = WorldFootprintPose.Place(
            [1, .9, 2, 3.2, 1.1, 2, 3.2, 1.1, 2, 2.8, .9, 2, 2.8]);
        check("A print lies in the middle of its corners", Near(translation, new(1, 2, -3)));
        check("A print is as wide and as long as its corners", Near(scale, new(.2f, 1, .4f)));
        check("A level print heading north is not turned",
            Near(Vector3.Transform(Vector3.UnitX, rotation), Vector3.UnitX) && Near(Vector3.Transform(Vector3.UnitY, rotation), Vector3.UnitY));

        // The toes are .3 higher than the heel over .4 of ground: a slope of 3, 4, 5.
        (_, rotation, scale) = WorldFootprintPose.Place([1, -.1, .3, .4, .1, .3, .4, .1, 0, 0, -.1, 0, 0]);
        check("A print on a slope points its toes uphill", Near(Vector3.Transform(-Vector3.UnitZ, rotation), new(0, .6f, -.8f)));
        check("A print on a slope faces away from the ground", Near(Vector3.Transform(Vector3.UnitY, rotation), new(0, .8f, .6f)));
        check("A print on a slope keeps its length along the ground", Near(scale, new(.2f, 1, .5f)));
    }

    private static bool Near(double value, double expected) => Math.Abs(value - expected) < 1e-5;

    private static bool Near(Vector3 value, Vector3 expected) => Vector3.Distance(value, expected) < 1e-5f;
}
