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
    private double PlayerHeightOnGround => _sim.HeightOnGround(_groundHeight);
    private double PlayerRenderedHeight => PlayerHeightOnGround + _sim.JumpHeight;

    // A stand-in humanoid stands for the player from the first frame, on the player's own measurements and in the
    // villager's colours (GraphicsStandIn); the verified villager package gives it a new body when it arrives
    // (GraphicsGameScene.Characters).
    private void AddPlayer(Scene scene)
    {
        var rig = new GraphicsCharacterRig(PlayerName, StandInModel(GraphicsStandIn.Villager(_packet.Body)), _packet.Body, _packet.Anatomy);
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

    // One delegate for the scene's life, so a frame reserves no memory.
    private Action? _dragResolved;
    private double _frameDelta;

    // The player is still at the old place here, which the effects of the load measure from.
    private void ShowResolvedDrag()
    {
        ShowDrag();
        FeelDrag(_frameDelta);
    }

    // The engine resolves acceleration, collision and the body yaw from the keys and the camera direction.
    private void MovePlayer(double delta)
    {
        if (delta <= 0 || _interior is { Walk: null }) return;
        // One input frame from the engine: keys, touch sticks and gamepad already combined.
        _playerSession.Input.Read(_sim.Input);
        var moving = _sim.Moving;
        var (forwardX, forwardZ) = moving ? (_camera.ForwardX, _camera.ForwardZ) : (0, 0);
        // With tunnels in the world the engine needs the body's own height to tell the gallery from the roof above it.
        var tunnels = _world.Ground.Edits.HasTunnels;
        var solids = SolidsAroundDrag();
        // With a rigged body, the engine's character frame gives the gait, the arm swing and the feet height.
        var rig = _player is not null ? _rigs.GetValueOrDefault(_player) : null;
        PlayerBodyStep? step = null;
        if (rig is not null)
        {
            var (partnerX, partnerZ) = _talk.Place(_companion);
            var action = _playerSession.Action;
            step = new(rig.Phase, rig.Weight, rig.Clock, rig.Speech, PlayerName.Length,
                partnerX, partnerZ, action.X, action.Z, action.Elapsed, action.Clip?.Duration ?? 0, action.Clip?.Bend ?? 0, action.Clip?.Reach ?? 0);
        }
        _frameDelta = delta;
        var frame = _playerSession.AdvanceFrame(_world.Ground, _sim, _held?.Drag, step, forwardX, forwardZ, delta, tunnels, solids,
            _dragResolved ??= ShowResolvedDrag);
        if (rig is not null && frame is not null)
        {
            rig.Pose(frame, true, _playerSkin is not null);
            // Crouching, lying, sitting and the other postures blend into the rig after the gait.
            if (_playerSkin is not null) rig.Posture(_sim.Posture);
            PoseCarry(rig, delta);
            AdvanceAction(frame);
        }
        PlacePlayer();
        if (_interior is not null) _playerSession.Characters.Set(PlayerCharacterSpace.Player, _sim.X, PlayerRenderedHeight, _sim.Z);
    }
}
