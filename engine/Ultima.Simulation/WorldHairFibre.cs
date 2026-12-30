namespace Ultima.Terrain;

/// <summary>
/// How hair drawn strand by strand reflects light, from its pattern, oil and dryness, for every view.
/// Without a <see cref="Coil"/> the view keeps its usual highlight.
/// </summary>
internal readonly record struct WorldHairFibre(float Roughness, WorldHairCoil? Coil)
{
    /// <summary>The look of dry strands of this style.</summary>
    internal static WorldHairFibre For(WorldCastStyle style) => style.HairPattern == "coily"
        // Use the actual fibre tangents to shape the lobe and keep dry tips free of sharp pinpoints.
        ? new(.62f - .27f * style.HairOil + .25f * style.HairDryness, new(.55f + .30f * style.HairOil, .71f, .09f))
        : new(.52f - .30f * style.HairOil + .30f * style.HairDryness, null);
}
