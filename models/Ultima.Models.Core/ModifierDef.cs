namespace Ultima.Models.Core;

public sealed class ModifierDef
{
    /// <summary>"jitter" (silhueta orgânica), "flute" (estrias verticais), "ao" (oclusão assada).</summary>
    public string Kind { get; set; } = "";
    public double Amount { get; set; }
    public int Seed { get; set; }
}
