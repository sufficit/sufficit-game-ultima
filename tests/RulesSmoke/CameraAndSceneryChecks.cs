using Ultima.Npc;
using Ultima.Rules;
using Ultima.Terrain;
using System.Runtime.InteropServices;


internal static class CameraAndSceneryChecks
{
    public static void Run(Action<string, bool> Check)
    {
        var treeSet = new Ultima.Terrain.Graphics.GraphicsScatterSet("pine:", "pine",
            [System.Numerics.Vector3.Zero, System.Numerics.Vector3.UnitX], [], []);
        var frameInstances = treeSet.Current;
        treeSet.Refresh((_, _, id, _) => id == "pine:0");
        Check("A prepared frame retains both instance slots when the first tree is hidden",
            ReferenceEquals(frameInstances, treeSet.Current) && frameInstances.Count == 2 && treeSet.Hidden == 1 &&
            !frameInstances.IsVisible(0) && frameInstances.IsVisible(1) && treeSet.ResourceId(1) == "pine:1" &&
            frameInstances.Matrix(1).Translation == System.Numerics.Vector3.UnitX);
        treeSet.Refresh((_, _, _, _) => false);
        Check("Removing the carve restores the first tree in its original slot",
            ReferenceEquals(frameInstances, treeSet.Current) && frameInstances.IsVisible(0) && treeSet.Hidden == 0);

        var turned = System.Numerics.Quaternion.CreateFromAxisAngle(System.Numerics.Vector3.UnitY, -1.25f);
        var spot = new System.Numerics.Vector3(4, 0.5f, -7);
        Check("A relocated copy keeps its slot and id and stands at the shared place",
            treeSet.Relocate("pine:1", spot, turned) && ReferenceEquals(frameInstances, treeSet.Current) &&
            frameInstances.Count == 2 && frameInstances.Translation(1) == spot && frameInstances.Rotation(1) == turned &&
            frameInstances.Translation(0) == System.Numerics.Vector3.Zero && treeSet.Moved == 1);
        treeSet.Place(1, spot + System.Numerics.Vector3.UnitY, turned, false);
        Check("A copy put back where it grew is no longer a moved one, and foreign ids have no copy",
            !treeSet.IsMoved(1) && treeSet.IndexOf("pine:1") == 1 && treeSet.IndexOf("pine:2") == -1 && treeSet.IndexOf("rock:1") == -1);
        treeSet.Place(1, spot, turned, true);
        var version = frameInstances.Version;
        Check("The same relocation again does not touch the instance buffer",
            treeSet.Relocate("pine:1", spot, turned) && frameInstances.Version == version && treeSet.Moved == 1);
        Check("Ids of other sets, unknown copies and malformed indices are refused",
            !treeSet.Relocate("catalog:rock:1", spot, turned) && !treeSet.Relocate("pine:2", spot, turned) &&
            !treeSet.Relocate("pine:-1", spot, turned) && !treeSet.Relocate("pine:", spot, turned) && treeSet.Moved == 1);
        treeSet.Refresh((x, z, _, moved) => !moved || x != 4 || z != 7);
        Check("The visibility rule receives the new place in engine coordinates and that a player moved the copy",
            !frameInstances.IsVisible(0) && frameInstances.IsVisible(1) && treeSet.Hidden == 1);

        var cameraObstacles = new PlayerCameraObstacles();
        cameraObstacles.Set([
            1, -1, 2, 1, 5, -1, 6, 1, -3, -1, -2, 1, 1, 4, 2, 5, 1, -5, 2, -4
        ], 0.28);
        Check("índice da câmera preserva a folga nas bordas da região",
            cameraObstacles.Query(0, 1.2, 3, 1.5).SequenceEqual(new[] { 0 }));
        Check("índice da câmera descarta as malhas das regiões vizinhas",
            cameraObstacles.Query(-4, -0.5, 0, 0.5).SequenceEqual(new[] { 2 }));
        cameraObstacles.Set([], 0.28);
        Check("remoção de malhas limpa o índice da câmera", cameraObstacles.Query(-4, -4, 4, 4).Length == 0);

        var camera = new PlayerCamera();
        Span<double> orbit = stackalloc double[9];
        camera.Advance(orbit, -Math.PI / 2, 1.12, 7.5, 40, 0.04, false, 0, 0, 0, 0, 0, 0);
        Check("órbita conserva o raio e o sentido inicial",
            Math.Abs(double.Hypot(double.Hypot(orbit[3], orbit[4]), orbit[5]) - 7.5) < 1e-12 && orbit[5] < 0 && orbit[7] == 1);
        camera.Advance(orbit, 0, 1.12, 1.25, 40, 0.04, true, 1, 1, 20, -200, -12000, 0);
        Check("câmera congelada mantém arrasto, limita zoom e amortece retorno",
            orbit[0] == -0.20 && orbit[1] == 0.18 && orbit[2] == 2.4 && orbit[6] > 1.25 && orbit[6] < 7.5 && orbit[7] == 0);
        camera.Reset();
        camera.Advance(orbit, 0, 1.12, 7.5, 40, 0.04, false, 0, 0, 0, 0, 0, 0);
        Check("reiniciar restaura o zoom da câmera", orbit[2] == 7.5 && orbit[6] == 7.5);

        camera.Advance(orbit, 0, 1.12, 7.5, 40, 0.04, false, 0, 0, 0, 0, 0, 0.1);
        Check("a câmera amortece um degrau sem deslocar a órbita", orbit[8] is > 0 and < 0.1 && orbit[6] == 7.5);
        for (var i = 0; i < 40; i++)
            camera.Advance(orbit, 0, 1.12, 7.5, 40, 0.04, false, 0, 0, 0, 0, 0, 0.1);
        Check("a câmera alcança a nova altura e volta a repousar", orbit[8] == 0.1 && orbit[7] == 1);
        camera.Advance(orbit, 0, 1.12, 7.5, 40, 0.04, false, 0, 0, 0, 0, 0, -2);
        Check("a câmera limita a distância vertical em uma descida", Math.Abs(orbit[8] + 1.76) < 1e-12);
        camera.ResetFollow();
        camera.Advance(orbit, 0, 1.12, 7.5, 40, 0.04, false, 0, 0, 0, 0, 0, 5);
        Check("teletransporte reposiciona a câmera sem arrasto vertical", orbit[8] == 5);

        var closeCamera = new PlayerCamera();
        Span<double> closeOrbit = stackalloc double[12];
        Check("Camera cycle enters first person, then close third person",
            closeCamera.Cycle(0) == PlayerCameraView.FirstPerson &&
            closeCamera.Cycle(Math.PI / 2) == PlayerCameraView.Close);
        closeCamera.Advance(closeOrbit, 0, 1.12, 7.5, 40, .04, false, 0, 0, 0, 0, 0, 0);
        Check("Close camera starts behind the avatar at its own distance",
            closeOrbit[3] < -2 && Math.Abs(closeOrbit[5]) < 1e-9 && closeOrbit[6] == 7.5);
        closeCamera.Advance(closeOrbit, 0, 1.12, 7.5, 40, .04, false, 0, 0, 100, 25, 0, 0);
        Check("Close mouse look changes aim without altering elevated orbit angles or zoom",
            Math.Abs(closeOrbit[10] - (Math.PI / 2 + .4)) < 1e-9 &&
            closeOrbit[4] > .6 && closeOrbit[0] == 0 && closeOrbit[1] == 1.12 && closeOrbit[2] == 7.5);
        closeCamera.Advance(closeOrbit, 0, 1.12, 7.5, 40, .04, false, 0, 0, 0, 0, -1200, 0);
        Check("Close zoom eases toward the nearer limit and keeps rendering until settled",
            CameraDistance(closeOrbit) is > 1.85 and < 2.15 && closeOrbit[7] == 0 && closeOrbit[2] == 7.5);
        for (var i = 0; i < 40; i++)
            closeCamera.Advance(closeOrbit, 0, 1.12, 7.5, 40, .04, false, 0, 0, 0, 0, 0, 0);
        Check("Close camera settles at the nearer limit",
            Math.Abs(CameraDistance(closeOrbit) - 1.85) < 1e-9 && closeOrbit[7] == 1);
        Check("Camera cycle restores the elevated orbit",
            closeCamera.Cycle(0) == PlayerCameraView.Rear && double.IsNaN(closeCamera.AimYaw));

        closeCamera.Cycle(0);
        closeCamera.Cycle(0);
        closeCamera.Advance(closeOrbit, 0, 1.12, 7.5, 40, .04, false, 0, 0, 0, 0, 0, 0);
        Check("Close zoom persists when switching views", Math.Abs(CameraDistance(closeOrbit) - 1.85) < 1e-9);

        closeCamera.Advance(closeOrbit, 0, 1.12, 7.5, 40, .04, false, 0, 0, 0, 0, 120, 0);
        for (var i = 0; i < 40; i++)
            closeCamera.Advance(closeOrbit, 0, 1.12, 7.5, 40, .04, false, 0, 0, 0, 0, 0, 0);
        Check("A standard wheel step changes close distance by 0.08 m",
            Math.Abs(CameraDistance(closeOrbit) - 1.93) < 1e-9);
        closeCamera.Advance(closeOrbit, 0, 1.12, 7.5, 40, .04, false, 0, 0, 0, 0, 4800, 0);
        for (var i = 0; i < 40; i++)
            closeCamera.Advance(closeOrbit, 0, 1.12, 7.5, 40, .04, false, 0, 0, 0, 0, 0, 0);
        Check("Close zoom settles at the expanded far limit while preserving elevated zoom",
            Math.Abs(CameraDistance(closeOrbit) - 3.80) < 1e-9 && closeOrbit[2] == 7.5 && closeOrbit[7] == 1);

        static double CameraDistance(ReadOnlySpan<double> pose) =>
            double.Hypot(double.Hypot(pose[3], pose[4]), pose[5]);

        var aimMovement = new PlayerMovement(1.75, .41, .03);
        var flatSurface = new TerrainSurface(flatHeight: 0);
        var queryVolumes = new TerrainVolumes(flatSurface);
        queryVolumes.Set([2, 2, 0, -4, 0, 2, -4, 2]);
        var occupiedChunk = queryVolumes.InChunk(0, 0);
        queryVolumes.Set([2, 2, 400, -4, 400, 402, -4, 402]);
        Check("Grass root queries see tunnel replacements in the same chunk",
            occupiedChunk.Length == 1 && queryVolumes.InChunk(0, 0).Length == 0);
        var backpedal = aimMovement.Advance(0, .03, 0, 0, 0, 1, 0, -1, 0, 0, false, .04,
            flatSurface, new TerrainVolumes(flatSurface), false, aimYaw: 0);
        Check("Close aim can backpedal without pivoting the character",
            backpedal.Z < -.01 && backpedal.Yaw == 0 && aimMovement.PivotProgress < 0);

        var pausedAction = PlayerPose.AdvanceAction(0.125, 0.5, 0.15, frozen: true);
        Check("diálogo congela o avanço das ações", pausedAction == (0.125, 0.25, 0.25));
        var resumedAction = PlayerPose.AdvanceAction(pausedAction.Elapsed, 0.5, 0.15, frozen: false);
        Check("retomar ação cruza a marca de impacto uma vez",
            Ultima.AnimationTimeline.Crossed(resumedAction.Previous, resumedAction.Progress, false, [0.5]).SequenceEqual(new[] { 0 }));

        DirtTrackWeatherChecks.Run(Check);

        var cutSurface = new TerrainSurface(flatHeight: 0);
        var geology = new TerrainPalette(cutSurface);
        Check("Unedited garden has no excavation features", geology.ExcavationFeatures(0, 0).Length == 0);
        cutSurface.SetEdits([1, 0, 0, 12, -.65]);
        var shallow = geology.ExcavationFeatures(0, 0).Chunk(6).ToArray();
        Check("Shallow garden cut exposes stones only", shallow.Length > 0 && shallow.All(row => row[0] == 1));
        cutSurface.SetEdits([1, 0, 0, 12, -4]);
        var deep = geology.ExcavationFeatures(0, 0);
        var features = deep.Chunk(6).ToArray();
        Check("Deep garden cut exposes iron, copper and level groundwater", features.Any(row => row[0] == 2)
            && features.Any(row => row[0] == 3) && features.Any(row => row[0] == 0 && row[2] == TerrainPalette.GardenWaterLevel));
        Check("Reloading geological features preserves placement", deep.SequenceEqual(geology.ExcavationFeatures(0, 0)));
        Check("Geological features read from the sampled chunk are the same", deep.SequenceEqual(
            geology.ExcavationFeatures(0, 0, new TerrainMesh.Heights(cutSurface, 0, 0).Complete())));
        cutSurface.SetEdits([]);
        Check("Undoing the excavation removes deposits and water", geology.ExcavationFeatures(0, 0).Length == 0);

        var paletteSurface = new TerrainSurface();
        var palette = new TerrainPalette(paletteSurface);
        var raster = palette.Rasterize(0, 0, 128, 4, detailed: false);
        uint hash = 2166136261;
        foreach (var value in raster) hash = unchecked((hash ^ value) * 16777619);
        Check("paleta procedural coincide com os pixels do build JavaScript", hash == 1797590622);

        var leftPalette = palette.Rasterize(0, 0, 128, 4, detailed: true);
        var rightPalette = palette.Rasterize(1, 0, 128, 4, detailed: true);
        var sliced = new TerrainPalette.Raster(palette, 1, 0, 128, 4, detailed: true);
        var slices = 1;
        while (!sliced.Advance(17)) slices++;
        Check("a paleta pintada em partes é igual à pintada de uma vez", slices == 8 && sliced.Data.SequenceEqual(rightPalette));
        var hurried = new TerrainPalette.Raster(palette, 1, 0, 128, 4, detailed: true);
        slices = 1;
        while (!hurried.Advance(8, 0)) slices++;
        Check("A raster out of time still paints one row per frame", slices == 136 && hurried.Data.SequenceEqual(rightPalette));
        var unhurried = new TerrainPalette.Raster(palette, 1, 0, 128, 4, detailed: true);
        slices = 1;
        while (!unhurried.Advance(8, double.PositiveInfinity)) slices++;
        Check("A raster with time to spare paints every row asked for", slices == 17 && unhurried.Data.SequenceEqual(rightPalette));
        const int paletteSide = 136;
        const int row = paletteSide * 4;
        var edgeMatches = true;
        for (var plane = 0; plane < 3; plane++)
        for (var j = 0; j < paletteSide; j++)
        {
            var offset = (plane * paletteSide + j) * row;
            edgeMatches &= leftPalette.AsSpan(offset + 128 * 4, 8 * 4).SequenceEqual(rightPalette.AsSpan(offset, 8 * 4));
        }
        Check("os três planos compartilham os texels da divisa", edgeMatches);

        Check("Dirt path contacts use the same coverage as the garden palette",
            palette.DirtCoverage(TerrainSurface.PathOffset(0), 0, 0) > .9 && palette.DirtCoverage(5, 0, 0) < .1);

        palette.SetPaints([75, 75, 5, 3]);
        Check("pintura distante não altera a paleta do chunk", palette.Rasterize(0, 0, 128, 4, false).SequenceEqual(raster));
        palette.SetPaints([5, 0, 4, 3, 5, 0, 4, 5]);
        Check("a última pintura decide o material da coleta", palette.MaterialLabel(5, 0, 0) == "Água");
        Check("Water paint suppresses dirt contacts", palette.DirtCoverage(5, 0, 0) == 0);
        palette.SetPaints([5, 0, 4, 3]);
        Check("ao retirar água, a coleta usa a pintura anterior", palette.MaterialLabel(5, 0, 0) == "Rocha");
        palette.SetPaints([]);
        paletteSurface.AddDig(5, 0);
        Check("a escavação expõe terra sob a grama", palette.MaterialLabel(5, paletteSurface.Height(5, 0), 0) == "Terra");

        static uint Fingerprint(ReadOnlySpan<byte> bytes)
        {
            uint value = 2166136261;
            foreach (var b in bytes) value = unchecked((value ^ b) * 16777619);
            return value;
        }

        const int textureSize = 128;
        const int colorBytes = textureSize * textureSize * 4;
        var bark = TerrainSceneryTextures.Bark(textureSize);
        Check("casca procedural preserva pixels do JavaScript", Fingerprint(bark.AsSpan(0, colorBytes)) == 2978609026);
        Check("folhagem procedural preserva pixels do JavaScript",
            Fingerprint(TerrainSceneryTextures.Foliage(textureSize)) == 1901876341);
        Check("normais de água preservam pixels do JavaScript",
            Fingerprint(TerrainSceneryTextures.Water(textureSize)) == 881805511);
        Check("relevo de casca preserva pixels do JavaScript",
            Fingerprint(TerrainSceneryTextures.Bump(MemoryMarshal.Cast<byte, float>(bark.AsSpan(colorBytes)),
                textureSize, 3.2)) == 2991320888);

        ModelTextureChecks.Run(Check);

        var vertices = new float[] { 1, -1, 0, 1, 2, 0 };
        var prepared = MemoryMarshal.Cast<byte, float>(TerrainMeshEffects.Prepare(
            MemoryMarshal.AsBytes(vertices.AsSpan()), [1, 0.08, 123, 2, 0.38, 456]));
        Check("efeitos de malha preservam altura na estria e empacotam RGBA",
            prepared.Length == 14 && prepared[1] == -1 && prepared[4] == 2 &&
            prepared[9] == 1 && prepared[13] == 1 && prepared[6] < prepared[10]);

        var scatter = new double[TerrainScatter.Header + TerrainScatter.Batch * TerrainScatter.Channels];
        TerrainScatter.Fill(scatter, new TerrainSurface(), 123, 30, 1200, false, false, 0, -14, 5, 14, 0.55, 0.7, 1.5, 0);
        var firstScatter = (double[])scatter.Clone();
        TerrainScatter.Fill(scatter, new TerrainSurface(), 123, 30, 1200, false, false, 0, -14, 5, 14, 0.55, 0.7, 1.5, 0);
        Check("espalhamento em lote é determinístico", scatter.SequenceEqual(firstScatter) && scatter[2] == TerrainScatter.Batch);
        TerrainScatter.Fill(scatter, new TerrainSurface(), (uint)firstScatter[0], 6, (int)firstScatter[1],
            false, false, 0, -14, 5, 14, 0.55, 0.7, 1.5, 0);
        Check("espalhamento retoma o estado e fecha a quantidade final", scatter[2] == 6 && scatter[1] < firstScatter[1]);

        var crowd = new TerrainCrowd(new TerrainSurface(), 4, [1.5, 1.8]);
        var inView = crowd.Cull(0, 0, 0, new double[24], 720, 0.85, 60);
        Check("multidão próxima preenche o LOD detalhado", inView[0] == 4 && (inView[4] & 1) == 0);
        var behindPlane = crowd.Cull(0, 0, 0, [0, 0, 0, -2], 720, 0.85, 60);
        Check("multidão fora do frustum sai do lote", behindPlane[0] == 0 && behindPlane[2] == 4);
        var far = crowd.Cull(100, 0, 0, new double[24], 720, 0.85, 60);
        Check("multidão distante preserva o contador de descarte", far[0] == 0 && far[1] == 4);

        var patrol = PlayerCompanionMotion.Patrol(5, 1.4, Math.PI / 2, 5, 0, 0, 0.05);
        Check("Andarilho conserva raio e velocidade angular da patrulha",
            Math.Abs(double.Hypot(patrol.X - 5, patrol.Z) - 1.4) < 1e-12 && patrol.Phase == 0.0325 && patrol.Distance > 0);
        var turnAcrossPi = PlayerCompanionMotion.Follow(1, 2, 3, 2, 4, -3, 0.05);
        Check("remoto interpola deslocamento e atravessa pi pelo arco curto",
            turnAcrossPi.X > 1 && turnAcrossPi.X < 2 && turnAcrossPi.Yaw > 3
            && Math.Abs(turnAcrossPi.Distance - double.Hypot(turnAcrossPi.X - 1, turnAcrossPi.Z - 2)) < 1e-12);
        Check("remoto no destino mantém a pose e percorre zero",
            PlayerCompanionMotion.Follow(1, 2, 3, 1, 2, 3, 0.05) == new PlayerCompanionMotion.Frame(1, 2, 3, 0, 0));

        var remoteSurface = new TerrainSurface();
        var sample = new PlayerRemoteAvatars.GroundSample();
        var baseHeight = sample.Sample(remoteSurface, 0, 0);
        Check("amostra de remoto distingue coordenadas exatas",
            sample.Sample(remoteSurface, 0.25, 0.5) == remoteSurface.Height(0.25, 0.5));
        sample.Sample(remoteSurface, 0, 0);
        remoteSurface.AddDig(0, 0);
        Check("amostra de remoto invalida após escavação",
            sample.Sample(remoteSurface, 0, 0) < baseHeight && sample.Sample(remoteSurface, 0, 0) == remoteSurface.Height(0, 0));

        var avatars = new PlayerRemoteAvatars(remoteSurface, 0.03, 0.82, 0.39, 0.06, 0.16, 0.05);
        avatars.Add(7, 8, 0, baseHeight, 0, 0);
        Check("primeira pose remota ajusta posição imediatamente", avatars.Target(7, 0, 0, 0));
        var initialRemoteY = avatars.Tick(0.02, 0, 0)[2];
        var nearRemoteFlags = PlayerRemoteAvatars.PoseReady | PlayerRemoteAvatars.NearPlayer;
        Check("LOD remoto mantém a pose perto e dentro da faixa de histerese",
            avatars.Tick(0.02, 29, 0)[5] == nearRemoteFlags);
        Check("LOD remoto longe conserva a pose entre atualizações",
            avatars.Tick(0.02, 33, 0)[5] == 0 && avatars.Tick(0.02, 29, 0)[5] == 0);
        Check("novo destino próximo interpola sem teleporte", !avatars.Target(7, 2, 0, 1));
        var remoteMoving = avatars.Tick(0.02, 29, 0);
        Check("remoto distante interpola raiz sem recalcular a pose",
            remoteMoving[1] > 0 && remoteMoving[1] < 2 && remoteMoving[4] > 0 && remoteMoving[5] == 0);
        Check("LOD remoto atualiza pose depois de acumular 100 ms",
            avatars.Tick(0.04, 31, 0)[5] == PlayerRemoteAvatars.PoseReady);
        remoteSurface.SetEdits([0, 0, 0, 4, 1.5]);
        var remoteAfterEdit = avatars.Tick(0.02, 35, 0);
        Check("edição força o apoio remoto longe antes do próximo intervalo",
            remoteAfterEdit[5] == PlayerRemoteAvatars.PoseReady && remoteAfterEdit[2] > initialRemoteY);
        Check("remoto voltando ao raio de entrada retoma a pose por quadro",
            avatars.Tick(0.02, 25, 0)[5] == nearRemoteFlags && avatars.Tick(0.02, 26, 0)[5] == nearRemoteFlags);
        Check("teleporte distante força uma pose nova",
            avatars.Target(7, 50, 0, 2) && avatars.Tick(0.02, 0, 0)[1] == 50 && avatars.Tick(0.02, 0, 0)[5] == 0);
        avatars.Add(20, 6, 2, baseHeight, 3, 0);
        var remoteBatch = avatars.Tick(0.02, 0, 0);
        Check("lote tem uma linha por avatar e mantém o mesmo buffer entre quadros",
            remoteBatch.Length == 2 * PlayerRemoteAvatars.Stride && remoteBatch[0] == 7
            && remoteBatch[PlayerRemoteAvatars.Stride] == 20 && ReferenceEquals(remoteBatch, avatars.Tick(0.02, 0, 0)));
        avatars.Remove(7);
        var remainingRemote = avatars.Tick(0.02, 0, 0);
        Check("desconexão remove somente a linha do avatar",
            remainingRemote.Length == PlayerRemoteAvatars.Stride && remainingRemote[0] == 20);

        var indoorSurface = new TerrainSurface(flatHeight: 0);
        var space = new PlayerCharacterSpace();
        space.Set(PlayerCharacterSpace.Player, 0, 0, 0);
        var indoor = new PlayerRemoteAvatars(indoorSurface, .03, .82, .39, .06, .16, .05, space)
            { RecoverBlockedTargets = true };
        indoor.Add(1, 8, 0, .03, .36, 0);
        indoor.Target(1, 0, .36, 0);
        indoor.Target(1, 0, -1.5, Math.PI);
        Check("Indoor avatar respects contact during ordinary interpolation", indoor.Tick(.1, 0, 0)[3] > 0);
        for (var frame = 0; frame < 10; frame++) indoor.Tick(.05, 0, 0);
        Check("Indoor avatar rejoins the peer after sustained obstruction with a free destination",
            indoor.Tick(.02, 0, 0)[3] < -1.45);
    }
}
