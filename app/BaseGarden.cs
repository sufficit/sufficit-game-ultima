using System.Text.Json.Nodes;
using Ultima.Terrain;

namespace Ultima.Server;

/// <summary>
/// The garden a new world starts with: a cleared lawn with one gate, one path to a pagoda, two ponds with koi, fruit
/// trees, large flowering ipes, a few animals and stone lanterns. It is written once to the journal as ordinary edits, so players and the
/// Guardian can change all of it. A world that already has any change is left as it is. ULTIMA_BASE_GARDEN=off starts
/// an empty world; "replace" clears the garden's area of an existing world, once, and plants the garden there.
/// </summary>
sealed partial class GameWorld
{
    // Packaged models of the base garden. They stay out of BuiltinAssets, from which new chunks draw random landmarks.
    static readonly string[] BaseGardenPlants = ["flora.peach", "flora.persimmon", "flora.lotus", "flora.ipe-yellow", "flora.ipe-pink"];
    static readonly string[] BaseGardenDecor =
        ["prop.moon-gate", "prop.gate-pier", "prop.stone-lantern", "prop.pagoda", "fauna.koi", "fauna.crane", "fauna.deer"];

    // Metres. The water stays below the lowest point of the shore.
    const double PondDepth = .6, PondWater = .45;
    static readonly (double X, double Z, double R, int Koi)[] Ponds = [(9.5, -8, 4.2, 5), (-9.5, -17, 4, 4)];

    // The circle that "replace" clears: the lawn and a margin around it.
    const double GardenAreaX = 0, GardenAreaZ = -12, GardenAreaRadius = 30;

    // Runs while the world loads: the world's lists are the ones of the given state.
    void SeedBaseGarden(WorldState state)
    {
        var mode = Environment.GetEnvironmentVariable("ULTIMA_BASE_GARDEN");
        if (string.Equals(mode, "off", StringComparison.OrdinalIgnoreCase)) return;
        var replace = string.Equals(mode, "replace", StringComparison.OrdinalIgnoreCase) && !state.GardenReplaced;
        if (!replace && (_revision != 1 || _edits.Count + _placements.Count + _jobs.Count + _tiles.Count != 0)) return;
        var changes = BaseGardenChanges();
        var (now, revision) = (J.R(J.Now, 3), _revision);
        foreach (var op in changes)
        {
            op["by"] = "Guardiã";
            op["at"] = now;
            op["rev"] = ++revision;
        }
        var batch = new JsonObject { ["rev"] = revision, ["changes"] = J.Arr(changes.Select(op => op.DeepClone())) };
        if (replace) (batch["x"], batch["z"], batch["r"]) = (GardenAreaX, GardenAreaZ, GardenAreaRadius);
        _store.Append(replace ? "garden_replace" : "garden_batch", batch);
        if (replace)
        {
            state.ClearArea(GardenAreaX, GardenAreaZ, GardenAreaRadius);
            state.GardenReplaced = true;
        }
        foreach (var op in changes)
            if (J.Str(op["kind"]) == "place") _placements.Add(Placement.FromJson(op));
            else _edits.Add(op);
        _revision = revision;
    }

