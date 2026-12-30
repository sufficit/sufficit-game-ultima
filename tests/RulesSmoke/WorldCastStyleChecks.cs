using System.Text.Json;
using Ultima.Terrain;

// The look of a scene character is read from its profile with no scene, page or graphics card.
internal static class WorldCastStyleChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var plain = Read("{}", "Ana");
        check("a character without a profile keeps a face of its own, the same every time", plain == Read("{}", "Ana") &&
            Near(plain.Nose, 0.105296f) && plain.Nose != Read("{}", "Rui").Nose);
        check("a character without a profile has no chosen skin, haircut or glasses",
            plain is { Complexion: null, Haircut: null, HairColor: null, Glasses: false, Jaw: 0, NoseWidth: 0 });

        var chosen = Read("""
            {"profile":{"skin":16711680,"hairStyle":"bob","hairColor":255,"eyewear":"glasses","faceStyle":"feminine",
             "hairPattern":"curly","hairDiameter":500,"hairOil":0.5,"hairDryness":-1,
             "features":{"jawWidth":0.25,"noseProjection":7}}}
            """, "Ana");
        check("a profile chooses the skin, the hair and the glasses",
            chosen is { Complexion: 0xff0000, Haircut: "bob", HairColor: 255, Glasses: true, HairPattern: "curly" });
        check("a facial control given by the profile wins and stays within its range", chosen.Jaw == .25f && chosen.Nose == 1);
        check("a feminine face changes only the controls the profile omits",
            chosen.NoseWidth == -.3f && Near(chosen.Lips, 0.578068f));
        check("the hair fibre stays within its range",
            chosen.Fiber.Diameter == 115 && chosen.HairOil == .5f && chosen.HairDryness == 0);

        var unknown = Read("""
            {"profile":{"skin":-1,"hairStyle":"mohawk","hairColor":"red","eyewear":"none","hairPattern":"zigzag","features":[]}}
            """, "Ana");
        check("values a profile does not know count as not given",
            unknown is { Complexion: null, Haircut: null, HairColor: null, Glasses: false, HairPattern: null } &&
            unknown.Fiber.Diameter == 0 && unknown.Nose == plain.Nose);
    }

    private static bool Near(float value, float expected) => Math.Abs(value - expected) < 1e-4f;

    private static WorldCastStyle Read(string entry, string actor)
    {
        using var document = JsonDocument.Parse(entry);
        return WorldCastStyle.Read(document.RootElement, actor);
    }
}
