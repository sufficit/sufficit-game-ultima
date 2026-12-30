using Ultima.Terrain;

// The measurements of a character without an anatomy packet, with no scene, page or graphics card.
internal static class WorldCastFrameChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static bool Near(double a, double b) => Math.Abs(a - b) < 1e-6;
        check("The arm joints of a character are one arm segment apart",
            Near(WorldCastFrame.ShoulderHeight, 1.409065) &&
            Near(WorldCastFrame.ShoulderHeight - WorldCastFrame.ElbowHeight, WorldCastFrame.UpperArm) &&
            Near(WorldCastFrame.ElbowHeight - WorldCastFrame.WristHeight, WorldCastFrame.Forearm));
        check("The legs of a character reach from the hip to just under the ankle height",
            Near(WorldCastFrame.HipHeight, .77) &&
            Near(WorldCastFrame.HipHeight - 2 * WorldCastFrame.LegSegment, WorldCastFrame.AnkleHeight - .004));
        check("The head of a character ends at its full height",
            Near(WorldCastFrame.Head(false), .1225) &&
            Near(WorldCastFrame.HeadBase(false) + 2 * WorldCastFrame.Head(false), WorldCastFrame.Height));
        check("A robed character has its own head and waist",
            Near(WorldCastFrame.Head(true), .1275) && Near(WorldCastFrame.HeadBase(true), 1.394) &&
            Near(WorldCastFrame.Waist(true), .884) && Near(WorldCastFrame.Waist(false), WorldCastFrame.HipHeight));
    }
}
