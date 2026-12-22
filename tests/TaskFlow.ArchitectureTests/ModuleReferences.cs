using System.Runtime.CompilerServices;
using System.Xml.Linq;

namespace TaskFlow.ArchitectureTests;

public sealed record Project(string Name, IReadOnlyList<string> References);

public static class ModuleReferences
{
    private const string SharedKernel = "TaskFlow.SharedKernel";

    public static IReadOnlyList<string> FindViolations(IEnumerable<Project> projects) =>
        [.. from project in projects
            from reference in project.References
            where !IsAllowed(project.Name, reference)
            select $"{project.Name} must not reference {reference}"];

    private static bool IsAllowed(string from, string to)
    {
        if (from == SharedKernel)
        {
            return false; // Everything depends on the kernel, so it depends on nothing.
        }

        return to == SharedKernel || (IsContracts(to) && !IsContracts(from));
    }

    private static bool IsContracts(string project) => project.EndsWith(".Contracts", StringComparison.Ordinal);

    /// <summary>Reads the shared kernel and every module project from disk.</summary>
    public static IReadOnlyList<Project> ReadRepository([CallerFilePath] string thisFile = "")
    {
        var source = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(thisFile)!, "..", "..", "src"));
        return Directory.EnumerateFiles(Path.Combine(source, "Modules"), "*.csproj", SearchOption.AllDirectories)
            .Concat(Directory.EnumerateFiles(Path.Combine(source, "TaskFlow.SharedKernel"), "*.csproj"))
            .Select(Read)
            .ToList();
    }

    private static Project Read(string path) => new(
        Path.GetFileNameWithoutExtension(path),
        XDocument.Load(path).Descendants("ProjectReference")
            .Select(r => Path.GetFileNameWithoutExtension(r.Attribute("Include")!.Value.Replace('\\', '/')))
            .ToList());
}
