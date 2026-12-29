namespace Ultima.Terrain;

/// <summary>Ultima's items. This file is game content: another game replaces it and keeps the engine.</summary>
internal static class WorldGardenItems
{
    // The fallen log's low fill covers hollow wood, projecting branches and the empty space around them.
    internal static WorldItemCatalog Create() => new(
        new("flora.pine") { Name = "Pinheiro", Size = 7, Blocking = WorldItemBlocking.Always, TrunkRadius = .28 },
        new("tree.pine") { Name = "Pinheiro" },
        new("rock.boulder") { Name = "Pedra", CarryKind = 1, Density = 2500, Fill = .44 },
        new("rock.boulder2")
            { Name = "Pedra", Size = 1.9, CarryKind = 1, Density = 2500, Fill = .44, Blocking = WorldItemBlocking.Always },
        new("prop.log")
            { Name = "Tronco caído", Size = 2.3, CarryKind = 1, Density = 380, Fill = .065, Blocking = WorldItemBlocking.Always },
        new("prop.stump")
            { Name = "Toco", Size = .75, CarryKind = 1, Density = 360, Fill = .39, Blocking = WorldItemBlocking.Always },
        new("prop.lantern") { Name = "Luminária", Blocking = WorldItemBlocking.Always },
        new("scenery.bush")
            { Name = "Arbusto", Size = .95, CarryKind = 2, Density = 580, Fill = .012, Blocking = WorldItemBlocking.Never },
        new("scenery.bush-lod2") { Size = .95 },
        new("flora.fern")
            { Name = "Samambaia", Size = 1.15, CarryKind = 2, Density = 380, Fill = .014, Blocking = WorldItemBlocking.Never },
        new("flora.flowers")
            { Name = "Flores", Size = .55, CarryKind = 2, Density = 450, Fill = .025, Blocking = WorldItemBlocking.Never },
        new("flora.mushroom")
            { Name = "Cogumelo", Size = .32, CarryKind = 2, Density = 450, Fill = .10, Blocking = WorldItemBlocking.Never },
        new("scenery.grass") { Name = "Tufo de grama" },
        new("scenery.grass2") { Name = "Tufo de grama", Size = .55, Blocking = WorldItemBlocking.Never },
        // The base garden (app/BaseGarden.cs). Size is the largest side of each Sculta model. Only the gate's piers block.
        new("flora.peach") { Name = "Pessegueiro", Size = 3.98, Blocking = WorldItemBlocking.Always, TrunkRadius = .2 },
        new("flora.persimmon") { Name = "Caquizeiro", Size = 4.96, Blocking = WorldItemBlocking.Always, TrunkRadius = .19 },
        new("flora.ipe-yellow") { Name = "Ipê-amarelo", Size = 11.49, Blocking = WorldItemBlocking.Always, TrunkRadius = .36 },
        new("flora.ipe-pink") { Name = "Ipê-rosa", Size = 10.88, Blocking = WorldItemBlocking.Always, TrunkRadius = .36 },
        new("flora.lotus") { Name = "Lótus", Size = 1.05, Blocking = WorldItemBlocking.Never },
        new("prop.moon-gate") { Name = "Portal", Size = 6.08, Blocking = WorldItemBlocking.Never },
        new("prop.gate-pier") { Name = "Pilar de pedra", Size = 2.4, Blocking = WorldItemBlocking.Always },
        new("prop.stone-lantern") { Name = "Lanterna de pedra", Size = 1.8, Blocking = WorldItemBlocking.Always },
        new("prop.pagoda") { Name = "Pagode", Size = 4.4, Blocking = WorldItemBlocking.Always },
        new("fauna.koi") { Name = "Carpa", Size = .61, Blocking = WorldItemBlocking.Never },
        new("fauna.crane") { Name = "Grou", Size = 1.44, Blocking = WorldItemBlocking.Always },
        new("fauna.deer") { Name = "Cervo", Size = 1.72, Blocking = WorldItemBlocking.Always },
        new("ore.iron") { Name = "Minério de ferro" },
        new("ore.copper") { Name = "Minério de cobre" },
        new("stone.pebble") { Name = "Pedra" },
        new("material.water") { Name = "Água" },
        new("material.rock") { Name = "Rocha" });
}
