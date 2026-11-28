namespace Ultima.Models.Core;

/// <summary>
/// Descrição de um modelo em dados puros (serializável em JSON). Não depende do motor 3D:
/// o renderizador genérico do jogo (Babylon.js) e o servidor podem ler o mesmo formato.
/// Unidades em metros; origem do modelo = ponto de apoio no chão (y = 0).
/// </summary>
public sealed class ModelDescriptor
{
    public int CoreApi { get; set; } = ModelCore.ApiVersion;
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public int Version { get; set; }
    public string Category { get; set; } = "";
    public List<MaterialDef> Materials { get; set; } = [];
    /// <summary>Grupos de partes; cada grupo vira uma malha (mesmo material) no motor.</summary>
    public List<PartGroup> Groups { get; set; } = [];
    public SkeletalClip? CrowdWalk { get; set; }
    public Dictionary<string, ActionClip>? Actions { get; set; }
    public Bounds Bounds { get; set; } = new();
    /// <summary>Raio de colisão no plano XZ (0 = sem colisão).</summary>
    public double CollisionRadius { get; set; }
    /// <summary>Quanto a base pode afundar no terreno para não deixar vão em encostas.</summary>
    public double GroundSink { get; set; }
}
