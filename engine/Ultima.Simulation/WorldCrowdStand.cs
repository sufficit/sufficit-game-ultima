using System.Globalization;

namespace Ultima.Terrain;

/// <summary>
/// The walkers of the load test (?crowd=): how many there are, which model each one wears, where it faces and where
/// its walk starts. <see cref="TerrainCrowd"/> gives their places on the ground.
/// </summary>
internal static class WorldCrowdStand
{
    internal const int Limit = 300;

    /// <summary>The models that take turns in the crowd.</summary>
    internal static readonly string[] Models = ["character.villager", "character.wanderer"];

    /// <summary>The walkers asked for, up to the limit; null when the text is not a plain number.</summary>
    internal static int? Count(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var wanted) ? Math.Clamp(wanted, 0, Limit) : null;

    /// <summary>How many walkers of a crowd wear a model.</summary>
    internal static int Share(int count, int kind) => (count + Models.Length - 1 - kind) / Models.Length;

    /// <summary>
    /// The model of a walker, its number among those of that model, its turn about the vertical axis in engine
    /// coordinates and the point of the walk where it starts, from 0 to 1.
    /// </summary>
    internal static (int Kind, int Slot, float Turn, float Phase) At(int index) =>
        (index % Models.Length, index / Models.Length, index * 2.39996f, index * .618034f % 1);
}
