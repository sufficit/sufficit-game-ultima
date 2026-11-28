using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ultima.Models.Core;

public sealed class ModelPackageEntry
{
    /// <summary>Caminho relativo ao site, ex.: "models/Ultima.Models.Trees.dll".</summary>
    public string File { get; set; } = "";
    /// <summary>SHA-256 do arquivo em hexadecimal minúsculo (obrigatório).</summary>
    public string Sha256 { get; set; } = "";
    public int CoreApi { get; set; }
}
