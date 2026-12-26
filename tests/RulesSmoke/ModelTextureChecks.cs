using System.Runtime.InteropServices;
using Ultima.Models.Core;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

// The Graphics scene draws bark and rock with the relief their height map describes.
internal static class ModelTextureChecks
{
    internal static void Run(Action<string, bool> check)
    {
        const int size = GraphicsModelBuilder.TextureSize;
        var bark = GraphicsModelBuilder.Material(new MaterialDef { Id = "bark", Texture = "bark", BumpStrength = 3.2, UScale = 2 });
        check("Bark has a relief that repeats with its colours",
            bark.NormalTexture is { Transform: { } relief } && bark.BaseColorTexture is { Transform: { } colours } && relief.Equals(colours));
        check("Rock has a relief", GraphicsModelBuilder.Material(new MaterialDef { Id = "stone", Texture = "rock", BumpStrength = 4 }).NormalTexture is not null);
        check("Materials without a relief strength or a height map stay flat",
            GraphicsModelBuilder.Material(new MaterialDef { Id = "flat", Texture = "rock" }).NormalTexture is null &&
            GraphicsModelBuilder.Material(new MaterialDef { Id = "leaves", Texture = "foliage", BumpStrength = 3 }).NormalTexture is null);

        // Every other row of the small bark falls on the same point of the trunk in the large one.
        var small = TerrainSceneryTextures.Bark(size / 2);
        var large = TerrainSceneryTextures.Bark(size);
        var same = true;
        for (var y = 0; y < size / 2; y++)
        for (var x = 0; x < size / 2; x++)
            same &= Math.Abs(small[(y * (size / 2) + x) * 4] - large[(y * 2 * size + x * 2) * 4]) <= 1;
        check("A larger bark texture draws the same bark", same);

        // Heights that grow down the rows face up, towards the top of the texture; heights that grow to the right face left.
        var heights = new float[size * size];
        for (var i = 0; i < heights.Length; i++) heights[i] = i / size * .01f;
        var down = GraphicsModelBuilder.Relief(MemoryMarshal.AsBytes(heights.AsSpan()), 4);
        for (var i = 0; i < heights.Length; i++) heights[i] = i % size * .01f;
        var right = GraphicsModelBuilder.Relief(MemoryMarshal.AsBytes(heights.AsSpan()), 4);
        const int middle = (size / 2 * size + size / 2) * 4;
        check("The relief follows the renderer's axes", down[middle + 1] > 132 && right[middle] < 123);
    }
}
