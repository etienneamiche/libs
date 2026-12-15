using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>The directory of the configured mode: the fictitious one in Local mode, the one of the app otherwise.</summary>
internal static class UserDirectoryResolver
{
    public const string Missing = "Impersonation needs a user directory, absent in this mode.";

    /// <summary>Null when the app registered no <see cref="IUserDirectory"/> outside the Local mode.</summary>
    public static IUserDirectory? Resolve(HttpContext context)
    {
        var services = context.RequestServices;
        return services.GetRequiredService<IOptions<AuthSettings>>().Value.Mode == AuthenticationMode.Local
            ? services.GetRequiredService<LocalUserDirectory>()
            : services.GetService<IUserDirectory>();
    }
}
