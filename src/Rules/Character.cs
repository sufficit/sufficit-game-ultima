using System;
using System.Collections.Generic;

namespace Ultima.Rules;

// Regras baseadas no System Reference Document 5.2.1 (D&D 2024), licença CC-BY-4.0.
// Fonte: https://www.dndbeyond.com/srd

public enum Ability { Strength, Dexterity, Constitution, Intelligence, Wisdom, Charisma }

public enum CharacterClass
{
    Barbarian, Bard, Cleric, Druid, Fighter, Monk,
    Paladin, Ranger, Rogue, Sorcerer, Warlock, Wizard
}

public sealed class Character
{
    private readonly int[] _scores = { 10, 10, 10, 10, 10, 10 };

    public string Name { get; set; } = "Herói";
    public CharacterClass Class { get; }
    public int Level { get; private set; } = 1;
    public int Experience { get; private set; }
    public int MaxHitPoints { get; private set; }
    public int HitPoints { get; private set; }
    public int DeathSaveSuccesses { get; private set; }
    public int DeathSaveFailures { get; private set; }
    public bool Stable { get; private set; }
    public bool Dead { get; private set; }

    public Character(string name, CharacterClass characterClass, IReadOnlyList<int> abilityScores)
    {
        if (abilityScores is null || abilityScores.Count != 6)
            throw new ArgumentException("São necessários seis valores de atributo.", nameof(abilityScores));
        for (int i = 0; i < 6; i++)
        {
            if (abilityScores[i] is < 1 or > 30)
                throw new ArgumentOutOfRangeException(nameof(abilityScores), "Atributos ficam entre 1 e 30.");
            _scores[i] = abilityScores[i];
        }
        Name = name;
        Class = characterClass;
        // Nível 1: valor máximo do dado de vida + modificador de Constituição.
        MaxHitPoints = Math.Max(1, ClassTable.Get(characterClass).HitDie + ConMod);
        HitPoints = MaxHitPoints;
    }

    private int ConMod => Progression.Modifier(Score(Ability.Constitution));

    public int Score(Ability a) => _scores[(int)a];
    public int Mod(Ability a) => Progression.Modifier(Score(a));
    public int ProficiencyBonus => Progression.ProficiencyBonus(Level);
    public bool IsProficientInSave(Ability a) => Array.IndexOf(ClassTable.Get(Class).SavingThrows, a) >= 0;
    public int SaveModifier(Ability a) => Mod(a) + (IsProficientInSave(a) ? ProficiencyBonus : 0);

    /// <summary>CA sem armadura: 10 + modificador de Destreza.</summary>
    public int UnarmoredArmorClass => 10 + Mod(Ability.Dexterity);

    public int InitiativeModifier => Mod(Ability.Dexterity);

    public D20Result RollInitiative(IRandomSource random, RollMode mode = RollMode.Normal)
        => D20.RollInitiative(random, InitiativeModifier, mode);

    public D20Result RollSave(IRandomSource random, Ability a, int dc, RollMode mode = RollMode.Normal)
        => D20.Test(random, SaveModifier(a), dc, mode, D20Kind.Check);

    public D20Result RollAttack(IRandomSource random, Ability a, bool proficient, int armorClass, RollMode mode = RollMode.Normal)
        => D20.Test(random, Mod(a) + (proficient ? ProficiencyBonus : 0), armorClass, mode, D20Kind.Attack);

    /// <summary>Ganha XP e sobe de nível quando o limite é atingido; retorna quantos níveis subiu.</summary>
    public int GainExperience(int xp, IRandomSource? random = null, bool useAverageHp = true)
    {
        if (xp < 0) throw new ArgumentOutOfRangeException(nameof(xp));
        Experience += xp;
        int gained = 0;
        while (Level < Progression.MaxLevel && Experience >= Progression.XpForLevel(Level + 1))
        {
            LevelUp(random, useAverageHp);
            gained++;
        }
        return gained;
    }

    private void LevelUp(IRandomSource? random, bool useAverageHp)
    {
        int die = ClassTable.Get(Class).HitDie;
        Level++;
        int hp;
        if (useAverageHp || random is null) hp = die / 2 + 1;
        else hp = random.Die(die);
        hp = Math.Max(1, hp + ConMod);
        MaxHitPoints += hp;
        HitPoints += hp;
    }

    public void Heal(int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (Dead) return;
        if (HitPoints == 0 && amount > 0) ResetDeathSaves();
        HitPoints = Math.Min(MaxHitPoints, HitPoints + amount);
    }

    /// <summary>Aplica dano. A 0 PV o dano causa uma falha de morte (duas se crítico); dano restante >= PV máximo mata na hora.</summary>
    public void TakeDamage(int amount, bool critical = false)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
        if (Dead || amount == 0) return;

        if (HitPoints == 0)
        {
            // SRD 5.2.1: dano igual ou maior que o PV máximo mata; senão causa falha(s) de morte.
            if (amount >= MaxHitPoints) { Dead = true; return; }
            Stable = false;
            AddDeathFailures(critical ? 2 : 1);
            return;
        }

        int overflow = amount - HitPoints;
        HitPoints = Math.Max(0, HitPoints - amount);
        if (HitPoints == 0)
        {
            if (overflow >= MaxHitPoints) Dead = true;
            else { Stable = false; ResetDeathSaves(); }
        }
    }

    /// <summary>Teste de morte: CD 10, sem modificadores. 20 natural: volta com 1 PV; 1 natural: duas falhas.</summary>
    public D20Result RollDeathSave(IRandomSource random, RollMode mode = RollMode.Normal)
    {
        if (HitPoints != 0 || Dead || Stable)
            throw new InvalidOperationException("Testes de morte só ocorrem com 0 PV, vivo e instável.");

        var result = D20.Test(random, 0, 10, mode, D20Kind.Check);
        if (result.Natural == 20)
        {
            HitPoints = 1;
            ResetDeathSaves();
        }
        else if (result.Natural == 1) AddDeathFailures(2);
        else if (result.Success) AddDeathSuccess();
        else AddDeathFailures(1);
        return result;
    }

    /// <summary>Um personagem Estável que não foi curado recupera 1 PV após 1d4 horas (SRD 5.2.1).</summary>
    public int RollStableRecoveryHours(IRandomSource random) => random.Die(4);

    public void RecoverFromStable()
    {
        if (!Stable || Dead) throw new InvalidOperationException("Apenas um personagem Estável recupera PV dessa forma.");
        HitPoints = 1;
        Stable = false;
    }

    private void AddDeathSuccess()
    {
        if (++DeathSaveSuccesses >= 3) { Stable = true; DeathSaveSuccesses = 0; DeathSaveFailures = 0; }
    }

    private void AddDeathFailures(int n)
    {
        DeathSaveFailures += n;
        if (DeathSaveFailures >= 3) { Dead = true; DeathSaveFailures = 3; }
    }

    private void ResetDeathSaves()
    {
        DeathSaveSuccesses = 0;
        DeathSaveFailures = 0;
        Stable = false;
    }
}
