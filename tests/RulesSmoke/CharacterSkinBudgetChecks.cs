using System.Numerics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Formats.Gltf;
using Ultima.Models.Core;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

#pragma warning disable CA1416 // The avatar is plain C# over scene nodes; nothing here reaches the browser.

// The player's dressed avatar, from the file the game serves, through one cycle of walking, jumping, crouching,
// dancing, lying, getting up and a gesture. Posing it must reserve no memory per frame; counted, not timed.
internal static class CharacterSkinBudgetChecks
{
    private const int Cycle = 960;

    internal static void Run(Action<string, bool> check)
    {
        BrowserExports.Reset(true);
        var player = BrowserExports.Player;
        var world = BrowserExports.World.Ground;
        var packet = player.ConfigureProfile("null", world.Surface);
        var descriptor = GraphicsStandIn.Villager(packet.Body).Build(ModelParams.Default);
        var materials = descriptor.Materials.ToDictionary(m => m.Id, GraphicsModelBuilder.Material, StringComparer.Ordinal);
        var rig = new GraphicsCharacterRig("player", new GraphicsCharacterModel(descriptor, materials, new Material()), packet.Body, packet.Anatomy);
        var root = RepositoryFileSize.Git(AppContext.BaseDirectory, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        var template = GltfReader.Read(File.ReadAllBytes(Path.Combine(root, "assets", "characters", "innerscene-preview.glb")));
        GraphicsCastSkin.Prepare(template);
        var skin = GraphicsCastSkin.Attach(template, rig, PlayerOutfit.CastColors("budget"), "budget", (float)packet.Body.Height, rig.SkinDrivers());
        check("The dressed avatar binds to the player's rig", skin is not null);
        if (skin is null) return;
        var avatar = new GraphicsPlayerAvatar(player, rig, skin, packet.Body) { Scarf = GraphicsPlayerScarf.Wear(rig.Root, skin.Visual, 0x336699) };
        var body = new PlayerSimulation();
        Func<double, double, double> ground = (x, z) => world.Surface.Height(x, z);
        float lowest = float.MaxValue, highest = float.MinValue;
        bool danced = false, posedLegs = false, lay = false, armed = true;
        var frames = 0;

        void Keys(int frame)
        {
            switch (frame)
            {
                case 0: player.SetKey("KeyW", true); break;
                case 60: player.SetKey("Space", true); break;
                case 70: player.SetKey("Space", false); break;
                case 150 or 210: player.SetKey("KeyC", true); break;
                case 240: player.SetKey("KeyW", false); break;
                case 300 or 420: player.SetKey("KeyG", true); break;
                case 480 or 660: player.SetKey("KeyZ", true); break;
                case 820: player.SetKey("KeyH", true); break;
            }
        }

        void Step()
        {
            const double delta = 1d / 60;
            var at = frames++ % Cycle;
            Keys(at);
            player.Input.Read(body.Input);
            var feet = body.HeightOnGround(world);
            var step = player.Step(world, body, null, 0, 1, delta, false, []);
            var distance = step[3];
            body.Advance(step[0], step[1], step[2], delta);
            var frame = player.SolveBody(world, body, new(rig.Phase, rig.Weight, rig.Clock, rig.Speech, 6,
                double.NaN, double.NaN, double.NaN, double.NaN, 0, 0, 0, 0), feet, distance, delta, false);
            rig.Pose(frame, true, true);
            rig.Posture(body.Posture);
            var rendered = body.HeightOnGround(world) + body.JumpHeight;
            rig.Root.Translation = new((float)body.X, (float)rendered, (float)-body.Z);
            rig.Root.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-body.Yaw);
            var placed = avatar.Pose(body, body.StandingHeight(ground), rendered, .5, -1, delta);
            if (at < 60 && skin.ActorTranslation("foot_l") is { } foot) (lowest, highest) = (Math.Min(lowest, foot.Z), Math.Max(highest, foot.Z));
            danced |= at is > 300 and < 420 && avatar.Poses.Weight > 0;
            posedLegs |= avatar.Poses.LegWeight > 0;
            lay |= placed[4] > 0;
            // What carrying and dragging ask of the drawn arms every frame.
            for (var side = 0; side < 2; side++)
                armed &= avatar.Arms.Palm(side) is { } palm && avatar.Arms.UpperArm(side) is { } upper && avatar.Arms.Forearm(side) is not null &&
                    Vector3.Distance(palm, upper.WorldMatrix.Translation) is > .1f and < 1.2f;
        }

        // One whole cycle first: the runtime compiles every pose and the objects create the buffers they keep.
        for (var i = 0; i < Cycle; i++) Step();
        (lowest, highest, danced, posedLegs, lay) = (float.MaxValue, float.MinValue, false, false, false);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Cycle; i++) Step();
        var reserved = GC.GetAllocatedBytesForCurrentThread() - before;
        check($"The dressed avatar walks, dances, lies down and gets up (dance {danced}, lying {lay}, getting up {posedLegs}, stride {highest - lowest:0.00} m)",
            danced && lay && posedLegs && highest - lowest > .1f);
        check("The dressed avatar has the arm bones and spine that carry and drag objects", armed && avatar.Arms.Spine is not null);
        check($"Sixteen seconds of posing the dressed avatar reserve no memory ({reserved} bytes)", reserved == 0);
        CheckPalms(check, player, rig, avatar, body, Step);
        BrowserExports.Reset(true);
    }

    // Four seconds of walking and jumping with a load that drifts within and beyond the arms' reach.
    private static void CheckPalms(Action<string, bool> check, PlayerSession player, GraphicsCharacterRig rig,
        GraphicsPlayerAvatar avatar, PlayerSimulation body, Action step)
    {
        const int Walk = 240;
        var palms = new GraphicsPlayerPalms();
        int leaning = 0, resting = 0;
        var worst = 0f;

        void Rest(int index)
        {
            step();
            var (sin, cos) = Math.SinCos(body.Yaw);
            var reach = .4 + .25 * Math.Sin(index * .08);
            var ahead = new Vector3((float)(sin * reach), -.25f, (float)(-cos * reach));
            var left = GraphicsPlayerPalms.UpperArm(rig, avatar.Arms, 0).WorldMatrix.Translation + ahead;
            var right = GraphicsPlayerPalms.UpperArm(rig, avatar.Arms, 1).WorldMatrix.Translation + ahead;
            var upright = avatar.Arms.Spine!.Rotation;
            palms.Rest(player, rig, avatar.Arms, left, right, body.Yaw);
            if (avatar.Arms.Spine.Rotation != upright)
            {
                leaning++;
                return;
            }
            resting++;
            worst = Math.Max(worst, Math.Max(Vector3.Distance(GraphicsPlayerPalms.Palm(rig, avatar.Arms, 0), left),
                Vector3.Distance(GraphicsPlayerPalms.Palm(rig, avatar.Arms, 1), right)));
        }

        // The same stretch once before, for the runtime to compile it; then the rest of the cycle, to start it again.
        for (var i = 0; i < Walk; i++) Rest(i);
        for (var i = Walk; i < Cycle; i++) step();
        (leaning, resting, worst) = (0, 0, 0);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < Walk; i++) Rest(i);
        var reserved = GC.GetAllocatedBytesForCurrentThread() - before;
        check($"The drawn body leans only for a load beyond its arms ({leaning} leaning, {resting} resting)", leaning > 0 && resting > 0);
        check($"The drawn palms meet a load within reach ({worst:0.0000} m away)", resting > 0 && worst < .01f);
        check($"Four seconds of resting the drawn palms reserve no memory ({reserved} bytes)", reserved == 0);
    }
}

#pragma warning restore CA1416
