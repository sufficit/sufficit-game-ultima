using System.Text.Json;
using Ultima.Terrain;

internal static class WorldGroundChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var edited = new WorldGround(authored: true);
        var untouched = new WorldGround(authored: true);
        var before = untouched.Surface.Height(1, 2);
        using var edits = JsonDocument.Parse("""
            [{"kind":"sculpt","x":1,"z":2,"r":3,"dh":0.5},
             {"kind":"tunnel","radius":2,"points":[{"x":0,"y":0,"z":0},{"x":4,"y":-1,"z":0}]}]
            """);
        edited.Edits.Replace(edits.RootElement);
        edited.SyncGeometry();

        check("An edit reaches the surface and the tunnels of its own world",
            edited.Surface.Height(1, 2) > before && edited.Volumes.InChunk(0, 0).Length != 0);
        check("A second world side by side keeps its own ground",
            untouched.Surface.Height(1, 2) == before && untouched.Volumes.InChunk(0, 0).Length == 0 &&
            !untouched.Edits.HasGeometry && !ReferenceEquals(edited.Visible, untouched.Visible));

        check("Tunnel chunks report the height field outside and the reachable floor inside",
            edited.VisibleHeight(2, 0, true, -1, .5) == edited.Surface.Height(2, 0) &&
            edited.VisibleHeight(2, 0, false, double.NaN, .5) == edited.Surface.Height(2, 0) &&
            edited.VisibleHeight(2, 0, false, -1, .5) == edited.Volumes.Floor(2, 0, -1, .5));

        var raised = new WorldGround(authored: true);
        using var hill = JsonDocument.Parse("""[{"kind":"sculpt","x":1,"z":2,"r":3,"dh":1.5}]""");
        raised.Edits.Replace(hill.RootElement);
        raised.SyncGeometry();
        var overHill = raised.LimitCamera(1, 6, 2, 0, -1, 0, 8, 8, false, double.NaN, .5);
        var overFlat = untouched.LimitCamera(1, 6, 2, 0, -1, 0, 8, 8, false, double.NaN, .5);
        check("The ground of each world limits its own camera", overHill < overFlat && overFlat < 8);
    }
}
