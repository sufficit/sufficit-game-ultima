namespace Ultima.Terrain;

/// <summary>
/// The highlight of coily strands: its strength, how much it stretches along the fibre, and the small coloured
/// transmission that gives backlit coils a rim without lighting the whole surface.
/// </summary>
internal readonly record struct WorldHairCoil(float Specular, float Anisotropy, float Transmission);
