using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class CSharpFileLayout
{
    internal const int LineLimit = 400;

    public static string[] Inspect(string path, string source)
    {
        using var reader = new StringReader(source);
        var lines = 0;
        while (reader.ReadLine() is not null) lines++;

        var findings = new List<string>();
        if (lines > LineLimit)
            findings.Add($"{path}: {lines} lines exceed {LineLimit}.");

        var declarations = CSharpSyntaxTree.ParseText(source).GetRoot().DescendantNodes()
            .OfType<TypeDeclarationSyntax>()
            .Where(IsClass)
            .Where(type => !IsPartialContainer(type))
            .ToArray();
        if (declarations.Length > 1)
            findings.Add($"{path}: place each class in its own file ({string.Join(", ", declarations.Select(d => d.Identifier.ValueText))}).");
        return findings.ToArray();
    }

    public static IEnumerable<string> InspectRepository(string workDirectory)
    {
        var root = RepositoryFileSize.Git(workDirectory, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        var files = RepositoryFileSize.Git(root, "ls-files", "-z", "--cached", "--others", "--exclude-standard", "--", "*.cs");
        foreach (var file in files.Split('\0', StringSplitOptions.RemoveEmptyEntries).Distinct(StringComparer.Ordinal))
        {
            var path = Path.Combine(root, file);
            if (!File.Exists(path) || File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) continue;
            foreach (var finding in Inspect(file, File.ReadAllText(path)))
                yield return finding;
        }
    }

    private static bool IsClass(TypeDeclarationSyntax type) =>
        type is ClassDeclarationSyntax ||
        type is RecordDeclarationSyntax record && !record.ClassOrStructKeyword.IsKind(SyntaxKind.StructKeyword);

    private static bool IsPartialContainer(TypeDeclarationSyntax type) =>
        type.Modifiers.Any(SyntaxKind.PartialKeyword) &&
        type.Members is [TypeDeclarationSyntax nested] && IsClass(nested);
}
