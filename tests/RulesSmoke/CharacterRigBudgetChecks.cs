using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Models.Core;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

#pragma warning disable CA1416 // The rig is plain C# over scene nodes; nothing here reaches the browser.

// The scene's character rig fed by the player's real step: gait, legs, skinned gait, posture and the carrying pose, plus
// a second body without anatomy. Posing must reserve no memory per frame; counted, not timed.
internal static class CharacterRigBudgetChecks
{
    internal static void Run(Action<string, bool> check)
    {
        BrowserExports.Reset(true);
        var player = BrowserExports.Player;
        var world = BrowserExports.World.Ground;
        var packet = player.ConfigureProfile("null", world.Surface);
        player.UseNaturalGait();
        var descriptor = GraphicsStandIn.Villager(packet.Body).Build(ModelParams.Default);
        var materials = descriptor.Materials.ToDictionary(m => m.Id, GraphicsModelBuilder.Material, StringComparer.Ordinal);
        var model = new GraphicsCharacterModel(descriptor, materials, new Material());
        var rig = new GraphicsCharacterRig("player", model, packet.Body, packet.Anatomy);
        var simple = new GraphicsCharacterRig("companion", model);
        var body = new PlayerSimulation();
        var lift = new WorldCarry();
        lift.TryBegin(1, 1, 50);
        var held = new PlayerCarry(.2, .1, .5, 0);
        double lowest = double.MaxValue, highest = double.MinValue;
        var frames = 0;
        player.SetKey("KeyW", true);

        void Step()
        {
            const double delta = 1d / 60;
            if (frames++ % 180 == 60) player.SetKey("Space", true);
            else if (frames % 180 == 70) player.SetKey("Space", false);
            player.Input.Read(body.Input);
            var feet = body.HeightOnGround(world);
            var step = player.Step(world, body, null, 0, 1, delta, false, []);
            var distance = step[3];
            body.Advance(step[0], step[1], step[2], delta);
            var frame = player.SolveBody(world, body, new(rig.Phase, rig.Weight, rig.Clock, rig.Speech, 6,
                double.NaN, double.NaN, double.NaN, double.NaN, 0, 0, 0, 0), feet, distance, delta, false);
            rig.Pose(frame, true, true);
            rig.Posture(body.Posture);
            simple.Pose(frame, false);
            held.Advance(lift, delta);
            for (var side = 0; side < 2; side++)
            {
                var arm = rig.Palm(side) - rig.Shoulder(side).WorldMatrix.Translation;
                held.Close(side, arm.X, -arm.Z, body.Yaw, .19);
            }
            rig.Carry(held.Pose, held.Closure);
            var ankle = rig.Ankle(0).WorldMatrix.Translation.Z;
            (lowest, highest) = (Math.Min(lowest, ankle), Math.Max(highest, ankle));
        }

        // Four seconds first: the runtime compiles the step and the objects create the buffers they keep.
        for (var i = 0; i < 240; i++) Step();
        (lowest, highest) = (double.MaxValue, double.MinValue);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 600; i++) Step();
        var reserved = GC.GetAllocatedBytesForCurrentThread() - before;
        check("The character rig swings the legs with the player's gait", rig.HasAnatomy && rig.CanCarry && highest - lowest > .1);
        check($"Ten seconds of posing the character rig reserve no memory ({reserved} bytes)", reserved == 0);
        player.SetKey("KeyW", false);
    }
}

#pragma warning restore CA1416
