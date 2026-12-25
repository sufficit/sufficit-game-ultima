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
        // One model may serve several characters, so every role is checked.
        var cast = WorldCast.Current;
        if (descriptor.Id == cast.PlayerModel && _player is not null)
            _player = Rebody(_player, PlayerName, model, new GraphicsCharacterRig(PlayerName, model, _packet.Body, _packet.Anatomy));
        if (descriptor.Id == cast.CompanionModel) AddCompanion(model);
        if (descriptor.Id == cast.GuideModel && WorldMechanics.Current.Guide) AddGuide(model);
    }

    // The remote players change to the companion's model; the companion itself walks only where the situation has one.
    private void AddCompanion(GraphicsCharacterModel model)
    {
        foreach (var (remoteId, remote) in _remotes.ToArray())
        {
            var node = Rebody(remote.Node, RemoteName(remoteId), model);
            _remotes[remoteId] = (remote.Serial, node);
            _remoteNodes[remote.Serial] = node;
        }
        if (!WorldMechanics.Current.Companion) return;
        _wanderer = Body(WandererName, model);
        PlaceCharacters();
    }

    private void AddGuide(GraphicsCharacterModel model)
    {
        _guardian = Body(GuideName, model);
        var ring = new Material { Name = "npc-marker", BaseColorFactor = new(0, 0, 0, 1), EmissiveFactor = new(.95f, .75f, .2f), MetallicFactor = 0, RoughnessFactor = 1 };
        Scene.Add(new Node("npc-marker")
        {
            Mesh = MeshBuilder.ToMesh("npc-marker", GraphicsShapes.Torus(1.5f, .08f, 32, ring)),
            Translation = ToGraphics(GuideX, GroundHeight(GuideX, GuideZ) + .06, GuideZ),
        });
        PlaceCharacters();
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

    /// <summary>
    /// The player's body profile (JSON HumanoidProfile, or null for the default): the engine resolves the body and
    /// the player's rig is rebuilt with its anatomy when the villager model is already here.
    /// </summary>
    internal void SetProfile(string json)
    {
        InterruptCarry();
        _packet = _playerSession.ConfigureProfile(json, _world.Ground.Surface);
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
        var y = GroundHeight(GuideX, GuideZ) + StandGap;
        var listening = _partner == "npc";
        _guardianYaw = PlayerFacing.Yaw(_guardianYaw, GuideX, GuideZ, listening, listening ? _sim.X : double.NaN,
            listening ? _sim.Z : double.NaN, double.NaN, double.NaN, 0, delta);
        _guardian.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-_guardianYaw);
        rig.Pose(_playerSession.AnimateCharacter(_world.Ground, GuideX, y, GuideZ, _guardianYaw, rig.Phase, rig.Weight, rig.Clock, rig.Speech, 0, 0, 0, delta,
            GuideName.Length, listening, false, 0, 0, false, false, false), false);
    }

    // Tells the engine where the three characters stand, so the player collides with the Guardian and the companion.
    private void PlaceCharacters()
    {
        var guardianY = GroundHeight(GuideX, GuideZ) + StandGap;
        var wandererY = _wandererY = GroundHeight(_wandererX, _wandererZ) + StandGap;
        if (_guardian is not null) _guardian.Translation = ToGraphics(GuideX, guardianY, GuideZ);
        PlaceWanderer(wandererY);
        _playerSession.SetCharacterPositions(_sim.X, GroundHeight(_sim.X, _sim.Z) + StandGap, _sim.Z, GuideX, guardianY, GuideZ, _wandererX, wandererY, _wandererZ);
        // A character the situation does not have must not block the player.
        if (!WorldMechanics.Current.Guide) _playerSession.Characters.Remove(PlayerCharacterSpace.Guide);
        if (!WorldMechanics.Current.Companion) _playerSession.Characters.Remove(PlayerCharacterSpace.Companion);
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
            _wandererYaw = PlayerFacing.Yaw(_wandererYaw, _wandererX, _wandererZ, true, _sim.X, _sim.Z, double.NaN, double.NaN, 0, delta);
            var feet = rig.Pose(_playerSession.AnimateCharacter(_world.Ground, _wandererX, _wandererY, _wandererZ, _wandererYaw, rig.Phase, rig.Weight, rig.Clock,
                rig.Speech, 0, 0, 0, delta, WandererName.Length, true, false, 0, 0, true, false, false), false);
            if (double.IsFinite(feet)) _wandererY = feet;
            PlaceWanderer(_wandererY);
            return;
        }
        var frame = _playerSession.AnimateCompanion(_world.Ground, _wandererX, _wandererY, _wandererZ, _wandererYaw, rig.Phase, rig.Weight, rig.Clock,
            rig.Speech, delta, WandererName.Length, WandererHomeX, WandererHomeZ, _wandererHeading);
        (_wandererX, _wandererZ, _wandererYaw, _wandererHeading) = (frame[24], frame[25], frame[26], frame[27]);
        var solved = rig.Pose(frame, false);
        _wandererY = double.IsFinite(solved) ? solved : GroundHeight(_wandererX, _wandererZ) + StandGap;
        PlaceWanderer(_wandererY);
    }
}
