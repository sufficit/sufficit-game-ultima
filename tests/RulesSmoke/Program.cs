using Ultima.Npc;
using Ultima.Rules;
using Ultima.Terrain;
using System.Runtime.InteropServices;

int failures = 0;
void Check(string name, bool ok)
{
    Console.WriteLine($"{(ok ? "OK  " : "FAIL")} {name}");
    if (!ok) failures++;
}

RepositoryFileSizeChecks.Run(Check);
RepositoryLanguageChecks.Run(Check);
CSharpFileLayoutChecks.Run(Check); RendererChoiceChecks.Run(Check);

RulesAndNpcChecks.Run(Check); IrisChecks.Run(Check);
WorldCarryChecks.Run(Check); SceneCastChecks.Run(Check); WorldContentChecks.Run(Check); EnvironmentMechanicsChecks.Run(Check);
var surface = new TerrainSurface();
Check("terreno mantém a altura da clareira inicial", surface.Height(0, 0) == 0.05);
var baseGeometry = TerrainMesh.Build(surface, 0, 0);
Check("terreno base mantém a grade de 64 células",
    MemoryMarshal.Cast<byte, int>(baseGeometry.AsSpan())[0] == 4225);
var slowHeights = new TerrainMesh.Heights(surface, 3, -2);
var heightFrames = 0;
for (; !slowHeights.Ready; heightFrames++) slowHeights.Advance(8);
Check("heights sampled over nine frames build the same chunk, byte for byte", heightFrames == 9 &&
    TerrainMesh.Build(surface, slowHeights).AsSpan().SequenceEqual(TerrainMesh.Build(surface, 3, -2)));
var staleHeights = new TerrainMesh.Heights(surface, 0, 0);
staleHeights.Advance(40);
surface.AddDig(0, 0);
surface.AddDig(0, 0);
Check("a dig between frames restarts the sampled heights",
    TerrainMesh.Build(surface, staleHeights).AsSpan().SequenceEqual(TerrainMesh.Build(surface, 0, 0)));
Check("escavação acumula duas camadas", Math.Abs(surface.Height(0, 0) + 0.91) < 1e-10);
var refinedGeometry = TerrainMesh.Build(surface, 0, 0);
Check("a malha refina apenas perto da escavação", MemoryMarshal.Cast<byte, int>(refinedGeometry.AsSpan())[0] > 4225);
surface.SetEdits([0, 0, 0, 2, 1]);
Check("escultura preserva as marcas da mochila", Math.Abs(surface.Height(0, 0) - 0.09) < 1e-10);

var heightfield = new TerrainSurface();
var volumes = new TerrainVolumes(heightfield);
volumes.Set([2, 3, 13, -2, 2, 16, -2, 0, 20, -2.1, 3]);
var groundY = heightfield.Height(16, 0);
var lowerFloor = volumes.Floor(16, 0, -3.27, 0.4);
Check("corredor mantém piso subterrâneo e superfície na mesma coordenada", lowerFloor < -3 &&
    Math.Abs(volumes.Floor(16, 0, groundY, 0.4) - groundY) < 0.003);
Check("campo do corredor liberta a passagem e preserva o teto",
    !volumes.Blocks(16, -2, 0, 0.1) && volumes.Blocks(16, 0.1, 0, 0)
    && volumes.Blocks(16, -2, 5, 0));
var cameraSamples = volumes.TraceCamera(10, -2, 0, 1, 0, 0, 10.13, 0.28);
var expectedCameraSamples = new byte[cameraSamples.Length];
for (var i = 0; i < expectedCameraSamples.Length; i++)
{
    var x = 10 + Math.Min((i + 1) * 0.25, 10.13);
    if (!volumes.Near(x, 0)) continue;
    expectedCameraSamples[i] = (byte)(volumes.Blocks(x, -2, 0, 0.28) ? 2 : 1);
    if (expectedCameraSamples[i] == 2) break;
}
Check("câmera preserva a ordem das amostras de túnel e superfície",
    cameraSamples.SequenceEqual(expectedCameraSamples) && cameraSamples.Contains((byte)2));
Check("raio longe de túneis dispensa amostras volumétricas",
    volumes.TraceCamera(10, 0, 40, 1, 0, 0, 10, 0.28).Length == 0);
