using Ultima.Terrain;

/// <summary>The engine keeps the head drawn hair by hair.</summary>
internal static class WorldHairFocusChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var focus = new WorldHairFocus<string>();
        focus.Offer("far", 4);
        focus.Offer("near", 1);
        check("The closest head offered gets the detailed hair", focus.Settle() is null && focus.Head == "near");

        focus.Offer("near", 9);
        check("The head keeps its detailed hair up to the outer radius", focus.Settle() is null && focus.Head == "near");

        focus.Offer("near", 4);
        focus.Offer("far", 1);
        check("A head that loses the detail is told once",
            focus.Settle() == "near" && focus.Head == "far" && focus.Settle() == "far" && focus.Settle() is null);

        focus.Offer("near", 1);
        focus.Settle();
        focus.Enabled = false;
        focus.Offer("near", 1);
        check("Turned off, no head has detailed hair", focus.Settle() == "near" && focus.Head is null);
    }
}
