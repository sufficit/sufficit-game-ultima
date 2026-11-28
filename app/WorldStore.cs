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