Check("teto só é criado quando todo o perímetro tem cobertura",
    heightfield.CanCoverCarve(0, 0, 2, -0.5) && !heightfield.CanCoverCarve(0, 0, 2, 0));

var leftTunnel = TerrainVolumeMesh.Build(heightfield, volumes, volumes.InChunk(0, 0), 0, 0);
var rightTunnel = TerrainVolumeMesh.Build(heightfield, volumes, volumes.InChunk(1, 0), 1, 0);
Check("corredor cruza chunks usando o mesmo contorno voxelizado",
    TunnelEdge(leftTunnel).SetEquals(TunnelEdge(rightTunnel)) && TunnelEdge(leftTunnel).Count > 10);
Check("mesher mantém faces subterrâneas", MemoryMarshal.Cast<byte, int>(leftTunnel.AsSpan())[1] > 18000);

static HashSet<(float Y, float Z)> TunnelEdge(byte[] mesh)
{
    var count = MemoryMarshal.Cast<byte, int>(mesh.AsSpan())[0];
    var positions = MemoryMarshal.Cast<byte, float>(mesh.AsSpan())[3..];
    var edge = new HashSet<(float Y, float Z)>();
    for (var vertex = 0; vertex < count; vertex++)
    {
        var p = vertex * 3;
        if (positions[p] == 16 && positions[p + 1] < -1) edge.Add((positions[p + 1], positions[p + 2]));
    }
    return edge;
}

var marks = new double[] { 0.50, 0.62 };
Check("timeline emite impacto e áudio no cruzamento",
    Ultima.AnimationTimeline.Crossed(0.49, 0.63, false, marks).SequenceEqual(new[] { 0, 1 }));
Check("timeline mantém pausa e não repete uma marca de fronteira",
    Ultima.AnimationTimeline.Crossed(0.50, 0.50, false, marks).Length == 0 &&
    Ultima.AnimationTimeline.Crossed(0.50, 0.62, false, marks).SequenceEqual(new[] { 1 }));
Check("timeline recomeça o ciclo em ordem",
    Ultima.AnimationTimeline.Crossed(0.51, 1.51, true, marks).SequenceEqual(new[] { 1, 0 }));
Check("troca de ação descarta as marcas do clipe anterior",
    Ultima.AnimationTimeline.Crossed(0, 0.2, false, marks).Length == 0 &&
    Ultima.AnimationTimeline.Crossed(0.7, 1.8, false, marks).Length == 0);
var animated = new NpcScheduler();
animated.Submit(new AnimationMarked(3010, "hit", "collect", default));
Check("agendador entrega impacto mesmo fora de diálogo",
    animated.Tick(new WorldSnapshot(0, -12, true, false, false, false, 1000)).Single().Commands.Single() is ResolveAnimationMark { Name: "hit", Payload: "collect" });

// Regressões da simulação compartilhada com o navegador.
Check("translação é integral quando rumo e corpo estão alinhados", PlayerMovement.TurnTravelScale(0) == 1);
Check("mudança de rumo modera avanço lateral e inversão",
    Math.Abs(PlayerMovement.TurnTravelScale(Math.PI / 4) - 0.5) < 1e-12
    && PlayerMovement.TurnTravelScale(Math.PI / 2) < 1e-12
    && PlayerMovement.TurnTravelScale(Math.PI) == 0);
var pivotSurface = new TerrainSurface();
var pivotVolumes = new TerrainVolumes(pivotSurface);
var pivotMovement = new PlayerMovement(1.75, .41, .03);
double PivotBeforeAlignment(bool obstructed)
{
    pivotMovement.Stop();
    pivotMovement.SetColliders(obstructed ? [0, -.6, .28, 0, 5, 0] : []);
    var z = 0d;
    var yaw = 0d;
    for (var step = 0; step < 60; step++)
    {
        var pose = pivotMovement.Advance(0, .03, z, yaw, 0, 1, 0, -1, 0, 0, false, .01,
            pivotSurface, pivotVolumes, false);
        if (Math.Abs(pose.Yaw) >= Math.PI * .96) break;
        (z, yaw) = (pose.Z, pose.Yaw);
    }
    return -z;
}
var pivotAdvance = PivotBeforeAlignment(false);
var pivotObstructed = PivotBeforeAlignment(true);
Check("a primeira passada começa durante o giro e respeita o colisor",
    pivotAdvance > .10 && pivotObstructed is > .05 and < .075);

