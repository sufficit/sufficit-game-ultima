using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Ultima.Browser;
using Ultima.Npc;
using Ultima.Windows;

namespace Ultima.Pages;

public partial class Index
{
    private sealed record LocalAiStatus(string State, double Progress, string Detail, string? Model, double? LastReplyMs, string? ModelKey);
}
