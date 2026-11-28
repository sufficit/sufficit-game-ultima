using System;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace Ultima.Rules;

/// <summary>
/// Gerador pseudoaleatório determinístico xoshiro256**, semeado por SplitMix64.
/// Uma mesma semente reproduz a mesma sequência. Não é um gerador criptográfico.
/// </summary>
public sealed class Rng : IRandomSource
{
    private ulong _s0, _s1, _s2, _s3;

    public ulong Seed { get; }

    public Rng(ulong seed)
    {
        Seed = seed;
        ulong state = seed;
        _s0 = SplitMix64(ref state);
        _s1 = SplitMix64(ref state);
        _s2 = SplitMix64(ref state);
        _s3 = SplitMix64(ref state);
        if ((_s0 | _s1 | _s2 | _s3) == 0UL)
            _s0 = 0x9E3779B97F4A7C15UL;
    }

    /// <summary>Cria uma semente a partir de entropia criptográfica do sistema.</summary>
    public static Rng FromEntropy()
    {
        Span<byte> bytes = stackalloc byte[sizeof(ulong)];
        RandomNumberGenerator.Fill(bytes);
        return new Rng(System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(bytes));
    }

    private static ulong SplitMix64(ref ulong state)
    {
        state += 0x9E3779B97F4A7C15UL;
        ulong z = state;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>Próximo inteiro de 64 bits.</summary>
    public ulong NextUInt64()
    {
        ulong result = BitOperations.RotateLeft(_s1 * 5, 7) * 9;
        ulong t = _s1 << 17;
        _s2 ^= _s0;
        _s3 ^= _s1;
        _s1 ^= _s2;
        _s0 ^= _s3;
        _s2 ^= t;
        _s3 = BitOperations.RotateLeft(_s3, 45);
        return result;
    }

    /// <summary>Inteiro uniforme no intervalo [minInclusive, maxExclusive), sem viés de módulo.</summary>
    public int Next(int minInclusive, int maxExclusive)
    {
        if (maxExclusive <= minInclusive)
            throw new ArgumentOutOfRangeException(nameof(maxExclusive), "O intervalo precisa ter ao menos um valor.");

        ulong range = (ulong)((long)maxExclusive - minInclusive);
        ulong threshold = unchecked(0UL - range) % range;
        ulong value;
        do { value = NextUInt64(); } while (value < threshold);
        return checked((int)(minInclusive + (long)(value % range)));
    }

    public int Next(int maxExclusive) => Next(0, maxExclusive);

    /// <summary>Rola um dado uniforme com faces numeradas de 1 até sides.</summary>
    public int Die(int sides)
    {
        if (sides < 1 || sides == int.MaxValue)
            throw new ArgumentOutOfRangeException(nameof(sides));
        return Next(1, sides + 1);
    }

    public int[] Roll(int count, int sides)
    {
        if (count < 0)
            throw new ArgumentOutOfRangeException(nameof(count));
        var result = new int[count];
        for (int i = 0; i < count; i++) result[i] = Die(sides);
        return result;
    }
}
