namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // One scattered copy a player can lift, with its measures.
    private sealed record CarryItem(GraphicsScatterSet Set, int Index, int Kind, double HalfX, double HalfZ, double Height, double Bottom,
        double Reach, (double Radius, double Depth)? Root, double Mass)
    {
        internal string Id => Set.ResourceId(Index);
    }
}
