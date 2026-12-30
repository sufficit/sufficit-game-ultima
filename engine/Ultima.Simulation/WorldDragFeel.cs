namespace Ultima.Terrain;

/// <summary>
/// What pushing a load feels like, for the effects of any view: how fast it slides, when it breaks loose and when it hits
/// something. It only reads the steps already taken and never changes them.
/// </summary>
internal sealed class WorldDragFeel
{
    // At most one hit in this time, so a load leaning on a wall does not keep shaking or flashing.
    internal const double HitRest = .4;
    private const double StillTime = .35, DustInterval = .11;
    private double _sinceContact = 1, _still = 1, _dust, _x, _z;
    private bool _following;

    /// <summary>
    /// What one frame of the load is worth to a view: the camera trauma, whether dust rises now, whether it is the burst
    /// of a hit, and the direction <see cref="WorldDragDust.Raise"/> takes.
    /// </summary>
    internal readonly record struct Effect(double Trauma, bool Dust, bool Burst, WorldDrag.Point Direction);

    /// <summary>Metres per second, smoothed.</summary>
    internal double Speed { get; private set; }

    /// <summary>Metres moved since the load was gripped.</summary>
    internal double Distance { get; private set; }

    internal int Hits { get; private set; }
    internal double HitStrength { get; private set; }

    /// <summary>Times the load broke loose from rest.</summary>
    internal int Starts { get; private set; }

    internal void Reset()
    {
        (Speed, Distance, HitStrength, _dust) = (0, 0, 0, 0);
        (Hits, Starts) = (0, 0);
        (_sinceContact, _still) = (1, 1);
    }

    /// <summary>
    /// Follows the held load for one frame, with the player still at the old place; null when nothing is dragged. A new
    /// grip starts from nothing. Without <paramref name="dust"/> the view draws none and the next puff waits.
    /// </summary>
    internal Effect Follow(PlayerDrag? load, double playerX, double playerZ, double delta, bool blocked, bool dust)
    {
        if (load is null)
        {
            _following = false;
            return default;
        }
        if (!_following)
        {
            Reset();
            (_following, _x, _z) = (true, load.X, load.Z);
        }
        var travel = new WorldDrag.Point(load.X - _x, load.Z - _z);
        (_x, _z) = (load.X, load.Z);
        var hits = Hits;
        var trauma = Advance(delta, load.Pulled ? load.Step[3] : 0, blocked);
        if (!dust) return new(trauma, false, false, travel);
        if (Hits > hits) return new(trauma, true, true, new(load.X - playerX, load.Z - playerZ));
        return new(trauma, RaisesDust(delta), false, travel);
    }

    /// <summary>Takes one step and returns the camera trauma it is worth, 0 for most.</summary>
    internal double Advance(double delta, double moved, bool blocked)
    {
        if (delta <= 0) return 0;
        var trauma = 0d;
        _sinceContact += delta;
        if (blocked)
        {
            if (_sinceContact >= HitRest && Speed > .05)
            {
                Hits++;
                HitStrength = Math.Clamp(Speed / .6, .3, 1);
                trauma = .4 + .3 * HitStrength;
            }
            _sinceContact = 0;
        }
        if (moved > 0 && _still >= StillTime)
        {
            Starts++;
            trauma = Math.Max(trauma, .2);
        }
        _still = moved > 0 ? 0 : _still + delta;
        Distance += moved;
        Speed += (moved / delta - Speed) * (1 - Math.Exp(-10 * Math.Min(delta, .1)));
        return trauma;
    }

    /// <summary>Whether the sliding load raises its next puff of dust.</summary>
    internal bool RaisesDust(double delta)
    {
        if (_still > 0 || Speed < .04) return false;
        _dust += delta;
        if (_dust < DustInterval) return false;
        _dust = 0;
        return true;
    }

    /// <summary>
    /// A point of the load's edge, from the load's centre, on the side it leaves behind (or, with a negative direction,
    /// the side that hits). <paramref name="along"/> walks the outline from 0 to 1.
    /// </summary>
    internal static WorldDrag.Point Edge(PlayerDrag load, double along, WorldDrag.Point direction)
    {
        double x = load.HalfX, z = load.HalfZ, place = along * (x + z) * 2;
        // Half of the outline is enough: the other half is its mirror through the centre.
        var local = place < 2 * x ? new WorldDrag.Point(place - x, z) : new WorldDrag.Point(x, place - 2 * x - z);
        var point = local.Rotate(load.Yaw);
        return point.X * direction.X + point.Z * direction.Z > 0 ? point * -1 : point;
    }

    /// <summary>Fills the gauge's last places; see WorldDragSession.Gauge.</summary>
    internal void Write(double[] gauge, bool effects)
    {
        gauge[34] = Speed;
        gauge[35] = Distance;
        gauge[36] = Hits;
        gauge[37] = HitStrength;
        gauge[38] = Starts;
        gauge[39] = effects ? 1 : 0;
    }
}
