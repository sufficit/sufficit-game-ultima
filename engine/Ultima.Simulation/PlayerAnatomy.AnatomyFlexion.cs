using System.Text.Json.Serialization;

using Ultima.Models.Core;

namespace Ultima.Terrain;

/// <summary>Unit axis in neutral model space and signed primary-flexion bounds in radians.</summary>
internal sealed record AnatomyFlexion(int AxisX, int AxisY, int AxisZ, double MinRadians, double MaxRadians);
