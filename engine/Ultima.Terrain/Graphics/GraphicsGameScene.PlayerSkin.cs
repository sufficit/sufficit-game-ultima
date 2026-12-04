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
    private void ResetPlayerSkin() => (_playerSkin, _playerFeet, _playerSkinTried) = (null, null, false);

    // Each frame after the player's pose: attaches the avatar once the rig and the file are there, then follows the rig.
    private void PosePlayerSkin(double delta)
    {
        if (_player is null || !_rigs.TryGetValue(_player, out var rig)) return;
        _castSkinAsset ??= LoadCastSkinAsync();
        if (!_playerSkinTried && _castSkinAsset.IsCompleted)
        {
            _playerSkinTried = true;
            if (_castSkinAsset is { IsCompletedSuccessfully: true, Result: { } template })
            {
                var colors = PlayerOutfit.CastColors(_playerIdentity);
                (colors[3], colors[4]) = (Rgb(_packet.Body.Skin), Rgb(_packet.Body.Hair));
                _playerSkin = GraphicsCastSkin.Attach(template, rig, colors, _playerIdentity, (float)_packet.Body.Height, rig.SkinDrivers());
                // The dressed avatar walks with the natural gait, as when the Babylon.js game binds it.
                if (_playerSkin is not null)
                {
                    BrowserExports.UseNaturalGait();
                    _playerFeet = GraphicsPlayerFeet.Bind(rig.Root, _playerSkin.Visual, rig);
                }
            }
        }
        // Lowered by the body's floor offset so the soles meet the ground, and swayed with the gait.
        if (_playerSkin is null) return;
        _playerSkin.Update(default, 0, (float)_packet.Body.FloorOffset, (float)rig.SkinSway);
        // The feet follow the rig's foot targets on the floor the player stands on.
        _playerFeet?.Align(PlayerRenderedHeight, PlayerHeightOnGround - _packet.Body.FloorOffset, rig.Weight, delta, _yaw);
    }

    private static int Rgb(BodyColor color) =>
        ((int)Math.Round(Math.Clamp(color.Red, 0, 1) * 255) << 16) | ((int)Math.Round(Math.Clamp(color.Green, 0, 1) * 255) << 8) |
        (int)Math.Round(Math.Clamp(color.Blue, 0, 1) * 255);
}
