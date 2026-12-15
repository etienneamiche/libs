using System.Text.RegularExpressions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>Checked at startup: a missing or unsafe setting stops the app rather than leaving it open.</summary>
internal sealed partial class AuthSettingsValidator(IHostEnvironment environment) : IValidateOptions<AuthSettings>
{
    public ValidateOptionsResult Validate(string? name, AuthSettings options)
    {
        List<string> errors = [];
        if (options.Mode is null)
        {
            errors.Add($"{AuthSettings.SectionName}:Mode is required (Oidc, ForwardAuth or Local).");
        }
        if (string.IsNullOrWhiteSpace(options.Application))
        {
            errors.Add($"{AuthSettings.SectionName}:Application is required: it prefixes the Authentik groups.");
        }
        else if (!ApplicationName().IsMatch(options.Application))
        {
            errors.Add($"{AuthSettings.SectionName}:Application must be lowercase letters, digits and single hyphens, like the Authentik groups.");
        }
        switch (options.Mode)
        {
            case AuthenticationMode.Oidc:
                if (!Uri.TryCreate(options.Authority, UriKind.Absolute, out var authority) || authority.Scheme != Uri.UriSchemeHttps)
                {
                    errors.Add($"{AuthSettings.SectionName}:Authority must be an https URL in Oidc mode.");
                }
                if (string.IsNullOrWhiteSpace(options.Audience))
                {
                    errors.Add($"{AuthSettings.SectionName}:Audience is required in Oidc mode.");
                }
                break;
            case AuthenticationMode.Local:
                if (!environment.IsEnvironment("Local"))
                {
                    errors.Add($"{AuthSettings.SectionName}:Mode Local is refused outside the Local environment (current: {environment.EnvironmentName}).");
                }
                if (string.IsNullOrWhiteSpace(options.LocalUser.Id))
                {
                    errors.Add($"{AuthSettings.SectionName}:LocalUser:Id is required in Local mode.");
                }
                if (options.LocalDirectory.Any(user => string.IsNullOrWhiteSpace(user.Id)))
                {
                    errors.Add($"{AuthSettings.SectionName}:LocalDirectory: every user needs an Id.");
                }
                else if (options.LocalDirectory.GroupBy(user => user.Id, StringComparer.Ordinal).FirstOrDefault(ids => ids.Count() > 1) is { } twice)
                {
                    errors.Add($"{AuthSettings.SectionName}:LocalDirectory: the Id {twice.Key} is given twice.");
                }
                break;
        }
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex ApplicationName();
}
