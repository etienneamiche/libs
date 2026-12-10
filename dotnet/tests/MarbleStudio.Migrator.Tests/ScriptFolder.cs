namespace MarbleStudio.Migrator.Tests;

/// <summary>Throwaway folder of migration scripts, deleted at the end of the test.</summary>
internal sealed class ScriptFolder : IDisposable
{
    public string Path { get; } = Directory.CreateTempSubdirectory("migrator-test-").FullName;

    public ScriptFolder With(string name, string contents)
    {
        File.WriteAllText(System.IO.Path.Combine(Path, name), contents);
        return this;
    }

    public ScriptFolder WithBytes(string name, byte[] contents)
    {
        File.WriteAllBytes(System.IO.Path.Combine(Path, name), contents);
        return this;
    }

    public void Dispose() => Directory.Delete(Path, recursive: true);
}
