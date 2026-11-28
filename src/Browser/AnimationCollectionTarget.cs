using System.Text.Json.Serialization;

namespace Ultima.Browser;

internal sealed record AnimationCollectionTarget(CollectedResource Resource, GroundPoint? Point);
