using System.Diagnostics;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>
/// Between authentication and authorization: replaces the signed-in user by the one of
/// <see cref="Impersonation.Header"/>, so that authorization and handlers see the effective user.
/// </summary>
internal sealed partial class ImpersonationMiddleware(
    RequestDelegate next,
    RolePermissions rolePermissions,
    ILogger<ImpersonationMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var targetId = context.Request.Headers[Impersonation.Header].ToString().Trim();
        var real = context.User;
        // An anonymous request keeps its fate: 401 on a protected route, ignored on an anonymous one.
        if (targetId.Length == 0 || real.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        var realId = real.FindFirstValue(UserPrincipal.IdClaim)!;
        // Acting as oneself is no impersonation, with or without the permission.
        if (string.Equals(targetId, realId, StringComparison.Ordinal))
        {
            await next(context);
            return;
        }
        if (!real.HasClaim(UserPrincipal.PermissionClaim, Impersonation.Permission))
        {
            LogRefused(logger, realId, targetId);
            await Problem(context, StatusCodes.Status403Forbidden, $"Impersonating needs the {Impersonation.Permission} permission.");
            return;
        }
        if (UserDirectoryResolver.Resolve(context) is not { } directory)
        {
            await Problem(context, StatusCodes.Status501NotImplemented, UserDirectoryResolver.Missing);
            return;
        }
        if (await directory.FindAsync(targetId, context.RequestAborted) is not { } target)
        {
            await Problem(context, StatusCodes.Status400BadRequest, $"The user directory does not know the user {targetId}.");
            return;
        }

        context.User = UserPrincipal.Impersonate(real, target, rolePermissions);
        Activity.Current?.SetTag("enduser.id", target.Id);
        Activity.Current?.SetTag("marblestudio.real_user.id", realId);
        using (logger.BeginScope(new Dictionary<string, object> { ["UserId"] = target.Id, ["RealUserId"] = realId }))
        {
            LogImpersonating(logger, realId, target.Id, context.Request.Method, context.Request.Path);
            await next(context);
        }
    }

    private static Task Problem(HttpContext context, int status, string detail) =>
        TypedResults.Problem(detail: detail, statusCode: status).ExecuteAsync(context);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {RealUserId} acts as {UserId}: {Method} {Path}")]
    private static partial void LogImpersonating(ILogger logger, string realUserId, string userId, string method, PathString path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User {RealUserId} tried to act as {TargetUserId} without the permission")]
    private static partial void LogRefused(ILogger logger, string realUserId, string targetUserId);
}
