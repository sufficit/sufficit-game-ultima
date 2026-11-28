namespace Ultima.Models.Core;

/// <summary>Erro de regra do Core (ex.: parte flutuando). O modelo é rejeitado e vira marcador.</summary>
public sealed class ModelValidationException(string message) : Exception(message);
