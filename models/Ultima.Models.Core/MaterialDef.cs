namespace Ultima.Models.Core;

public sealed class MaterialDef
{
    public string Id { get; set; } = "";
    /// <summary>Textura procedural do Core: "bark", "foliage", "rock", "none".</summary>
    public string Texture { get; set; } = "none";
    /// <summary>Cor difusa RGB 0..1 (multiplica a textura quando houver).</summary>
    public double[] Color { get; set; } = [1, 1, 1];
    public double[] Emissive { get; set; } = [0, 0, 0];
    public double Specular { get; set; } = 0.02;
    public double BumpStrength { get; set; }
    public double UScale { get; set; } = 1;
}
