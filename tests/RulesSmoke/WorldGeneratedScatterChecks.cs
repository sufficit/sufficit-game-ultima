using Ultima.Models.Core;
using Ultima.Models.Rocks;
using Ultima.Models.Trees;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

// The generated pines and boulders are planted with no scene, page or graphics card.
internal static class WorldGeneratedScatterChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const string pineId = "tree.pine", rockId = "rock.boulder";
        double[] catalog = [12, 1, 1.2, 15, .4, 9, 6], stones = [12, 1, 1.2, 15, .4, 0, 6];
        var surface = new TerrainSurface(flatHeight: 0);
        var tree = new PineTree().Build(ModelParams.Default);
        var rock = new Boulder().Build(ModelParams.Default);
        var garden = WorldContent.Current;
        var (x, z) = (garden.Cast.GuideX, garden.Cast.GuideZ);
        try
        {
            WorldContent.Use(garden with
            {
                Scenery = garden.Scenery with { Instances = new() { [pineId] = catalog, [rockId] = stones } },
            });

            var pines = WorldGeneratedScatter.Plant(tree, surface);
            double[] sunk = [.. catalog];
            sunk[5] = tree.GroundSink;
            check("Generated pines are planted as deep as their model says, with the catalog left as it was",
                pines.Count == 1 && catalog[5] == 9 && Same(pines[0].Copies, WorldScatterCopies.Plant("tree", pineId, sunk, surface, x, z)));
            check("Generated pines keep their names, ids and what they block",
                pines[0] is { Name: pineId, Key: pineId, IdPrefix: "pine:", Asset: pineId, Shape: not null, CameraShape: not null } &&
                pines[0].Radius == tree.CollisionRadius);

            var planted = WorldGeneratedScatter.Plant(rock, surface);
            var names = rock.Groups.Select(group => $"model-{rockId}-{group.Id}").ToArray();
            check("Each generated boulder is followed by its loose stones",
                planted.Select(model => model.Name).SequenceEqual(names.SelectMany(name => new[] { name, name + "-loose" })));
            check("Generated boulders and loose stones keep their ids and what they block",
                planted.All(model => model.IdPrefix == $"scenery:{model.Name}:" && model.Asset == rockId && model.Shape is not null) &&
                planted[0].Key == rockId && planted[0].Radius == rock.CollisionRadius &&
                planted[1].Key == planted[1].Name && planted[1].Radius == 0);
            check("Generated boulders and loose stones stand where their seeds put them",
                Same(planted[0].Copies, WorldScatterCopies.Plant("instances", names[0], stones, surface, x, z)) &&
                Same(planted[1].Copies, WorldGeneratedModel.Create(rock)[0].PlantLoose(names[0] + "-loose", surface, x, z)));

            rock.Id = "rock.other";
            check("A generated model the garden does not scatter plants nothing", WorldGeneratedScatter.Plant(rock, surface).Count == 0);
        }
        finally { WorldContent.Use(garden); }
    }

    private static bool Same(WorldScatterCopies copies, WorldScatterCopies expected) =>
        copies.Count > 0 && copies.Translations.AsSpan().SequenceEqual(expected.Translations) &&
        copies.Scales.AsSpan().SequenceEqual(expected.Scales) && copies.Rotations.AsSpan().SequenceEqual(expected.Rotations);
}
