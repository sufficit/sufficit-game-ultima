using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Ultima.Models.Core;

namespace Ultima.Environments;

public sealed record SceneCamera(double Alpha, double Beta, double Radius, double TargetX, double TargetY, double TargetZ);
