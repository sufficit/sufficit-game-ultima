using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Player actions on this scene: collecting soil with a click plays the engine's dig clip (PlayerActions), the
    // body bends and reaches through the character frame, and the clip's markers go to the page, which collects on
    // the hit. Events wait in a queue the host drains (GraphicsEvents). Scattered objects and placements are gathered the same way.
    private readonly Queue<string> _events = new();
    private ActionClip? _action;
    private double _actionElapsed, _actionX = double.NaN, _actionZ = double.NaN;
    private string _actionTarget = "null";
    private const double SoilRadius = 1;
    private double _armMin = double.PositiveInfinity;

    /// <summary>Action markers sent to the page, for the measurement probe.</summary>
    internal int MarkerCount { get; private set; }

    /// <summary>The events since the last call as a JSON array ({"status": text} or {"marker": {name, payload, target}}), or "".</summary>
    internal string DrainEvents()
    {
        if (_events.Count == 0) return "";
        var json = new StringBuilder("[").AppendJoin(',', _events).Append(']').ToString();
        _events.Clear();
        return json;
    }

    // A click in collect mode on the ground at an engine-space point: refuses with the engine's reason or digs.
    private void CollectSoil(double x, double y, double z)
    {
        // A new action replaces one still playing, as in the Babylon.js game (a quick second dig is not lost).
        if (_sim.Frozen || _held is not null) return;
        var feet = double.IsFinite(_sim.Feet) ? _sim.Feet : GroundHeight(_sim.X, _sim.Z) + StandGap;
        var refusal = WorldInteraction.CollectionRefusal(PlayerPose.CanCollect(x - _sim.X, y - feet - PlayerHeight / 2, z - _sim.Z), false);
        if (refusal is not null)
        {
            _events.Enqueue($"{{\"status\":\"{JavaScriptEncoder.Default.Encode(refusal)}\"}}");
            return;
        }
        if (BeginAction("dig") is not { } clip) return;
        static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        var item = JavaScriptEncoder.Default.Encode(_world.Ground.Palette.MaterialLabel(x, y, z));
        _actionTarget = $"{{\"resource\":{{\"item\":\"{item}\",\"kind\":\"soil\",\"x\":{N(x)},\"z\":{N(z)}}},\"point\":{{\"x\":{N(x)},\"z\":{N(z)}}}}}";
        (_action, _actionElapsed, _actionX, _actionZ) = (clip, 0, x, z);
    }

    // A click in collect mode on a scattered object: refuses with the engine's reason or gathers it.
    private void CollectObject(string id, string asset, double x, double y, double z, WorldEditOp? water = null)
    {
        // A new action replaces one still playing, as in the Babylon.js game (a quick second dig is not lost).
        if (_sim.Frozen || _held is not null) return;
        var feet = double.IsFinite(_sim.Feet) ? _sim.Feet : GroundHeight(_sim.X, _sim.Z) + StandGap;
        var refusal = WorldInteraction.CollectionRefusal(PlayerPose.CanCollect(x - _sim.X, y - feet - PlayerHeight / 2, z - _sim.Z), _garden.Scatters.Collected.Contains(id));
        if (refusal is not null)
        {
            _events.Enqueue($"{{\"status\":\"{JavaScriptEncoder.Default.Encode(refusal)}\"}}");
            return;
        }
        if (BeginAction("gather") is not { } clip) return;
        static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        var item = JavaScriptEncoder.Default.Encode(WorldResourceLabels.Label(asset));
        var brush = water is null ? "" : $",\"brush\":{{\"x\":{N(water.X)},\"z\":{N(water.Z)},\"r\":{N(water.R)}}}";
        _actionTarget = $"{{\"resource\":{{\"id\":\"{JavaScriptEncoder.Default.Encode(id)}\",\"item\":\"{item}\",\"kind\":\"object\"{brush}}},\"point\":{{\"x\":{N(x)},\"z\":{N(z)}}}}}";
        (_action, _actionElapsed, _actionX, _actionZ) = (clip, 0, x, z);
    }

    /// <summary>
    /// The resources the world already gave (JSON array of {id, kind, x, z}): collected objects leave the scene and
    /// collected soil leaves a pit in the ground. Collected water gives the painted ground its own color back.
    /// </summary>
    internal void SetCollected(string json)
    {
        using var document = System.Text.Json.JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Array) return;
        var brushes = new List<double>();
        var water = _world.Ground.Edits.Water(_garden.Scatters.Collected).ToLookup(op => op.ResourceId("water"), StringComparer.Ordinal);
        foreach (var entry in document.RootElement.EnumerateArray())
        {
            if (Text(entry, "id") is { } id)
            {
                if (!_garden.Scatters.Collected.Add(id)) continue;
                foreach (var op in water[id]) brushes.AddRange([op.X, op.Z, op.R, 0]);
            }
            if (Text(entry, "kind") != "soil") continue;
            double x = Number(entry, "x"), z = Number(entry, "z");
            if (!double.IsFinite(x + z)) continue;
            _world.Ground.Surface.AddDig(x, z);
            brushes.AddRange([x, z, SoilRadius, 1]);
        }
        CutScenery();
        HideCollectedPlacements();
        if (brushes.Count > 0) RepaintGround([.. brushes]);
    }

    // The engine resolves the clip (PlayerActions) and, for the dressed avatar, starts the authored clip whose
    // duration replaces the procedural one, as the Babylon.js game does through BeginPlayerAction.
    private ActionClip? BeginAction(string name) =>
        _playerSession.BeginAction(name, null, _playerSkin is not null);

    // After the player's character frame: sends the markers the action crossed and ends it when the clip is over.
    private void AdvanceAction(double[] frame)
    {
        _armMin = Math.Min(_armMin, frame[11]);
        if (_action is not { } clip) return;
        double previous = frame[15], progress = frame[16];
        _actionElapsed = frame[14];
        if (clip.Markers.Length > 0 && progress > previous)
        {
            foreach (var index in AnimationTimeline.Crossed(previous, progress, false, Array.ConvertAll(clip.Markers, marker => marker.Time)))
            {
                var mark = clip.Markers[index];
                _events.Enqueue($"{{\"marker\":{{\"name\":\"{JavaScriptEncoder.Default.Encode(mark.Name)}\",\"payload\":\"{JavaScriptEncoder.Default.Encode(mark.Payload)}\",\"target\":{_actionTarget}}}}}");
                MarkerCount++;
            }
        }
        if (progress >= 1) (_action, _actionX, _actionZ) = (null, double.NaN, double.NaN);
    }
}