    static List<JsonObject> BaseGardenChanges()
    {
        var surface = new TerrainSurface();
        List<JsonObject> changes = [];
        var uid = 0;
        void Place(string asset, double x, double z, double rot = 0, double scale = 1, double y = 0) => changes.Add(new JsonObject
        {
            ["kind"] = "place", ["uid"] = "base" + uid++, ["asset"] = asset, ["x"] = J.R(x, 3), ["y"] = J.R(y, 3), ["z"] = J.R(z, 3),
            ["rot"] = J.R(rot, 3), ["scale"] = J.R(scale, 3),
        });

        // The lawn. "clear" hides the plants, logs and stones the engine scatters there, so only the garden is seen.
        var lawn = GardenPaint(0, -12, 26, "grass");
        lawn["clear"] = true;
        changes.Add(lawn);
        for (var z = 11d; z >= -25; z -= 1.5) changes.Add(GardenPaint(TerrainSurface.PathOffset(z), z, 1.6, "sand"));

        foreach (var (x, z, r, koi) in Ponds)
        {
            var shore = double.PositiveInfinity;
            for (var i = 0; i < 24; i++)
            {
                var (sin, cos) = Math.SinCos(i * Math.Tau / 24);
                shore = Math.Min(shore, surface.Height(x + cos * r, z + sin * r));
            }
            var floor = shore - PondDepth;
            changes.Add(GardenPaint(x, z, r + .7, "sand"));
            changes.Add(new JsonObject { ["kind"] = "carve", ["x"] = x, ["z"] = z, ["r"] = r, ["y0"] = J.R(floor, 3), ["y1"] = J.R(floor + 12, 3) });
            var water = GardenPaint(x, z, r, "water");
            water["dh"] = PondWater;
            changes.Add(water);
            for (var i = 0; i < koi; i++)
            {
                var (sin, cos) = Math.SinCos(i * Math.Tau / koi);
                Place("fauna.koi", x + cos * r * .32, z + sin * r * .32, i, .85 + i % 3 * .15, floor + .16);
            }
            for (var i = 0; i < 3; i++)
            {
                var (sin, cos) = Math.SinCos(.7 + i * Math.Tau / 3);
                // The pads lie 13 to 16 cm above the model's base.
                Place("flora.lotus", x + cos * r * .66, z + sin * r * .66, i * 1.9, 1, floor + PondWater - .11);
            }
            foreach (var angle in new[] { .8, 3.9 })
                Place("prop.stone-lantern", x + Math.Cos(angle) * (r + .9), z + Math.Sin(angle) * (r + .9), angle);
        }

        // Random landmarks of the chunks under the garden would land on it: these edits mark the chunks as visited.
        var surfaces = changes.Where(op => J.Str(op["kind"]) != "place").ToArray();
        var marked = 0;
        for (var cx = -1; cx <= 1; cx++)
            for (var cz = -2; cz <= 1; cz++)
                surfaces[marked++]["chk"] = cx + "," + cz;

        // The gate spans the path; only its piers block, 3.4 m apart. The pagoda closes the path at the other end.
        const double gateZ = 7, pagodaZ = -28;
        var gateX = TerrainSurface.PathOffset(gateZ);
        Place("prop.moon-gate", gateX, gateZ);
        Place("prop.gate-pier", gateX - 1.7, gateZ);
        Place("prop.gate-pier", gateX + 1.7, gateZ);
        Place("prop.pagoda", TerrainSurface.PathOffset(pagodaZ), pagodaZ);
        foreach (var (z, side) in new[] { (4d, -1), (4d, 1), (-1d, 1), (-6d, -1), (-11d, 1), (-16d, -1), (-21d, 1), (-25d, -1), (-25d, 1) })
            Place("prop.stone-lantern", TerrainSurface.PathOffset(z) + side * 2.6, z);

        foreach (var (x, z, rot, scale) in new[] { (6.5, -17.5, .4, 1d), (12d, -18, 1.3, 1.1), (7.5, -23, 2.2, 1) })
            Place("flora.peach", x, z, rot, scale);
        foreach (var (x, z, rot, scale) in new[] { (-6.5, -8, .2, 1d), (-12.5, -8.5, 1.7, 1.05), (-8, -1.5, 2.6, .95) })
            Place("flora.persimmon", x, z, rot, scale);

        // About 11 m tall: their crowns pass over the smaller trees and their flowers fall on the lawn, path and ponds.
        foreach (var (x, z, rot, scale) in new[] { (9d, 1d, .3, 1d), (16, -13, 2.1, 1.08), (-8, -27, 4, .95) })
            Place("flora.ipe-yellow", x, z, rot, scale);
        foreach (var (x, z, rot, scale) in new[] { (-15d, -3d, 1.2, 1.05), (-16, -22, 3.3, 1) })
            Place("flora.ipe-pink", x, z, rot, scale);

        Place("fauna.deer", 9.5, -20.5, 1.1);
        Place("fauna.deer", -5, -4.5, 5.2, .9);
        Place("fauna.crane", 4.5, -10, .8);
        Place("fauna.crane", -4.7, -18, 2.4, .95);
        return changes;
    }
}
