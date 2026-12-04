using Microsoft.Playwright;
using static BrowserTest;

internal static partial class CameraViews
{
    private static Task<CameraFrame?> ReadFrameAsync(IPage page, bool ankles = false)
    {
        if (GraphicsRenderer)
            return ReadAsync<CameraFrame?>(page, "() => game.probe('cameraFrame')");

        var worker = MainThread ? null : page.Workers.FirstOrDefault();
        if (!MainThread && worker is null) return Task.FromResult<CameraFrame?>(null);
        return ReadAsync<CameraFrame?>(page, """
            ({ ankles }) => {
                const scene = globalThis.BABYLON?.EngineStore.LastCreatedScene;
                const camera = scene?.activeCamera;
                const player = scene?.getTransformNodeByName('player');
                if (!camera || !player) return null;
                const direction = camera.getForwardRay().direction;
                const visible = player.getChildMeshes().some(mesh => Boolean(mesh.layerMask & camera.layerMask));
                const lateral = side => {
                    const ankle = scene.getTransformNodeByName('player-ankle-' + side);
                    if (!ankle) return null;
                    ankle.computeWorldMatrix(true);
                    const foot = ankle.getAbsolutePosition();
                    return (foot.x - player.position.x) * Math.cos(player.rotation.y) -
                        (foot.z - player.position.z) * Math.sin(player.rotation.y);
                };
                return { visible, x: player.position.x, y: player.position.y, z: player.position.z,
                    heading: player.rotation.y, eyeX: camera.position.x, eyeY: camera.position.y, eyeZ: camera.position.z,
                    yaw: Math.atan2(direction.x, direction.z), vertical: direction.y,
                    left: ankles ? lateral('left') : null, right: ankles ? lateral('right') : null };
            }
            """, new { ankles }, worker);
    }
}
