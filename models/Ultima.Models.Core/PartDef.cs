namespace Ultima.Models.Core;

/// <summary>Forma primitiva já posicionada pelo <see cref="ModelBuilder"/>.</summary>
public sealed class PartDef
{
    public string Id { get; set; } = "";
    /// <summary>"cylinder" (cone se DiameterTop = 0), "sphere", "icosphere", "box" ou "plane".</summary>
    public string Shape { get; set; } = "cylinder";
    public double DiameterBottom { get; set; }
    public double DiameterTop { get; set; }
    public double Diameter { get; set; }
    public double Width { get; set; }
    public double Depth { get; set; }
    public double Height { get; set; }
    public int Tessellation { get; set; } = 12;
    public int Subdivisions { get; set; } = 2;
    /// <summary>Altura da BASE da parte (não do centro), relativa à origem do modelo.</summary>
    public double BaseY { get; set; }
    public double X { get; set; }
    public double Z { get; set; }
    /// <summary>Escala não uniforme da parte (1 = sem escala), aplicada antes da fusão do grupo.</summary>
    public double ScaleX { get; set; } = 1;
    public double ScaleY { get; set; } = 1;
    public double ScaleZ { get; set; } = 1;
    /// <summary>Parte em que esta se apoia ("" = chão).</summary>
    public string RestsOn { get; set; } = "";
}
