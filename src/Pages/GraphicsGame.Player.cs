using System.Numerics;
using Microsoft.AspNetCore.Components.Web;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;
using Ultima.Terrain;

namespace Ultima.Pages;

public partial class GraphicsGame
{
    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);
    private Node? _player;
    private double _x, _z, _yaw;

    // A capsule stands for the player until checkpoint 5 brings the skinned character.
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
        _player.Translation = ToGraphics(_x, BrowserExports.Height(_x, _z) + .85, _z);
        _player.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-_yaw);
    }

    // The engine resolves acceleration, collision and the body yaw from the keys and the camera direction.
    private void MovePlayer(double delta)
    {
        if (delta <= 0) return;
        var keyX = (Held("KeyD") ? 1 : 0) - (Held("KeyA") ? 1 : 0);
        var keyZ = (Held("KeyW") ? 1 : 0) - (Held("KeyS") ? 1 : 0);
        var (forwardX, forwardZ) = CameraForward();
        var y = BrowserExports.Height(_x, _z);
        var result = BrowserExports.MovePlayer(_x, y, _z, _yaw, forwardX, forwardZ, keyX, keyZ, 0, 0,
            Held("ShiftLeft") || Held("ShiftRight"), delta, false);
        (_x, _z, _yaw) = (result[0], result[1], result[2]);
        PlacePlayer();
    }

    // Horizontal view direction of the orbit camera, in engine (left-handed) coordinates.
    private (double X, double Z) CameraForward()
    {
        if (_renderer is null) return (0, 1);
        var camera = _renderer.Camera;
        var forward = camera.Target - camera.Position;
        return (forward.X, -forward.Z);
    }

    // The orbit target follows the player; the view's own drag and wheel turn and zoom around it.
    private void FollowPlayer(bool reset)
    {
        if (_renderer is null) return;
        var camera = _renderer.Camera;
        camera.Target = ToGraphics(_x, BrowserExports.Height(_x, _z) + 1.2, _z);
        if (!reset) return;
        camera.Radius = 6;
        camera.Alpha = MathF.PI / 2;
        camera.Beta = 1.25f;
        camera.Far = 400;
    }

    private bool Held(string code) => _keys.Contains(code);

    private void KeyDown(KeyboardEventArgs e) => _keys.Add(e.Code);

    private void KeyUp(KeyboardEventArgs e) => _keys.Remove(e.Code);
}
