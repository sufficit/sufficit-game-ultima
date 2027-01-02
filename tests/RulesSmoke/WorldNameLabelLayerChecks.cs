using System.Numerics;
using Ultima.Terrain;

// The engine keeps the name labels of other players with no scene, page or graphics card.
internal static class WorldNameLabelLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var log = new List<string>();
        var places = new Dictionary<string, (Vector3 Position, float Yaw)>();
        var feet = new Dictionary<int, Vector3> { [1] = new(2, 1, 3), [2] = new(-4, 0, 0) };
        var layer = new WorldNameLabelLayer<string>(text =>
        {
            log.Add("draw " + text);
            return "plate " + text;
        }, serial => feet[serial], serial => serial == 2 ? .5f : 0,
            (label, position, yaw) => places[label] = (position, yaw), label => log.Add("drop " + label));

        layer.Set(1, " João ");
        layer.Set(2, "Ana");
        layer.Set(3, null);
        check("Each named body gets a label, and a body without a name gets none",
            log.SequenceEqual(["draw " + WorldLabelText.Name(" João "), "draw Ana"]) && layer.Drawn.Count == 2);

        layer.Place(new(2, 9, 8));
        var standing = places[layer.Drawn[1]];
        check("A label stands above its body and turns to the eye",
            standing.Position == new Vector3(2, 1 + WorldLabelHeight.Name(0), 3) && standing.Yaw == 0);
        check("A seated body lowers its label",
            places["plate Ana"].Position == new Vector3(-4, WorldLabelHeight.Name(.5f), 0));

        feet[2] = new(5, 0, 5);
        layer.Place(Vector3.Zero);
        check("A label follows its body", places["plate Ana"].Position.X == 5 && places["plate Ana"].Position.Z == 5);

        log.Clear();
        layer.Set(2, "Bia");
        check("A new name replaces the label", log.SequenceEqual(["drop plate Ana", "draw Bia"]) && layer.Drawn[2] == "plate Bia");

        log.Clear();
        layer.Set(2, " ");
        layer.Remove(2);
        check("A cleared name loses its label, once", log.SequenceEqual(["drop plate Bia"]) && !layer.Drawn.ContainsKey(2));
    }
}
