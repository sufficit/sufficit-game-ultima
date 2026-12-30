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

    // A new action replaces one still playing, as in the Babylon.js game (a quick second dig is not lost).
    private bool Collect(string action, double x, double y, double z, bool collected)
    {
        var (started, refusal) = _playerSession.Collect(_sim, _world.Ground, action, x, y, z, collected, _held is not null, _playerSkin is not null);
        if (refusal is not null) _events.Enqueue($"{{\"status\":\"{JavaScriptEncoder.Default.Encode(refusal)}\"}}");
        return started;
    }

    // A click in collect mode on the ground at an engine-space point: refuses with the engine's reason or digs.
    private void CollectSoil(double x, double y, double z)
    {
        if (!Collect("dig", x, y, z, false)) return;
        static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        var item = JavaScriptEncoder.Default.Encode(_world.Ground.Palette.MaterialLabel(x, y, z));
        _actionTarget = $"{{\"resource\":{{\"item\":\"{item}\",\"kind\":\"soil\",\"x\":{N(x)},\"z\":{N(z)}}},\"point\":{{\"x\":{N(x)},\"z\":{N(z)}}}}}";
    }

    // A click in collect mode on a scattered object: refuses with the engine's reason or gathers it.
    private void CollectObject(string id, string asset, double x, double y, double z, WorldEditOp? water = null)
    {
        if (!Collect("gather", x, y, z, _garden.Scatters.Collected.Contains(id))) return;
        static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        var item = JavaScriptEncoder.Default.Encode(WorldResourceLabels.Label(asset));
        var brush = water is null ? "" : $",\"brush\":{{\"x\":{N(water.X)},\"z\":{N(water.Z)},\"r\":{N(water.R)}}}";
        _actionTarget = $"{{\"resource\":{{\"id\":\"{JavaScriptEncoder.Default.Encode(id)}\",\"item\":\"{item}\",\"kind\":\"object\"{brush}}},\"point\":{{\"x\":{N(x)},\"z\":{N(z)}}}}}";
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

    // After the player's character frame: sends the markers the action crossed.
    private void AdvanceAction(double[] frame)
    {
        _armMin = Math.Min(_armMin, frame[11]);
        foreach (var mark in _playerSession.Action.Advance(frame[14], frame[15], frame[16]))
        {
            _events.Enqueue($"{{\"marker\":{{\"name\":\"{JavaScriptEncoder.Default.Encode(mark.Name)}\",\"payload\":\"{JavaScriptEncoder.Default.Encode(mark.Payload)}\",\"target\":{_actionTarget}}}}}");
            MarkerCount++;
        }
    }
}
