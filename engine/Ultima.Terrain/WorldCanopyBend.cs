namespace Ultima.Terrain;

// Wind bend of tree and shrub instances (moved from game-canopy.js): the local flow eases toward the wind with a
// tanh drag, the fine flutter fades with distance while the overall bend stays, and the flutter phase advances
// faster in stronger wind. Trunks and roots keep their transforms; only the instanced bend changes.
internal static class WorldCanopyBend
{
    internal const int Stride = 10;

    /// <summary>
    /// Advances each instance in place. Layout per instance: [east, north, yaw, x, z, bend x, bend z, phase, flutter,
    /// updated at]; east and north are the local wind in m/s, updated at is 0 before the first update.
    /// </summary>
    internal static void Advance(Span<double> states, double now, double step, double eyeX, double eyeZ, double detailRange)
    {
        for (var i = 0; i + Stride <= states.Length; i += Stride)
        {
            var s = states.Slice(i, Stride);
            var elapsed = s[9] != 0 ? Math.Min(.30, now - s[9]) : step;
            s[9] = now;
            var response = 1 - Math.Exp(-elapsed * 9);
            double sin = Math.Sin(s[2]), cos = Math.Cos(s[2]);
            double east = s[0], north = s[1];
            var speed = Math.Sqrt(east * east + north * north);
            var drag = speed > 0 ? Math.Tanh(speed / 5) / speed : 0;
            var localX = (east * cos - north * sin) * drag;
            var localZ = (east * sin + north * cos) * drag;
            s[5] += (localX - s[5]) * response;
            s[6] += (localZ - s[6]) * response;
            // Keep the overall bend at distance while the fine flutter fades.
            var distance = Math.Sqrt((s[3] - eyeX) * (s[3] - eyeX) + (s[4] - eyeZ) * (s[4] - eyeZ));
            var t = Math.Clamp((detailRange - distance) / (detailRange * .35), 0, 1);
            s[8] = t * t * (3 - 2 * t);
            if (s[8] != 0) s[7] = (s[7] + elapsed * (3 + Math.Sqrt(s[5] * s[5] + s[6] * s[6]) * 8)) % (2 * Math.PI);
        }
    }
}
