using System.Numerics;
using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>A running job of the server's map: its cell, its owner and how much is done, from 0 to 100. It uses no renderer type.</summary>
internal sealed record WorldMapJob(string Id, long X, long Z, string Owner, int Percent)
{
    /// <summary>How far above the ground the job's ring and its line are, in metres: the line reads clear of the ring.</summary>
    internal const double RingLift = .3, LineLift = 1.5;

    /// <summary>The size of the job's ring and the height of its line's plate, in metres.</summary>
    internal const float RingDiameter = 3.2f, RingThickness = .2f, LineTall = .4f;

    /// <summary>The colour of the job's line, as 0xRRGGBB.</summary>
    internal const uint LineTone = 0xFFD27D;

    /// <summary>The linear colour of the ring's glow.</summary>
    internal static Vector3 RingGlow { get; } = new(.95f, .62f, .12f);

    /// <summary>The most characters of the owner's name that the line shows.</summary>
    internal const int OwnerLimit = 16;

    /// <summary>Reads the whole list, [{id, cx, cz, ownerName, progress}], in its order. Jobs without an id or a cell are left out.</summary>
    internal static List<WorldMapJob> ReadAll(string json)
    {
        var jobs = new List<WorldMapJob>();
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array) return jobs;
        foreach (var item in document.RootElement.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object || Text(item, "id") is not { Length: > 0 } id) continue;
            double x = Number(item, "cx"), z = Number(item, "cz"), progress = Number(item, "progress");
            if (!double.IsFinite(x + z)) continue;
            var percent = (int)Math.Round(Math.Clamp(double.IsFinite(progress) ? progress : 0, 0, 1) * 100);
            jobs.Add(new(id, (long)x, (long)z, Text(item, "ownerName") ?? "?", percent));
        }
        return jobs;
    }

    /// <summary>The line over the job: its owner, as the view can write it, and its progress.</summary>
    internal static string Line(string owner, int percent) => FormattableString.Invariant($"{owner} - {percent}%");

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
