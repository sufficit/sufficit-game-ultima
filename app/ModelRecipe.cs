using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;

namespace Ultima.Server;

/// <summary>
/// Editable source of a Guardian model: a bounded list of primitive parts. The Sculta script is always
/// generated here from validated numbers, so text written by a player or a language model never runs.
/// Units are metres. x and z are horizontal offsets of the part's centre, y is the height of its base.
/// </summary>
sealed class ModelRecipe
{
    internal const int MaxParts = 16;
    internal const double MinSize = .02, MaxSize = 6;

    // Every primitive fills a unit box, so width, depth and height are its exact final dimensions.
    private static readonly Dictionary<string, string> Shapes = new(StringComparer.Ordinal)
    {
        ["box"] = "box(1,1,1)",
        ["cylinder"] = "cyl(0.5,1)",
        ["cone"] = "cone(0.5,0,1)",
        ["sphere"] = "sphere(0.5,segs=24)",
        ["ring"] = "pipe(0.5,0.44,1)",
        ["barrel"] = "revolve([(0,0),(0.39,0),(0.46,0.22),(0.5,0.5),(0.46,0.78),(0.39,1),(0,1)],segs=24)",
    };

    private static readonly Dictionary<string, (double Metallic, double Roughness)> Materials = new(StringComparer.Ordinal)
    {
        ["wood"] = (0, .85), ["metal"] = (.8, .5), ["stone"] = (0, .95), ["plastic"] = (0, .4),
    };

    private static readonly string[] Keys = ["shape", "width", "height", "depth", "x", "y", "z", "color", "material"];

    private readonly List<JsonObject> _parts;

    private ModelRecipe(List<JsonObject> parts) => _parts = parts;

    /// <summary>Returns null when any part is unknown, incomplete or outside the limits.</summary>
    internal static ModelRecipe? Read(JsonNode? node)
    {
        if (node is not JsonArray { Count: > 0 and <= MaxParts } input) return null;
        var parts = new List<JsonObject>();
        foreach (var item in input)
        {
            if (item is not JsonObject part || part.Any(entry => !Keys.Contains(entry.Key))) return null;
            var shape = J.Str(part["shape"]);
            var material = part.ContainsKey("material") ? J.Str(part["material"]) : "wood";
            var color = J.Str(part["color"]);
            if (!Shapes.ContainsKey(shape) || !Materials.ContainsKey(material) ||
                color.Length != 7 || color[0] != '#' || !color.Skip(1).All(char.IsAsciiHexDigit)) return null;
            var clean = new JsonObject { ["shape"] = shape, ["material"] = material, ["color"] = color.ToUpperInvariant() };
            foreach (var key in new[] { "width", "height", "depth" })
            {
                if (!J.TryFloat(part[key], out var size) || !(size >= MinSize && size <= MaxSize)) return null;
                clean[key] = Math.Round(size, 4);
            }
            foreach (var key in new[] { "x", "y", "z" })
            {
                var offset = 0d;
                if (part.ContainsKey(key) && !J.TryFloat(part[key], out offset)) return null;
                if (!(Math.Abs(offset) <= MaxSize) || (key == "y" && offset < 0)) return null;
                clean[key] = Math.Round(offset, 4);
            }
            parts.Add(clean);
        }
        var recipe = new ModelRecipe(parts);
        var (width, height, depth) = recipe.Size();
        return Math.Max(width, Math.Max(height, depth)) <= MaxSize ? recipe : null;
    }

    /// <summary>Overall dimensions in metres.</summary>
    internal (double Width, double Height, double Depth) Size() =>
        (Extent("x", "width", centred: true), Extent("y", "height", centred: false), Extent("z", "depth", centred: true));

    /// <summary>Stretches the whole model along one dimension, keeping the others. Null when out of range.</summary>
    internal ModelRecipe? Resize(string dimension, double metres)
    {
        var (width, height, depth) = Size();
        var (axis, current) = dimension switch
        {
            "width" => ("x", width), "height" => ("y", height), "depth" => ("z", depth), _ => ("", 0),
        };
        if (axis.Length == 0 || !double.IsFinite(metres) || metres <= 0) return null;
        var factor = metres / current;
        var parts = ToJson();
        foreach (var part in parts.OfType<JsonObject>())
        {
            part[dimension] = Number(part, dimension) * factor;
            part[axis] = Number(part, axis) * factor;
        }
        return Read(parts);
    }

    internal JsonArray ToJson() => J.Arr(_parts.Select(part => part.DeepClone()));

    // Sculta is Z up and its GLB export maps (x, y, z) to (x, z, -y).
    internal string ToSculta()
    {
        var script = new StringBuilder();
        for (var i = 0; i < _parts.Count; i++)
        {
            var part = _parts[i];
            var (metallic, roughness) = Materials[J.Str(part["material"])];
            var rgb = Convert.FromHexString(J.Str(part["color"])[1..]);
            script.Append(CultureInfo.InvariantCulture, $"p{i} = {Shapes[J.Str(part["shape"])]}")
                .Append(CultureInfo.InvariantCulture, $" | scale({F(Number(part, "width"))},{F(Number(part, "depth"))},{F(Number(part, "height"))})")
                .Append(CultureInfo.InvariantCulture, $" | align_z0({F(Number(part, "y"))}) | move({F(Number(part, "x"))},{F(-Number(part, "z"))},0)")
                .Append(CultureInfo.InvariantCulture, $" | mat(\"m{i}\", color=({F(Linear(rgb[0]))},{F(Linear(rgb[1]))},{F(Linear(rgb[2]))}), metallic={F(metallic)}, roughness={F(roughness)})")
                .Append(J.Str(part["shape"]) == "box" ? "\n" : " | smooth(35)\n");
        }
        return script.ToString();
    }

    private double Extent(string axis, string size, bool centred)
    {
        var min = _parts.Min(part => Number(part, axis) - (centred ? Number(part, size) / 2 : 0));
        var max = _parts.Max(part => Number(part, axis) + Number(part, size) / (centred ? 2 : 1));
        return max - min;
    }

    private static double Number(JsonObject part, string key) => J.TryFloat(part[key], out var value) ? value : 0;

    private static string F(double value) => value.ToString("0.#####", CultureInfo.InvariantCulture);

    // glTF base colours are linear; the recipe keeps the sRGB value a player would name.
    private static double Linear(byte channel)
    {
        var value = channel / 255d;
        return value <= .04045 ? value / 12.92 : Math.Pow((value + .055) / 1.055, 2.4);
    }
}
