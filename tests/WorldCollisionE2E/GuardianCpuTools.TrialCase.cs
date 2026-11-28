using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class GuardianCpuTools
{
    private sealed record TrialCase(string Text, string? Property = null, string? Operation = null,
        string? Value = null, bool UseHistory = false)
    {
        internal bool Matches(string? output)
        {
            if (output is null) return false;
            try
            {
                using var envelope = JsonDocument.Parse(output);
                var calls = envelope.RootElement.GetProperty("calls");
                if (Property is null) return calls.GetArrayLength() == 0;
                if (calls.GetArrayLength() != 1) return false;
                var function = calls[0].GetProperty("function");
                var color = Value!.StartsWith('#');
                var tool = color ? "set_model_color" : "customize_model";
                if (function.GetProperty("name").GetString() != tool) return false;
                using var arguments = JsonDocument.Parse(function.GetProperty("arguments").GetString() ?? "");
                var args = arguments.RootElement;
                var value = args.GetProperty("value");
                return args.GetProperty("property").GetString() == Property
                    && !args.TryGetProperty("uid", out _)
                    && (color || args.GetProperty("operation").GetString() == Operation)
                    && (color
                        ? value.ValueKind == JsonValueKind.String && string.Equals(value.GetString(), Value, StringComparison.OrdinalIgnoreCase)
                        : value.ValueKind == JsonValueKind.Number && value.GetDouble() == double.Parse(Value, System.Globalization.CultureInfo.InvariantCulture));
            }
            catch (Exception error) when (error is JsonException or KeyNotFoundException or InvalidOperationException)
            {
                return false;
            }
        }
    }
}
