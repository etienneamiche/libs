using Microsoft.Extensions.Options;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>The fictitious directory of the Local mode: <c>MarbleStudio:Auth:LocalDirectory</c>.</summary>
internal sealed class LocalUserDirectory(IOptions<AuthSettings> settings) : IUserDirectory
{
    public Task<DirectoryUser?> FindAsync(string id, CancellationToken cancellationToken) =>
        Task.FromResult(settings.Value.LocalDirectory
            .Where(user => string.Equals(user.Id, id, StringComparison.Ordinal))
            .Select(user => new DirectoryUser(user.Id!, user.Name, user.Email, [.. user.Roles]))
            .FirstOrDefault());

    public Task<IReadOnlyList<UserSummary>> SearchAsync(string? search, int limit, CancellationToken cancellationToken)
    {
        IReadOnlyList<UserSummary> found = [.. settings.Value.LocalDirectory
            .Select(user => new UserSummary(user.Id!, string.IsNullOrWhiteSpace(user.Name) ? user.Id! : user.Name, user.Email))
            .Where(user => string.IsNullOrWhiteSpace(search) || Matches(user, search.Trim()))
            .OrderBy(user => user.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(user => user.Id, StringComparer.Ordinal)
            .Take(limit)];
        return Task.FromResult(found);
    }

    private static bool Matches(UserSummary user, string search) =>
        user.Id.Contains(search, StringComparison.OrdinalIgnoreCase)
        || user.Name.Contains(search, StringComparison.OrdinalIgnoreCase)
        || (user.Email?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false);
}