var movement = new PlayerMovement(1.75, 0.41, 0.03);
movement.SetColliders([0, 2, 0.28, 0, 5, 0]);
var blocked = movement.Sweep(0, 0.03, 0, 0, 5, 0);
Check("varredura contínua para na frente do tronco", Math.Abs(blocked.Z - 1.469) < 0.0001);
var slide = movement.Sweep(-0.40, 0.03, 0, 0, 3, 0);
Check("colisão oblíqua conserva o deslizamento", slide.X < -0.55 && slide.Z > 1.7);
Check("proximidade usa a mesma geometria da colisão", movement.NearbyObstacle(0, 0.03, 1) == 0);
movement.SetColliders([0, 2, 0.28, 0, 0.30, 0]);
Check("objeto abaixo do joelho permite avanço", movement.Sweep(0, 0.03, 0, 0, 5, 0).Z == 5);
movement.SetColliders([]);
Check("colisor removido também some da proximidade", movement.NearbyObstacle(0, 0.03, 1) == -1);
var axes = PlayerMovement.Stick(0.8, -0.8);
Check("zona morta radial preserva diagonal", PlayerMovement.Stick(0.1, 0.1) == (0, 0)
    && Math.Abs(axes.X + axes.Y) < 1e-12
    && Math.Abs(double.Hypot(axes.X, axes.Y) - 1) < 1e-12);
var playerInput = new PlayerInput();
Span<double> inputFrame = stackalloc double[7];
playerInput.SetKey("KeyW", true);
playerInput.SetKey("ArrowUp", true);
playerInput.SetKey("ShiftRight", true);
playerInput.Read(inputFrame);
Check("WASD movement combines with arrow-key look and sprint",
    inputFrame[1] == 1 && inputFrame[5] == -1 && inputFrame[6] == 1);
playerInput.SetKey("KeyW", false);
playerInput.SetKey("ArrowRight", true);
playerInput.Read(inputFrame);
Check("Arrow keys turn and tilt the camera without moving",
    inputFrame[0] == 0 && inputFrame[1] == 0 && inputFrame[4] == 1 && inputFrame[5] == -1);
playerInput.SetKey("ArrowUp", false);
playerInput.SetKey("ArrowRight", false);
playerInput.SetKey("KeyW", true);
playerInput.SetKey("KeyS", true);
playerInput.SetTouch(false, 0.1, 0.1);
playerInput.SetGamepad(0.1, -0.1, 0.1, -0.1, 0, 0);
playerInput.Read(inputFrame);
Check("teclas opostas e ruído dos analógicos não deslocam o jogador",
    inputFrame[..6].SequenceEqual(new double[6]));
playerInput.SetTouch(true, 1, 0);
playerInput.SetGamepad(0, -1, 0, 0.5, 1, 0);
playerInput.Read(inputFrame);
Check("controle e toque combinam movimento e órbita",
    inputFrame[2] == 1 && inputFrame[3] == 1 && inputFrame[4] == 1 && inputFrame[5] > 0);
playerInput.Clear(keepPad: true);
playerInput.Read(inputFrame);
Check("pausa limpa as teclas e o toque sem descartar a leitura do controle",
    inputFrame[2] == 1 && inputFrame[4] == 0 && inputFrame[6] == 0);
playerInput.Clear();
playerInput.Read(inputFrame);
Check("perda de foco limpa todos os dispositivos", inputFrame.SequenceEqual(new double[7]));
Check("alcance de coleta considera os três eixos", PlayerPose.CanCollect(0, 2.1, 2.8)
    && !PlayerPose.CanCollect(0, 2.2, 2.8));

Span<double> legs = stackalloc double[7];
PlayerPose.SolveLegs(legs, 0, 0.03, 0.03, 0.03, 0.77, 0.364, 0.051,
    0.1, 0, 0.22, true, -0.1, 0, 0.04, true);
Check("desnível eleva quadril com limite e mantém as solas niveladas", legs[0] > 0.03 && legs[0] <= 0.12
    && Math.Abs(legs[1] + legs[2] + legs[3]) < 1e-12 && Math.Abs(legs[4] + legs[5] + legs[6]) < 1e-12);

