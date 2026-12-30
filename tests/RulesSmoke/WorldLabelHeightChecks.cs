using Ultima.Terrain;

/// <summary>How high the name and the task of a body stand.</summary>
internal static class WorldLabelHeightChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static bool Near(float a, float b) => Math.Abs(a - b) < 1e-5f;

        check("A name stands 1.925 m above the feet", Near(WorldLabelHeight.Name(0), 1.925f));
        check("The task stands 19 cm under the name", Near(WorldLabelHeight.Name(0) - WorldLabelHeight.Task(0), .19f));
        check("A seated body lowers its name and its task alike",
            Near(WorldLabelHeight.Name(.4f), 1.525f) && Near(WorldLabelHeight.Task(.4f), 1.335f));
    }
}
