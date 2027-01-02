namespace Ultima.Terrain;

/// <summary>
/// Keeps the one head drawn hair by hair. Each frame the view offers the heads it can draw and then settles the choice.
/// It uses no renderer type.
/// </summary>
internal sealed class WorldHairFocus<THead> where THead : class
{
    private THead? _closest;
    private float _best = float.PositiveInfinity;

    /// <summary>Whether any head may be drawn hair by hair.</summary>
    internal bool Enabled { get; set; } = true;

    /// <summary>The head drawn hair by hair, as of the last <see cref="Settle"/>.</summary>
    internal THead? Head { get; private set; }

    /// <summary>Offers a head at this squared distance from the eye, in square metres.</summary>
    internal void Offer(THead head, float distanceSquared)
    {
        if (Enabled && WorldHairDetail.Prefers(distanceSquared, ReferenceEquals(head, Head), ref _best)) _closest = head;
    }

    /// <summary>Takes the best head offered since the last call and returns the one that lost the detail, if any.</summary>
    internal THead? Settle()
    {
        var lost = ReferenceEquals(_closest, Head) ? null : Head;
        Head = _closest;
        _closest = null;
        _best = float.PositiveInfinity;
        return lost;
    }
}
