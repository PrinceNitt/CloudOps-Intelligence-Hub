namespace CloudOps.Http;

/// <summary>
/// Configuration for Microsoft Entra ID JWT authentication on the Functions host.
/// All identifiers remain empty in source control; supply via environment variables or app settings.
/// </summary>
public sealed class EntraIdOptions
{
    public const string SectionName = "EntraId";

    private static readonly char[] ListSeparators = [',', ';', ' '];

    public bool Enabled { get; set; }

    public string Instance { get; set; } = "https://login.microsoftonline.com/";

    public string TenantId { get; set; } = string.Empty;

    public string ClientId { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Delegated scopes (scp claim) or app roles (roles claim) accepted on business routes.
    /// Comma, semicolon, or space separated; any one match is sufficient.
    /// </summary>
    public string RequiredScope { get; set; } = string.Empty;

    /// <summary>
    /// Optional scopes or app roles additionally required to approve RCA reports.
    /// Same format as <see cref="RequiredScope"/>.
    /// </summary>
    public string ApproverScope { get; set; } = string.Empty;

    /// <summary>
    /// Optional extra token issuers (for example the v1.0 issuer when the app registration
    /// does not set accessTokenAcceptedVersion to 2). Comma, semicolon, or space separated.
    /// </summary>
    public string AdditionalValidIssuers { get; set; } = string.Empty;

    public string GetAuthority()
    {
        var baseInstance = string.IsNullOrWhiteSpace(Instance)
            ? "https://login.microsoftonline.com/"
            : Instance.TrimEnd('/') + "/";
        return $"{baseInstance}{TenantId.Trim()}/v2.0";
    }

    public string GetMetadataAddress() => $"{GetAuthority()}/.well-known/openid-configuration";

    public IReadOnlyList<string> GetValidAudiences()
    {
        var audiences = new List<string>();
        if (!string.IsNullOrWhiteSpace(Audience))
        {
            audiences.Add(Audience.Trim());
        }

        if (!string.IsNullOrWhiteSpace(ClientId))
        {
            var clientId = ClientId.Trim();
            if (!audiences.Contains(clientId, StringComparer.OrdinalIgnoreCase))
            {
                audiences.Add(clientId);
            }

            var apiUri = $"api://{clientId}";
            if (!audiences.Contains(apiUri, StringComparer.OrdinalIgnoreCase))
            {
                audiences.Add(apiUri);
            }
        }

        return audiences;
    }

    public IReadOnlyList<string> GetAdditionalValidIssuers() => SplitList(AdditionalValidIssuers);

    public static IReadOnlyList<string> SplitList(string? value) =>
        string.IsNullOrWhiteSpace(value)
            ? []
            : value.Split(ListSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>
    /// Returns configuration problems that must block startup. In Production, authentication
    /// must be enabled, fully configured, and restricted to explicit scopes or app roles.
    /// </summary>
    public IReadOnlyList<string> Validate(bool isProduction)
    {
        var errors = new List<string>();

        if (!Enabled)
        {
            if (isProduction)
            {
                errors.Add("EntraId:Enabled must be true in Production.");
            }

            return errors;
        }

        if (string.IsNullOrWhiteSpace(TenantId))
        {
            errors.Add("EntraId:TenantId is required when Entra ID authentication is enabled.");
        }

        if (string.IsNullOrWhiteSpace(ClientId))
        {
            errors.Add("EntraId:ClientId is required when Entra ID authentication is enabled.");
        }

        if (!Uri.TryCreate(Instance, UriKind.Absolute, out var instanceUri) ||
            !string.Equals(instanceUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            errors.Add("EntraId:Instance must be an absolute https URL.");
        }

        foreach (var issuer in GetAdditionalValidIssuers())
        {
            if (!Uri.TryCreate(issuer, UriKind.Absolute, out var issuerUri) ||
                !string.Equals(issuerUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
            {
                errors.Add("EntraId:AdditionalValidIssuers entries must be absolute https URLs.");
                break;
            }
        }

        if (isProduction && SplitList(RequiredScope).Count == 0)
        {
            errors.Add("EntraId:RequiredScope must list at least one scope or app role in Production.");
        }

        return errors;
    }
}
