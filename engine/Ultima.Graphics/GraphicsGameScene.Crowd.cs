using System.Globalization;
using System.Numerics;
using System.Text;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private static readonly string[] CrowdModels = ["character.villager", "character.wanderer"];
    private readonly ModelDescriptor?[] _crowdBodies = new ModelDescriptor?[CrowdModels.Length];
    private GraphicsCrowd[] _crowds = [];
    private int _crowdCount;

    // The load test of ?crowd=: up to 300 walkers standing in a grid, as in the Babylon.js game.
    private void SetCrowd(string count)
    {
        if (_interior is not null || _crowds.Length > 0 || !int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out var wanted)) return;
        _crowdCount = Math.Clamp(wanted, 0, 300);
        BuildCrowd();
    }

    private void AddCrowdBody(ModelDescriptor descriptor)
    {
        var kind = Array.IndexOf(CrowdModels, descriptor.Id);
        if (kind < 0 || descriptor.CrowdWalk is not { Version: 1 }) return;
        _crowdBodies[kind] = descriptor;
        BuildCrowd();
    }

    private void BuildCrowd()
    {
        if (_crowdCount == 0 || _crowds.Length > 0 || Array.Exists(_crowdBodies, body => body is null)) return;
        var kinds = _crowdBodies.Length;
        var places = new TerrainCrowd(_world.Ground.Surface, _crowdCount, new double[kinds]).Positions;
        var crowds = new GraphicsCrowd[kinds];
        for (var kind = 0; kind < kinds; kind++)
            crowds[kind] = new GraphicsCrowd(_crowdBodies[kind]!, (_crowdCount + kinds - 1 - kind) / kinds);
        for (var i = 0; i < _crowdCount; i++)
        {
            var crowd = crowds[i % kinds].Crowd;
            crowd.Place(i / kinds, ToGraphics(places[i * 3], places[i * 3 + 1], places[i * 3 + 2]),
                Quaternion.CreateFromAxisAngle(Vector3.UnitY, -i * 2.39996f));
            crowd.Play(i / kinds, 0, i * .618034f % 1);
        }
        foreach (var crowd in crowds) Scene.Add(crowd.Crowd.Root);
        _crowds = crowds;
    }

    private void AdvanceCrowd(double delta)
    {
        if (_crowds.Length == 0 || _renderer is null || _viewWidth <= 0) return;
        var camera = _renderer.Camera;
        var view = camera.View * camera.Projection((float)(_viewWidth / _viewHeight));
        foreach (var crowd in _crowds) crowd.Crowd.Update((float)delta, camera.Position, view);
    }

    // Per model: the clip time, the walkers given to each distance level and each level's vertices.
    private string CrowdStatus()
    {
        var json = new StringBuilder("{\"requested\":").Append(_crowdCount)
            .Append(",\"frustumCulled\":").Append(_crowds.Sum(crowd => crowd.Crowd.Count - crowd.Crowd.InView)).Append(",\"types\":[");
        for (var kind = 0; kind < _crowds.Length; kind++)
        {
            var crowd = _crowds[kind].Crowd;
            var levels = crowd.Levels.Select(level => level.Node).ToArray();
            json.Append(kind == 0 ? "" : ",").Append("{\"ready\":true,\"time\":")
                .Append((crowd.Count > 0 ? crowd.TimeOf(0) : 0).ToString("R", CultureInfo.InvariantCulture)).Append(",\"visible\":[")
                .AppendJoin(',', levels.Select(node => Enumerable.Range(0, crowd.Count).Count(node.Instances!.IsVisible))).Append("],\"vertices\":[")
                .AppendJoin(',', levels.Select(node => node.Mesh!.Primitives.Sum(part => part.Positions.Length))).Append("]}");
        }
        return json.Append("]}").ToString();
    }
}
