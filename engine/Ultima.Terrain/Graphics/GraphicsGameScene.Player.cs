using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const double StandGap = PlayerSimulation.StandGap;
    // The player's state belongs to the engine; the scene reads it to draw.
    private readonly PlayerSimulation _sim = new();
    private Node? _player;

    private bool PlayerCanJump => _interior is not { Walk: null } && _player is not null && _rigs.ContainsKey(_player);
    private double PlayerHeightOnGround => _sim.HeightOnGround(BrowserExports.Height);
    private double PlayerRenderedHeight => PlayerHeightOnGround + _sim.JumpHeight;

    // A stand-in humanoid stands for the player from the first frame, on the player's own measurements and in the
    // villager's colours (GraphicsStandIn); the verified villager package gives it a new body when it arrives
    // (GraphicsGameScene.Characters).
    private void AddPlayer(Scene scene)
    {
        var rig = new GraphicsCharacterRig("player", StandInModel(GraphicsStandIn.Villager(_packet.Body)), _packet.Body, _packet.Anatomy);
        _rigs[rig.Root] = rig;
        _player = scene.Add(rig.Root);
        PlacePlayer();
    }

    private void PlacePlayer()
    {
        if (_player is null) return;
        _player.Translation = ToGraphics(_sim.X, PlayerRenderedHeight, _sim.Z);
        _player.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-_sim.Yaw);
    }

    // The engine resolves acceleration, collision and the body yaw from the keys and the camera direction.
    private void MovePlayer(double delta)
    {
        if (delta <= 0 || _interior is { Walk: null }) return;
        // One input frame from the engine: keys, touch sticks and gamepad already combined.
        BrowserExports.ReadPlayerInput().CopyTo(_sim.Input, 0);
        var moving = _sim.Moving;
        var (forwardX, forwardZ) = moving ? CameraForward() : (0, 0);
        // With tunnels in the world the engine needs the body's own height to tell the gallery from the roof above it.
        var tunnels = BrowserExports.WorldHasTunnels();
        var bodyY = PlayerHeightOnGround;
        var result = DragStep(forwardX, forwardZ, delta, tunnels) ?? BrowserExports.MovePlayer(_sim.X, bodyY, _sim.Z, _sim.Yaw, forwardX, forwardZ, _sim.Frozen ? 0 : _sim.Input[0],
            _sim.Frozen ? 0 : _sim.Input[1], _sim.Frozen ? 0 : _sim.Input[2], _sim.Frozen ? 0 : _sim.Input[3], _sim.Input[6] != 0, delta, tunnels);
        _sim.Advance(result[0], result[1], result[2], delta);
        // With a rigged body, the engine's character frame gives the gait, the arm swing and the feet height.
        if (_player is not null && _rigs.TryGetValue(_player, out var rig))
        {
            var (partnerX, partnerZ) = PartnerPosition();
            var listening = double.IsFinite(partnerX);
            // In a conversation the engine (PlayerFacing) turns the player to the partner.
            _sim.Yaw = BrowserExports.CharacterFacingYaw(_sim.Yaw, _sim.X, _sim.Z, listening, partnerX, partnerZ, _actionX, _actionZ, result[3], delta);
            var frame = BrowserExports.AnimateCharacter(_sim.X, bodyY, _sim.Z, _sim.Yaw, rig.Phase, rig.Weight, rig.Clock, rig.Speech, _actionElapsed,
                _action?.Duration ?? 0, result[3], delta, _player.Name.Length, listening, _sim.Frozen, _action?.Bend ?? 0, _action?.Reach ?? 0, true, true, tunnels);
            AdvancePlayerJump(frame, bodyY, delta, tunnels);
            _sim.Feet = PoseBody(rig, frame, true, _playerSkin is not null);
            // Crouching, lying, sitting and the other postures blend into the rig after the gait.
            if (_playerSkin is not null) rig.Posture(_posture);
            PoseCarry(rig, delta);
            AdvanceAction(frame);
        }
        PlacePlayer();
        if (_interior is not null) BrowserExports.SetPlayerPosition(_sim.X, PlayerRenderedHeight, _sim.Z);
    }

    // Horizontal view direction of the camera, in engine (left-handed) coordinates.
    private (double X, double Z) CameraForward()
    {
        if (_renderer is null) return (0, 1);
        var forward = _renderer.Camera.Target - _renderer.Camera.Position;
        return (forward.X, -forward.Z);
    }

}
