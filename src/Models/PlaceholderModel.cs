using System.Net.Http.Json;
using System.Reflection;
using System.Security.Cryptography;
using Microsoft.JSInterop;
using Ultima.Models.Core;

namespace Ultima.Models;

/// <summary>Marcador provisório (caixa cinza) usado quando um modelo esperado não carrega.</summary>
internal sealed class PlaceholderModel(string id) : ModelBase
{
    public override string Id => id;
    public override string Name => "Marcador provisório";
    public override string Category => "placeholder";

    protected override void Compose(ModelBuilder b)
    {
        b.Material("placeholder", color: [0.6, 0.6, 0.62], emissive: [0.08, 0.08, 0.08])
         .Group("body", "placeholder")
         .Box("body", 0.6, 1.2, 0.6, sink: 0.05);
    }
}
