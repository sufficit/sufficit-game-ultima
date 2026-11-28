using System;
using System.Collections.Generic;

namespace Ultima.Rules;

public static class AbilityGeneration
{
    public static readonly int[] StandardArray = { 15, 14, 13, 12, 10, 8 };

    public const int PointBuyBudget = 27;

    public static int PointCost(int score) => score switch
    {
        8 => 0, 9 => 1, 10 => 2, 11 => 3, 12 => 4, 13 => 5, 14 => 7, 15 => 9,
        _ => throw new ArgumentOutOfRangeException(nameof(score), "Compra de pontos aceita valores de 8 a 15.")
    };

    public static bool IsValidPointBuy(IReadOnlyCollection<int> scores)
    {
        if (scores.Count != 6) return false;
        int total = 0;
        foreach (int score in scores)
        {
            if (score < 8 || score > 15) return false;
            total += PointCost(score);
        }
        return total <= PointBuyBudget;
    }

    /// <summary>Geração aleatória: rola 4d6 e soma os três maiores, seis vezes.</summary>
    public static int[] RollRandom(IRandomSource random)
    {
        var scores = new int[6];
        for (int i = 0; i < scores.Length; i++) scores[i] = Dice.Roll("4d6kh3", random).Total;
        return scores;
    }
}
