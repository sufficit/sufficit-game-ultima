using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    // Recognize only a bare relative request whose model and property resolve uniquely.
    // The player supplies the amount before the normal tool and confirmation flow.
    private static string? MissingGardenQuantity(string text, IEnumerable<GardenProperty> properties)
    {
        var request = BareRelativeGardenEdit().Match(NormalizeGardenLabel(text));
        if (!request.Success) return null;

        var model = request.Groups["model"].Value;
        var label = request.Groups["property"].Value;
        var matches = properties.Where(property =>
        {
            if (property.Unit is not ("m" or "lm") || property.Label is null) return false;
            var modelName = NormalizeGardenLabel(property.Model);
            var propertyName = NormalizeGardenLabel(property.Label);
            return (model == modelName || model == modelName + "s") &&
                (label == propertyName || propertyName.StartsWith(label + " ", StringComparison.Ordinal));
        }).Take(2).ToArray();
        if (matches.Length != 1) return null;

        var match = matches[0];
        var action = request.Groups["verb"].Value is "aumente" or "eleve" ? "aumentar" : "reduzir";
        var example = match.Unit == "m" ? "30 cm" : "100 lm";
        return $"Em quanto você quer {action} {request.Groups["article"].Value} {match.Label!.ToLowerInvariant()}? " +
            $"Acrescente a medida ao pedido, por exemplo {example}.";
    }

    private static string NormalizeGardenLabel(string text)
    {
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var normalized = new string(decomposed.Where(character =>
            CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark).ToArray());
        return string.Join(' ', normalized.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    [GeneratedRegex(@"\A(?<verb>aumente|eleve|reduza|diminua|abaixe) (?<article>a|o) (?<property>[a-z]+(?: [a-z]+)*?) (?:da|do|das|dos|dessa|desse|dessas|desses) (?<model>[a-z]+(?: [a-z]+)*?)[.!]?\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex BareRelativeGardenEdit();
}
