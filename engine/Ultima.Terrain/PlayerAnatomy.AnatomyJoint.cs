using System.Text.Json.Serialization;

using Ultima.Models.Core;

namespace Ultima.Terrain;

// Neutral joint pivots in model-space meters. A parent precedes its children.
internal sealed record AnatomyJoint(string Name, string Parent, double X, double Y, double Z, string Motion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AnatomyFlexion? Flexion = null);
