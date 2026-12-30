using Ultima.Terrain;

// What changed on the map between two lists of the server is decided with no scene, page or graphics card.
internal static class WorldMarkListChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var list = new WorldMarkList<(long, long), WorldMapTile>(tile => (tile.X, tile.Z));
        WorldMapTile path = new(1, 2, "path"), rock = new(3, 4, "rock"), water = new(1, 2, "water");

        var first = list.Update([path, rock]);
        check("The first list shows every mark, in its order", first.Changed.SequenceEqual([path, rock]) && first.Gone.Count == 0);
        var same = list.Update([new(3, 4, "rock"), new(1, 2, "path")]);
        check("The same marks in another order change nothing", same.Changed.Count == 0 && same.Gone.Count == 0);
        var next = list.Update([water]);
        check("A cell with another type is shown again", next.Changed.SequenceEqual([water]));
        check("A cell that left the list is taken away, once",
            next.Gone.SequenceEqual([(3L, 4L)]) && list.Update([water]).Gone.Count == 0);
        check("A cell that comes back is shown again", list.Update([water, rock]).Changed.SequenceEqual([rock]));

        check("A job's line has its owner and its progress", WorldMapJob.Line("Ana", 43) == "Ana - 43%");
    }
}
