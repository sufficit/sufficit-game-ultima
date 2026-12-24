using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>A running map job as drawn: its cell, its ring and its label.</summary>
internal sealed record GraphicsMapJob(long X, long Z, Node Ring, Node Label, string Text);