Span<double> gait = stackalloc double[12];
Span<double> feet = stackalloc double[10];
var walked = 0.0;
var phase = 0.0;
var maxContactDrift = 0.0;
foreach (var step in new[] { 0.01, 0.02, 0.035, 0.045, 0.055, 0.06 })
{
    walked += step;
    PlayerPose.Animate(gait, phase, 1, 0, step, 0.01, 1, false, false, 0, 0, 0);
    phase = gait[0];
    PlayerPose.FootTargets(feet, 0, phase, gait[1], step / 0.01, 0.077, 0.06);
    PlayerPose.SolveLegs(legs, 0, 0.03, 0.01, 0.03, 0.77, 0.364, 0.051,
        feet[0], feet[1], 0, false, feet[4], feet[5], 0, false, feet[8], feet[9]);
    var ankleForward = -0.364 * (Math.Sin(legs[1]) + Math.Sin(legs[1] + legs[2]));
    maxContactDrift = Math.Max(maxContactDrift, Math.Abs(walked + ankleForward));
}
Check("sola de apoio resiste à aceleração e à troca de velocidade em linha reta", maxContactDrift < 1e-9);
PlayerPose.FootTargets(feet, 0, Math.PI * 0.75, 1, 3.5, 0.077, 0.06);
var toePitch = feet[8];
PlayerPose.FootTargets(feet, 0, Math.PI * 1.25, 1, 3.5, 0.077, 0.06);
Check("tornozelo alterna inclinação na saída e na preparação do contato", toePitch > 0.1 && feet[8] < -0.1);

foreach (var kind in new[] { "humano", "canino", "equino", "ave" })
{
    var structure = PlayerAnatomy.Create(kind, 1.75);
    var parents = new HashSet<string> { "root" };
    Check("estrutura ordenada de " + kind, structure.All(joint => parents.Contains(joint.Parent) && parents.Add(joint.Name)));
}
var human = PlayerAnatomy.Create("humano", 1.75).ToDictionary(joint => joint.Name);
Check("humano liga tornozelo ao joelho e falanges aos punhos",
    human["ankle-left"].Parent == "knee-left" && human["finger-5-right"].Parent == "wrist-right"
    && human["toe-4-right-tip"].Parent == "toe-4-right");

var contacts = new PlayerFootContacts();
Span<double> alignment = stackalloc double[4];
contacts.Begin(0, 0, 0, 0);
PlayerPose.FootTargets(feet, 0, 0, 1, 3.5, 0.091, 0.06);
contacts.Apply(feet, alignment, 0, 0.091, 0.06);
var plantedX = feet[2];
var plantedZ = feet[3];
const double cornerYaw = 0.65;
contacts.Begin(0.13, 0.025, cornerYaw, 0.14);
PlayerPose.FootTargets(feet, cornerYaw, 0.6, 1, 3.5, 0.091, 0.06);
contacts.Apply(feet, alignment, 0.6, 0.091, 0.06);
Check("sola guarda posição e rumo mundiais na curva",
    Math.Abs(0.13 + feet[2] - plantedX) < 1e-12 && Math.Abs(0.025 + feet[3] - plantedZ) < 1e-12
    && Math.Abs(alignment[2] + cornerYaw) < 1e-12 && Math.Abs(alignment[0]) > 0.01);
Check("o plano do joelho acompanha a sola sem inverter na fronteira angular",
    PlayerPose.KneeSwivel(0) == 0 && PlayerPose.KneeSwivel(alignment[2]) < -0.3
    && PlayerPose.KneeSwivel(-alignment[2]) > 0.3
    && Math.Abs(PlayerPose.KneeSwivel(Math.PI - 0.001) - PlayerPose.KneeSwivel(-Math.PI + 0.001)) < 0.002);
Span<double> legs3D = stackalloc double[9];
PlayerPose.SolveLegs(legs3D, 0, .03, .02, .03, .77, .364, .051,
    feet[0], feet[1], 0, false, feet[4], feet[5], 0, false, feet[8], feet[9], alignment[0], alignment[1]);
var lateralReach = .364 * (Math.Cos(legs3D[1]) + Math.Cos(legs3D[1] + legs3D[2])) * Math.Sin(legs3D[7]);
Check("inclinação do quadril alcança o alvo lateral sem mover o contato", Math.Abs(lateralReach - alignment[0]) < 1e-9);
contacts.Begin(10, 20, 0, 0);
PlayerPose.FootTargets(feet, 0, 0, 1, 3.5, 0.091, 0.06);
contacts.Apply(feet, alignment, 0, 0.091, 0.06);
Check("teleporte solta os apoios anteriores", Math.Abs(feet[2] - plantedX) < 1e-12 && Math.Abs(feet[3] - plantedZ) < 1e-12);

