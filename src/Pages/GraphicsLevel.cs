namespace Ultima.Pages;

public sealed record GraphicsLevel(string Key, string Label, int Minimum, int Maximum, int Step,
    string Unit = "%", string[]? Choices = null, int? Start = null)
{
    internal static readonly GraphicsLevel Resolution = new("resolution", "Resolução da cena", 45, 100, 5);
    internal static readonly GraphicsLevel Density = new("density", "Densidade da grama", 0, 100, 5);
    internal static readonly GraphicsLevel ShadowStrength = new("shadowStrength", "Intensidade das sombras projetadas", 0, 100, 5);
    internal static readonly GraphicsLevel Fxaa = new("fxaa", "Suavização FXAA", -1, 1, 1, Choices: ["Do perfil", "Desligada", "Ligada"]);
    internal static readonly GraphicsLevel Materials = new("materials", "Materiais dos modelos", -1, 1, 1, Choices: ["Do perfil", "Simplificados", "PBR"]);
    internal static readonly GraphicsLevel[] Shadows =
    [
        new("shadowMap", "Resolução do mapa de sombras", 0, 4, 1, Choices: ["Do perfil", "512 px", "1.024 px", "2.048 px", "4.096 px"]),
        new("shadowFilter", "Qualidade do filtro de sombras", 0, 3, 1, Choices: ["Do perfil", "Baixa", "Média", "Alta"]),
        new("shadowDistance", "Alcance das sombras (Cinemático)", 0, 80, 5, " m"),
        new("cascades", "Cascatas de sombra (Cinemático)", 1, 4, 1, ""),
        new("ssao", "Oclusão de contato (SSAO)", -5, 100, 5),
        new("ssaoSamples", "Amostras de oclusão", 0, 24, 4, "")
    ];
    internal static readonly GraphicsLevel[] Terrain =
    [
        new("grassNear", "Distância da grama detalhada", 15, 150, 5),
        new("grassFar", "Alcance da cobertura distante", 40, 150, 5),
        new("vegetation", "Distância de detalhe da vegetação", 15, 150, 5)
    ];
    internal static readonly GraphicsLevel[] Effects =
    [
        new("msaa", "Antisserrilhado (MSAA)", 0, 4, 1, Choices: ["Do perfil", "Desligado", "2×", "4×", "8×"]),
        new("bloom", "Brilho (bloom)", -5, 100, 5),
        new("sharpness", "Nitidez", -5, 100, 5),
        new("depthOfField", "Profundidade de campo", -5, 100, 5),
        new("ibl", "Iluminação ambiente nos materiais PBR", 0, 150, 5),
        new("rain", "Limite de partículas de chuva", 0, 100, 5)
    ];

    internal static readonly GraphicsLevel GraphicsGrassDensity = new("graphicsGrassDensity", "Densidade da grama", 0, 2, 1,
        Choices: ["Leve", "Padrão", "Alta"]);
    internal static readonly GraphicsLevel GraphicsGrassNear = new("graphicsGrassNear", "Alcance da grama", 20, 150, 5);
    internal static readonly GraphicsLevel GraphicsShadows = new("graphicsShadows", "Sombras projetadas", 0, 1, 1,
        Choices: ["Desligadas", "Ligadas"]);
    internal static readonly GraphicsLevel GraphicsAmbient = new("graphicsAmbient", "Intensidade da luz ambiente", 0, 150, 5);
    internal static readonly GraphicsLevel GraphicsOcclusion = new("graphicsOcclusion", "Oclusão de contato (SSAO)", 0, 100, 5);
    internal static readonly GraphicsLevel GraphicsSharpness = new("graphicsSharpness", "Nitidez", 0, 100, 5);
    internal static readonly GraphicsLevel GraphicsBloomStrength = new("graphicsBloomStrength", "Intensidade do brilho", 0, 200, 5, Start: 100);
    internal static readonly GraphicsLevel GraphicsDepthOfField = new("graphicsDepthOfField", "Profundidade de campo", 0, 100, 5);
    internal static readonly GraphicsLevel[] GraphicsTerrain = [GraphicsGrassDensity, GraphicsGrassNear];
    internal static readonly GraphicsLevel[] GraphicsLighting = [GraphicsShadows, GraphicsAmbient, GraphicsOcclusion];

    // One bit each, in the order of the engine's GraphicsFeatures.
    internal static readonly GraphicsLevel[] Switches =
    [
        Switch("graphicsDynamicResolution", "Resolução dinâmica (mantém 60 FPS)"),
        Switch("graphicsFog", "Névoa"),
        Switch("graphicsLanterns", "Luz das luminárias"),
        Switch("graphicsBloom", "Brilho (bloom)"),
        Switch("graphicsFootprints", "Pegadas no chão"),
        Switch("graphicsGrass", "Grama"),
        Switch("graphicsWind", "Vento"),
        Switch("graphicsLightFog", "Névoa leve"),
        Switch("graphicsLightShadows", "Sombras econômicas"),
        Switch("graphicsMultisampling", "Antisserrilhado (MSAA 4×)", 0),
        Switch("graphicsImpactEffects", "Impactos (tremor, som e vibração)")
    ];
    internal static readonly GraphicsLevel[] GraphicsEffects = [.. Switches[1..7], Switches[10], GraphicsBloomStrength, GraphicsSharpness, GraphicsDepthOfField];
    internal static readonly GraphicsLevel[] GraphicsReload = Switches[7..10];

    private static GraphicsLevel Switch(string key, string label, int start = 1) =>
        new(key, label, 0, 1, 1, Choices: ["Desligado", "Ligado"], Start: start);

    internal static readonly GraphicsLevel[] All =
        [Resolution, Density, ShadowStrength, Fxaa, Materials, .. Shadows, .. Terrain, .. Effects, .. GraphicsTerrain, .. GraphicsLighting, GraphicsSharpness, GraphicsBloomStrength, GraphicsDepthOfField, .. Switches];

    internal int Normalize(int value)
    {
        var bounded = Math.Clamp(value, Minimum, Maximum);
        return Minimum + (int)Math.Round((bounded - Minimum) / (double)Step) * Step;
    }

    internal string Display(int value) => Choices is not null ? Choices[value - Minimum] : Key switch
    {
        "resolution" when value == Minimum => "Automática",
        "shadowDistance" or "ssaoSamples" or "cascades" when value == Minimum => "Do perfil",
        _ when value < 0 || Key is "grassNear" or "grassFar" or "vegetation" && value == Minimum => "Do perfil",
        _ => $"{value}{Unit}"
    };
}
