using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Character bodies from the C# model descriptors, standing in their rest pose: every group of the descriptor in one
    // mesh, plus the face marks the Babylon.js rig draws. The player takes the villager, remote players and the
    // wandering companion the wanderer, and the Guardian stands at the guide point with her marker ring. Joints and
    // animation come next (docs/PLAN-GRAPHICS-RENDERER.md, checkpoint 5).
    private const double WandererHomeX = 5, WandererHomeZ = 0, WandererRadius = 1.4;
    private readonly Dictionary<string, Mesh> _bodies = new(StringComparer.Ordinal);
    private readonly Material _faceInk = new()
    {
        Name = "character-face-ink", BaseColorFactor = new(.10f, .045f, .028f, 1), EmissiveFactor = new(.035f, .014f, .009f),
        MetallicFactor = 0, RoughnessFactor = .9f,
    };
    private Node? _guardian, _wanderer;
    private double _wandererX = WandererHomeX, _wandererZ = WandererHomeZ + WandererRadius, _wandererYaw = Math.PI / 2, _wandererHeading;
    private double _wandererPhase, _wandererWeight, _wandererClock, _wandererSpeech;

    /// <summary>Characters drawn with a body from a model descriptor, for the measurement probe.</summary>
    internal int CharacterCount => new[] { _player, _guardian, _wanderer }.Concat(_remotes.Values.Select(remote => remote.Node))
        .Count(node => node?.Mesh is { } mesh && _bodies.ContainsValue(mesh));

    /// <summary>The wandering companion's position (x, z) in engine coordinates, for the measurement probe.</summary>
    internal (double X, double Z) WandererPosition => (_wandererX, _wandererZ);

    private void AddCharacter(ModelDescriptor descriptor, Dictionary<string, Material> materials)
    {
        var mesh = new Mesh { Name = "model-" + descriptor.Id };
        foreach (var group in descriptor.Groups)
            mesh.Primitives.Add(GraphicsModelBuilder.Group(group, materials.GetValueOrDefault(group.Material)));
        _bodies[descriptor.Id] = mesh;
        switch (descriptor.Id)
        {
            case "character.villager":
                AddHumanFace(mesh);
                if (_player is not null) _player = Rebody(_player, mesh);
                break;
            case "character.wanderer":
                AddHumanFace(mesh);
                foreach (var (id, remote) in _remotes.ToArray())
                {
                    var node = Rebody(remote.Node, mesh);
                    _remotes[id] = (remote.Serial, node);
                    _remoteNodes[remote.Serial] = node;
                }
                _wanderer = Scene.Add(new Node("wanderer") { Mesh = mesh });
                PlaceCharacters();
                break;
            case "character.guardian":
                AddGuardianEyes(mesh);
                _guardian = Scene.Add(new Node("npc") { Mesh = mesh });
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

    // The body a remote player shows: the wanderer model once it arrived, a capsule until then.
    private Mesh RemoteBody(string id) => _bodies.GetValueOrDefault("character.wanderer")
        ?? MeshBuilder.ToMesh("remote-" + id, MeshBuilder.Capsule(.28f, 1.7f, material: _remoteMaterial));

    // A node is replaced instead of changed, so the renderer never keeps buffers of the placeholder.
    private Node Rebody(Node old, Mesh mesh)
    {
        Scene.Nodes.Remove(old);
        return Scene.Add(new Node(old.Name) { Mesh = mesh, Translation = old.Translation, Rotation = old.Rotation });
    }

    // Tells the engine where the three characters stand, so the player collides with the Guardian and the companion.
    private void PlaceCharacters()
    {
        var guardianY = BrowserExports.Height(GuideX, GuideZ) + StandGap;
        var wandererY = BrowserExports.Height(_wandererX, _wandererZ) + StandGap;
        if (_guardian is not null) _guardian.Translation = ToGraphics(GuideX, guardianY, GuideZ);
        PlaceWanderer(wandererY);
        BrowserExports.SetCharacterPositions(_x, BrowserExports.Height(_x, _z) + StandGap, _z, GuideX, guardianY, GuideZ, _wandererX, wandererY, _wandererZ);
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
        if (_wanderer is null || delta <= 0) return;
        var y = BrowserExports.Height(_wandererX, _wandererZ) + StandGap;
        var frame = BrowserExports.AnimateCompanion(_wandererX, y, _wandererZ, _wandererYaw, _wandererPhase, _wandererWeight, _wandererClock,
            _wandererSpeech, delta, _wanderer.Name.Length, WandererHomeX, WandererHomeZ, _wandererHeading);
        (_wandererPhase, _wandererWeight, _wandererClock, _wandererSpeech) = (frame[0], frame[1], frame[12], frame[13]);
        (_wandererX, _wandererZ, _wandererYaw, _wandererHeading) = (frame[24], frame[25], frame[26], frame[27]);
        PlaceWanderer(BrowserExports.Height(_wandererX, _wandererZ) + StandGap);
    }

    // Brows and mouth of the procedural humanoid, at the rig's fallback head measurements for the default body.
    private void AddHumanFace(Mesh mesh)
    {
        var body = Humanoid.ResolveBody(null);
        double head = body.Height * .07, headBase = body.Height - 2 * head;
        foreach (var side in new[] { -1, 1 })
            mesh.Primitives.Add(FaceMark(side * head * .36 * body.FaceWidth, headBase + head * 1.34, head * .9, .038, .009));
        mesh.Primitives.Add(FaceMark(0, headBase + head * .68, head * .96, .048, .008));
    }

    private void AddGuardianEyes(Mesh mesh)
    {
        const double head = 1.7 * .075, eyes = 1.7 * .82 + 1.1 * head;
        foreach (var side in new[] { -1, 1 }) mesh.Primitives.Add(FaceMark(side * head * .36, eyes, head * .94, .023, .018));
    }

    // A flattened ink sphere at an engine-space point of the model (z forward, mirrored for the renderer).
    private MeshPrimitive FaceMark(double x, double y, double z, double width, double height)
    {
        var mark = MeshBuilder.Sphere(.5f, 8, 5, _faceInk);
        var scale = new Vector3((float)width, (float)height, .012f);
        var centre = new Vector3((float)x, (float)y, (float)-z);
        mark.Positions = Array.ConvertAll(mark.Positions, p => p * scale + centre);
        if (mark.Normals is { } normals) mark.Normals = Array.ConvertAll(normals, n => Vector3.Normalize(n / scale));
        return mark;
    }
}
