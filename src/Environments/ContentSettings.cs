using Ultima.Terrain;

namespace Ultima.Environments;

/// <summary>The rules and items one environment changes over the content of its kind (garden or room).</summary>
public sealed record ContentSettings(RuleSettings? Rules = null, ItemSettings[]? Items = null)
{
    internal bool IsValid() => Rules?.IsValid() != false &&
        (Items is null || (Items.Length <= 200 && Items.All(item => item?.IsValid() == true) &&
            Items.Select(item => item.Id).Distinct(StringComparer.Ordinal).Count() == Items.Length));

    internal WorldContent Apply(WorldContent content) => content with
    {
        Rules = Rules?.Apply(content.Rules) ?? content.Rules,
        Items = Items is null ? content.Items : content.Items.With(
            Items.Select(item => item.Apply(content.Items.Find(item.Id) ?? new WorldItem(item.Id)))),
    };
}
