namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // How far the camera may sit from a target (engine coordinates) along an offset, in the world shown now.
    private double CameraReach(double x, double y, double z, double offsetX, double offsetY, double offsetZ, double length)
        => WorldCameraReach.Allowed(_world.Ground, _garden.Obstacles, _interior is null ? null : _interiorSolids,
            _camera.Floor, _playerSession.Body.KneeHeight, x, y, z, offsetX, offsetY, offsetZ, length);
}
