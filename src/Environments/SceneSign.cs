using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Ultima.Models.Core;

namespace Ultima.Environments;

public sealed record SceneSign(string Text, double X, double Y, double Z, double Width, double Height);
