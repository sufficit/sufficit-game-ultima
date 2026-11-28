using System.Net.Http.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

using Ultima.Models.Core;

namespace Ultima.Environments;

public sealed record SceneWalkSettings(double X, double Z, double Yaw, double MinX, double MaxX, double MinZ, double MaxZ)
{
    internal bool IsValid() => new[] { X, Z, Yaw, MinX, MaxX, MinZ, MaxZ }.All(value => Math.Abs(value) <= 500) &&
        X > MinX + .26 && X < MaxX - .26 && Z > MinZ + .26 && Z < MaxZ - .26;
}