const double swingStart = Math.PI / 2;
var playerStride = PlayerFootContacts.StrideLength;
contacts.Reset();
contacts.Begin(0, 0, 0, 0);
PlayerPose.FootTargets(feet, 0, swingStart, 1, 3.5, .091, .06, playerStride);
contacts.Apply(feet, alignment, swingStart, .091, .06);
var toeOff = feet[3];
var advance = playerStride * .075;
contacts.Begin(0, 0, 0, .001);
PlayerPose.FootTargets(feet, 0, swingStart + .001, 1, 3.5, .091, .06, playerStride);
contacts.Apply(feet, alignment, swingStart + .001, .091, .06, .016);
contacts.Begin(0, advance, 0, advance);
var earlySwing = swingStart + Math.PI * .15;
PlayerPose.FootTargets(feet, 0, earlySwing, 1, 3.5, .091, .06, playerStride);
contacts.Apply(feet, alignment, earlySwing, .091, .06);
Check("pé começa a avançar em relação ao corpo após a saída do apoio", feet[3] > toeOff);
PlayerPose.Animate(gait, Math.PI / 2, 1, 0, 0, 0, 0, false, false, 0, 0, 0, playerStride, playerGait: true);
Check("braço esquerdo avança quando a perna direita aterrissa", gait[10] < -.3 && gait[11] > .3);

contacts.Reset();
var midSwing = Math.PI * .75;
contacts.Begin(0, 0, 0, .02);
PlayerPose.FootTargets(feet, 0, midSwing, 1, 3.5, .091, .06, playerStride);
contacts.Apply(feet, alignment, midSwing, .091, .06, .02);
var swingHeight = feet[1];
var previousFeet = feet[..8].ToArray();
var stepKeepsSupport = true;
for (var i = 0; i < 25; i++)
{
    contacts.Begin(0, 0, 0, 0);
    PlayerPose.FootTargets(feet, 0, midSwing, 1, 0, .091, .06, playerStride);
    stepKeepsSupport &= !contacts.Apply(feet, alignment, midSwing, .091, .06, .02)
        && (feet[1] == 0 || feet[5] == 0);
    for (var foot = 0; foot <= 4; foot += 4)
    {
        if (feet[foot + 1] != 0 || previousFeet[foot + 1] != 0) continue;
        stepKeepsSupport &= double.Hypot(feet[foot + 2] - previousFeet[foot + 2],
            feet[foot + 3] - previousFeet[foot + 3]) < 1e-12;
    }
    feet[..8].CopyTo(previousFeet);
}
Check("parar no meio do balanço reequilibra o quadril com um pé plantado de cada vez",
    swingHeight > .05 && stepKeepsSupport && Math.Abs(feet[0]) < 1e-12 && Math.Abs(feet[4]) < 1e-12
    && feet[1] == 0 && feet[5] == 0 && feet[8] == 0 && feet[9] == 0);
contacts.Begin(0, .02, 0, .02);
PlayerPose.FootTargets(feet, 0, midSwing, 1, 1, .091, .06, playerStride);
contacts.Apply(feet, alignment, midSwing, .091, .06, .02);
Check("voltar a andar eleva gradualmente a sola", feet[1] > 0 && feet[1] < swingHeight / 2);
PlayerPose.Animate(gait, midSwing, 0, .5, 0, .02, 1, false, false, 0, 0, 0, playerStride, playerGait: true);
Check("tronco em repouso mantém pose neutra", gait[2] == 0 && gait[3] == 0);

var turnKeepsSupport = true;
var maxPivotWidth = 0d;
foreach (var turn in new[] { Math.PI, -Math.PI })
{
    contacts.Reset();
    contacts.Begin(0, 0, 0, 0);
    contacts.Apply(feet, alignment, 0, .091, .06, .01);
    for (var step = 1; step <= 84; step++)
    {
        var progress = step / 84d;
        var yaw = PlayerMovement.PivotYaw(0, turn, progress);
        contacts.Begin(0, 0, yaw, 0);
        contacts.ApplyPivot(feet, alignment, .091, .06, 0, turn, progress);
        turnKeepsSupport &= feet[1] == 0 || feet[5] == 0;
        maxPivotWidth = Math.Max(maxPivotWidth, double.Hypot(feet[6] - feet[2], feet[7] - feet[3]));
    }
    turnKeepsSupport &= feet[1] == 0 && feet[5] == 0 && Math.Abs(feet[0]) < .04 && Math.Abs(feet[4]) < .04;
}
Check("inversão em ambos os sentidos alterna apoio com base compacta",
    turnKeepsSupport && maxPivotWidth < .28);

