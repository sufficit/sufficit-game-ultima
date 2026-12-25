using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics.Assets;
using Ultima.Models.Core;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

#pragma warning disable CA1416 // The rig is plain C# over scene nodes; nothing here reaches the browser.

/// <summary>The office states read from the body: each stance puts the palms or the head somewhere else.</summary>
internal static class CastStanceChecks
{
    internal static void Run(Action<string, bool> check)
    {
        BrowserExports.Reset(true);
        var packet = BrowserExports.Player.ConfigureProfile("null", BrowserExports.World.Ground.Surface);
        var descriptor = GraphicsStandIn.Villager(packet.Body).Build(ModelParams.Default);
        var materials = descriptor.Materials.ToDictionary(m => m.Id, GraphicsModelBuilder.Material, StringComparer.Ordinal);
        var rig = new GraphicsCharacterRig("cast", new GraphicsCharacterModel(descriptor, materials, new Material()));

        (Vector3 Left, Vector3 Right, Vector3 Head) Stand(string state, double weight = 1)
        {
            rig.Upper(0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 0);
            rig.StandCast(GraphicsCastStance.For(state), weight);
            var drivers = rig.CastDrivers().ToDictionary(d => d.Bone, d => d.Driver.WorldMatrix, StringComparer.Ordinal);
            // A point one forearm below each elbow, and one 20 cm above the head joint.
            return (Vector3.Transform(new(0, -.3f, 0), drivers["lowerarm_l"]), Vector3.Transform(new(0, -.3f, 0), drivers["lowerarm_r"]),
                Vector3.Transform(new(0, .2f, 0), drivers["head"]));
        }

        var idle = Stand("idle");
        var raised = Stand("waiting");
        check("A waiting character raises one hand above its head",
            raised.Right.Y > idle.Head.Y && Vector3.Distance(raised.Left, idle.Left) < .001f);
        var folded = Stand("queued");
        // The renderer looks along -Z, so a hand in front of the body has a smaller Z.
        check("A queued character folds both arms in front of the chest", folded.Left.Z < idle.Left.Z - .15f && folded.Right.Z < idle.Right.Z - .15f &&
            Math.Abs(folded.Left.X) < Math.Abs(idle.Left.X) && Math.Abs(folded.Right.X) < Math.Abs(idle.Right.X));
        var hips = Stand("paused");
        check("A paused character lifts both hands to the hips", Math.Abs(hips.Left.Y - idle.Left.Y) > .05f && Math.Abs(hips.Left.Y - hips.Right.Y) < .001f);
        var slumped = Stand("failed");
        check("A failed character lowers its head", slumped.Head.Y < idle.Head.Y - .02f && slumped.Head.Z < idle.Head.Z - .1f);
        check("An away character turns its back to the desk", GraphicsCastStance.For("away").FacesOut && !GraphicsCastStance.For("waiting").FacesOut);
        var rested = Stand("queued", 0);
        check("A stance without weight is the idle pose", Vector3.Distance(rested.Left, idle.Left) < .001f && Vector3.Distance(rested.Head, idle.Head) < .001f);
        check("A stance eases in and out and stays between 0 and 1", GraphicsCastStance.Ease(0, true, .1) is > .2 and < .4 &&
            GraphicsCastStance.Ease(.9, true, 1) == 1 && GraphicsCastStance.Ease(.1, false, 1) == 0);

        Ages(check);

        var stance = GraphicsCastStance.For("waiting");
        for (var i = 0; i < 240; i++) rig.StandCast(stance, 1);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 600; i++) rig.StandCast(GraphicsCastStance.For("waiting"), GraphicsCastStance.Ease(.5, true, .001));
        check("Ten seconds of a stance reserve no memory", GC.GetAllocatedBytesForCurrentThread() == before);
    }

    private static void Ages(Action<string, bool> check)
    {
        var now = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
        string Age(string json)
        {
            using var task = JsonDocument.Parse(json);
            return GraphicsCastAge.Text(GraphicsCastAge.Shown(GraphicsCastAge.Minutes(GraphicsCastAge.Since(task.RootElement), now)));
        }

        check("A task tells how long it has been open", Age("{\"since\":\"2026-12-25T11:48:00Z\"}") == "12 min" &&
            Age("{\"since\":\"2026-12-25T05:30:00-03:00\"}") == "3 h" && Age("{\"since\":\"2026-12-22T11:00:00Z\"}") == "3 d" &&
            Age($"{{\"since\":{now.AddMinutes(-59).ToUnixTimeMilliseconds()}}}") == "59 min");
        check("A task from a clock slightly ahead has just started", Age("{\"since\":\"2026-12-25T12:00:30Z\"}") == "0 min");
        check("A task without a valid start shows no age", Age("{}") == "" && Age("{\"since\":\"soon\"}") == "" && Age("{\"since\":-1}") == "" && Age("null") == "");
    }
}

#pragma warning restore CA1416
