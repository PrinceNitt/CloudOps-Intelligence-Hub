using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace CloudOps.Http;

public sealed record TokenValidationOutcome(
    bool IsAuthenticated,
    ClaimsPrincipal? Principal,
    string? FailureReason)
{
    public static TokenValidationOutcome Success(ClaimsPrincipal principal) =>
        new(true, principal, null);

    public static TokenValidationOutcome Failure(string reason) =>
        new(false, null, reason);
}

public interface IEntraTokenValidator
{
    Task<TokenValidationOutcome> ValidateAsync(string token, CancellationToken cancellationToken = default);
}

/// <summary>
/// Validates Microsoft Entra ID Bearer JWTs using OpenID Connect metadata discovery.
/// </summary>
public sealed class EntraJwtTokenValidator : IEntraTokenValidator
{
    // Entra access tokens, including group overage claims, stay well below this size.
    public const int MaxTokenLength = 16 * 1024;

    private readonly EntraIdOptions _options;
    private readonly IConfigurationManager<OpenIdConnectConfiguration> _configurationManager;
    private readonly JwtSecurityTokenHandler _tokenHandler = new()
    {
        MapInboundClaims = false,
        MaximumTokenSizeInBytes = MaxTokenLength
    };

    public EntraJwtTokenValidator(
        EntraIdOptions options,
        IConfigurationManager<OpenIdConnectConfiguration>? configurationManager = null)
    {
        _options = options;
        _configurationManager = configurationManager ?? new ConfigurationManager<OpenIdConnectConfiguration>(
            options.GetMetadataAddress(),
            new OpenIdConnectConfigurationRetriever(),
            new HttpDocumentRetriever { RequireHttps = true });
    }

    public async Task<TokenValidationOutcome> ValidateAsync(
        string token,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return TokenValidationOutcome.Failure("MissingBearerToken");
        }

        if (token.Length > MaxTokenLength)
        {
            return TokenValidationOutcome.Failure("TokenTooLarge");
        }

        if (string.IsNullOrWhiteSpace(_options.TenantId))
        {
            return TokenValidationOutcome.Failure("AuthMisconfigured");
        }

        var audiences = _options.GetValidAudiences();
        if (audiences.Count == 0)
        {
            return TokenValidationOutcome.Failure("AuthMisconfigured");
        }

        OpenIdConnectConfiguration oidcConfig;
        try
        {
            oidcConfig = await _configurationManager.GetConfigurationAsync(cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return TokenValidationOutcome.Failure("MetadataUnavailable");
        }

        try
        {
            return Validate(token, oidcConfig, audiences);
        }
        catch (SecurityTokenSignatureKeyNotFoundException)
        {
            // Signing keys rotate; refresh metadata once before rejecting the token.
            _configurationManager.RequestRefresh();
            try
            {
                oidcConfig = await _configurationManager.GetConfigurationAsync(cancellationToken);
                return Validate(token, oidcConfig, audiences);
            }
            catch (SecurityTokenExpiredException)
            {
                return TokenValidationOutcome.Failure("TokenExpired");
            }
            catch (SecurityTokenException)
            {
                return TokenValidationOutcome.Failure("InvalidToken");
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                return TokenValidationOutcome.Failure("TokenValidationError");
            }
        }
        catch (SecurityTokenExpiredException)
        {
            return TokenValidationOutcome.Failure("TokenExpired");
        }
        catch (SecurityTokenException)
        {
            return TokenValidationOutcome.Failure("InvalidToken");
        }
        catch (ArgumentException)
        {
            return TokenValidationOutcome.Failure("InvalidToken");
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return TokenValidationOutcome.Failure("TokenValidationError");
        }
    }

    private TokenValidationOutcome Validate(
        string token,
        OpenIdConnectConfiguration oidcConfig,
        IReadOnlyList<string> audiences)
    {
        var issuers = new List<string> { _options.GetAuthority() };
        if (!string.IsNullOrWhiteSpace(oidcConfig.Issuer))
        {
            issuers.Add(oidcConfig.Issuer);
        }

        issuers.AddRange(_options.GetAdditionalValidIssuers());

        var parameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuers = issuers.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
            ValidateAudience = true,
            ValidAudiences = audiences,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = oidcConfig.SigningKeys,
            RequireSignedTokens = true,
            RequireExpirationTime = true,
            ValidateLifetime = true,
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
            ClockSkew = TimeSpan.FromMinutes(2)
        };

        var principal = _tokenHandler.ValidateToken(token, parameters, out _);
        return TokenValidationOutcome.Success(principal);
    }

    /// <summary>
    /// True when <paramref name="requiredScope"/> is empty or the principal holds at least one of
    /// the listed delegated scopes (scp) or app roles (roles).
    /// </summary>
    public static bool HasRequiredScope(ClaimsPrincipal principal, string requiredScope)
    {
        var accepted = EntraIdOptions.SplitList(requiredScope);
        if (accepted.Count == 0)
        {
            return true;
        }

        foreach (var claim in principal.Claims)
        {
            if (string.Equals(claim.Type, "scp", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(claim.Type, "http://schemas.microsoft.com/identity/claims/scope", StringComparison.OrdinalIgnoreCase))
            {
                var scopes = claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (scopes.Any(s => accepted.Contains(s, StringComparer.OrdinalIgnoreCase)))
                {
                    return true;
                }
            }

            if (string.Equals(claim.Type, "roles", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(claim.Type, ClaimTypes.Role, StringComparison.OrdinalIgnoreCase))
            {
                if (accepted.Contains(claim.Value, StringComparer.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
