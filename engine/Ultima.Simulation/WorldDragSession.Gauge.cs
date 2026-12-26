namespace Ultima.Terrain;

internal sealed partial class WorldDragSession
{
    internal const int GaugeSize = 40;

    private readonly double[] _gauge = new double[GaugeSize];
    private double _viewX, _viewZ = 1;
    private double _effort;
    private bool _pulling, _stalled;

    /// <summary>
    /// How the load would move from the present grip, seen from above with the camera's forward up, in metres from the
    /// load's centre: 0 four corners, 8 the same corners after a push, 16 hands, 18 push direction, 20 centre of
    /// turning (NaN when straight), 22 advance of the first end, the centre and the second end per metre of the hands,
    /// 25 turn (-1 left, 0 straight, 1 right), 26 pulling, 27 too heavy at this point, 28 the two ends,
    /// 32 share of the player's strength in use, 33 how many times lighter the load feels at this point. WorldDragFeel
    /// writes the rest: 34 speed, 35 metres moved, 36 hits, 37 strength of the last hit, 38 starts, 39 effects allowed.
    /// </summary>
    internal double[] Gauge(PlayerDrag load, double playerX, double playerZ)
    {
        var lever = _localContact.Rotate(load.Yaw);
        var direction = lever + new WorldDrag.Point(load.X - playerX, load.Z - playerZ);
        var length = double.Hypot(direction.X, direction.Z);
        direction = length < .01 ? new WorldDrag.Point(0, 1).Rotate(_initialGripYaw) : direction * (1 / length);
        if (_pulling) direction = direction * -1;
        var rate = WorldDrag.TurnRate(lever, direction, load.HalfX, load.HalfZ);
        var half = Math.Max(load.HalfX, load.HalfZ);
        var turn = rate * .35 * half;
        var center = lever + direction * (.35 * half) - lever.Rotate(turn);
        for (var i = 0; i < 4; i++)
        {
            var corner = new WorldDrag.Point(i is 0 or 3 ? -load.HalfX : load.HalfX, i < 2 ? -load.HalfZ : load.HalfZ).Rotate(load.Yaw);
            Show(2 * i, corner);
            Show(8 + 2 * i, center + corner.Rotate(turn));
        }
        Show(16, lever);
        Show(18, direction);
        var straight = Math.Abs(rate) * half < .05;
        if (straight) _gauge[20] = _gauge[21] = double.NaN;
        else Show(20, lever + new WorldDrag.Point(direction.Z / rate, -direction.X / rate));
        var end = (load.HalfX >= load.HalfZ ? new WorldDrag.Point(load.HalfX, 0) : new(0, load.HalfZ)).Rotate(load.Yaw);
        _gauge[22] = Advance(end * -1);
        _gauge[23] = Advance(default);
        _gauge[24] = Advance(end);
        _gauge[25] = straight ? 0 : Math.Sign(rate);
        _gauge[26] = _pulling ? 1 : 0;
        _gauge[27] = _stalled ? 1 : 0;
        Show(28, end * -1);
        Show(30, end);
        _gauge[32] = _effort;
        _gauge[33] = 1 / WorldDrag.WeightShare(lever, direction, load.HalfX, load.HalfZ);
        return _gauge;

        double Advance(WorldDrag.Point point)
        {
            var arm = point - lever;
            return 1 + rate * (arm.Z * direction.X - arm.X * direction.Z);
        }

        void Show(int at, WorldDrag.Point point) =>
            (_gauge[at], _gauge[at + 1]) = (point.X * _viewZ - point.Z * _viewX, point.X * _viewX + point.Z * _viewZ);
    }

    private void LookFrom(double forwardX, double forwardZ)
    {
        var length = double.Hypot(forwardX, forwardZ);
        if (length > 1e-6) (_viewX, _viewZ) = (forwardX / length, forwardZ / length);
    }
}
