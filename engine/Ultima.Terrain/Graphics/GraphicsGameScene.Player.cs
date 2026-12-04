using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // MeshBuilder.Capsule has its pivot at the base, so a body stands on the ground with the game's 3 cm foot gap.
    private const double StandGap = .03;
    private Node? _player;
    private double _x, _z, _yaw, _feet = double.NaN;
    private double _jumpHeight;

    private bool PlayerCanJump => _interior is not { Walk: null } && _player is not null && _rigs.ContainsKey(_player);
    private double PlayerHeightOnGround => double.IsFinite(_feet) ? _feet : BrowserExports.Height(_x, _z) + StandGap;
    private double PlayerRenderedHeight => PlayerHeightOnGround + _jumpHeight;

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
        _player.Translation = ToGraphics(_x, PlayerRenderedHeight, _z);
        _player.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-_yaw);
    }

    // The engine resolves acceleration, collision and the body yaw from the keys and the camera direction.
    private void MovePlayer(double delta)
    {
        if (delta <= 0 || _interior is { Walk: null }) return;
        // One input frame from the engine: keys, touch sticks and gamepad already combined.
        BrowserExports.ReadPlayerInput().CopyTo(_input, 0);
        var moving = !_frozen && (_input[0] != 0 || _input[1] != 0 || _input[2] != 0 || _input[3] != 0);
        var (forwardX, forwardZ) = moving ? CameraForward() : (0, 0);
        // With tunnels in the world the engine needs the body's own height to tell the gallery from the roof above it.
        var tunnels = BrowserExports.WorldEditState()[1] != 0;
        var bodyY = PlayerHeightOnGround;
        var result = BrowserExports.MovePlayer(_x, bodyY, _z, _yaw, forwardX, forwardZ, _frozen ? 0 : _input[0],
            _frozen ? 0 : _input[1], _frozen ? 0 : _input[2], _frozen ? 0 : _input[3], _input[6] != 0, delta, tunnels);
        (_velocityX, _velocityZ) = ((result[0] - _x) / delta, (result[1] - _z) / delta);
        (_x, _z, _yaw) = (result[0], result[1], result[2]);
        // With a rigged body, the engine's character frame gives the gait, the arm swing and the feet height.
        if (_player is not null && _rigs.TryGetValue(_player, out var rig))
        {
            var (partnerX, partnerZ) = PartnerPosition();
            var listening = double.IsFinite(partnerX);
            // In a conversation the engine (PlayerFacing) turns the player to the partner.
            _yaw = BrowserExports.CharacterFacingYaw(_yaw, _x, _z, listening, partnerX, partnerZ, _actionX, _actionZ, result[3], delta);
            var frame = BrowserExports.AnimateCharacter(_x, bodyY, _z, _yaw, rig.Phase, rig.Weight, rig.Clock, rig.Speech, _actionElapsed,
                _action?.Duration ?? 0, result[3], delta, _player.Name.Length, listening, _frozen, _action?.Bend ?? 0, _action?.Reach ?? 0, true, true, tunnels);
            AdvancePlayerJump(frame, bodyY, delta, tunnels);
            _feet = PoseBody(rig, frame, true, _playerSkin is not null);
            // Crouching, lying, sitting and the other postures blend into the rig after the gait.
            if (_playerSkin is not null) rig.Posture(_posture);
            AdvanceAction(frame);
        }
        PlacePlayer();
        if (_interior is not null) BrowserExports.SetPlayerPosition(_x, PlayerRenderedHeight, _z);
    }

    // Horizontal view direction of the camera, in engine (left-handed) coordinates.
    private (double X, double Z) CameraForward()
    {
        if (_renderer is null) return (0, 1);
        var forward = _renderer.Camera.Target - _renderer.Camera.Position;
        return (forward.X, -forward.Z);
    }

}
