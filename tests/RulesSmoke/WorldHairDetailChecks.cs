using Ultima.Terrain;

/// <summary>Which head is drawn hair by hair.</summary>
internal static class WorldHairDetailChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static bool Alone(float distance, bool detailed)
        {
            var best = float.PositiveInfinity;
            return WorldHairDetail.Prefers(distance * distance, detailed, ref best);
        }

        check("A head gets detailed hair within 2.7 m and keeps it up to 3.1 m",
            Alone(2.6f, false) && !Alone(2.8f, false) && Alone(3, true) && !Alone(3.2f, true));

        var best = float.PositiveInfinity;
        check("The closest head wins whatever the order",
            WorldHairDetail.Prefers(4, false, ref best) && WorldHairDetail.Prefers(1, false, ref best) &&
            !WorldHairDetail.Prefers(2.25f, false, ref best));

        best = float.PositiveInfinity;
        check("A head only slightly closer does not take the detail from the one that has it",
            WorldHairDetail.Prefers(4, true, ref best) && !WorldHairDetail.Prefers(3.8f, false, ref best) &&
            WorldHairDetail.Prefers(3.5f, false, ref best));
    }
}
