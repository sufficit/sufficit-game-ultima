using System.Numerics;
using Ultima.Terrain;

internal static class WorldCarryChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("carregar separa objetos soltos, plantas e árvores", WorldAssetPhysics.Kind("prop.log") == 1 &&
            WorldAssetPhysics.Kind("rock.boulder") == 1 && WorldAssetPhysics.Kind("flora.fern") == 2 &&
            WorldAssetPhysics.Kind("scenery.bush") == 2 && WorldAssetPhysics.Kind("tree.pine") == 0 &&
            WorldAssetPhysics.Kind("prop.lantern") == 0);
        CheckLoad(check);
        CheckDrag(check);
        PlayerCarryChecks.Run(check);
        WorldScatterSetChecks.Run(check);
        WorldScatterCopiesChecks.Run(check);
        WorldScattersChecks.Run(check);
        WorldPlacedObjectsChecks.Run(check);
        WorldPlacementLayerChecks.Run(check);
        WorldPlacementPoseChecks.Run(check);
        WorldPlacementRequestChecks.Run(check);
        WorldRelocationChecks.Run(check);
        WorldCarryNoticesChecks.Run(check);
        WorldCollectTargetChecks.Run(check);
        WorldCollectedChecks.Run(check);
        PlayerSpawnChecks.Run(check);
        PlayerCharacterPlacesChecks.Run(check);
        WorldMapMarksChecks.Run(check);
        WorldMarkListChecks.Run(check);
        WorldMapPlacesChecks.Run(check);
        WorldArmRestChecks.Run(check);
        WorldRoomSolidsChecks.Run(check);
        WorldRoomShelterChecks.Run(check);
        PlayerCameraRoomChecks.Run(check);
        WorldKoiSwimChecks.Run(check);
        WorldCrowdStandChecks.Run(check);
        WorldCrowdWalkChecks.Run(check);
        WorldCrowdBodyChecks.Run(check);
        WorldStepClockChecks.Run(check);
        WorldBoundsChecks.Run(check);
        WorldGrassBladeChecks.Run(check);
        WorldCastFrameChecks.Run(check);
        WorldScarfShapeChecks.Run(check);
        WorldJointTurnChecks.Run(check);
        WorldCameraReachChecks.Run(check);
        WorldRoomFinishChecks.Run(check);
        WorldRoomSurfacesChecks.Run(check);
        WorldRoomChecks.Run(check);
        WorldRoomLightChecks.Run(check);
        WorldCastStanceChecks.Run(check);
        WorldWaterLookChecks.Run(check);
        WorldWaterShapeChecks.Run(check);
        WorldSkyDiscChecks.Run(check);
        WorldSkyPlacesChecks.Run(check);
        WorldMapJobLookChecks.Run(check);
        WorldFlowerLookChecks.Run(check);
        WorldSplashLookChecks.Run(check);
        PlayerBodyStepChecks.Run(check);
        PlayerFreezeChecks.Run(check);
        WorldBuildCommandChecks.Run(check);
        WorldBuildRequestChecks.Run(check);
        WorldChunkQueueChecks.Run(check);
        WorldChunkPainterChecks.Run(check);
        WorldRainSplashesChecks.Run(check);
        WorldLanternLightChecks.Run(check);
        WorldWatersChecks.Run(check);
        WorldWaterLayerChecks.Run(check);
        WorldCastLinkLayerChecks.Run(check);
        WorldNameLabelLayerChecks.Run(check);
        WorldCastTaskLayerChecks.Run(check);
        WorldCastMembersChecks.Run(check);
        WorldMapMarkLayerChecks.Run(check);
        WorldCoverRingChecks.Run(check);
        WorldCoverLayerChecks.Run(check);
        WorldCoverTurnsChecks.Run(check);
        WorldChunkLayerChecks.Run(check);
        WorldRootHollowsChecks.Run(check);
        WorldRootSoilLayerChecks.Run(check);
        WorldFootprintsChecks.Run(check);
        WorldFootprintPoseChecks.Run(check);
        WorldFootprintLookChecks.Run(check);
        WorldShrubTouchChecks.Run(check);
        WorldShrubLayerChecks.Run(check);
        WorldPageEventsChecks.Run(check);
        WorldShrubGridChecks.Run(check);
        WorldStepDustChecks.Run(check);
        WorldDustPuffChecks.Run(check);
        PlayerFingerCurlChecks.Run(check);
        WorldDragDustChecks.Run(check);
        WorldPlacementTurnChecks.Run(check);
        WorldPlacementStandChecks.Run(check);
        WorldCarveRoofsChecks.Run(check);
        WorldCarveRoofLayerChecks.Run(check);
        WorldGardenObjectsChecks.Run(check);
        WorldLanternShapeChecks.Run(check);
        WorldLanternLookChecks.Run(check);
        WorldGeneratedModelChecks.Run(check);
        WorldGeneratedScatterChecks.Run(check);
        WorldWorkshopScatterChecks.Run(check);
        WorldPlacementLoadingChecks.Run(check);
        WorldPlacementListChecks.Run(check);
        WorldGardenSolidsChecks.Run(check);
        WorldCarryChoiceChecks.Run(check);
        double[] face = [0, 0, 0, 1, 0, 0, 0, 1, 0];
        var anchor = WorldPalmContact.Anchor(new(.4f, .3f, 1), face, [0, 0, 0, 0, 1, 2], new(2, 1, 1));
        check("palm anchor uses the scaled triangle surface and skips degenerate faces",
            Vector3.Distance(anchor, new(.2f, .3f, 0)) < .00001f);
        check("palm outside a face lands on its edge; error is in centimetres",
            Vector3.Distance(WorldPalmContact.Anchor(new(1, 1, 0), face, [0, 1, 2], Vector3.One),
                new(.5f, .5f, 0)) < .00001f && Math.Abs(WorldPalmContact.ErrorCm(.03, -.04, 0) - 5) < 1e-9);
        var sliding = new WorldSlidingPalmContact(face, [0, 1, 2], new(2, 1, 1), [.1, .2, 0, .3, .2, 0]);
        var palms = new double[6];
        check("lateral grip shifts each palm at a different rate on the scaled face",
            sliding.TrySlide(new(.06, 0), palms) && palms[0] > .14 && palms[3] is > .30 and < .32 &&
            palms[2] == 0 && palms[5] == 0);
        check("unreachable slide preserves the grip and reversing returns both palms",
            !sliding.TrySlide(new(2, 0), palms) && sliding.TrySlide(new(-.06, 0), palms) &&
            Math.Abs(palms[0] - .1) < 1e-6 && Math.Abs(palms[3] - .3) < 1e-6);
        var (ballRadius, ballDepth) = WorldAssetPhysics.RootBall(.30, .26, .62);
        var ballMass = WorldAssetPhysics.RootBallMass(.30, .26, .62);
        var (seedlingRadius, _) = WorldAssetPhysics.RootBall(.04, .04, .10);
        check("uma planta arrancada traz um torrão proporcional, com peso de terra",
            ballRadius is > .09 and < .12 && ballDepth is > .09 and < .13 && ballMass is > 2 and < 5 &&
            seedlingRadius == .045 && WorldAssetPhysics.RootBall(2, 2, 2).Radius == .20);
        double[] items = [0, .3, -.6, .2, .4, .5, 2, 0, .3, 2.4, .6, .9, .6, 1,
            0, 1.7, .7, .3, .8, .3, 2, 0, .3, 1.2, .25, .5, .55, 2, 0, .5, .6, .7, 2, 1.5, 1];
        check("carregar escolhe o objeto alcançável à frente e ignora o grande demais",
            WorldCarry.Select(0, 0, 0, 0, items) == 3 && WorldCarry.Select(0, 0, 0, Math.PI, items) == 0 &&
            WorldCarry.Select(0, 0, 10, 0, items) == -1);

        double[] longLogContact = [0, .4, .6, 0, 4, .8, 1];
        check("a ponta próxima de um tronco longo permite arraste mesmo quando ele é grande demais para levantar",
            WorldCarry.Select(0, 0, 0, 0, longLogContact, true) == 0 &&
            WorldCarry.Select(0, 0, -2, 0, longLogContact, true) == -1 && !WorldCarry.LiftableSize(4, .8));

        var carry = new WorldCarry();
        Span<double> pose = stackalloc double[WorldCarry.PoseLength];
        carry.TryBegin(2, .1, 50);
        carry.Advance(.32, pose);
        check("arrancar espera o personagem alcançar a planta", pose[0] == 0 && pose[1] > .45);
        carry.Advance(.08, pose);
        check("o objeto é levantado progressivamente", pose[0] == 1 && pose[5] is > 0 and < .4);
        carry.Advance(.5, pose);
        check("pose estabiliza com os itens nas mãos", pose[0] == 1 && pose[1] < .001 && pose[3] < -.9 && pose[5] == 1 && pose[7] > 0);
        var wideCurl = pose[7];
        check("as mãos já fecharam quando o objeto sai do chão e a palma encosta nele",
            pose[8] == 1 && Math.Abs(pose[9] - .102) < 1e-10);
        carry.End();
        check("soltar libera as mãos", !carry.Active && !carry.Attached);
        carry.TryBegin(2, .1, 50, .004);
        carry.Advance(2, pose);
        check("um caule fino aproxima as palmas e fecha mais os dedos",
            Math.Abs(pose[9] - .040) < 1e-10 && pose[7] > wideCurl + .15);
        carry.End();
        // Palm 7 cm outside the shoulder line and 38.5 cm ahead, shoulders 19 cm from the body axis.
        var closure = WorldCarry.GripClosure(-.07, .385, 0, .19, .075);
        var reach = double.Hypot(.07, .385);
        check("o ombro gira até a palma chegar à largura do objeto",
            closure is > .4 and < .6 &&
            Math.Abs(.19 - reach * Math.Sin(Math.Atan2(-.07, .385) + closure) - .075) < 1e-10 &&
            Math.Abs(WorldCarry.GripClosure(reach * Math.Sin(Math.Atan2(-.07, .385) + .05),
                reach * Math.Cos(Math.Atan2(-.07, .385) + .05), .05, .19, .075) - closure) < 1e-10 &&
            WorldCarry.GripClosure(-.07, .385, 0, .19, .26) is > -.01 and < .01 &&
            WorldCarry.GripClosure(-.07, .385, 0, .19, .9) == -.35 && WorldCarry.GripClosure(0, 0, 0, .19, .1) == 0);
        check("os caules de um arbusto são juntados nas mãos e um objeto solto é seguro pelo lado estreito",
            WorldCarry.GripRadius(2, .42, .30) == .10 && WorldCarry.GripRadius(2, .058, .20) == .058 &&
            WorldCarry.GripRadius(1, 1.26, .21) == .21 && WorldCarry.GripRadius(1, .9, .9) == .24 &&
            WorldCarry.GripRadius(2, 0, .2) == .018);
        check("a grama retoma o solo exposto em semanas, da borda para o centro",
            WorldAssetPhysics.BarePatchRadius(.10, 0) == .10 && WorldAssetPhysics.BarePatchRadius(.10, 7) == .10 &&
            WorldAssetPhysics.BarePatchRadius(.10, 21) is > .049 and < .051 &&
            WorldAssetPhysics.BarePatchRadius(.10, 35) < 1e-12 && WorldAssetPhysics.BarePatchRadius(.25, 60) > 0 &&
            WorldAssetPhysics.BarePatchRadius(.25, 77) < 1e-12 && WorldAssetPhysics.BarePatchRadius(.10, double.NaN) == 0);

        var site = WorldCarry.DropSite(2, 3, Math.PI / 2, .2, 1.2);
        check("solta um tronco de lado e à frente do jogador",
            Math.Abs(site[0] - 2.72) < 1e-10 && Math.Abs(site[1] - 3) < 1e-10 &&
            Math.Abs(site[3] - .2) < 1e-10 && Math.Abs(site[4] - 1.2) < 1e-10);
        double Drop(double[] ground, double[] obstacles) =>
            WorldCarry.DropHeight(site[0], site[1], site[3], site[4], .4, .03, ground, obstacles);
        check("apoio usa a altura do terreno sem ocupar um sólido",
            Drop([0, .02, .03, .04, .1], [2, 3, 1, 5, 2, 3]) == .1 &&
            double.IsNaN(Drop([0, 0, 0, 0, 0], [2, 3, 1, 5, 0, 1])) &&
            double.IsNaN(Drop([0, 0, -.5, 0, 0], [])));

        var buttons = new PlayerGamepadButtons();
        var pressed = buttons.Update(1 << 5, (_, _) => false);
        var held = buttons.Update(1 << 5, (_, _) => false);
        check("RB carrega ou solta uma vez por acionamento",
            pressed.HasFlag(PlayerGamepadButtons.Events.Carry) && !held.HasFlag(PlayerGamepadButtons.Events.Carry));
    }

    private static void CheckDrag(Action<string, bool> check)
    {
        const double mass = 63, capacity = 47.6;
        var friction = WorldDrag.Friction(1);
        var flat = WorldDrag.Speed(mass, capacity, friction, 0);
        var hill = WorldDrag.Speed(mass, capacity, friction, .16);
        check("arrasto perde velocidade na subida e em terreno de maior atrito",
            flat > hill && hill > 0 && WorldDrag.Speed(mass, capacity, WorldDrag.Friction(2), 0) < flat &&
            WorldDrag.Speed(180, capacity, friction, 0) == 0 && WorldDrag.Speed(mass, capacity, friction, .6) == 0);
        check("arrasto usa a pegada ao alcance e aceita empurrar e puxar",
            WorldDrag.InReach(0, .9, 0, .4, .35) && !WorldDrag.InReach(0, 1.3, 0, .4, .35) &&
            WorldDrag.GripInput(0, -1, 0, 1, 0, -1) == 1 && WorldDrag.GripInput(0, -1, 0, 1, 0, 1) == -1);
        WorldDrag.Impact Pivot(double[] blocks, double gripX = 0) =>
            WorldDrag.Pivot(new(0, 0), 0, new(0, -.65), new(gripX, -.2), new(0, .01), 0, .5, 1, .2, blocks);
        var right = Pivot([.8, 1.2, .2, .6, 0, 1]);
        var left = Pivot([-1.2, -.8, .2, .6, 0, 1]);
        check("impact on mirrored tips has mirrored support and torque",
            right.Hit && Math.Abs(right.Contact.X - .8) < .00001 && right.Turn > 0 &&
            Math.Abs(right.Turn + left.Turn) < 1e-8 && Math.Abs(right.Center.X + left.Center.X) < 1e-8);
        check("a face supporting the push line produces no yaw",
            Pivot([-2, 2, .2, .6, 0, 1]).Turn == 0 && Pivot([-.1,.1,.2,.6,0,1], .5).Turn < 0);
        double[] two = [-1.1,-.8,.2,.5,0,1, .8,1.1,.2,.5,0,1];
        check("simultaneous supports balance independently of obstacle order",
            Pivot(two).Turn == 0 && Pivot([..two[6..], ..two[..6]]).Turn == 0);
        double[] obstacle = [.55, 1, -1, 1, 0, 1];
        check("a carga acompanha a superfície e não atravessa sólidos",
            Math.Abs(WorldDrag.Support(0, 0, 0, .5, .4, (x, _) => x * .1) - .05) < 1e-10 &&
            !WorldDrag.Clear(0, 0, .10, 0, 0, .7, 0, .5, .4, obstacle) &&
            WorldDrag.Clear(.12, 0, .07, 0, 0, .7, 0, .5, .4, obstacle));
    }

    private static void CheckLoad(Action<string, bool> check)
    {
        var stone = WorldAssetPhysics.Mass("rock.boulder", .25, .18, .24);
        var fern = WorldAssetPhysics.Mass("flora.fern", .25, .18, .24);
        var log = WorldAssetPhysics.Mass("prop.log", .70, .58, 2.2);
        var largeStone = WorldAssetPhysics.Mass("rock.boulder", .50, .36, .48);
        check("massa usa volume e material e o peso usa a gravidade",
            fern > 0 && stone > fern * 20 && log > stone && Math.Abs(largeStone - stone * 8) < 1e-10 &&
            Math.Abs(WorldAssetPhysics.Weight(stone) / stone - 9.8) < .02 &&
            WorldAssetPhysics.Mass("rock.boulder", double.NaN, 1, 1) == 0);

        var capacity = WorldCarry.Capacity(70, 1, 1);
        check("capacidade considera massa do corpo, braços e vigor",
            capacity > log && capacity < largeStone && WorldCarry.Capacity(70, 1, .3) < capacity &&
            WorldCarry.Capacity(55, .85, 1) < capacity && WorldCarry.Capacity(80, 1.15, 1) > capacity);
        var light = new WorldCarry();
        var heavy = new WorldCarry();
        check("peso limita o que pode ser levantado sem equipar o objeto",
            !heavy.TryBegin(1, largeStone, capacity) && !heavy.Active &&
            light.TryBegin(1, stone, capacity) && heavy.TryBegin(1, log, capacity) &&
            heavy.Effort > light.Effort);
        Span<double> lightPose = stackalloc double[WorldCarry.PoseLength], heavyPose = stackalloc double[WorldCarry.PoseLength];
        light.Advance(.40, lightPose);
        heavy.Advance(.40, heavyPose);
        check("carga pesada demora mais para sair do chão", lightPose[0] == 1 && heavyPose[0] == 0);
        check("carga pesada reduz caminhada, corrida e impulso de salto",
            WorldCarry.LoadedSpeed(1.75, 1.75, heavy.Effort) < WorldCarry.LoadedSpeed(1.75, 1.75, light.Effort) &&
            WorldCarry.LoadedSpeed(1.75, 4.15, heavy.Effort) < WorldCarry.LoadedSpeed(1.75, 4.15, light.Effort) &&
            WorldCarry.LoadedSpeed(1.75, 4.15, 0) == 4.15 && WorldCarry.JumpScale(heavy.Effort) < WorldCarry.JumpScale(light.Effort));
        heavy.End();
        check("soltar descarrega os controles e a pose", heavy.Effort == 0 && !heavy.Active);

        Span<double> plan = stackalloc double[TerrainScatterPlan.PlanSize];
        TerrainScatterPlan.LooseStones(plan, "rock-loose", 2);
        check("pedras soltas têm escala própria para serem carregadas",
            plan[TerrainScatterPlan.Total] == 20 && Math.Abs(plan[TerrainScatterPlan.MinScale] * 2 - .20) < 1e-10 &&
            Math.Abs(plan[TerrainScatterPlan.MaxScale] * 2 - .35) < 1e-10);
    }
}
