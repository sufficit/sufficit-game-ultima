using System.Numerics;
using Ultima.Terrain;

// The engine keeps the objects placed on the map drawn with no scene, page or graphics card.
internal static class WorldPlacementLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var placed = new WorldPlacedObjects();
        var stood = new List<string>();
        var places = new Dictionary<string, Vector3>();
        var shown = new Dictionary<string, bool>();
        var dropped = new List<string>();
        var layer = new WorldPlacementLayer<string>(placed, (drawn, item) =>
        {
            stood.Add(drawn);
            places[drawn] = item.Translation;
        }, (drawn, at, _) => places[drawn] = at, (drawn, visible) => shown[drawn] = visible, dropped.Add);
        void Put(string uid, string asset, float x, bool ownHeight, string drawn)
        {
            placed.Set(uid, new(asset, new(x, 0, 0), Quaternion.Identity, Vector3.One, ownHeight, .5, () => null));
            layer.Add(uid, drawn);
        }

        Put("a", "test.stone", 2, false, "stone");
        Put("b", "test.stone", 10, true, "shelf");
        Put("k", WorldKoiSwim.Asset, 5, true, "koi");
        check("A drawn placement stands where its object is", stood.SequenceEqual(["stone", "shelf", "koi"]) && places["stone"].X == 2);

        layer.Hide(new HashSet<string> { "placed:a" });
        check("A collected placement is hidden, not dropped", !shown["stone"] && shown["shelf"] && dropped.Count == 0);

        layer.Ground((x, _) => x);
        check("Only placements without their own height follow the ground",
            Math.Abs(places["stone"].Y - 1.48f) < .0001f && places["shelf"].Y == 0);

        layer.Swim(1000);
        check("Only the placed koi swim", places["koi"] != new Vector3(5, 0, 0) &&
            Vector3.Distance(places["koi"], new(5, 0, 0)) < 1 && places["shelf"] == new Vector3(10, 0, 0));

        Put("b", "test.stone", 11, true, "shelf2");
        check("A placement drawn again replaces its former drawing", dropped.SequenceEqual(["shelf"]) && layer.Drawn["b"] == "shelf2");

        layer.Clear();
        check("Another map drops everything drawn", layer.Drawn.Count == 0 && dropped.Count == 4);
    }
}
