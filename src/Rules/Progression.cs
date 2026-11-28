using System;
using System.Collections.Generic;

namespace Ultima.Rules;

public static class Progression
{
    public const int MaxLevel = 20;

    /// <summary>XP mínimo para cada nível (índice 0 = nível 1).</summary>
    private static readonly int[] XpThresholds =
    {
        0, 300, 900, 2700, 6500, 14000, 23000, 34000, 48000, 64000,
        85000, 100000, 120000, 140000, 165000, 195000, 225000, 265000, 305000, 355000
    };

    public static int XpForLevel(int level)
    {
        CheckLevel(level);
        return XpThresholds[level - 1];
    }

    public static int LevelForXp(int xp)
    {
        if (xp < 0) throw new ArgumentOutOfRangeException(nameof(xp));
        int level = 1;
        for (int i = 1; i < XpThresholds.Length; i++)
            if (xp >= XpThresholds[i]) level = i + 1;
        return level;
    }

    /// <summary>Bônus de proficiência: +2 nos níveis 1-4, +3 em 5-8, +4 em 9-12, +5 em 13-16, +6 em 17-20.</summary>
    public static int ProficiencyBonus(int level)
    {
        CheckLevel(level);
        return 2 + (level - 1) / 4;
    }

    /// <summary>Modificador de atributo: (valor - 10) / 2, arredondado para baixo.</summary>
    public static int Modifier(int score) => (int)Math.Floor((score - 10) / 2.0);

    private static void CheckLevel(int level)
    {
        if (level < 1 || level > MaxLevel) throw new ArgumentOutOfRangeException(nameof(level), "O nível deve estar entre 1 e 20.");
    }
}
