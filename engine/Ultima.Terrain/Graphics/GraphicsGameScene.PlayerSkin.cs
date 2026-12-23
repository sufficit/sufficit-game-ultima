using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The player's dressed avatar: the verified Innerscene skeleton the office cast wears (GraphicsCastSkin), driven
    // by the player's own rig, in the outfit the engine picks for the player's identity and with the complexion and
    // hair of the player's body. Until the file arrives the procedural body shows, as in the Babylon.js game.
    private GraphicsCastSkin? _playerSkin;
    private bool _playerSkinTried;
    private GraphicsPlayerFeet? _playerFeet;
    private GraphicsPlayerPoses? _playerPoses;
    private GraphicsPlayerFingers? _playerFingers;
    private GraphicsPlayerRest? _playerRest;
    // The engine's posture frame of this frame (AdvancePlayerPosture) and the player's ground velocity.
    private readonly double[] _posture = new double[PlayerPosture.ChannelCount];
    private double _velocityX, _velocityZ;
    private string _playerIdentity = "";

    /// <summary>"loading", "ready" or "error", as the Babylon.js game reports its skinned avatar.</summary>
    internal string PlayerSkinState => _playerSkin is not null ? "ready" : _playerSkinTried ? "error" : "loading";

    /// <summary>The player's stable identity (uuid), which chooses the outfit.</summary>
    internal void SetIdentity(string identity)
    {
        _playerIdentity = identity.Trim().Trim('"');
        ResetPlayerSkin();
    }

    // A new rig (the villager model or another body profile) wears the avatar again.
    private void ResetPlayerSkin() => (_playerSkin, _playerFeet, _playerPoses, _playerScarf, _playerFingers, _playerRest, _playerSkinTried) = (null, null, null, null, null, null, false);

    // Each frame after the player's pose: attaches the avatar once the rig and the file are there, then follows the rig.
    private void PosePlayerSkin(double delta)
    {
        if (_player is null || !_rigs.TryGetValue(_player, out var rig)) return;
        var asset = PlayerSkinAsset();
        if (!_playerSkinTried && asset.IsCompleted)
        {
            _playerSkinTried = true;
            if (asset is { IsCompletedSuccessfully: true, Result: { } template })
            {
                var colors = PlayerOutfit.CastColors(_playerIdentity);
                (colors[3], colors[4]) = (Rgb(_packet.Body.Skin), Rgb(_packet.Body.Hair));
                _playerSkin = GraphicsCastSkin.Attach(template, rig, colors, _playerIdentity, (float)_packet.Body.Height, rig.SkinDrivers());
                // The dressed avatar walks with the natural gait, as when the Babylon.js game binds it.
                if (_playerSkin is not null)
                {
                    BrowserExports.UseNaturalGait();
                    _playerFeet = GraphicsPlayerFeet.Bind(rig.Root, _playerSkin.Visual, rig, _packet.Body.FloorOffset);
                    _playerPoses = new GraphicsPlayerPoses(_playerSkin);
                    _playerFingers = GraphicsPlayerFingers.Bind(rig.Root, _playerSkin.Visual);
                    _playerRest = GraphicsPlayerRest.Bind(rig.Root, _playerSkin.Visual);
                    DressPlayer(rig);
                }
            }
        }
        // Lowered by the body's floor offset so the soles meet the ground, and swayed with the gait.
        if (_playerSkin is null) return;
        var body = _packet.Body;
        // The engine places the avatar for the posture (PlayerSkinPlacement): [elevation, crouch, prone, sit, tuck,
        // crawl, fall yaw] in, offsets, the foot-alignment flag and the lying pitch and yaw out.
        // The hips hang from the standing height, foot gap included, as in the Babylon.js game: measured from the bare
        // floor they sat 3 cm low and the knees stayed bent.
        var support = PlayerStandingHeight;
        double[] posture = [_posture[1], _posture[2], _posture[3], _posture[4], _posture[6], _posture[7], _posture[8]];
        var cloth = BrowserExports.AdvancePlayerOutfit(_velocityX, _velocityZ, _light[WorldLighting.Wind], _yaw, rig.Phase, delta, 0);
        // Authored poses (dance, gestures, actions) advance with the player's action, if one is playing.
        _playerPoses?.Advance(delta, _action is { Duration: > 0 } action ? Math.Clamp(_actionElapsed / action.Duration, 0, 1) : -1);
        var placed = BrowserExports.PlaceSkin(posture, support, PlayerRenderedHeight, body.FloorOffset, body.Height / 1.6803, body.Height,
            _playerPoses?.Placement() ?? new double[5], cloth);
        // The skeleton is retargeted upright (last frame's lying pitch would otherwise be cancelled joint by joint),
        // at the gait's sway and the authored pelvis travel; a low posture tilts the whole body afterwards.
        _playerSkin.Place(0, 0, 0, 0, 0);
        _playerRest?.Reset();
        var posing = _playerPoses is { Weight: > 0 } or { LegWeight: > 0 } ? _playerPoses : null;
        _playerSkin.Update(default, placed[2], (float)(body.FloorOffset - placed[1]), (float)(rig.SkinSway + placed[0]), posing is null ? null : posing.Pose);
        // Authored poses can swing an arm through the torso; the engine corrects it.
        if (posing is { Weight: > 0 }) GraphicsPlayerArms.Clear(_playerSkin);
        _playerFingers?.Curl(rig.FingerAngles);
        // The feet follow the rig's foot targets on the floor the player stands on, unless the posture lays the body down.
        if (placed[3] > 0) _playerFeet?.Align(PlayerRenderedHeight, support + posture[0] - posture[1], rig.Weight, delta, _yaw);
        // A clip that poses the legs does so after the ground solve, parents first.
        if (posing is { LegWeight: > 0 })
            foreach (var bone in GraphicsPlayerPoses.LegBones) _playerSkin.Turn(bone, posing.PoseLeg);
        if (placed[4] > 0)
        {
            _playerSkin.Place(rig.SkinSway + placed[0], placed[6], placed[2], placed[5], placed[7]);
            // Lying on the back, the engine fits the spine, head and hands to the floor.
            _playerRest?.Apply(placed[8], support - StandGap + posture[0], placed[7], _yaw);
        }
        WearGarments(placed, cloth, support);
    }

    private static int Rgb(BodyColor color) =>
        ((int)Math.Round(Math.Clamp(color.Red, 0, 1) * 255) << 16) | ((int)Math.Round(Math.Clamp(color.Green, 0, 1) * 255) << 8) |
        (int)Math.Round(Math.Clamp(color.Blue, 0, 1) * 255);
}
