namespace MarbleStudio.Hosting.Authentication;

/// <summary>A fictitious user of the Local mode: the signed-in one or one of the directory. Its roles are given without the app prefix.</summary>
internal sealed class LocalUserSettings
{
    public string? Id { get; set; }

    public string? Name { get; set; }

    public string? Email { get; set; }

    public IList<string> Roles { get; set; } = [];
}
