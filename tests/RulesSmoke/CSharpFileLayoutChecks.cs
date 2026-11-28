internal static class CSharpFileLayoutChecks
{
    public static void Run(Action<string, bool> check)
    {
        var findings = CSharpFileLayout.InspectRepository(AppContext.BaseDirectory).ToArray();
        check(string.Join(Environment.NewLine, new[] { "C# classes have their own files within 400 lines" }.Concat(findings)),
            findings.Length == 0);

        var cases = new (string Source, int Count)[]
        {
            ("class First {} record Second;", 1),
            ("class Outer { private class Inner {} }", 1),
            ("partial class Outer { void Method() {} private record Inner; }", 1),
            ("partial class Outer { private record Inner; }", 0),
            ("class One { string text = \"class Two {}\"; } // class Three {}", 0),
            ("class One {} record struct Value;", 0)
        };
        check("C# layout recognizes syntax and permits partial wrappers for nested types", cases.All(item =>
            CSharpFileLayout.Inspect("Sample.cs", item.Source).Length == item.Count));
        check("C# layout passes 400 physical lines and rejects 401", new[] { 400, 401 }.All(lines =>
            CSharpFileLayout.Inspect("Sample.cs", string.Join("\r\n", Enumerable.Repeat("// comment", lines))).Length == lines - 400));
    }
}
