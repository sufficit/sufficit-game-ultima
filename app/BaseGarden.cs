using System.Text.Json.Nodes;
using Ultima.Terrain;

namespace Ultima.Server;

/// <summary>
/// The garden a new world starts with: medieval stone and oriental roofs, ponds with koi, fruit trees, animals and
/// lanterns. It is written once to the journal as ordinary edits, so players and the Guardian can change all of it.
/// A world that already has any change is left as it is. ULTIMA_BASE_GARDEN=off starts an empty world.
/// </summary>
sealed partial class GameWorld
{
    // Packaged models of the base garden. They stay out of BuiltinAssets, from which new chunks draw random landmarks.
    static readonly string[] BaseGardenPlants = ["flora.peach", "flora.persimmon", "flora.lotus"];
    static readonly string[] BaseGardenDecor =
        ["prop.moon-gate", "prop.gate-pier", "prop.stone-lantern", "prop.pagoda", "fauna.koi", "fauna.crane", "fauna.deer"];

    // Metres. The water stays below the lowest point of the shore.
    const double PondDepth = .6, PondWater = .45;
    static readonly (double X, double Z, double R, int Koi)[] Ponds = [(9.5, -8, 4.2, 5), (-9.5, -17, 4, 4), (-9, 3, 3.4, 3)];

    void SeedBaseGarden()
    {
        if (string.Equals(Environment.GetEnvironmentVariable("ULTIMA_BASE_GARDEN"), "off", StringComparison.OrdinalIgnoreCase)) return;
        if (_revision != 1 || _edits.Count + _placements.Count + _jobs.Count + _tiles.Count != 0) return;
        var changes = BaseGardenChanges();
        var (now, revision) = (J.R(J.Now, 3), _revision);
        foreach (var op in changes)
        {
            op["by"] = "Guardiã";
            op["at"] = now;
            op["rev"] = ++revision;
        }
        _store.Append("garden_batch", new JsonObject { ["rev"] = revision, ["changes"] = J.Arr(changes.Select(op => op.DeepClone())) });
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
        void Place(string asset, double x, double z, double rot = 0, double scale = 1, double y = 0, JsonObject? parameters = null)
        {
            var op = new JsonObject
            {
                ["kind"] = "place", ["uid"] = "base" + uid++, ["asset"] = asset, ["x"] = J.R(x, 3), ["y"] = J.R(y, 3), ["z"] = J.R(z, 3),
                ["rot"] = J.R(rot, 3), ["scale"] = J.R(scale, 3),
            };
            if (parameters is not null) op["parameters"] = parameters;
            changes.Add(op);
        }
        void Lamp(double x, double z, double pole, double lumens) => Place("prop.lantern", x, z,
            parameters: new JsonObject { ["poleHeight"] = pole, ["lightLumens"] = lumens, ["lightRgb"] = (double)0xffb866 });

        foreach (var (x, z, r, koi) in Ponds)
        {
            var shore = double.PositiveInfinity;
            for (var i = 0; i < 24; i++)
            {
                var (sin, cos) = Math.SinCos(i * Math.Tau / 24);
                shore = Math.Min(shore, surface.Height(x + cos * r, z + sin * r));
            }
            var floor = shore - PondDepth;
            changes.Add(GardenPaint(x, z, r + 1, "sand"));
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
                // The pads lie 13 to 15 cm above the model's base.
                Place("flora.lotus", x + cos * r * .66, z + sin * r * .66, i * 1.9, 1, floor + PondWater - .11);
            }
            for (var i = 0; i < 4; i++)
            {
                var (sin, cos) = Math.SinCos(.35 + i * Math.Tau / 4);
                Place(i % 2 == 0 ? "prop.stone-lantern" : "rock.boulder2", x + cos * (r + .9), z + sin * (r + .9), i, i % 2 == 0 ? 1 : .45);
            }
            Lamp(x + r + 1.2, z, 1.6, 1200);
            Lamp(x - r - 1.2, z, 1.6, 1200);
        }

        // Random landmarks of the chunks under the garden would land on it: these edits mark the chunks as visited.
        string[] chunks = ["-1,-2", "0,-2", "-1,-1", "0,-1", "-1,0", "0,0"];
        var surfaces = changes.Where(op => J.Str(op["kind"]) != "place").ToArray();
        for (var i = 0; i < chunks.Length; i++) surfaces[i]["chk"] = chunks[i];

        // The gates span the path; only their piers block, 3.4 m apart.
        foreach (var z in new[] { -22d, 7d })
        {
            var x = TerrainSurface.PathOffset(z);
            Place("prop.moon-gate", x, z);
            Place("prop.gate-pier", x - 1.7, z);
            Place("prop.gate-pier", x + 1.7, z);
        }
        for (var i = 0; i < 9; i++)
        {
            var z = -27 + i * 4.2;
            if (Math.Abs(z + 14) < 1.5) continue;
            Lamp(TerrainSurface.PathOffset(z) + (i % 2 == 0 ? 2.6 : -2.6), z, 2.4, 2200);
        }

        foreach (var (x, z, rot, scale) in new[]
                 { (5.5, -20d, .4, 1d), (9d, -18.5, 1.3, 1.1), (-6d, -8.5, 2.2, 1), (-10.5, -8, .9, 1.15), (6d, 2.5, 3, 1), (10d, .5, 4.1, 1.1) })
            Place("flora.peach", x, z, rot, scale);
        foreach (var (x, z, rot, scale) in new[]
                 { (12.5, -21.5, .2, 1d), (-5.5, -24, 1.7, 1.05), (-14.5, -10.5, 2.6, 1.1), (13.5, 3.5, 3.5, 1), (4.8, 10.5, 5, .95) })
            Place("flora.persimmon", x, z, rot, scale);

        Place("prop.pagoda", 6.5, -26);
        Place("prop.pagoda", -5, 9.5);
        Place("fauna.crane", 5, -4.2, .8);
        Place("fauna.crane", -4.9, -14.6, 2.4, .95);
        Place("fauna.crane", -5.2, 5.4, 4);
        Place("fauna.deer", 8, -22.5, 1.1);
        Place("fauna.deer", 10.2, -24, 2.7, .85);
        Place("fauna.deer", -8.2, -5.6, 5.2);
        foreach (var (x, z) in new[] { (3.6, -9d), (-3.7, -10.5), (3.8, -17), (-3.6, -19.5), (3.5, 4), (-3.8, .5) })
            Place("flora.flowers", x, z, x, 1.3);
        return changes;
    }
}
