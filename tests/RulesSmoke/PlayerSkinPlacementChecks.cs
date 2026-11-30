using Ultima.Terrain;

internal static class PlayerSkinPlacementChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var output = new double[PlayerSkinPlacement.OutputSize];
        var cloth = new double[10];
        // Posture: elevation, crouch, prone, sit, tuck, crawl, fall yaw.
        PlayerSkinPlacement.Apply([0, 0, 0, 0, 0, 0, 0], 0, 0, .05, 1, 1.8, [1, 1, .1, .2, .3], cloth, output);
        check("A standing avatar follows the ground with its feet and carries the authored pelvis travel",
            output[3] == 1 && output[4] == 0 && output[6] == -.05 && output[0] == .1 && output[1] == .2 && output[2] == .3);

        PlayerSkinPlacement.Apply([0, 0, 0, 0, 0, 0, 0], 0, 0, .05, 1, 0.9, [1, 1, .1, .2, .3], cloth, output);
        check("Pelvis travel scales with the avatar's height", Math.Abs(output[0] - .05) < 1e-12);

        PlayerSkinPlacement.Apply([0, 0, 1, 0, 0, 0, .7], .2, .1, .05, 1, 1.8, [0, 0, 0, 0, 0], cloth, output);
        check("Lying flat turns the body face up along the fall yaw and leaves the feet alone",
            output[3] == 0 && output[4] == 1 && Math.Abs(output[5] + Math.PI / 2) < 1e-12 && Math.Abs(output[7] - .7) < 1e-12 &&
            output[8] == 1 && output[6] == -.05);

        cloth[1] = .4; cloth[2] = -.3; cloth[3] = .2;
        PlayerSkinPlacement.Apply([0, 0, 0, 0, 0, 0, 0], 0, 0, .05, 1, 1.8, [0, 0, 0, 0, 0], cloth, output);
        var free = output.AsSpan(PlayerSkinPlacement.Fabric, 7).ToArray();
        PlayerSkinPlacement.Apply([0, 0, 0, 1, 0, 0, 0], 0, 0, .05, 1, 1.8, [0, 0, 0, 0, 0], cloth, output);
        var seated = output.AsSpan(PlayerSkinPlacement.Fabric, 7).ToArray();
        check("Garment morphs follow the cloth channels and a seated pose damps them to a fifth",
            free is [0, 0, .4, .3, 0, .2, 0] && Math.Abs(seated[2] - .08) < 1e-12 && Math.Abs(seated[5] - .04) < 1e-12);
    }
}
