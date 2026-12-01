namespace Ultima.Tools;

/// <summary>
/// Tileable normal maps for garment surfaces: the thread pattern of the cloth plus the broad unevenness of
/// worn fabric. One tile covers TileMetres of cloth, so a thread is about two millimetres wide.
/// </summary>
internal static class FabricTexture
{
    internal const double TileMetres = .10;
    private const int Size = 256, Threads = 48;

    internal static byte[] NormalMap(string kind)
    {
        var height = new double[Size * Size];
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
                height[y * Size + x] = Height(kind, (x + .5) / Size, (y + .5) / Size);
        // Slope of one thread height across one thread width, by pattern.
        var strength = kind == "leather" ? 2.2 : 1.6;
        var pixels = new byte[Size * Size * 3];
        for (var y = 0; y < Size; y++)
            for (var x = 0; x < Size; x++)
            {
                double At(int dx, int dy) => height[(y + dy + Size) % Size * Size + (x + dx + Size) % Size];
                var slopeX = (At(1, 0) - At(-1, 0)) * strength * Size / (2.0 * Threads);
                var slopeY = (At(0, 1) - At(0, -1)) * strength * Size / (2.0 * Threads);
                var length = Math.Sqrt(slopeX * slopeX + slopeY * slopeY + 1);
                var pixel = (y * Size + x) * 3;
                pixels[pixel] = Channel(-slopeX / length);
                // Image rows run down while the texture's second axis runs with them: keep the green channel upright.
                pixels[pixel + 1] = Channel(slopeY / length);
                pixels[pixel + 2] = Channel(1 / length);
            }
        return PngWriter.Rgb(Size, Size, pixels);
    }

    private static byte Channel(double value) => (byte)Math.Clamp(Math.Round((value * .5 + .5) * 255), 0, 255);

    private static double Height(string kind, double x, double y)
    {
        double u = x * Threads, v = y * Threads;
        double across = Math.Sin(Math.PI * (u - Math.Floor(u))), along = Math.Sin(Math.PI * (v - Math.Floor(v)));
        var folds = 5 * (Noise(x, y, 3, 11) - .5) + 2 * (Noise(x, y, 7, 23) - .5);
        return kind switch
        {
            // Plain weave: each thread passes over one and under one.
            "weave" => (((int)Math.Floor(u) + (int)Math.Floor(v)) & 1) == 0 ? across * (.55 + .45 * along) : along * (.55 + .45 * across),
            // Twill: diagonal ribs three threads apart, as on work trousers.
            "twill" => .5 + .5 * Math.Sin(2 * Math.PI * (u + v) / 3) + .25 * across,
            // Leather: irregular grain, no threads.
            "leather" => 2.4 * Noise(x, y, 40, 5) + 1.2 * Noise(x, y, 90, 17),
            _ => throw new ArgumentException($"Unknown fabric {kind}.")
        } + (kind == "leather" ? .5 * folds : folds);
    }

    // Value noise that repeats after `period` cells, so the image tiles.
    private static double Noise(double x, double y, int period, int seed)
    {
        double px = x * period, py = y * period;
        int ix = (int)Math.Floor(px), iy = (int)Math.Floor(py);
        double fx = px - ix, fy = py - iy;
        fx = fx * fx * (3 - 2 * fx);
        fy = fy * fy * (3 - 2 * fy);
        double Corner(int cx, int cy)
        {
            var hash = (uint)(((cx % period + period) % period) * 73856093 ^ ((cy % period + period) % period) * 19349663 ^ seed * 83492791);
            hash ^= hash >> 13;
            hash *= 0x5bd1e995;
            hash ^= hash >> 15;
            return (hash & 0xFFFFFF) / (double)0xFFFFFF;
        }
        var top = Corner(ix, iy) + (Corner(ix + 1, iy) - Corner(ix, iy)) * fx;
        var bottom = Corner(ix, iy + 1) + (Corner(ix + 1, iy + 1) - Corner(ix, iy + 1)) * fx;
        return top + (bottom - top) * fy;
    }
}
