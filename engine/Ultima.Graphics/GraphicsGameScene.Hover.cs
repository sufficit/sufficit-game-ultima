using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The collection preview under the pointer, as the Babylon.js game shows it: a reachable object glows and
    // reachable ground gets a ring; out of reach, collected or outside collect mode nothing is marked.
    private readonly Material _glow = new()
    {
        Name = "collect-glow", BaseColorFactor = new(WorldCollectMark.Glow, WorldCollectMark.Opacity), EmissiveFactor = WorldCollectMark.Glow,
        MetallicFactor = 0, RoughnessFactor = 1, AlphaMode = AlphaMode.Blend, DoubleSided = true,
    };
    private readonly Dictionary<Mesh, Mesh> _glowing = [];
    private Node? _previewObject, _previewRing;
    private string? _previewName;

    /// <summary>The pointer over the view (x and y from 0 to 1), or outside it with a negative x.</summary>
    internal void Hover(double x, double y, double aspect)
    {
        ClearPreview();
        if (_renderer is null || x < 0 || !PlayerSession.Previews(_sim, _world.BuildTool.Mode)) return;
        var ray = _renderer.Camera.ScreenRay((float)x, (float)y, (float)aspect);
        var target = PickGarden(ray, water: true);
        if (target is not { } hit) return;
        bool Collectable(string? id) => PlayerSession.Collectable(_sim, _world.Ground, hit.Point.X, hit.Point.Y, -hit.Point.Z,
            id is not null && _garden.Scatters.Collected.Contains(id));
        if (ScatterOf(hit.Node) is { } set && hit.Instance >= 0)
        {
            if (!Collectable(set.ResourceId(hit.Instance)) || hit.Node.Mesh is not { } mesh) return;
            var instances = set.Current;
            _previewName = $"{hit.Node.Name}#{hit.Instance}";
            _previewObject = Scene.Add(new Node("collect-preview:" + _previewName)
            {
                Mesh = Glowing(mesh), Translation = instances.Translation(hit.Instance), Rotation = instances.Rotation(hit.Instance),
                Scale = instances.Scale(hit.Instance) * (float)PlayerSession.MarkScale,
            });
        }
        else if (PlacementUid(hit.Node) is { } uid && _placements.TryGetValue(uid, out var placement))
        {
            if (!Collectable("placed:" + uid)) return;
            _previewName = placement.Name;
            _previewObject = Scene.Add(GlowCopy(placement, "collect-preview:" + placement.Name));
            _previewObject.Scale *= (float)PlayerSession.MarkScale;
        }
        else if (!Collectable(null)) return;
        else if (_waterNodes.ContainsKey(hit.Node))
        {
            _previewName = hit.Node.Name;
            _previewObject = Scene.Add(GlowCopy(hit.Node, "collect-preview:" + _previewName));
            _previewObject.Scale *= (float)PlayerSession.MarkScale;
        }
        else
        {
            _previewRing = Scene.Add(new Node("collect-ring-1")
            {
                Mesh = MeshBuilder.ToMesh("collect-ring", GraphicsShapes.Torus(2 * (float)WorldCollected.SoilRadius,
                    WorldCollectMark.RingThickness, WorldCollectMark.RingSides, _glow)),
                Translation = hit.Point + new Vector3(0, (float)PlayerSession.MarkLift, 0),
            });
        }
    }

    private void ClearPreview()
    {
        if (_previewObject is not null) Scene.Nodes.Remove(_previewObject);
        if (_previewRing is not null) Scene.Nodes.Remove(_previewRing);
        (_previewObject, _previewRing, _previewName) = (null, null, null);
    }

    // The same nodes with every mesh drawn in the glow material.
    private Node GlowCopy(Node source, string name)
    {
        var copy = new Node(name)
        {
            Translation = source.Translation, Rotation = source.Rotation, Scale = source.Scale,
            Mesh = source.Mesh is { } mesh ? Glowing(mesh) : null,
        };
        foreach (var child in source.Children) copy.AddChild(GlowCopy(child, child.Name ?? ""));
        return copy;
    }

    private Mesh Glowing(Mesh mesh)
    {
        if (_glowing.TryGetValue(mesh, out var glowing)) return glowing;
        glowing = new Mesh { Name = mesh.Name + ":glow" };
        foreach (var primitive in mesh.Primitives)
        {
            glowing.Primitives.Add(new MeshPrimitive
            {
                Topology = primitive.Topology, Positions = primitive.Positions, Normals = primitive.Normals, Indices = primitive.Indices, Material = _glow,
            });
        }
        return _glowing[mesh] = glowing;
    }

    // {objects: [names], ground: {x, y, z} or null} in engine coordinates, for the scenarios.
    private string PreviewJson()
    {
        static string N(double value) => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
        var ground = _previewRing is { } ring ? $"{{\"x\":{N(ring.Translation.X)},\"y\":{N(ring.Translation.Y)},\"z\":{N(-ring.Translation.Z)}}}" : "null";
        var objects = _previewName is null ? "" : "\"" + System.Text.Encodings.Web.JavaScriptEncoder.Default.Encode(_previewName) + "\"";
        return $"{{\"objects\":[{objects}],\"ground\":{ground}}}";
    }
}
