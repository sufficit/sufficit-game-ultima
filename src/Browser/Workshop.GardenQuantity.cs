using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    // Recognize only a bare relative request whose model and property resolve uniquely.
    // The player supplies the amount before the normal tool and confirmation flow.
    private static PendingGardenQuantity? MissingGardenQuantity(string text, IEnumerable<GardenProperty> properties)
    {
        var original = NormalizeGardenLabel(text);
        var request = BareRelativeGardenEdit().Match(original);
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
        var increase = request.Groups["verb"].Value is "aumente" or "eleve";
        var action = increase ? "aumentar" : "reduzir";
        var example = match.Unit == "m" ? "30 cm" : "100 lm";
        var clarification = $"Em quanto você quer {action} {request.Groups["article"].Value} {match.Label!.ToLowerInvariant()}? " +
            $"Informe a medida, por exemplo {example}.";
        return new(match, original.TrimEnd('.', '!'), increase, clarification);
    }

    internal static GuardianTurnResult? ResolveGardenQuantity(PendingGardenQuantity pending, string text)
    {
        const string source = "Oficina do jardim";
        var input = NormalizeGardenLabel(text);
        if (input.StartsWith(pending.OriginalRequest + " ", StringComparison.Ordinal))
            input = input[(pending.OriginalRequest.Length + 1)..];
        var match = GardenQuantityAnswer().Match(input);
        if (!match.Success) return null;

        var unit = match.Groups["unit"].Value;
        var factor = (pending.Property.Unit, unit) switch
        {
            ("m", "m" or "metro" or "metros") => 1d,
            ("m", "cm" or "centimetro" or "centimetros") => .01,
            ("lm", "lm" or "lumen" or "lumens") => 1d,
            _ => 0d
        };
        var number = match.Groups["amount"].Value.Replace(',', '.');
        if (factor == 0 || !double.TryParse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var amount) ||
            !double.IsFinite(amount) || amount <= 0)
            return new(pending.Clarification, source, KeepDraft: true, QualityOutcome: "no_change") { PendingQuantity = pending };

        var delta = amount * factor * (pending.Increase ? 1 : -1);
        var proposal = CreateModelProposal(pending.Property, "add", JsonSerializer.SerializeToElement(delta), null);
        return new(proposal.Preview, source, KeepDraft: true, Proposal: proposal);
    }

    [GeneratedRegex(@"\A(?:(?:em|de) )?(?<amount>[+-]?[0-9]+(?:[.,][0-9]+)?) *(?<unit>[a-z%]+)?(?: cada)?[.!]?\z",
        RegexOptions.CultureInvariant)]
    private static partial Regex GardenQuantityAnswer();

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
