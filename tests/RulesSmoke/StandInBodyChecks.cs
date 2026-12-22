using Ultima.Models.Characters;
using Ultima.Models.Core;
using Ultima.Terrain.Graphics;

// The Sufficit.Graphics scene draws a stand-in humanoid until the verified model packages arrive
// (decisions/stand-in-body.md).
internal static class StandInBodyChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var body = Humanoid.ResolveBody(null);
        var standIn = GraphicsStandIn.Villager(body).Build(ModelParams.Default);
        var villager = new Villager().Build(new() { Body = body });
        string[] groups = ["legs", "torso", "arm-left", "arm-right", "hand-left", "hand-right", "shoes", "head", "eyes", "hair"];
        check("the stand-in has the groups the character rig reads", groups.All(id => standIn.Groups.Any(group => group.Id == id)));
        check("the stand-in wears the villager's shirt, trousers and shoes",
            Same(standIn, villager, "shirt") && Same(standIn, villager, "pants") && Same(standIn, villager, "shoe"));
        check("the stand-in stands on the ground and reaches the body's height", standIn.Bounds.MinY <= 0 && standIn.Bounds.MaxY >= body.Height);
        check("the stand-in is lighter than the villager",
            standIn.Groups.Sum(group => group.Parts.Sum(Triangles)) < villager.Groups.Sum(group => group.Parts.Sum(Triangles)));
        var remote = GraphicsStandIn.Wanderer(body).Build(ModelParams.Default);
        check("a remote player's stand-in wears the wanderer's shirt", Same(remote, new Wanderer().Build(new() { Body = body }), "shirt"));
    }

    // A proxy of the mesh weight: a sphere of n segments has n by n/2 quads, and a capsule is counted by its
    // subdivisions (Babylon.js) or as 12 sides (Sufficit.Graphics).
    private static int Triangles(PartDef part) => part.Shape == "sphere" ? part.Tessellation * Math.Max(4, part.Tessellation / 2) : part.Subdivisions * 12;

    private static bool Same(ModelDescriptor first, ModelDescriptor second, string material) =>
        first.Materials.Where(m => m.Id == material).First().Color.SequenceEqual(second.Materials.Where(m => m.Id == material).First().Color);
}
