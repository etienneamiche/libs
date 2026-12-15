using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace MarbleStudio.Hosting.Authentication;

/// <summary>Checked at startup: a missing or unsafe setting stops the app rather than leaving it open.</summary>
internal sealed class AuthSettingsValidator(IHostEnvironment environment) : IValidateOptions<AuthSettings>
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
                break;
        }
        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
