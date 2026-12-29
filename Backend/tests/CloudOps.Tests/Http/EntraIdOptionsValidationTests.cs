using System.Security.Claims;
using CloudOps.Http;

namespace CloudOps.Tests.Http;

public class EntraIdOptionsValidationTests
{
    private const string TenantId = "11111111-2222-3333-4444-555555555555";
    private const string ClientId = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";

    [Fact]
    public void Validate_DisabledOutsideProduction_IsValid()
    {
        var options = new EntraIdOptions { Enabled = false };

        Assert.Empty(options.Validate(isProduction: false));
    }

    [Fact]
    public void Validate_DisabledInProduction_Fails()
    {
        var options = new EntraIdOptions { Enabled = false };

        Assert.Contains(options.Validate(isProduction: true), e => e.Contains("Enabled"));
    }

    [Fact]
    public void Validate_ProductionWithoutRequiredScope_Fails()
    {
        var options = CreateEnabled(requiredScope: "");

        Assert.Contains(options.Validate(isProduction: true), e => e.Contains("RequiredScope"));
    }

    [Fact]
    public void Validate_ProductionFullyConfigured_IsValid()
    {
        var options = CreateEnabled(requiredScope: "CloudOps.ReadWrite,CloudOps.ReadWrite.All");

        Assert.Empty(options.Validate(isProduction: true));
    }

    [Fact]
    public void Validate_MissingIdentifiers_Fails()
    {
        var options = new EntraIdOptions { Enabled = true, RequiredScope = "CloudOps.ReadWrite" };

        var errors = options.Validate(isProduction: false);

        Assert.Contains(errors, e => e.Contains("TenantId"));
        Assert.Contains(errors, e => e.Contains("ClientId"));
    }

    [Fact]
    public void Validate_NonHttpsInstance_Fails()
    {
        var options = CreateEnabled(requiredScope: "CloudOps.ReadWrite");
        options.Instance = "http://login.example.test/";

        Assert.Contains(options.Validate(isProduction: true), e => e.Contains("Instance"));
    }

    [Fact]
    public void Validate_NonHttpsAdditionalIssuer_Fails()
    {
        var options = CreateEnabled(requiredScope: "CloudOps.ReadWrite");
        options.AdditionalValidIssuers = "http://issuer.example.test/";

        Assert.Contains(options.Validate(isProduction: true), e => e.Contains("AdditionalValidIssuers"));
    }

    [Fact]
    public void HasRequiredScope_AcceptsAnyListedScopeOrRole()
    {
        var delegated = new ClaimsPrincipal(new ClaimsIdentity([new Claim("scp", "CloudOps.ReadWrite")]));
        var application = new ClaimsPrincipal(new ClaimsIdentity([new Claim("roles", "CloudOps.ReadWrite.All")]));
        var other = new ClaimsPrincipal(new ClaimsIdentity([new Claim("roles", "Something.Else")]));
        const string accepted = "CloudOps.ReadWrite, CloudOps.ReadWrite.All";

        Assert.True(EntraJwtTokenValidator.HasRequiredScope(delegated, accepted));
        Assert.True(EntraJwtTokenValidator.HasRequiredScope(application, accepted));
        Assert.False(EntraJwtTokenValidator.HasRequiredScope(other, accepted));
    }

    private static EntraIdOptions CreateEnabled(string requiredScope) => new()
    {
        Enabled = true,
        TenantId = TenantId,
        ClientId = ClientId,
        RequiredScope = requiredScope
    };
}
