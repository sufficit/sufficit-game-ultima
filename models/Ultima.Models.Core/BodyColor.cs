namespace Ultima.Models.Core;

/// <summary>A color expressed as red, green, and blue channels in the range 0 to 1.</summary>
public readonly record struct BodyColor(double Red, double Green, double Blue)
{
    public double[] ToArray() => [Red, Green, Blue];
}
