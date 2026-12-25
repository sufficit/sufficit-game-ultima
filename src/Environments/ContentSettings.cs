using Ultima.Terrain;

namespace Ultima.Environments;

/// <summary>
/// The rules, items and character models one environment changes over the content of its kind (garden or room), and
/// what the characters of a room say. The page reads the dialogue; the scene does not use it.
/// </summary>
public sealed record ContentSettings(RuleSettings? Rules = null, ItemSettings[]? Items = null,
    CharacterModelSettings? Models = null, DialogueSettings? Dialogue = null)
{
    internal bool IsValid() => Rules?.IsValid() != false && Models?.IsValid() != false && Dialogue?.IsValid() != false &&
        (Items is null || (Items.Length <= 200 && Items.All(item => item?.IsValid() == true) &&
            Items.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() == Items.Length));

    internal WorldContent Apply(WorldContent content) => content with
    {
        Rules = Rules?.Apply(content.Rules) ?? content.Rules,
        Cast = Models?.Apply(content.Cast) ?? content.Cast,
        Items = Items is null ? content.Items : content.Items.With(
            Items.Select(item => item.Apply(content.Items.Find(item.Id) ?? new WorldItem(item.Id)))),
    };
}
