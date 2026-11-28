using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ultima.Models.Core;

/// <summary>Catálogo models.json: lista dos pacotes de modelos que o jogo pode carregar.</summary>
public sealed class ModelCatalog
{
    public int CoreApi { get; set; }
    public List<ModelPackageEntry> Packages { get; set; } = [];
}
