namespace Ultima.Rules;

/// <summary>One message on screen and how many times it was asked for while it was there.</summary>
public sealed record Notice(Guid Id, string Message, string Severity, int Count, TimeSpan Duration, DateTime ExpiresAt, bool Held = false);
