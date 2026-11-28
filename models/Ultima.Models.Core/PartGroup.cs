namespace Ultima.Models.Core;

public sealed class PartGroup
{
    public string Id { get; set; } = "";
    public string Material { get; set; } = "";
    public bool CastShadow { get; set; } = true;
    public List<PartDef> Parts { get; set; } = [];
    /// <summary>Deformações aplicadas ao grupo inteiro, em ordem.</summary>
    public List<ModifierDef> Modifiers { get; set; } = [];
}