PlayerSupportChecks.Run(Check);
PlayerBalanceChecks.Run(Check);
HumanoidBodyChecks.Run(Check);
SceneCollisionChecks.Run(Check); PlayerMovementChecks.Run(Check); PlayerSimulationChecks.Run(Check); PlayerDragChecks.Run(Check); PlayerCameraRigChecks.Run(Check); PlayerJumpChecks.Run(Check); PlayerPoseChecks.Run(Check); PlayerActionPoseChecks.Run(Check); PlayerInputMappingChecks.Run(Check); PlayerJumpBufferChecks.Run(Check); PlayerLedgeJumpChecks.Run(Check); EngineFrameBudgetChecks.Run(Check); WorldTileWindowChecks.Run(Check); WorldFramePaceChecks.Run(Check); WorldFramePartsChecks.Run(Check); PlayerStepBudgetChecks.Run(Check); CharacterRigBudgetChecks.Run(Check); CastStanceChecks.Run(Check); CharacterSkinBudgetChecks.Run(Check); WorldDragSessionChecks.Run(Check); WorldDragSwingChecks.Run(Check); WorldDragFeelChecks.Run(Check); PlayerLegRotationChecks.Run(Check); PlayerRestFitChecks.Run(Check); PlayerStepSurfaceChecks.Run(Check); PlayerGetUpChecks.Run(Check); PlayerSwingEaseChecks.Run(Check);
PlayerArmClearanceChecks.Run(Check);
WorldWindChecks.Run(Check);
WorldWaterFlowChecks.Run(Check);

const double minimumGap = PlayerCharacterSpace.TorsoDepth * 2;
var occupied = new PlayerCharacterSpace();
occupied.Set(PlayerCharacterSpace.Guide, 0, 0, 2);
var blockedByActor = occupied.Move(PlayerCharacterSpace.Player, 0, 0, 0, 0, 6);
Check("varredura impede atravessar personagem em alta velocidade",
    blockedByActor.Blocked && Math.Abs(blockedByActor.Z - (2 - minimumGap - 0.002)) < 1e-5);
Check("atores acima do alcance vertical podem se cruzar no plano",
    !occupied.Move(PlayerCharacterSpace.Player, 0, 3, 0, 0, 6).Blocked);
var actorSpawn = occupied.Place(3, 0, 0, 2);
Check("pose de rede sobreposta é separada sem impor o raio antigo",
    double.Hypot(actorSpawn.X, actorSpawn.Z - 2) >= minimumGap && double.Hypot(actorSpawn.X, actorSpawn.Z - 2) < 0.55);
var tangent = occupied.Move(PlayerCharacterSpace.Player, 0, 0, 1.65, 1, 2.15);
Check("contato deixa avançar pela tangente", tangent.Blocked && tangent.X > 0.8);
occupied.Set(PlayerCharacterSpace.Player, 0, 0, 0);
occupied.SetHitboxes([
    PlayerCharacterSpace.Guide, 0.25, 0.40, 0, 0.07, 0, 0, 0, 0.35, 0, 0, 0, 0.07,
    PlayerCharacterSpace.Player, 0.25, 0.40, 0, 0.07, 0, 0, 0, 0.35, 0, 0, 0, 0.07
]);
var legsOnly = occupied.Move(PlayerCharacterSpace.Player, 0, 0, 0, 0, 3);
Check("duas malhas finas aproximam até o contato real de suas caixas",
    legsOnly.Blocked && Math.Abs(legsOnly.Z - 1.858) < 1e-5);
Check("partes desencontradas deixam passagem",
    !occupied.Move(PlayerCharacterSpace.Player, 0.2, 0, 0, 0.2, 3).Blocked);
