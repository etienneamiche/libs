using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>
/// Refuses to start when an endpoint requires a policy that does not exist, such as a permission granted by
/// no role: a typo then stops the app instead of failing its first request.
/// </summary>
internal sealed class PermissionPolicyCheck(PermissionPolicyCheck.AppEndpoints app, IAuthorizationPolicyProvider policies) : IHostedService
{
    /// <summary>The route sources of the app, given by <c>UseMarbleStudioDefaults</c> and filled as the app maps its routes.</summary>
    internal sealed class AppEndpoints
    {
        public ICollection<EndpointDataSource> Sources { get; set; } = [];
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var required = app.Sources
            .SelectMany(source => source.Endpoints)
            .SelectMany(endpoint => endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>())
            .Select(data => data.Policy)
            .OfType<string>()
            .Distinct(StringComparer.Ordinal);

        List<string> unknown = [];
        foreach (var policy in required)
        {
            if (await policies.GetPolicyAsync(policy) is null)
            {
                unknown.Add(policy);
            }
        }
        if (unknown.Count > 0)
        {
            throw new InvalidOperationException(
                $"Endpoints require permissions granted by no role of UseAuthentication: {string.Join(", ", unknown.Order(StringComparer.Ordinal))}.");
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
