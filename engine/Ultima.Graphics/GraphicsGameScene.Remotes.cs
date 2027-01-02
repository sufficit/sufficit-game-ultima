using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Other players from the live session. The engine (PlayerSession) lists them and eases each avatar toward its last pose;
    // the wanderer model is the body, a stand-in body until it arrives (GraphicsGameScene.Characters).
    private readonly Dictionary<string, (int Serial, Node Node)> _remotes = new(StringComparer.Ordinal);
    private readonly Dictionary<int, Node> _remoteNodes = [];

    /// <summary>The player's pose in engine coordinates, reported to the live session.</summary>
    internal double[] Pose => [_sim.X, _sim.Z, _sim.Yaw];

    /// <summary>Remote players drawn, for the measurement probe.</summary>
    internal int RemoteCount => _remotes.Count;

    /// <summary>Applies remote player updates (JSON array of {op: "add"|"remove"|"pose", id, name, x, z, yaw}).</summary>
    internal void ApplyRemotes(string json)
    {
        foreach (var update in WorldRemoteUpdate.Read(json))
        {
            if (update.Op == "remove")
            {
                RemoveRemote(update.Id);
                continue;
            }
            AddRemote(update.Id, update.Name);
            if (update.Op == "pose") _playerSession.MoveRemote(update);
        }
    }

    private void AddRemote(string id, string? name)
    {
        if (_playerSession.JoinRemote(id, name, _world.Ground) is not { } place) return;
        var node = RemoteBody(id);
        node.Translation = ToGraphics(place.X, place.Y, place.Z);
        _remotes[id] = (place.Serial, node);
        _remoteNodes[place.Serial] = node;
        NameLabels.Set(place.Serial, name);
    }

    private void RemoveRemote(string id)
    {
        if (!_playerSession.LeaveRemote(id) || !_remotes.Remove(id, out var remote)) return;
        _remoteNodes.Remove(remote.Serial);
        _rigs.Remove(remote.Node);
        NameLabels.Remove(remote.Serial);
        CastTasks.Remove(remote.Serial);
        Scene.Nodes.Remove(remote.Node);
    }

    private void MoveRemotes(double delta)
    {
        if (_remotes.Count == 0) return;
        var frame = _world.Cast.Advance(_playerSession.RemoteAvatars!, delta).Tick(delta, _sim.X, _sim.Z);
        for (var i = 0; i < PlayerRemoteRow.Count(frame); i++)
        {
            var row = new PlayerRemoteRow(frame, i);
            if (!_remoteNodes.TryGetValue(row.Serial, out var node)) continue;
            double x = row.X, z = row.Z, yaw = row.Yaw;
            node.Translation = ToGraphics(x, row.Y, z);
            node.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-yaw);
            if (!row.PoseReady || !_rigs.TryGetValue(node, out var rig)) continue;
            rig.Legs(row.Legs);
            rig.Upper(row.TorsoX, 0, row.TorsoZ, row.HeadX, 0, row.Blink, 1, 1, 0, row.LeftArm, row.RightArm);
            PoseCast(row.Serial, rig, x, z, yaw, delta);
        }
    }
}