occupied.SetHitboxes([
    PlayerCharacterSpace.Guide, 0, .90, 0, 0, 0, -.23, 0, .79, 0, .17, 0, 0,
    PlayerCharacterSpace.Player, 0, .90, 0, .23, 0, 0, 0, .79, 0, 0, 0, .17
]);
var sideBody = occupied.Move(PlayerCharacterSpace.Player, 0, 0, 0, 0, 3);
Check("aproximação lateral usa o semieixo girado junto com a malha",
    sideBody.Blocked && Math.Abs(sideBody.Z - 1.598) < 1e-5);
var animatedBodies = new PlayerCharacterSpace();
animatedBodies.Set(PlayerCharacterSpace.Player, 0, 0, 0);
animatedBodies.Set(0, 0.62, 0, 0);
animatedBodies.SetHitboxes([
    PlayerCharacterSpace.Player, .31, 1.03, 0, .06, 0, 0, 0, .21, 0, 0, 0, .05,
    0, -.31, 1.03, 0, .06, 0, 0, 0, .21, 0, 0, 0, .05
]);
var poseCorrection = animatedBodies.ResolveAnimatedContacts();
Check("braços que entram em contato na pose são corrigidos sem deslocar o jogador",
    poseCorrection.Length == 3 && poseCorrection[0] == 0 && double.Hypot(poseCorrection[1] - .62, poseCorrection[2]) >= .099);
Check("a resolução da pose estabiliza quando o contato some", animatedBodies.ResolveAnimatedContacts().Length == 0);
var articulated = new PlayerCharacterSpace();
articulated.Set(PlayerCharacterSpace.Player, 0, 0, 0);
articulated.Set(0, 0.62, 0, 0);
double[] occupiedArm = [0, -.31, 1.03, 0, .06, 0, 0, 0, .21, 0, 0, 0, .05, 1];
articulated.SetHitboxes([
    PlayerCharacterSpace.Player, .31, 1.03, 0, .06, 0, 0, 0, .21, 0, 0, 0, .05, 2,
    .. occupiedArm
], tagged: true);
Check("detecção de pose identifica os membros em contato", articulated.CollectLimbContacts().SequenceEqual([-1, 2, 0, 1]));
Check("validação rejeita uma articulação ainda sobreposta", !articulated.TryLimbPose(0, 1, occupiedArm));
var retractedArm = occupiedArm.ToArray();
retractedArm[1] = -.16;
Check("braço retraído resolve contato sem separar raízes",
    articulated.TryLimbPose(0, 1, retractedArm) && articulated.ResolveAnimatedContacts().Length == 0);
Span<double> shortenedLeg = stackalloc double[4];
PlayerPose.SolveSingleLeg(shortenedLeg, .53, .12, .04, .36, .10);
var solvedForward = -.36 * (Math.Sin(shortenedLeg[0]) + Math.Sin(shortenedLeg[0] + shortenedLeg[1]));
Check("passo encurtado alcança o alvo com o quadril fixo",
    Math.Abs(solvedForward - .12) < 1e-9 && shortenedLeg[1] > 0
    && Math.Abs(shortenedLeg[0] + shortenedLeg[1] + shortenedLeg[2] - .10) < 1e-9);

var recovering = new PlayerMovement(1.75, .41, .03);
recovering.Trip(1);
Check("tropeço tem reação e recuperação finita", recovering.Recover(.16) > 0.8 && recovering.Recover(.48) == 0);

contacts.Reset();
contacts.Begin(0, 0, 0, 0);
PlayerPose.FootTargets(feet, 0, 0, 1, 0, .091, .06, playerStride);
contacts.Apply(feet, alignment, 0, .091, .06);
contacts.Begin(0, 0, Math.PI, 0);
PlayerPose.FootTargets(feet, Math.PI, 0, 1, 0, .091, .06, playerStride);
Check("cruzamento de pernas levanta o pé e separa o apoio",
    contacts.Apply(feet, alignment, 0, .091, .06, .016) && feet[5] > 0.05 && alignment[1] - alignment[0] + 0.182 >= 0.17);

CameraAndSceneryChecks.Run(Check); WorldSessionChecks.Run(Check);
GrassTileChecks.Run(Check); TerrainSnowChecks.Run(Check); StandInBodyChecks.Run(Check); GardenMissionChecks.Run(Check);

Console.WriteLine(failures == 0 ? "\nTODOS OS TESTES PASSARAM" : $"\n{failures} FALHA(S)");
return failures == 0 ? 0 : 1;
