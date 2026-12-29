using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using CloudOps.Http;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace CloudOps.Tests.Http;

public class EntraJwtTokenValidatorTests
{
    private const string TenantId = "11111111-2222-3333-4444-555555555555";
    private const string ClientId = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";
    private const string Audience = "api://aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";
    private static readonly string Issuer = $"https://login.microsoftonline.com/{TenantId}/v2.0";

    [Fact]
    public void EntraIdOptions_BuildsAuthorityMetadataAndAudiences()
    {
        var options = new EntraIdOptions
        {
            Enabled = true,
            TenantId = TenantId,
            ClientId = ClientId,
            Audience = Audience
        };

        Assert.Equal(Issuer, options.GetAuthority());
        Assert.Equal($"{Issuer}/.well-known/openid-configuration", options.GetMetadataAddress());
        var audiences = options.GetValidAudiences();
        Assert.Contains(Audience, audiences);
        Assert.Contains(ClientId, audiences);
    }

    [Fact]
    public async Task ValidateAsync_ValidSignedToken_SucceedsAndMatchesScope()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var validator = CreateValidator(key, requiredScope: "access_as_user");
        var token = CreateToken(key, Issuer, Audience, DateTime.UtcNow.AddMinutes(10), [new Claim("scp", "access_as_user read")]);

        var outcome = await validator.ValidateAsync(token);

        Assert.True(outcome.IsAuthenticated);
        Assert.NotNull(outcome.Principal);
        Assert.True(EntraJwtTokenValidator.HasRequiredScope(outcome.Principal!, "access_as_user"));
        Assert.False(EntraJwtTokenValidator.HasRequiredScope(outcome.Principal!, "admin"));
    }

    [Fact]
    public async Task ValidateAsync_ValidTokenWithRole_MatchesRequiredScope()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var validator = CreateValidator(key, requiredScope: "Incidents.Write");
        var token = CreateToken(key, Issuer, Audience, DateTime.UtcNow.AddMinutes(10), [new Claim("roles", "Incidents.Write")]);

        var outcome = await validator.ValidateAsync(token);

        Assert.True(outcome.IsAuthenticated);
        Assert.True(EntraJwtTokenValidator.HasRequiredScope(outcome.Principal!, "Incidents.Write"));
    }

    [Fact]
    public async Task ValidateAsync_ExpiredToken_ReturnsTokenExpired()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var validator = CreateValidator(key);
        var token = CreateToken(
            key,
            Issuer,
            Audience,
            DateTime.UtcNow.AddMinutes(-10),
            [],
            notBefore: DateTime.UtcNow.AddMinutes(-20));

        var outcome = await validator.ValidateAsync(token);

        Assert.False(outcome.IsAuthenticated);
        Assert.Equal("TokenExpired", outcome.FailureReason);
    }

    [Fact]
    public async Task ValidateAsync_WrongAudience_ReturnsInvalidToken()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var validator = CreateValidator(key);
        var token = CreateToken(key, Issuer, "api://other-app", DateTime.UtcNow.AddMinutes(10), []);

        var outcome = await validator.ValidateAsync(token);

        Assert.False(outcome.IsAuthenticated);
        Assert.Equal("InvalidToken", outcome.FailureReason);
    }

    [Fact]
    public async Task ValidateAsync_WrongIssuer_ReturnsInvalidToken()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var validator = CreateValidator(key);
        var token = CreateToken(key, "https://login.microsoftonline.com/other-tenant/v2.0", Audience, DateTime.UtcNow.AddMinutes(10), []);

        var outcome = await validator.ValidateAsync(token);

        Assert.False(outcome.IsAuthenticated);
        Assert.Equal("InvalidToken", outcome.FailureReason);
    }

    [Fact]
    public async Task ValidateAsync_EmptyToken_ReturnsMissingBearerToken()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var validator = CreateValidator(key);

        var outcome = await validator.ValidateAsync(" ");

        Assert.False(outcome.IsAuthenticated);
        Assert.Equal("MissingBearerToken", outcome.FailureReason);
    }

    [Fact]
    public async Task ValidateAsync_OversizedToken_ReturnsTokenTooLarge()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var validator = CreateValidator(key);

        var outcome = await validator.ValidateAsync(new string('a', EntraJwtTokenValidator.MaxTokenLength + 1));

        Assert.False(outcome.IsAuthenticated);
        Assert.Equal("TokenTooLarge", outcome.FailureReason);
    }

    [Fact]
    public async Task ValidateAsync_UnsignedToken_ReturnsInvalidToken()
    {
        using var rsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = "test-key" };
        var validator = CreateValidator(key);
        var unsigned = new JwtSecurityTokenHandler().WriteToken(new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            notBefore: DateTime.UtcNow.AddMinutes(-1),
            expires: DateTime.UtcNow.AddMinutes(10)));

        var outcome = await validator.ValidateAsync(unsigned);

        Assert.False(outcome.IsAuthenticated);
        Assert.Equal("InvalidToken", outcome.FailureReason);
    }

    private static EntraJwtTokenValidator CreateValidator(SecurityKey key, string requiredScope = "")
    {
        var options = new EntraIdOptions
        {
            Enabled = true,
            TenantId = TenantId,
            ClientId = ClientId,
            Audience = Audience,
            RequiredScope = requiredScope
        };

        var oidcConfig = new OpenIdConnectConfiguration { Issuer = Issuer };
        oidcConfig.SigningKeys.Add(key);

        return new EntraJwtTokenValidator(options, new StaticConfigurationManager<OpenIdConnectConfiguration>(oidcConfig));
    }

    private static string CreateToken(
        SecurityKey key,
        string issuer,
        string audience,
        DateTime expires,
        IEnumerable<Claim> claims,
        DateTime? notBefore = null)
    {
        var credentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);
        var token = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            notBefore: notBefore ?? DateTime.UtcNow.AddMinutes(-1),
            expires: expires,
            signingCredentials: credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
