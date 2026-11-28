namespace Ultima.Browser;

internal sealed record PendingGardenQuantity(
    Workshop.GardenProperty Property, string OriginalRequest, bool Increase, string Clarification);
