using System.Text;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Player actions on this scene: collecting soil with a click plays the engine's dig clip (PlayerActions), the
    // body bends and reaches through the character frame, and the clip's markers go to the page, which collects on
    // the hit. Events wait in a queue the host drains (GraphicsEvents). Scattered objects and placements are gathered the same way.
    private readonly Queue<string> _events = new();
    private string _actionTarget = WorldCollectTarget.None;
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

    // A click in collect mode at an engine-space point: refuses with the engine's reason, digs or gathers. A new action
    // replaces one still playing, as in the Babylon.js game (a quick second dig is not lost).
    private void Collect(WorldCollectPick pick, double x, double y, double z)
    {
        var (started, refusal) = _playerSession.Collect(_sim, _world.Ground, pick.Action, x, y, z,
            pick.IsCollected(_garden.Scatters.Collected), _held is not null, _playerSkin is not null);
        if (refusal is not null) Notice(refusal);
        if (started) _actionTarget = pick.Target(_world.Ground, x, y, z);
    }

    /// <summary>
    /// The resources the world already gave (JSON array of {id, kind, x, z}): collected objects leave the scene and
    /// collected soil leaves a pit in the ground. Collected water gives the painted ground its own color back.
    /// </summary>
    internal void SetCollected(string json)
    {
        if (WorldCollected.Apply(json, _world.Ground, _garden.Scatters.Collected) is not { } brushes) return;
        CutScenery();
        HideCollectedPlacements();
        if (brushes.Length > 0) RepaintGround(brushes);
    }

    // After the player's character frame: sends the markers the action crossed.
    private void AdvanceAction(double[] frame)
    {
        _armMin = Math.Min(_armMin, frame[11]);
        foreach (var mark in _playerSession.Action.Advance(frame[14], frame[15], frame[16]))
        {
            _events.Enqueue(WorldCollectTarget.Marker(mark.Name, mark.Payload, _actionTarget));
            MarkerCount++;
        }
    }
}
