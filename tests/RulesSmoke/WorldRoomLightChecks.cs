using System.Numerics;
using Ultima.Terrain;

// How a room is lit is decided with no scene, page or graphics card.
internal static class WorldRoomLightChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("A room's lamps are warm, reach eight metres and follow the strength the room asks for",
            WorldRoomLight.LampColour == new Vector3(1, .94f, .84f) && WorldRoomLight.LampRange == 8 &&
            WorldRoomLight.Lamp(.5) == 8 && WorldRoomLight.Lamp(0) == 0);
        check("The daylight in a room is cool, soft and falls from above",
            WorldRoomLight.SunColour == new Vector3(.8f, .88f, 1) && WorldRoomLight.SunIntensity == .27f &&
            WorldRoomLight.SunTravel == (.4, -1, -.6));
        check("The ambient setting scales the light around a room",
            Math.Abs(WorldRoomLight.Ambient(100) - .72f) < 1e-6 && Math.Abs(WorldRoomLight.Ambient(50) - .36f) < 1e-6 &&
            WorldRoomLight.Ambient(0) == 0);
        check("Outdoors the sky tints the light blue and the ground tints it warm",
            WorldSky.SkyTint == new Vector3(.62f, .72f, .86f) && WorldSky.GroundTint == new Vector3(.32f, .30f, .24f));
    }
}
