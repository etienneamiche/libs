namespace MarbleStudio.Hosting.Authentication;

/// <summary>The fictitious user of the Local mode. Its roles are given without the app prefix.</summary>
internal sealed class LocalUserSettings
{
    public string? Id { get; set; }

    public string? Name { get; set; }

    public string? Email { get; set; }

    public IList<string> Roles { get; set; } = [];
}
