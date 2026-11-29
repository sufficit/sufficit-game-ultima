using System.Globalization;

namespace Ultima.Tools;

internal sealed class Options
{
    private readonly Dictionary<string, string> _values = [];
    internal List<string> Arguments { get; } = [];

    internal Options(IEnumerable<string> args)
    {
        using var enumerator = args.GetEnumerator();
        while (enumerator.MoveNext())
        {
            var arg = enumerator.Current;
            if (!arg.StartsWith("--", StringComparison.Ordinal))
                Arguments.Add(arg);
            else if (!enumerator.MoveNext() || !_values.TryAdd(arg[2..], enumerator.Current))
                throw new ArgumentException($"Expected one value for {arg}.");
        }
    }

    internal string Get(string name, string fallback) => _values.Remove(name, out var value) ? value : fallback;
    internal string Require(string name) => Get(name, "") is { Length: > 0 } value
        ? value : throw new ArgumentException($"--{name} is required.");
    internal int Int(string name, int fallback) =>
        int.Parse(Get(name, fallback.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
    internal double Double(string name, double fallback) =>
        double.Parse(Get(name, fallback.ToString(CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
    internal void Validate(int minimum = 0, int maximum = 0)
    {
        if (_values.Count != 0) throw new ArgumentException($"Unknown option --{_values.Keys.First()}.");
        if (Arguments.Count < minimum || Arguments.Count > maximum)
            throw new ArgumentException($"Expected {minimum} to {maximum} positional arguments.");
    }
}
