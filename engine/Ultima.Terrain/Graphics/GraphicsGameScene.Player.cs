using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);
    // MeshBuilder.Capsule has its pivot at the base, so a body stands on the ground with the game's 3 cm foot gap.
    private const double StandGap = .03;
    private Node? _player;
    private double _x, _z, _yaw, _feet = double.NaN;

    /// <summary>Key state by <c>KeyboardEvent.code</c>.</summary>
    internal void Key(string code, bool down)
    {
        if (down) _keys.Add(code);
        else _keys.Remove(code);
    }

    // A capsule stands for the player until the villager model arrives (GraphicsGameScene.Characters).
    private void AddPlayer(Scene scene)
    {
        var material = new Material { Name = "player", BaseColorFactor = new Vector4(.78f, .46f, .22f, 1), MetallicFactor = 0, RoughnessFactor = .6f };
        scene.Materials.Add(material);
        var mesh = MeshBuilder.ToMesh("player", MeshBuilder.Capsule(.28f, 1.7f, material: material));
        scene.Meshes.Add(mesh);
        _player = scene.Add(new Node("player") { Mesh = mesh });
        PlacePlayer();
    }

    private void PlacePlayer()
    {
        if (_player is null) return;
        _player.Translation = ToGraphics(_x, double.IsFinite(_feet) ? _feet : BrowserExports.Height(_x, _z) + StandGap, _z);
        _player.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-_yaw);
    }

    // The engine resolves acceleration, collision and the body yaw from the keys and the camera direction.
    private void MovePlayer(double delta)
    {
        if (delta <= 0) return;
        var keyX = _frozen ? 0 : (Held("KeyD") ? 1 : 0) - (Held("KeyA") ? 1 : 0);
        var keyZ = _frozen ? 0 : (Held("KeyW") ? 1 : 0) - (Held("KeyS") ? 1 : 0);
        var (forwardX, forwardZ) = CameraForward();
        var result = BrowserExports.MovePlayer(_x, BrowserExports.Height(_x, _z), _z, _yaw, forwardX, forwardZ, keyX, keyZ, 0, 0,
            Held("ShiftLeft") || Held("ShiftRight"), delta, false);
        (_x, _z, _yaw) = (result[0], result[1], result[2]);
        // With a rigged body, the engine's character frame gives the gait, the arm swing and the feet height.
        if (_player is not null && _rigs.TryGetValue(_player, out var rig))
        {
            var y = double.IsFinite(_feet) ? _feet : BrowserExports.Height(_x, _z) + StandGap;
            var (partnerX, partnerZ) = PartnerPosition();
            var listening = double.IsFinite(partnerX);
            // In a conversation the engine (PlayerFacing) turns the player to the partner.
            _yaw = BrowserExports.CharacterFacingYaw(_yaw, _x, _z, listening, partnerX, partnerZ, _actionX, _actionZ, result[3], delta);
            var frame = BrowserExports.AnimateCharacter(_x, y, _z, _yaw, rig.Phase, rig.Weight, rig.Clock, rig.Speech, _actionElapsed,
                _action?.Duration ?? 0, result[3], delta, _player.Name.Length, listening, _frozen, _action?.Bend ?? 0, _action?.Reach ?? 0, true, true, false);
            _feet = PoseBody(rig, frame, true);
            AdvanceAction(frame);
        }
        PlacePlayer();
    }

    // Horizontal view direction of the camera, in engine (left-handed) coordinates.
    private (double X, double Z) CameraForward()
    {
        if (_renderer is null) return (0, 1);
        var forward = _renderer.Camera.Target - _renderer.Camera.Position;
        return (forward.X, -forward.Z);
    }

    private bool Held(string code) => _keys.Contains(code);
}
