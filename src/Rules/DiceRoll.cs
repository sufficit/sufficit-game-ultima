using System;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Ultima.Rules;

/// <summary>Resultado auditável de uma rolagem, mantendo os dados individuais.</summary>
public sealed record DiceRoll(
    string Notation,
    int[] Rolled,
    int[] Kept,
    int Modifier,
    int Total)
{
    public override string ToString() => $"{Notation} = [{string.Join(',', Rolled)}] => {Total}";
}
