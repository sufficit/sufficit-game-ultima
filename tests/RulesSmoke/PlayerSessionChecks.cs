using Ultima.Models.Core;
using Ultima.Terrain;

internal static class PlayerSessionChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var ground = new WorldGround(authored: true);
        var walker = new PlayerSession();
        var idle = new PlayerSession();
        walker.Configure(Humanoid.ResolveBody(new HumanoidProfile(Height: 1.9)), ground.Surface);
        idle.Configure(PlayerSession.DefaultBody, ground.Surface);
        walker.ResetPosture(1);
        idle.ResetPosture(1);
        var idlePosture = idle.Posture;

        double x = 0, z = 0, yaw = 0;
        for (var i = 0; i < 60; i++)
            (x, z, yaw, _) = walker.Movement.Advance(x, 0, z, yaw, 0, 1, 0, 1, 0, 0, false, 1 / 60d,
                ground.Surface, ground.Volumes, false);
        walker.Posture.Toggle(PlayerPosture.Kind.Crouching);

        check("One player walks and crouches in its own session",
            double.Hypot(x, z) > .5 && walker.Movement.Speed > 0 && walker.Posture.Target == PlayerPosture.Kind.Crouching);
        check("A second player side by side keeps its own body, movement and posture",
            idle.Movement.Speed == 0 && idle.Posture.Target == PlayerPosture.Kind.Standing &&
            idle.Body.Height == PlayerSession.DefaultBody.Height && walker.Body.Height != idle.Body.Height &&
            !ReferenceEquals(walker.Characters, idle.Characters));

        walker.ResetPosture(1);
        check("Resetting one player's posture leaves the other player's posture in place",
            walker.Posture.Target == PlayerPosture.Kind.Standing && ReferenceEquals(idle.Posture, idlePosture));

        var idleView = idle.Camera.View;
        walker.Input.SetKey("KeyW", true);
        walker.Camera.Cycle(0);
        var lifted = walker.Carry.TryBegin(1, 5, 100);
        double[] walkerKeys = new double[7], idleKeys = new double[7];
        walker.Input.Read(walkerKeys);
        idle.Input.Read(idleKeys);
        check("One player's keys, camera view and load stay out of the other player's session",
            lifted && walker.Carry.Active && !idle.Carry.Active && walkerKeys[1] == 1 && idleKeys[1] == 0 &&
            walker.Camera.View != idleView && idle.Camera.View == idleView);

        walker.EndCarry();
        var effort = walker.BeginCarry(1, 5, 100, .4, .4);
        check("Lifting an object slows only the player who holds it",
            effort > 0 && walker.Movement.CarryEffort == effort && idle.Movement.CarryEffort == 0 && !idle.Carry.Active);
        walker.EndCarry();
        check("Putting the object down frees the player",
            !walker.Carry.Active && walker.Movement.CarryEffort == 0 && walker.Posture.JumpLoadScale == 1);
        walker.ClearInput(false);
        walker.SetKey("KeyD", true);
        walker.Input.Read(walkerKeys);
        idle.Input.Read(idleKeys);
        check("Clearing the input releases the held keys and new keys reach only their player",
            walkerKeys[1] == 0 && walkerKeys[0] == 1 && idleKeys[0] == 0);

        walker.UseNaturalGait();
        check("Only the dressed player walks with the natural gait", walker.Movement.NaturalGait && !idle.Movement.NaturalGait);
        var walkerCloth = walker.AdvanceOutfit(3, 0, 1, 0, .5, 1 / 60d, 0);
        var clothBefore = walkerCloth.ToArray();
        idle.AdvanceOutfit(0, 0, 0, 0, 0, 1 / 60d, 0);
        check("One player's cloth stays as it was when another player's cloth moves",
            walkerCloth.Any(value => value != 0) && walkerCloth.SequenceEqual(clothBefore));
        check("An action resolves its clip and an unknown one gives none",
            walker.BeginAction("dig", null, false) is { Duration: .50 } && walker.BeginAction("unknown", null, false) is null);

        PlayerSimulation walkerBody = new() { X = 6, Z = 2 }, idleBody = new() { X = -5, Z = 1 };
        PlayerCameraRig walkerRig = new(), idleRig = new();
        walker.AdvanceCamera(walkerBody, walkerRig, ground, PlayerCameraRig.MaxZoom, 1 / 60d);
        idle.AdvanceCamera(idleBody, idleRig, ground, PlayerCameraRig.MaxZoom, 1 / 60d);
        walker.SolveCamera(walkerBody, walkerRig, static (_, _, _, _, _, _, length) => length);
        idle.SolveCamera(idleBody, idleRig, static (_, _, _, _, _, _, length) => length);
        check("Each camera follows its own player",
            walkerRig.TargetX == 6 && walkerRig.TargetZ == 2 && idleRig.TargetX == -5 && idleRig.TargetZ == 1);

        CheckSteps(check, ground);
        CheckGrip(check, ground);
        CheckPutDown(check, ground);
        PlayerGrabChecks.Run(check, ground);
        PlayerCarryActionChecks.Run(check, ground);
        PlayerCarryReadyChecks.Run(check, ground);
        PlayerActionRunChecks.Run(check, ground);
        PlayerCollectChecks.Run(check, ground);
        WorldCollectPickChecks.Run(check, ground);
        PlayerRemotesChecks.Run(check, ground);
        WorldRemoteLayerChecks.Run(check, ground);
        WorldCarryOriginChecks.Run(check);
        WorldCarrySettleChecks.Run(check);
        CheckSetup(check, ground);
        check("A floor without tunnels is the surface height", ground.FloorHeight(3, 4, 0, .5) == ground.Surface.Height(3, 4));
    }

    // Two whole steps per frame in the same world: one player walks, the other stands.
    private static void CheckSteps(Action<string, bool> check, WorldGround ground)
    {
        PlayerSession walker = new(), idle = new();
        PlayerSimulation walkerBody = new(), idleBody = new() { X = 4, Z = 4 };
        walker.Configure(PlayerSession.DefaultBody, ground.Surface);
        idle.Configure(PlayerSession.DefaultBody, ground.Surface);
        walker.ResetPosture();
        idle.ResetPosture();
        walker.SetKey("KeyW", true);
        double[] walkerFrame = [], idleFrame = [];
        for (var i = 0; i < 60; i++)
        {
            walkerFrame = Step(walker, walkerBody, ground);
            idleFrame = Step(idle, idleBody, ground);
        }
        check("Two players take their whole steps in one world and only the one with a key down moves",
            walkerBody.Z > .5 && idleBody.X == 4 && idleBody.Z == 4 &&
            double.IsFinite(walkerBody.Feet) && double.IsFinite(idleBody.Feet));
        check("Each player keeps its own character frame", !ReferenceEquals(walkerFrame, idleFrame));
        double before = walkerBody.Z, during = double.NaN;
        walker.Input.Read(walkerBody.Input);
        var bodiless = walker.AdvanceFrame(ground, walkerBody, null, null, 0, 1, 1d / 60, false, [], () => during = walkerBody.Z);
        check("A view hears of the resolved step before the player leaves the old place, and moves it without a body",
            during == before && walkerBody.Z > before && bodiless is null);
    }

    // One player lifts an object from its measures and puts it down where the solids allow, without a view.
    private static void CheckPutDown(Action<string, bool> check, WorldGround ground)
    {
        var player = new PlayerSession();
        var body = new PlayerSimulation();
        player.Configure(PlayerSession.DefaultBody, ground.Surface);
        player.ResetPosture(1);
        check("An object too wide for the arms is not lifted", player.BeginLift(1, false, 2, .2, 2, .1, .5) < 0 && !player.Carry.Active);
        var effort = player.BeginLift(1, false, 2, .2, .2, .1, .5);
        var held = new PlayerCarry(.2, .1, .5, 0);
        held.Advance(player.Carry, 5);
        held.Take(0, 0, 0, 0);
        double[] wall = [-50, 50, -50, 50, -50, 50];
        var refused = !player.PutDown(held, ground, body, .5, (_, _, _, _) => wall);
        check("A solid in the way keeps the object in the player's hands", effort > 0 && refused && player.Carry.Active);
        var asked = double.NaN;
        var placed = player.PutDown(held, ground, body, .5, (_, z, _, _) => { asked = z; return []; });
        check("Free ground in front of the player takes the object and frees the hands",
            placed && asked > .5 && Math.Abs(held.Z - asked) < .001 && !player.Carry.Active && player.Movement.CarryEffort == 0);
    }

    // One player grips a load; the other session's hands stay free and its palm answers are its own.
    private static void CheckGrip(Action<string, bool> check, WorldGround ground)
    {
        PlayerSession holder = new(), free = new();
        holder.Configure(PlayerSession.DefaultBody, ground.Surface);
        free.Configure(PlayerSession.DefaultBody, ground.Surface);
        holder.ResetPosture(1);
        free.ResetPosture(1);
        var mass = holder.CarryCapacity * 2;
        var gripped = holder.BeginDrag(mass, 0, .3, 0, 0, 0, 0, 0, .2);
        check("One player grips a heavy load and the other player's hands stay free",
            gripped && holder.Drag.Active && !free.Drag.Active);
        check("A load beyond the player's strength is refused",
            !free.BeginDrag(free.CarryCapacity * 4, 0, .3, 0, 0, 0, 0, 0, .2) && !free.Drag.Active);
        // Shoulder, elbow, wrist, wanted wrist and forward direction of each arm, in metres.
        double[] arms =
        [
            -.2, 1.4, 0, -.2, 1.1, .02, -.2, .85, 0, -.2, 1.1, .35, 0, 0, 1,
            .2, 1.4, 0, .2, 1.1, .02, .2, .85, 0, .2, 1.1, .35, 0, 0, 1
        ];
        check("Each player keeps its own palm answers",
            !ReferenceEquals(holder.SolvePalms(arms), free.SolvePalms(arms)));
        CheckPalmBudget(check, holder, arms);
        holder.EndDrag();
        check("Letting go frees the holder's hands", !holder.Drag.Active);
    }

    // The load drifts within and beyond the arms' reach, so the body leans on some frames and not on others.
    private static void CheckPalmBudget(Action<string, bool> check, PlayerSession holder, double[] arms)
    {
        int leaning = 0, resting = 0;
        var worst = 0d;

        void Step(int index)
        {
            var goal = .35 + .3 * Math.Sin(index * .05);
            arms[11] = arms[26] = goal;
            if (WorldPalmContact.Brace(arms, System.Numerics.Vector3.UnitY, 0) > 0) leaning++;
            else
            {
                var solved = holder.SolvePalms(arms);
                resting++;
                worst = Math.Max(worst, Math.Max(Math.Abs(solved[5] - goal), Math.Abs(solved[11] - goal)));
                return;
            }
            holder.SolvePalms(arms);
        }

        // One round first, for the runtime to compile both paths.
        for (var i = 0; i < 240; i++) Step(i);
        (leaning, resting, worst) = (0, 0, 0);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 600; i++) Step(i);
        var reserved = GC.GetAllocatedBytesForCurrentThread() - before;
        check($"The body leans only for a load beyond the arms ({leaning} leaning, {resting} resting)", leaning > 0 && resting > 0);
        check($"Palms within reach meet the load ({worst:0.00000} m away)", worst < .001);
        check($"Ten seconds of resting the palms reserve no memory ({reserved} bytes)", reserved == 0);
    }

    // A scene sets one player up from a profile and an authored room; the other session keeps its own.
    private static void CheckSetup(Action<string, bool> check, WorldGround ground)
    {
        PlayerSession tall = new(), usual = new();
        var frame = tall.ConfigureProfile("{\"height\":1.9}", ground.Surface);
        var plain = usual.ConfigureProfile("null", ground.Surface);
        check("A profile sets the body of its own player and the scene receives that same body",
            ReferenceEquals(frame.Body, tall.Body) && ReferenceEquals(plain.Body, usual.Body) &&
            tall.Body.Height > usual.Body.Height && frame.Anatomy.Length > 0);
        tall.ConfigureAuthoredScene(new WorldSceneCast(), [-2, 2, -2, 2], [], 5, 0);
        check("An authored room bounds only the player it was given to",
            tall.Movement.ClampPosition(50, 0).X <= 2 && usual.Movement.ClampPosition(50, 0).X > 2);
    }

    private static double[] Step(PlayerSession player, PlayerSimulation body, WorldGround ground)
    {
        const double delta = 1d / 60;
        player.Input.Read(body.Input);
        return player.AdvanceFrame(ground, body, null, new PlayerBodyStep(0, 0, 0, 0, 6,
            double.NaN, double.NaN, double.NaN, double.NaN, 0, 0, 0, 0), 0, 1, delta, false, [])!;
    }
}
