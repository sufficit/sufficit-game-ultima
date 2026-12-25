using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The avatar's eye image, decoded by the browser (js/graphics-eye-image.js); the iris takes the body's eye colour.
    private byte[]? _eyePixels;
    private bool _eyesApplied;

    /// <summary>Keeps the decoded eye image (square RGBA) for this avatar and the next ones.</summary>
    internal void UseEyeImage(byte[] rgba)
    {
        var side = (int)Math.Sqrt(rgba.Length / 4);
        if (side == 0 || side * side * 4 != rgba.Length) return;
        (_eyePixels, _eyesApplied) = (rgba, false);
    }

    // Once per avatar, when both the avatar and the image are here.
    private void PaintEyes()
    {
        if (_eyesApplied || _playerSkin is null || _eyePixels is not { } source) return;
        var pixels = source.ToArray();
        GraphicsIris.Tint(pixels, _packet.Body.Eyes);
        var side = (int)Math.Sqrt(pixels.Length / 4);
        _playerSkin.UseEyeImage(Image.FromPixels(side, side, pixels, name: "avatar-eyes-tinted"));
        _eyesApplied = true;
    }
}
