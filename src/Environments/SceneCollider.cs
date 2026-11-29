namespace Ultima.Environments;

/// <summary>An invisible axis-aligned movement collider in world metres.</summary>
public sealed record SceneCollider(double X, double Y, double Z, double Width, double Height, double Depth);
