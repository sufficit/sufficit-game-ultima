using Ultima.Npc;
using Ultima.Rules;
using Ultima.Terrain;
using System.Runtime.InteropServices;

sealed class Scripted : IRandomSource
{
    private readonly Queue<int> _values;
    public Scripted(params int[] values) => _values = new Queue<int>(values);
    public int Die(int sides) => _values.Dequeue();
}
