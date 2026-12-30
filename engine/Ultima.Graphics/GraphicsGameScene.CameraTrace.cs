namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // How far the camera may sit from a target (engine coordinates) along an offset: the nearest blocking mesh, then
    // the ground and tunnel march. The probe reaches one clearance past the eye, as in the Babylon.js game, so a
    // surface is met before the eye crosses it.
    private double CameraReach(double x, double y, double z, double offsetX, double offsetY, double offsetZ, double length)
    {
        var probe = length + PlayerCameraTrace.Clearance;
        var origin = ToGraphics(x, y, z);
        var direction = ToGraphics(offsetX / length, offsetY / length, offsetZ / length);
        var hit = _garden.Obstacles.CameraHit(origin, direction, (float)probe);
        var reach = Math.Min(length, _world.Ground.LimitCamera(x, y, z, offsetX / length, offsetY / length, offsetZ / length,
            probe, Math.Min(probe, hit), _world.Ground.Edits.HasTunnels, _camera.Floor, _playerSession.Body.KneeHeight));
        return _interior is null ? reach : _interiorSolids.CameraReach(x, y, z,
            offsetX / length, offsetY / length, offsetZ / length, reach);
    }
}
