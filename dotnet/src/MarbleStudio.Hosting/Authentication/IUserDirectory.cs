namespace MarbleStudio.Hosting.Authentication;

/// <summary>
/// The users an impersonation can target, with their roles in this app. The Local mode uses the fictitious
/// directory of its configuration; in the other modes, the app registers its implementation.
/// </summary>
public interface IUserDirectory
{
    /// <summary>The user with this id, or null when the directory does not know it.</summary>
    Task<DirectoryUser?> FindAsync(string id, CancellationToken cancellationToken);

    /// <summary>At most <paramref name="limit"/> users whose id, name or email contains <paramref name="search"/>, ignoring case; all users without it.</summary>
    Task<IReadOnlyList<UserSummary>> SearchAsync(string? search, int limit, CancellationToken cancellationToken);
}
