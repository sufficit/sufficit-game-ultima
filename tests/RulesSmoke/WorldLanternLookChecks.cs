using System.Numerics;
using Ultima.Terrain;

// The look of a garden lantern is decided with no scene, page or graphics card.
internal static class WorldLanternLookChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("A lantern's metal is dark, slightly metallic and rough",
            WorldLanternLook.Metal == new Vector3(.16f, .13f, .09f) &&
            WorldLanternLook.Metallic == .2f && WorldLanternLook.MetalRoughness == .7f);
        check("A lantern's glass is grey when off and glows at twice its colour when lit",
            WorldLanternLook.UnlitGlass == new Vector3(.30f, .27f, .21f) && WorldLanternLook.UnlitRoughness == .4f &&
            WorldLanternLook.LitRoughness == .3f && WorldLanternLook.GlowStrength == 2);
        check("A lantern keeps three tenths of its light by day", WorldLanternLook.DayRatio == .3f);
        check("A lantern's light takes each channel of its setting as written, and ignores the bits above",
            WorldLanternLook.Light(0xFF3300) == new Vector3(1, .2f, 0) &&
            WorldLanternLook.Light(0x7F0000FF) == new Vector3(0, 0, 1));
    }
}
