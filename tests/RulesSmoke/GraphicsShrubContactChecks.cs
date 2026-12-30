using System.Numerics;
using Sufficit.Graphics;
using Ultima.Terrain.Graphics;

internal static class GraphicsShrubContactChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // Two upright branches on X and a base, about a metre wide.
        var primitive = new MeshPrimitive
        {
            Positions = [new(-.5f, 0, -.5f), new(.5f, 0, -.5f), new(.5f, 0, .5f), new(.3f, .6f, 0), new(.3f, .7f, .1f), new(.2f, .6f, .1f)],
            Indices = [0, 1, 2, 3, 4, 5],
        };
        var mesh = new Mesh { Name = "bush" };
        mesh.Primitives.Add(primitive);
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI / 2);
        var set = new GraphicsScatterSet("bush:", "scenery.bush", [new(2, 0, 3), new(20, 0, 20)], [turn, Quaternion.Identity], [Vector3.One, Vector3.One]);
        set.Refresh((_, _, _, _) => false);
        var scene = new Scene();
        var shrubs = new GraphicsShrubContact(scene, mesh, set);
        var node = scene.Nodes.Single();
        var built = SceneParts.Of(scene);
        var bound = node.Mesh!.Primitives[0];
        check("Every shrub vertex keeps its full weight", bound.Weights!.All(w => Math.Abs(w.X + w.Y + w.Z + w.W - 1) < 1e-5f && w.X >= 0 && w.Z >= 0));

        Vector3[] Pose()
        {
            var positions = new Vector3[primitive.Positions.Length];
            Skin.Deform(bound, node.Instances!.Poses!.Palette(0), positions);
            return positions;
        }
        check("An untouched shrub keeps its shape",
            Pose().Zip(primitive.Positions).All(p => Vector3.Distance(p.First, p.Second) < 1e-5f));

        // The first shrub is turned a quarter: its local +X points to the world's -Z. The body stands at local (0.1, 0).
        double[] body = [2, 0, 2.9];
        for (var i = 0; i < 30; i++) shrubs.Advance(.05, body, _ => false);
        var pressed = Pose();
        check("A touched shrub is drawn bent instead of by its scatter",
            shrubs.Bent == 1 && node.Visible && set.IsShown(0) && !set.Current.IsVisible(0) && set.Current.IsVisible(1) &&
            node.Instances!.Translation(0) == new Vector3(2, 0, 3));
        check("Branches give way outwards and down while the base stays",
            pressed[3].X > .33f && pressed[3].Y < .6f && Vector3.Distance(pressed[0], primitive.Positions[0]) < 1e-5f);
        check("A bent shrub still answers as its own copy", shrubs.Draws(node) && shrubs.CopyAt(0) == 0 && shrubs.CopyAt(1) == -1);
        set.Refresh((_, _, _, _) => false);
        check("A map update does not draw a bent shrub twice", !set.Current.IsVisible(0));

        for (var i = 0; i < 200; i++) shrubs.Advance(.05, [], _ => false);
        check("A shrub stands up again when the body leaves", shrubs.Bent == 0 && !node.Visible && set.Current.IsVisible(0));

        shrubs.Advance(.05, body, _ => false);
        shrubs.Advance(.05, body, index => index == 0);
        check("A carried shrub returns to its scatter", shrubs.Bent == 0 && set.Current.IsVisible(0));
        shrubs.Advance(.05, body, _ => false);
        set.Refresh((x, _, _, _) => x < 10);
        shrubs.Advance(.05, body, _ => false);
        check("A collected shrub leaves no bent double", shrubs.Bent == 0 && !set.Current.IsVisible(0) && !set.IsShown(0));
        check("Bending shrubs never edits a node list, mesh or material", built.Length > 0 && built.SequenceEqual(SceneParts.Of(scene)));
    }
}
