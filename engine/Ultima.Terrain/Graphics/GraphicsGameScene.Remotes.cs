using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Other players from the live session. The engine (PlayerRemoteAvatars) eases each avatar toward its last pose;
    // the wanderer model is the body, a capsule until it arrives (GraphicsGameScene.Characters).
    private const int RemoteStride = 18;
    private readonly Dictionary<string, (int Serial, Node Node)> _remotes = new(StringComparer.Ordinal);
    private readonly Dictionary<int, Node> _remoteNodes = [];
    private readonly Material _remoteMaterial = new() { Name = "remote", BaseColorFactor = new(.66f, .30f, .82f, 1), MetallicFactor = 0, RoughnessFactor = .6f };
    private int _remoteSerial;

    /// <summary>The player's pose in engine coordinates, reported to the live session.</summary>
    internal double[] Pose => [_x, _z, _yaw];

    /// <summary>Remote players drawn, for the measurement probe.</summary>
    internal int RemoteCount => _remotes.Count;

    /// <summary>Applies remote player updates (JSON array of {op: "add"|"remove"|"pose", id, name, x, z, yaw}).</summary>
    internal void ApplyRemotes(string json)
    {
        using var document = JsonDocument.Parse(json);
        foreach (var update in document.RootElement.EnumerateArray())
        {
            if (Text(update, "id") is not { } id) continue;
            switch (Text(update, "op"))
            {
                case "remove":
                    RemoveRemote(id);
                    break;
                case "add":
                    AddRemote(id, Text(update, "name"));
                    break;
                case "pose":
                    AddRemote(id, Text(update, "name"));
                    double x = Number(update, "x"), z = Number(update, "z"), yaw = Number(update, "yaw");
                    BrowserExports.SetRemoteAvatarTarget(_remotes[id].Serial, x, z, double.IsFinite(yaw) ? yaw : 0, double.NaN);
                    break;
            }
        }
    }

    private void AddRemote(string id, string? name)
    {
        if (_remotes.ContainsKey(id)) return;
        var serial = _remoteSerial++;
        var (x, z) = WorldRemoteSpawn.Slot(serial);
        BrowserExports.AddRemoteAvatar(serial, name?.Length ?? 0, x, BrowserExports.Height(x, z) + .03, z, 0);
        var node = RemoteBody(id);
        node.Translation = ToGraphics(x, BrowserExports.Height(x, z) + StandGap, z);
        _remotes[id] = (serial, node);
        _remoteNodes[serial] = node;
        SetLabel(node, name);
    }

    private void RemoveRemote(string id)
    {
        if (!_remotes.Remove(id, out var remote)) return;
        BrowserExports.RemoveRemoteAvatar(remote.Serial);
        _remoteNodes.Remove(remote.Serial);
        _rigs.Remove(remote.Node);
        RemoveLabel(remote.Node);
        Scene.Nodes.Remove(remote.Node);
    }

    private void MoveRemotes(double delta)
    {
        if (_remotes.Count == 0) return;
        var frame = BrowserExports.UpdateRemoteAvatars(delta, _x, _z);
        for (var i = 0; i + 4 < frame.Length; i += RemoteStride)
        {
            if (!_remoteNodes.TryGetValue((int)frame[i], out var node)) continue;
            double x = frame[i + 1], z = frame[i + 3], yaw = frame[i + 4];
            node.Translation = ToGraphics(x, BrowserExports.Height(x, z) + StandGap, z);
            node.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-yaw);
            // Flag 1 (PlayerRemoteAvatars): the pose values of this avatar are ready.
            if (((int)frame[i + 5] & 1) == 0 || !_rigs.TryGetValue(node, out var rig)) continue;
            rig.Legs(frame.AsSpan(i + 12, 6));
            rig.Upper(frame[i + 6], 0, frame[i + 7], frame[i + 8], 0, frame[i + 9], 1, 1, 0, frame[i + 10], frame[i + 11]);
            PoseCast((int)frame[i], rig, x, z, yaw, delta);
        }
    }

    // Avatar positions on the horizontal plane (x, z pairs): the player first, then the remote players. The array is
    // reused between frames and resized only when a player joins or leaves, so the lantern rule reserves no memory
    // per frame.
    private double[] _avatarPositions = [];

    private ReadOnlySpan<double> AvatarPositions()
    {
        if (_avatarPositions.Length != 2 + _remotes.Count * 2) _avatarPositions = new double[2 + _remotes.Count * 2];
        var positions = _avatarPositions;
        (positions[0], positions[1]) = (_x, _z);
        var i = 2;
        foreach (var (_, node) in _remotes.Values)
        {
            positions[i++] = node.Translation.X;
            positions[i++] = -node.Translation.Z;
        }
        return positions;
    }
}
