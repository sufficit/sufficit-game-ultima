namespace Ultima.Models.Core;

public sealed record ActionClip(double Duration, double Bend, double Reach, ActionMarker[] Markers);
