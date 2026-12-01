using Ultima.Terrain;

// Ported from tests/shrub-contact.test.mjs when the contact logic moved to C#.
internal static class WorldShrubContactChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var contact = new WorldShrubContact();
        // Shrub 1 near the body, shrub 2 far; both turned a quarter, unit scale.
        double[] shrubs = [1, 1, 0, 2, Math.PI / 2, 1, 1, 1, 2, 5, 0, 5, Math.PI / 2, 1, 1, 1];
        double[] Step(double bodyY) => contact.Update([1.2, bodyY, 2], shrubs, .4, .45, .4, 1 / 30.0);
        double[] state = [];
        for (var t = 0; t < 6; t++) state = Step(0);
        var pressed = state.Length == 5 && state[0] == 0 && state[3] > .9 && Math.Abs(state[2] - .2) < 1e-6;
        var firstPass = state[4];
        state = Step(2);
        var releasing = state[3] is > 0 and < .95;
        for (var t = 0; t < 60; t++) state = Step(2);
        var released = state[3] == 0;
        state = Step(0);
        check("Nearby bodies press one shrub and release it, with a new phase on the next touch",
            pressed && releasing && released && state[3] > 0 && state[4] != firstPass);

        double[] positions = [0, .4, 0, .1, .4, 0, .2, .45, 0, .2, .5, 0, .05, .4, 0, .05, .2, 0, .06, .2, 0];
        double[] uv = [.01, .55, .24, .55, .24, .15, .01, .15, 0, .10, .2, .11, .2, .08];
        var anchors = WorldShrubContact.LeafAnchors(positions, uv, [0, 1, 2, 0, 2, 3, 4, 5, 6]);
        var leaf = true;
        for (var i = 0; i < 12; i += 3) leaf &= anchors[i] == .05f && anchors[i + 1] == .4f && anchors[i + 2] == 0;
        var stems = anchors.AsSpan(12).SequenceEqual(positions.AsSpan(12).ToArray().Select(v => (float)v).ToArray());
        check("Triangles of a leaf share their stem attachment while stem vertices keep individual anchors", leaf && stems);
    }
}
