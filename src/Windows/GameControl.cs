using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ultima.Windows;

public sealed record GameControl(
    string Type, string? Text = null, string? Bind = null, string? Action = null,
    string? When = null, string? Style = null, string? Icon = null, string? Id = null,
    string? Label = null, int? MaxLength = null, GameControl[]? Children = null, string? DisabledWhen = null);
