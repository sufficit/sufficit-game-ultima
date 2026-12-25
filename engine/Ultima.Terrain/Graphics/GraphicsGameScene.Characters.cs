using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Character bodies from the C# model descriptors, on the joints of GraphicsCharacterRig and posed by the engine's
    // character frames. The player takes the villager, remote players and the wandering companion the wanderer, and
    // the Guardian stands at the guide point with her marker ring.
    private static double WandererHomeX => WorldCast.Current.CompanionHomeX;
    private static double WandererHomeZ => WorldCast.Current.CompanionHomeZ;
    // Body names: the engine varies each character's blink by the length of its name (PlayerPose.Animate), so the
    // lengths passed to it come from these constants instead of the renderer's nullable Node.Name.
    private const string PlayerName = "player", GuideName = "npc", WandererName = "wanderer";
    private readonly Dictionary<string, GraphicsCharacterModel> _bodies = new(StringComparer.Ordinal);
    private readonly Dictionary<Node, GraphicsCharacterRig> _rigs = [];
    private readonly Material _faceInk = new()
    {
        Name = "character-face-ink", BaseColorFactor = new(.10f, .045f, .028f, 1), EmissiveFactor = new(.035f, .014f, .009f),
        MetallicFactor = 0, RoughnessFactor = .9f,
    };
    private Node? _guardian, _wanderer;
    // The player's resolved body and anatomy joints (ConfigurePlayer), for the player's rig.
    private PlayerBodyFrame _packet;
    private double _wandererX = WandererHomeX, _wandererZ = WandererHomeZ + PlayerCompanionMotion.PatrolRadius, _wandererYaw = Math.PI / 2, _wandererHeading;
    private double _wandererY = double.NaN;

    /// <summary>Characters drawn with a body from a model descriptor, for the measurement probe.</summary>
    internal int CharacterCount => _rigs.Count;

    /// <summary>The player's gait weight (0 standing, 1 walking), for the measurement probe.</summary>
    internal double PlayerGait => _player is not null && _rigs.TryGetValue(_player, out var rig) ? rig.Weight : 0;

    /// <summary>The wandering companion's position (x, z) in engine coordinates, for the measurement probe.</summary>
    internal (double X, double Z) WandererPosition => (_wandererX, _wandererZ);

    private void AddCharacter(ModelDescriptor descriptor, Dictionary<string, Material> materials)
    {
        var model = _bodies[descriptor.Id] = new GraphicsCharacterModel(descriptor, materials, _faceInk);
        switch (descriptor.Id)
        {
            case var id when id == WorldCast.Current.PlayerModel:
                if (_player is not null) _player = Rebody(_player, PlayerName, model, new GraphicsCharacterRig(PlayerName, model, _packet.Body, _packet.Anatomy));
                break;
            case var id when id == WorldCast.Current.CompanionModel:
                foreach (var (remoteId, remote) in _remotes.ToArray())
                {
                    var node = Rebody(remote.Node, RemoteName(remoteId), model);
                    _remotes[remoteId] = (remote.Serial, node);
                    _remoteNodes[remote.Serial] = node;
                }
                if (_interior is not null) break;
                _wanderer = Body(WandererName, model);
                PlaceCharacters();
                break;
            case var id when id == WorldCast.Current.GuideModel && _interior is null:
                _guardian = Body(GuideName, model);
                var ring = new Material { Name = "npc-marker", BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = new(.95f, .75f, .2f), MetallicFactor = 0, RoughnessFactor = 1 };
                Scene.Add(new Node("npc-marker")
                {
                    Mesh = MeshBuilder.ToMesh("npc-marker", GraphicsShapes.Torus(1.5f, .08f, 32, ring)),
                    Translation = ToGraphics(GuideX, BrowserExports.Height(GuideX, GuideZ) + .06, GuideZ),
                });
                PlaceCharacters();
                break;
        }
    }

    private Node Body(string name, GraphicsCharacterModel model)
    {
        var rig = new GraphicsCharacterRig(name, model);
        _rigs[rig.Root] = rig;
        return Scene.Add(rig.Root);
    }

    // The body a remote player shows: the wanderer model once it arrived, a stand-in in the wanderer's colours until then.
    private Node RemoteBody(string id) => _bodies.TryGetValue(WorldCast.Current.CompanionModel, out var model)
        ? Body(RemoteName(id), model)
        : Body(RemoteName(id), StandInModel(GraphicsStandIn.Wanderer(Humanoid.ResolveBody(null))));

    private static string RemoteName(string id) => "remote-" + id;

    // The model of a stand-in body (GraphicsStandIn), with the materials and face marks the rig reads.
    private GraphicsCharacterModel StandInModel(GraphicsStandIn standIn)
    {
        var descriptor = standIn.Build(ModelParams.Default);
        var materials = descriptor.Materials.ToDictionary(m => m.Id, GraphicsModelBuilder.Material, StringComparer.Ordinal);
        return new GraphicsCharacterModel(descriptor, materials, _faceInk);
    }

    // The stand-in node gives way to a rigged body at the same place, under the name the new body keeps.
    private Node Rebody(Node old, string name, GraphicsCharacterModel model, GraphicsCharacterRig? rig = null)
    {
        Scene.Nodes.Remove(old);
        _rigs.Remove(old);
        var node = rig is null ? Body(name, model) : Scene.Add((_rigs[rig.Root] = rig).Root);
        if (ReferenceEquals(old, _player)) ResetPlayerSkin();
        (node.Translation, node.Rotation) = (old.Translation, old.Rotation);
        MoveLabel(old, node);
        return node;
    }

    // Poses a body from an engine character frame (AnimateCharacter layout); returns the feet height the frame solved.
    private static double PoseBody(GraphicsCharacterRig rig, double[] frame, bool player, bool skinned = false)
    {
        (rig.Phase, rig.Weight, rig.Clock, rig.Speech) = (frame[0], frame[1], frame[12], frame[13]);
        if (rig.HasAnatomy) rig.SolveLegs(frame, 17);
        else rig.Legs(frame.AsSpan(18, 6));
        rig.Upper(frame[2], player ? frame[45] : 0, frame[3], frame[4], frame[5], frame[6], frame[7], frame[8], frame[9], frame[10], frame[11]);
        // With the dressed avatar the frame also carries the skinned gait (pelvis, chest, clavicles, elbows, wrists).
        if (player && skinned) rig.SkinGait(frame, 46);
        return frame[17];
    }

    /// <summary>
    /// The player's body profile (JSON HumanoidProfile, or null for the default): the engine resolves the body and
    /// the player's rig is rebuilt with its anatomy when the villager model is already here.
    /// </summary>
    internal void SetProfile(string json)
    {
        InterruptCarry();
        _packet = System.Text.Json.JsonSerializer.Deserialize(BrowserExports.ConfigurePlayer(json), PlayerBodyJson.Default.PlayerBodyFrame)!;
        // The engine starts a new movement state for the new body, without the garden's blockers.
        _obstaclesDirty = true;
        if (_player is not null)
        {
            // The villager when its package is already here, otherwise the stand-in rebuilt for the new body.
            var model = _bodies.TryGetValue(WorldCast.Current.PlayerModel, out var villager) ? villager : StandInModel(GraphicsStandIn.Villager(_packet.Body));
            _player = Rebody(_player, PlayerName, model, new GraphicsCharacterRig(PlayerName, model, _packet.Body, _packet.Anatomy));
        }
        if (_guardian is not null || _wanderer is not null) PlaceCharacters();
    }

    // The Guardian breathes and blinks in place.
    private void AnimateGuardian(double delta)
    {
        if (_guardian is null || delta <= 0 || !_rigs.TryGetValue(_guardian, out var rig)) return;
        var y = BrowserExports.Height(GuideX, GuideZ) + StandGap;
        var listening = _partner == "npc";
        _guardianYaw = BrowserExports.CharacterFacingYaw(_guardianYaw, GuideX, GuideZ, listening, listening ? _sim.X : double.NaN,
            listening ? _sim.Z : double.NaN, double.NaN, double.NaN, 0, delta);
        _guardian.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-_guardianYaw);
        PoseBody(rig, BrowserExports.AnimateCharacter(GuideX, y, GuideZ, _guardianYaw, rig.Phase, rig.Weight, rig.Clock, rig.Speech, 0, 0, 0, delta,
            GuideName.Length, listening, false, 0, 0, false, false, false), false);
    }

    // Tells the engine where the three characters stand, so the player collides with the Guardian and the companion.
    private void PlaceCharacters()
    {
        var guardianY = BrowserExports.Height(GuideX, GuideZ) + StandGap;
        var wandererY = _wandererY = BrowserExports.Height(_wandererX, _wandererZ) + StandGap;
        if (_guardian is not null) _guardian.Translation = ToGraphics(GuideX, guardianY, GuideZ);
        PlaceWanderer(wandererY);
        BrowserExports.SetCharacterPositions(_sim.X, BrowserExports.Height(_sim.X, _sim.Z) + StandGap, _sim.Z, GuideX, guardianY, GuideZ, _wandererX, wandererY, _wandererZ);
    }

    private void PlaceWanderer(double y)
    {
        if (_wanderer is null) return;
        _wanderer.Translation = ToGraphics(_wandererX, y, _wandererZ);
        _wanderer.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-_wandererYaw);
    }

    // The companion patrols around its home with the engine's rules (PlayerCompanionMotion), colliding as in the game.
    private void MoveWanderer(double delta)
    {
        if (_wanderer is null || delta <= 0 || !_rigs.TryGetValue(_wanderer, out var rig)) return;
        if (_partner == "wanderer")
        {
            // Talking to the player, the companion stops its patrol and turns to listen.
            _wandererYaw = BrowserExports.CharacterFacingYaw(_wandererYaw, _wandererX, _wandererZ, true, _sim.X, _sim.Z, double.NaN, double.NaN, 0, delta);
            var feet = PoseBody(rig, BrowserExports.AnimateCharacter(_wandererX, _wandererY, _wandererZ, _wandererYaw, rig.Phase, rig.Weight, rig.Clock,
                rig.Speech, 0, 0, 0, delta, WandererName.Length, true, false, 0, 0, true, false, false), false);
            if (double.IsFinite(feet)) _wandererY = feet;
            PlaceWanderer(_wandererY);
            return;
        }
        var frame = BrowserExports.AnimateCompanion(_wandererX, _wandererY, _wandererZ, _wandererYaw, rig.Phase, rig.Weight, rig.Clock,
            rig.Speech, delta, WandererName.Length, WandererHomeX, WandererHomeZ, _wandererHeading);
        (_wandererX, _wandererZ, _wandererYaw, _wandererHeading) = (frame[24], frame[25], frame[26], frame[27]);
        var solved = PoseBody(rig, frame, false);
        _wandererY = double.IsFinite(solved) ? solved : BrowserExports.Height(_wandererX, _wandererZ) + StandGap;
        PlaceWanderer(_wandererY);
    }
}
