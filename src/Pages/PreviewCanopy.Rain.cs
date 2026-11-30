using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;
using Sufficit.Graphics.Effects;

namespace Ultima.Pages;

internal sealed partial class PreviewCanopy
{
    private Vector3[] _contacts = [];
    private readonly List<Node> _splashes = [];
    private float _plantBase, _plantHeight;

    private void SampleContacts(Scene scene, BoundingBox bounds, HashSet<MeshPrimitive> foliage)
    {
        _plantBase = bounds.Min.Y;
        _plantHeight = Math.Max(bounds.Size.Y, .01f);
        _contacts = FoliageResponse.SampleRainContacts(scene, bounds, foliage);
    }

    private void CreateSplashes(Scene scene)
    {
        var mesh = new Mesh();
        mesh.Primitives.Add(new MeshPrimitive
        {
            Topology = PrimitiveTopology.Lines,
            Material = new Material { BaseColorFactor = new(.35f, .63f, .82f, 1), Unlit = true },
            Positions = [
                new(-.03f, 0, 0), new(-.55f, .72f, .36f), new(.03f, 0, 0), new(.68f, .54f, .22f),
                new(0, .1f, 0), new(.21f, .85f, -.48f)
            ]
        });
        for (var i = 0; i < _contacts.Length; i++)
            _splashes.Add(scene.Add(new Node("preview:rain-contact") { Mesh = mesh, Visible = false }));
    }

    private void MoveSplashes(Scene scene, bool wind, bool rain, float time)
    {
        for (var i = 0; i < _splashes.Count; i++)
        {
            var splash = _splashes[i];
            var phase = (time * 1.23f + i * .618034f) % 1f;
            splash.Visible = rain && phase < .17f;
            if (!splash.Visible) continue;

            var point = _contacts[i];
            if (wind)
            {
                // Match the plant's dominant shader bend. Local leaf flutter is a finer visual layer.
                var h = Math.Clamp((point.Y - _plantBase) / _plantHeight, 0, 1);
                var offset = scene.Weather.Wind.Velocity(point, scene.Weather.Time) * (.8f * h * h * .025f * _plantHeight);
                point += offset;
                point.Y -= offset.Length() * .25f * h * h;
            }

            splash.Translation = point;
            splash.Scale = new(_plantHeight * (.012f + phase * .07f));
        }
    }
}
