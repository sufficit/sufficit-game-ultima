using System;

namespace Ultima.Rules;

public sealed record D20Result(
    int[] Dice,
    int Natural,
    RollMode Mode,
    int Modifier,
    int Total,
    int TargetNumber,
    bool Success,
    bool CriticalHit,
    bool AutomaticMiss);
