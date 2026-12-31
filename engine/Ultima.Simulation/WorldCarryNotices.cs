using System.Globalization;

namespace Ultima.Terrain;

/// <summary>What the player reads while lifting, dragging and putting down an object. It uses no renderer type.</summary>
internal static class WorldCarryNotices
{
    internal const string NoFooting = "Apoie os pés no chão para manusear o objeto.";
    internal const string NothingNear = "Aproxime-se e vire para um objeto que possa carregar.";
    internal const string NoRoom = "Não há espaço para colocar o objeto aqui.";
    internal const string PutDown = "Objeto colocado no chão.";
    internal const string Released = "Objeto solto.";

    /// <summary>The answer to an attempt to take <paramref name="item"/>, read before it leaves its place.</summary>
    internal static string Grabbed<TSet>(PlayerGrab result, WorldCarryItem<TSet> item, double effort) where TSet : WorldScatterSet =>
        Grabbed(result, item.Set.Asset, item.Mass, item.Rooted, effort);

    /// <summary>
    /// The answer to an attempt to take an object of <paramref name="mass"/> kilograms. <paramref name="uprooting"/>
    /// tells a plant still in the ground; <paramref name="effort"/> is the share of the player's strength it takes.
    /// </summary>
    internal static string Grabbed(PlayerGrab result, string asset, double mass, bool uprooting, double effort)
    {
        var label = WorldResourceLabels.Label(asset);
        var weight = mass.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',') + " kg";
        return result switch
        {
            PlayerGrab.Lifted => $"{(uprooting ? "Arrancando" : "Pegando")} {label} · ≈ {weight} · esforço {Math.Round(effort * 100)}%",
            PlayerGrab.Dragged => $"{label} · ≈ {weight}. Avance para empurrar, recue para puxar ou ande de lado para mudar o apoio. Aperte o mesmo botão para soltar.",
            PlayerGrab.OutOfReach => "Aproxime-se do ponto de apoio para mover o objeto.",
            _ => $"{label} pesa cerca de {weight} e está pesado demais para levantar.",
        };
    }
}
