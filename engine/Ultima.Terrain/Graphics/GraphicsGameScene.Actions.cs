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
        var feet = double.IsFinite(_sim.Feet) ? _sim.Feet : BrowserExports.Height(_sim.X, _sim.Z) + StandGap;
        var refusal = BrowserExports.CollectionRefusal(BrowserExports.CanCollect(x - _sim.X, y - feet - PlayerHeight / 2, z - _sim.Z), false);
        if (refusal.Length > 0)
        {
            _events.Enqueue($"{{\"status\":\"{JavaScriptEncoder.Default.Encode(refusal)}\"}}");
            return;
        }
        if (BeginAction("dig") is not { } clip) return;
        static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        var item = JavaScriptEncoder.Default.Encode(BrowserExports.SoilItem(x, y, z));
        _actionTarget = $"{{\"resource\":{{\"item\":\"{item}\",\"kind\":\"soil\",\"x\":{N(x)},\"z\":{N(z)}}},\"point\":{{\"x\":{N(x)},\"z\":{N(z)}}}}}";
        (_action, _actionElapsed, _actionX, _actionZ) = (clip, 0, x, z);
    }

    // A click in collect mode on a scattered object: refuses with the engine's reason or gathers it.
    private void CollectObject(string id, string asset, double x, double y, double z)
    {
        // A new action replaces one still playing, as in the Babylon.js game (a quick second dig is not lost).
        if (_sim.Frozen || _held is not null) return;
        var feet = double.IsFinite(_sim.Feet) ? _sim.Feet : BrowserExports.Height(_sim.X, _sim.Z) + StandGap;
        var refusal = BrowserExports.CollectionRefusal(BrowserExports.CanCollect(x - _sim.X, y - feet - PlayerHeight / 2, z - _sim.Z), _collected.Contains(id));
        if (refusal.Length > 0)
        {
            _events.Enqueue($"{{\"status\":\"{JavaScriptEncoder.Default.Encode(refusal)}\"}}");
            return;
        }
        if (BeginAction("gather") is not { } clip) return;
        static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        var item = JavaScriptEncoder.Default.Encode(WorldResourceLabels.Label(asset));
        _actionTarget = $"{{\"resource\":{{\"id\":\"{JavaScriptEncoder.Default.Encode(id)}\",\"item\":\"{item}\",\"kind\":\"object\"}},\"point\":{{\"x\":{N(x)},\"z\":{N(z)}}}}}";
        (_action, _actionElapsed, _actionX, _actionZ) = (clip, 0, x, z);
    }

    /// <summary>
    /// The resources the world already gave (JSON array of {id, kind, x, z}): collected objects leave the scene and
    /// collected soil leaves a pit in the ground.
    /// </summary>
    internal void SetCollected(string json)
    {
        using var document = System.Text.Json.JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Array) return;
        var pits = new List<double>();
        foreach (var entry in document.RootElement.EnumerateArray())
        {
            if (Text(entry, "id") is { } id && !_collected.Add(id)) continue;
            if (Text(entry, "kind") != "soil") continue;
            double x = Number(entry, "x"), z = Number(entry, "z");
            if (!double.IsFinite(x + z)) continue;
            BrowserExports.AddDig(x, z);
            pits.AddRange([x, z, SoilRadius, 1]);
        }
        CutScenery();
        HideCollectedPlacements();
        if (pits.Count == 0) return;
        double[] brushes = [.. pits];
        foreach (var key in _chunks.Keys.ToArray())
        {
            for (var i = 0; i + 3 < brushes.Length; i += 4)
            {
                if (!WorldEditJournal.TouchesChunk(key.X, key.Z, brushes[i], brushes[i + 1], brushes[i + 2])) continue;
                _staleChunks.Add(key);
                break;
            }
        }
        InvalidateGrass(brushes);
    }

    // The engine resolves the clip (PlayerActions) and, for the dressed avatar, starts the authored clip whose
    // duration replaces the procedural one, as the Babylon.js game does through BeginPlayerAction.
    private ActionClip? BeginAction(string name) =>
        BrowserExports.BeginPlayerAction(name, "", _playerSkin is not null) is { Length: > 0 } json
            ? System.Text.Json.JsonSerializer.Deserialize(json, PlayerActionJson.Default.ActionClip) : null;

    // After the player's character frame: sends the markers the action crossed and ends it when the clip is over.
    private void AdvanceAction(double[] frame)
    {
        _armMin = Math.Min(_armMin, frame[11]);
        if (_action is not { } clip) return;
        double previous = frame[15], progress = frame[16];
        _actionElapsed = frame[14];
        if (clip.Markers.Length > 0 && progress > previous)
        {
            foreach (var index in BrowserExports.CrossedAnimationMarks(previous, progress, false, Array.ConvertAll(clip.Markers, marker => marker.Time)))
            {
                var mark = clip.Markers[index];
                _events.Enqueue($"{{\"marker\":{{\"name\":\"{JavaScriptEncoder.Default.Encode(mark.Name)}\",\"payload\":\"{JavaScriptEncoder.Default.Encode(mark.Payload)}\",\"target\":{_actionTarget}}}}}");
                MarkerCount++;
            }
        }
        if (progress >= 1) (_action, _actionX, _actionZ) = (null, double.NaN, double.NaN);
    }
}
