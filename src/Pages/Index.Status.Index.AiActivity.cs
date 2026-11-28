using Sufficit.Blazor.UI.Components;

namespace Ultima.Pages;

public partial class Index
{
    // --- What the AI is doing now, summarized for the status card (even collapsed) ---
    // Shown only when something happens or fails; "off", "checking", "unsupported" and "ready"
    // stay in the AI panel. Details and "Try again" remain in the panel.
    private sealed record AiActivity(string Label, double Progress, bool ShowProgress, Sufficit.Blazor.UI.Components.SUITone Tone);
}
