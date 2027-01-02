using System.Numerics;
using Ultima.Terrain;

// The sky is placed around the eye with no scene, page or graphics card.
internal static class WorldSkyPlacesChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var sky = new WorldSkyPlaces();
        var light = new double[WorldLighting.FrameSize];
        var eye = new Vector3(3, 2, -5);
        check("No sky shows before the first light", !sky.PaintShows && !sky.SunShows && !sky.MoonShows);

        // The sun straight up, the moon to the north (+Z in the world, -Z in the view).
        light[WorldLighting.Sky + 1] = 1;
        light[WorldLighting.Sky + 5] = 1;
        light[WorldLighting.SunDisc] = 1;
        light[WorldLighting.Moon] = .05;
        light[WorldLighting.SkyLevel] = 1;
        check("The first light paints the sky", sky.Place(light, eye) && sky.PaintShows && sky.Tint == WorldSkyPaint.Tint(1));
        check("The sun and the moon stand along their directions from the eye",
            Vector3.Distance(sky.Sun, new(3, 77, -5)) < .001f && Vector3.Distance(sky.Moon, new(3, 2, -80)) < .001f);
        check("Only a bright enough disc shows", sky.SunShows && !sky.MoonShows);

        check("The same light does not paint the sky again", !sky.Place(light, eye + Vector3.UnitX));
        check("The sun and the moon follow the eye",
            Vector3.Distance(sky.Sun, new(4, 77, -5)) < .001f && Vector3.Distance(sky.Moon, new(4, 2, -80)) < .001f);

        light[WorldLighting.Sky] = 1;
        light[WorldLighting.Sky + 1] = 0;
        sky.Place(light, eye);
        check("The moon turns its lit face to the sun",
            Vector3.Distance(Vector3.Transform(Vector3.UnitY, sky.MoonFacing), Vector3.UnitX) < .001f);

        light[WorldLighting.SkyLevel] = 0;
        check("A sky with no light is hidden", sky.Place(light, eye) && !sky.PaintShows);
    }
}
