using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Ultima.Models.Core;

namespace Ultima.Environments;

public sealed record SceneBox(double X, double Y, double Z, double Width, double Height, double Depth,
    string Color, string? Station, string? Material = null, bool Solid = false);
