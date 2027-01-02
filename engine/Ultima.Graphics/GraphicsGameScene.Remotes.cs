using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Other players from the live session. The engine lists them, keeps their bodies (WorldRemoteLayer) and eases each avatar
    // toward its last pose; the wanderer model is the body, a stand-in body until it arrives (GraphicsGameScene.Characters).
    private WorldRemoteLayer<Node>? _remoteLayer;
    private WorldRemoteLayer<Node> Remotes => _remoteLayer ??= new(_playerSession, DrawRemote,
        (serial, name) => NameLabels.Set(serial, name), DropRemote);

    /// <summary>The player's pose in engine coordinates, reported to the live session.</summary>
    internal double[] Pose => [_sim.X, _sim.Z, _sim.Yaw];

    /// <summary>Remote players drawn, for the measurement probe.</summary>
    internal int RemoteCount => Remotes.Count;

    /// <summary>Applies remote player updates (JSON array of {op: "add"|"remove"|"pose", id, name, x, z, yaw}).</summary>
    internal void ApplyRemotes(string json) => Remotes.Apply(WorldRemoteUpdate.Read(json), _world.Ground);

    private Node DrawRemote(string id, (double X, double Y, double Z) place)
    {
        var node = RemoteBody(id);
        node.Translation = ToGraphics(place.X, place.Y, place.Z);
        return node;
    }

    private void DropRemote(int serial, Node node)
    {
        _rigs.Remove(node);
        NameLabels.Remove(serial);
        CastTasks.Remove(serial);
        Scene.Nodes.Remove(node);
    }

    private void MoveRemotes(double delta)
    {
        if (Remotes.Count == 0) return;
        var frame = _world.Cast.Advance(_playerSession.RemoteAvatars!, delta).Tick(delta, _sim.X, _sim.Z);
        for (var i = 0; i < PlayerRemoteRow.Count(frame); i++)
        {
            var row = new PlayerRemoteRow(frame, i);
            if (Remotes.Find(row.Serial) is not { } node) continue;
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
