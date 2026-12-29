using System.Text.Json.Nodes;

namespace Ultima.Server;

/// <summary>Estado materializado do mundo: o que o GameWorld mantém em memória.</summary>
sealed class WorldState
{
    public long OpSeq;                 // ops do journal já consumidas pelo estado
    public int Revision = 1;
    public JsonObject Tiles = new();
    public List<Job> Jobs = [];
    public List<JsonObject> SurfaceEdits = [];   // ops sculpt/paint (replay determinístico no cliente)
    public List<Placement> Placements = [];      // objetos plantados (F6)
    public bool GardenReplaced;                  // the base garden already replaced its area once

    /// <summary>Removes the objects, terrain edits, tiles and jobs centred inside a circle; the rest stays.</summary>
    public void ClearArea(double x, double z, double r)
    {
        bool Inside(double px, double pz) => double.Hypot(px - x, pz - z) <= r;
        bool CellInside(long cx, long cz)
        {
            var (px, pz) = Ultima.Terrain.TerrainMapGrid.CellCenter(cx, cz);
            return Inside(px, pz);
        }
        Placements.RemoveAll(p => Inside(p.X, p.Z));
        SurfaceEdits.RemoveAll(op => J.TryFloat(op["x"], out var px) && J.TryFloat(op["z"], out var pz) && Inside(px, pz));
        Jobs.RemoveAll(job => CellInside(job.Cx, job.Cz));
        foreach (var key in Tiles.Select(tile => tile.Key).ToList())
            if (key.Split(',') is [var cx, var cz] && long.TryParse(cx, out var tx) && long.TryParse(cz, out var tz) && CellInside(tx, tz))
                Tiles.Remove(key);
    }
}

/// <summary>
/// Persistência do mundo (decisão world-store-v1). Implementações gravam ops e devolvem
/// o estado consolidado; o GameWorld nunca sabe o formato — a troca futura para
/// SQLite/MySQL é implementação nova desta interface, sem redesign do jogo.
/// </summary>
interface IWorldStore
{
    /// <summary>Estado completo (snapshot + replay do journal). Chamado uma vez no boot.</summary>
    WorldState Load();

    /// <summary>Registra uma op (kinds: tile/job/jobDone/jobCancel) no journal.</summary>
    void Append(string kind, JsonObject payload);

    /// <summary>Materializa o estado num snapshot e zera o journal (compaction).</summary>
    void Compact(WorldState state);
}
