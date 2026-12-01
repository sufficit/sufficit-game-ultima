using Ultima.Rules;

// Ported from tests/live-placement-updates.test.mjs when the revision order moved to C#.
internal static class MapRevisionGateChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var gate = new MapRevisionGate();
        var beforeMap = gate.Reserve(11) == MapUpdate.Reload;
        gate.Accept(10);
        var next = gate.Reserve(11) == MapUpdate.Apply && gate.Reserve(11) == MapUpdate.Shown;
        var older = !gate.Accept(10);
        var gap = gate.Reserve(13) == MapUpdate.Reload;
        var newer = gate.Accept(13) && gate.Reserve(14) == MapUpdate.Apply;
        check("Placement revisions apply in order, skip shown ones and reload after a gap",
            beforeMap && next && older && gap && newer && gate.Current == 14);

        var pending = new MapRevisionGate();
        pending.Accept(10);
        var reserved = pending.Reserve(11) == MapUpdate.Apply && !pending.Accept(10);
        pending.Release(11);
        check("A reserved update rejects older maps and gives its revision back on failure",
            reserved && pending.Current == 10 && pending.Reserve(12) == MapUpdate.Reload && pending.Accept(11));

        var snapshots = new MapRevisionGate();
        var first = snapshots.NeedsMap(10);
        snapshots.Accept(10);
        snapshots.Reserve(11);
        check("Periodic snapshots reuse the map shown and only update its jobs",
            first && !snapshots.NeedsMap(10) && !snapshots.NeedsMap(11) && snapshots.NeedsMap(13) && snapshots.NeedsMap(null) &&
            snapshots.Shows(11) && !snapshots.Shows(10));

        snapshots.Reset();
        check("A new session starts without a map", snapshots.NeedsMap(11) && snapshots.Current == -1);
    }
}
