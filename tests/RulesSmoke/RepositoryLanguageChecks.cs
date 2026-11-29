internal static class RepositoryLanguageChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var root = RepositoryFileSize.Git(AppContext.BaseDirectory, "rev-parse", "--show-toplevel").TrimEnd('\r', '\n');
        var files = RepositoryFileSize.Git(root, "ls-files", "-z", "--cached", "--others", "--exclude-standard");
        var python = files.Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .Where(file => Path.GetExtension(file) is { } extension &&
                (extension.Equals(".py", StringComparison.OrdinalIgnoreCase) ||
                 extension.Equals(".pyw", StringComparison.OrdinalIgnoreCase)) &&
                File.Exists(Path.Combine(root, file))).Distinct().ToArray();
        check(python.Length == 0 ? "Repository tool and game sources use the .NET and browser stacks"
            : $"Migrate Python sources to C#: {string.Join(", ", python)}", python.Length == 0);
    }
}
