using System;
using System.Collections.Generic;

namespace Ultima.Rules;

public sealed record ClassInfo(
    CharacterClass Class,
    int HitDie,
    Ability[] PrimaryAbilities,
    Ability[] SavingThrows);
