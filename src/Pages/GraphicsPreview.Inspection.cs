using System.Globalization;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.WebGpu;

namespace Ultima.Pages;

// Model facts, the renderer in use and click-to-identify. Picking runs in C# against the Sufficit Graphics scene, so
// it is only offered on the WebGPU path; the WebGL fallback keeps orbit and zoom.
public partial class GraphicsPreview
{
    // Highlight colour: the game's accent, added as emission so the part stays readable under any light.
    private static readonly System.Numerics.Vector3 HighlightGlow = new(.35f, .22f, .05f);

    private string? _details;
    private string? _picked;
    private string? _adapter;
    private readonly List<(MeshPrimitive Primitive, Material? Material)> _highlighted = [];

    private static string Describe(Scene scene)
    {
        // Parts are the primitives of the meshes: what a click can select.
        var primitives = scene.Traverse().Where(node => node.Mesh is not null).SelectMany(node => node.Mesh!.Primitives).ToArray();
        var parts = primitives.Length;
        var materials = primitives.Select(primitive => primitive.Material).Where(material => material is not null).Distinct().Count();
        var textures = primitives.Select(primitive => primitive.Material).Where(material => material is not null)
            .SelectMany(material => new[] { material!.BaseColorTexture, material.NormalTexture, material.MetallicRoughnessTexture,
                material.OcclusionTexture, material.EmissiveTexture })
            .Where(reference => reference is not null).Select(reference => reference!.Texture).Distinct().Count();
        return $"{Number(parts)} {Plural(parts, "peça", "peças")} · {Number(scene.CountTriangles())} triângulos · " +
            $"{Number(materials)} {Plural(materials, "material", "materiais")} · {Number(textures)} {Plural(textures, "textura", "texturas")}";
    }

    private async Task ReadyAsync(WebGpuRenderer renderer)
    {
        await PrepareLightIndicatorAsync(renderer);
        var stats = await renderer.StatsAsync();
        _adapter = $"Desenhado em WebGPU ({stats.Adapter}).";
        StateHasChanged();
    }

    // A click selects the part under the pointer, or clears the selection when it missed every mesh.
    private void Picked(PointerPick pick)
    {
        ClearHighlight();
        if (pick.Hit is not { } hit)
        {
            _picked = null;
            return;
        }
        // A part is one primitive of the mesh (the trunk or the leaves of a tree, for example). Its material can be shared
        // with other parts, so the highlighted part gets its own copy until the next click.
        var primitive = hit.Primitive;
        var material = primitive.Material;
        _highlighted.Add((primitive, material));
        var glow = material?.Clone() ?? new Material();
        glow.EmissiveFactor = HighlightGlow;
        glow.EmissiveStrength = 1;
        primitive.Material = glow;
        var name = hit.Node.Name ?? hit.Node.Mesh?.Name ?? "peça sem nome";
        var surface = material?.Name is { Length: > 0 } materialName ? $" (material {materialName})" : "";
        _picked = $"Peça selecionada: {name}{surface}, a {hit.Distance.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',')} m da câmera.";
    }

    private void ClearHighlight()
    {
        foreach (var (primitive, material) in _highlighted) primitive.Material = material;
        _highlighted.Clear();
    }

    private static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture).Replace(',', '.');

    private static string Plural(long count, string one, string many) => count == 1 ? one : many;
}
