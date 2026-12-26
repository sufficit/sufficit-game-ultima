using System.Numerics;
using Sufficit.Graphics;
using Ultima.Models.Characters;
using Ultima.Models.Core;
using Ultima.Terrain.Graphics;

internal static class GraphicsCrowdChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var descriptor = new Villager().Build(ModelParams.Default);
        var walk = descriptor.CrowdWalk!;
        var crowd = new GraphicsCrowd(descriptor, 3).Crowd;
        var fine = crowd.Levels[0].Node.Mesh!.Primitives.Single();
        var coarse = crowd.Levels[1].Node.Mesh!.Primitives.Single();
        check("A distant crowd walker has fewer vertices", coarse.Positions.Length < fine.Positions.Length);
        check("Every limb of a crowd walker follows its joint", Enumerable.Range(0, walk.Bones).All(j => fine.Joints!.Any(v => v.J0 == j)));

        // The library's joints must reproduce the baked matrices, mirrored in Z.
        var mirror = Matrix4x4.CreateScale(1, 1, -1);
        var channels = GraphicsCrowd.Walk(walk);
        var same = true;
        var joints = new Matrix4x4[walk.Bones];
        foreach (var frame in new[] { 0, 5, 8, 24, 31 })
        {
            channels.Clip.Apply((float)frame / walk.Fps);
            channels.Skin.ComputeJointMatrices(null, joints);
            for (var bone = 0; bone < walk.Bones; bone++)
            {
                var m = walk.Matrices.AsSpan((frame * (walk.Bones + 1) + bone) * 16, 16);
                var baked = new Matrix4x4(m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7], m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15]);
                var point = new Vector3(.1f, .4f, .2f);
                same &= Vector3.Distance(Vector3.Transform(point, mirror * baked * mirror), Vector3.Transform(point, joints[bone])) < .0005f;
            }
        }
        check("The crowd walks with the matrices baked in the model", same);

        var view = Matrix4x4.CreateLookAt(new(0, 2, 0), new(0, 1, -10), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 200);
        crowd.Place(0, new(0, 0, -5), Quaternion.Identity);
        crowd.Place(1, new(0, 0, -50), Quaternion.Identity);
        crowd.Place(2, new(0, 0, 40), Quaternion.Identity);
        crowd.Update(.1f, new(0, 2, 0), view);
        bool Shown(int level, int walker) => crowd.Levels[level].Node.Instances!.IsVisible(walker);
        check("Near and far walkers take different levels", Shown(0, 0) && !Shown(1, 0) && Shown(1, 1) && !Shown(0, 1));
        check("A walker behind the camera is out of view", crowd.InView == 2);
        check("The crowd's clock advances", Math.Abs(crowd.TimeOf(0) - .1f) < .0001f);
    }
}
