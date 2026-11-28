using System;
using System.Collections.Generic;

namespace Ultima.Rules;

public static class ClassTable
{
    private static readonly Dictionary<CharacterClass, ClassInfo> Table = new()
    {
        [CharacterClass.Barbarian] = new(CharacterClass.Barbarian, 12, new[] { Ability.Strength }, new[] { Ability.Strength, Ability.Constitution }),
        [CharacterClass.Bard] = new(CharacterClass.Bard, 8, new[] { Ability.Charisma }, new[] { Ability.Dexterity, Ability.Charisma }),
        [CharacterClass.Cleric] = new(CharacterClass.Cleric, 8, new[] { Ability.Wisdom }, new[] { Ability.Wisdom, Ability.Charisma }),
        [CharacterClass.Druid] = new(CharacterClass.Druid, 8, new[] { Ability.Wisdom }, new[] { Ability.Intelligence, Ability.Wisdom }),
        [CharacterClass.Fighter] = new(CharacterClass.Fighter, 10, new[] { Ability.Strength, Ability.Dexterity }, new[] { Ability.Strength, Ability.Constitution }),
        [CharacterClass.Monk] = new(CharacterClass.Monk, 8, new[] { Ability.Dexterity, Ability.Wisdom }, new[] { Ability.Strength, Ability.Dexterity }),
        [CharacterClass.Paladin] = new(CharacterClass.Paladin, 10, new[] { Ability.Strength, Ability.Charisma }, new[] { Ability.Wisdom, Ability.Charisma }),
        [CharacterClass.Ranger] = new(CharacterClass.Ranger, 10, new[] { Ability.Dexterity, Ability.Wisdom }, new[] { Ability.Strength, Ability.Dexterity }),
        [CharacterClass.Rogue] = new(CharacterClass.Rogue, 8, new[] { Ability.Dexterity }, new[] { Ability.Dexterity, Ability.Intelligence }),
        [CharacterClass.Sorcerer] = new(CharacterClass.Sorcerer, 6, new[] { Ability.Charisma }, new[] { Ability.Constitution, Ability.Charisma }),
        [CharacterClass.Warlock] = new(CharacterClass.Warlock, 8, new[] { Ability.Charisma }, new[] { Ability.Wisdom, Ability.Charisma }),
        [CharacterClass.Wizard] = new(CharacterClass.Wizard, 6, new[] { Ability.Intelligence }, new[] { Ability.Intelligence, Ability.Wisdom }),
    };

    public static ClassInfo Get(CharacterClass c) => Table[c];
}
