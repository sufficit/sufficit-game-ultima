using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The player's dressed avatar: the verified Innerscene skeleton the office cast wears (GraphicsCastSkin), driven
    // by the player's own rig, in the outfit the engine picks for the player's identity and with the complexion and
    // hair of the player's body. Until the file arrives the procedural body shows, as in the Babylon.js game.
    private GraphicsPlayerAvatar? _playerAvatar;
    private GraphicsCastSkin? _playerSkin => _playerAvatar?.Skin;
    private bool _playerSkinTried;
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
    private void ResetPlayerSkin() => (_playerAvatar, _playerSkinTried) = (null, false);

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
                if (GraphicsCastSkin.Attach(template, rig, colors, _playerIdentity, (float)_packet.Body.Height, rig.SkinDrivers()) is { } skin)
                {
                    _playerAvatar = new(_playerSession, rig, skin, _packet.Body);
                    DressPlayer(rig);
                }
            }
        }
        if (_playerAvatar is null) return;
        _playerPlaced = _playerAvatar.Pose(_sim, PlayerStandingHeight, PlayerRenderedHeight, _light[WorldLighting.Wind],
            _action is { Duration: > 0 } action ? Math.Clamp(_actionElapsed / action.Duration, 0, 1) : -1, delta);
        WearGarments();
    }

    private static int Rgb(BodyColor color) =>
        ((int)Math.Round(Math.Clamp(color.Red, 0, 1) * 255) << 16) | ((int)Math.Round(Math.Clamp(color.Green, 0, 1) * 255) << 8) |
        (int)Math.Round(Math.Clamp(color.Blue, 0, 1) * 255);
}
