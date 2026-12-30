using System.Numerics;
using System.Runtime.InteropServices;

namespace Ultima.Terrain;

/// <summary>
/// Which scattered shrubs give way to a body and how much (WorldShrubContact). A fixed number of places holds the touched
/// copies; a view draws one bent double per place.
/// </summary>
/// <param name="set">The scattered shrubs, in renderer axes.</param>
/// <param name="half">Half the size of the shrub's model.</param>
/// <param name="capacity">Most shrubs bent at once.</param>
internal sealed class WorldShrubTouch(WorldScatterSet set, Vector3 half, int capacity)
{
    /// <summary>An upright shrub is looked at within this distance of a body, on each axis.</summary>
    internal const double Reach = 3;

    /// <summary>Most shrubs a view bends at once.</summary>
    internal const int Capacity = 6;

    /// <summary>Room around the model, in shrub-local metres, that no branch pushed aside (Branch) leaves.</summary>
    internal const float Room = .3f;

    /// <summary>Share of its own colour a shrub keeps in the shade.</summary>
    internal const float ShadeFill = .14f;

    private readonly WorldShrubContact _contact = new();
    private readonly int[] _copies = [.. Enumerable.Repeat(-1, capacity)];
    private readonly (float X, float Z, float Pressure, float Phase)[] _presses = new (float, float, float, float)[capacity];
    private readonly List<int> _near = [];
    private readonly List<double> _values = [];

    /// <summary>Shrubs bent now.</summary>
    internal int Bent
    {
        get
        {
            var count = 0;
            foreach (var copy in _copies) if (copy >= 0) count++;
            return count;
        }
    }

    /// <summary>The scattered copy that a place holds, or -1.</summary>
    internal int CopyAt(int slot) => slot >= 0 && slot < capacity ? _copies[slot] : -1;

    /// <summary>Where the copy of a place is pressed, in shrub-local metres, how hard, and its own variation.</summary>
    internal (float X, float Z, float Pressure, float Phase) Press(int slot) => _presses[slot];

    /// <summary>
    /// Advances the contacts by <paramref name="delta"/> seconds. <paramref name="actors"/> are renderer positions
    /// [x, y, z] of the bodies; <paramref name="held"/> tells whether a copy is being carried.
    /// </summary>
    internal void Advance(double delta, ReadOnlySpan<double> actors, Func<int, bool> held)
    {
        _near.Clear();
        _values.Clear();
        for (var i = 0; i < set.Count; i++)
        {
            var slot = Array.IndexOf(_copies, i);
            if (!set.IsShown(i) || held(i))
            {
                if (slot >= 0) _copies[slot] = -1;
                continue;
            }
            var place = set.Translation(i);
            if (slot < 0 && !IsNear(actors, place)) continue;
            var rotation = set.Rotation(i);
            var scale = set.Scale(i);
            _near.Add(i);
            // The rule's yaw turns like the renderer's: both map local x to (cos, -sin) on the ground.
            _values.AddRange([i, place.X, place.Y, place.Z, 2 * Math.Atan2(rotation.Y, rotation.W), scale.X, scale.Y, scale.Z]);
        }
        if (_near.Count == 0) return;
        var states = _contact.Update(actors, CollectionsMarshal.AsSpan(_values), half.X, half.Y, half.Z, delta);
        for (var s = 0; s + WorldShrubContact.OutputStride <= states.Length; s += WorldShrubContact.OutputStride)
            Hold(_near[(int)states[s]], ((float)states[s + 1], (float)states[s + 2], (float)states[s + 3], (float)states[s + 4]));
    }

    /// <summary>Stands every shrub up at once.</summary>
    internal void Clear() => Array.Fill(_copies, -1);

    /// <summary>
    /// How far a branch at a shrub-local point moves aside on the ground, and the share of its height it keeps. The vertex
    /// weights of a view carry the flex by height.
    /// </summary>
    internal static (float X, float Z, float Height) Branch(
        float anchorX, float anchorZ, (float X, float Z, float Pressure, float Phase) press)
    {
        var away = new Vector2(anchorX - press.X, anchorZ - press.Z);
        var distance = away.Length();
        var touch = press.Pressure * (1 - Smooth(.12f, .57f, distance));
        if (touch <= 0) return (0, 0, 1);
        var angle = MathF.Atan2(anchorZ, anchorX + .0001f);
        var crush = Smooth(.10f, .76f, MathF.Sin(angle * 5 + press.Phase));
        var direction = away + (1 - Smooth(0, .12f, distance)) * .08f * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        var spread = direction / MathF.Max(direction.Length(), .06f) * touch * (.20f + .065f * crush);
        return (spread.X, spread.Y, 1 - touch * (.045f + .20f * crush));
    }

    /// <summary>Eases from 0 to 1 as <paramref name="value"/> goes from one bound to the other.</summary>
    internal static float Smooth(float from, float to, float value)
    {
        var t = Math.Clamp((value - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    private static bool IsNear(ReadOnlySpan<double> actors, Vector3 place)
    {
        for (var a = 0; a + 2 < actors.Length; a += 3)
            if (Math.Abs(actors[a] - place.X) < Reach && Math.Abs(actors[a + 2] - place.Z) < Reach) return true;
        return false;
    }

    // With every place taken, a further shrub stays upright until one is free.
    private void Hold(int copy, (float X, float Z, float Pressure, float Phase) press)
    {
        var slot = Array.IndexOf(_copies, copy);
        if (press.Pressure <= 0)
        {
            if (slot >= 0) _copies[slot] = -1;
            return;
        }
        if (slot < 0) slot = Array.IndexOf(_copies, -1);
        if (slot < 0) return;
        (_copies[slot], _presses[slot]) = (copy, press);
    }
}
