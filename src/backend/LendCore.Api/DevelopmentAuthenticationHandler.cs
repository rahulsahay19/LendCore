using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace LendCore.Api;

public sealed class DevelopmentAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "DevelopmentIdentity";
    private const string Header = "X-Development-Identity";

    private static readonly IReadOnlyDictionary<string, DevelopmentIdentity> Identities =
        new Dictionary<string, DevelopmentIdentity>(StringComparer.OrdinalIgnoreCase)
        {
            ["bank-a-maker"] = new("BANK_A", "bank-a-maker", ["Maker"]),
            ["bank-a-approver-1"] = new("BANK_A", "bank-a-approver-1", ["Approver"]),
            ["bank-a-approver-2"] = new("BANK_A", "bank-a-approver-2", ["Approver"]),
            ["bank-a-poster"] = new("BANK_A", "bank-a-poster", ["Poster"]),
            ["bank-b-maker"] = new("BANK_B", "bank-b-maker", ["Maker"]),
            ["bank-b-approver-1"] = new("BANK_B", "bank-b-approver-1", ["Approver"]),
            ["bank-b-approver-2"] = new("BANK_B", "bank-b-approver-2", ["Approver"]),
            ["bank-b-approver-3"] = new("BANK_B", "bank-b-approver-3", ["Approver"]),
            ["bank-b-poster"] = new("BANK_B", "bank-b-poster", ["Poster"]),
            ["bank-c-maker"] = new("BANK_C", "bank-c-maker", ["Maker"]),
            ["bank-c-approver-1"] = new("BANK_C", "bank-c-approver-1", ["Approver"]),
            ["bank-c-approver-2"] = new("BANK_C", "bank-c-approver-2", ["Approver"]),
            ["bank-c-poster"] = new("BANK_C", "bank-c-poster", ["Poster"])
        };

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Header, out var headerValue)
            || !Identities.TryGetValue(headerValue.ToString(), out var identity))
        {
            return Task.FromResult(AuthenticateResult.Fail(
                $"Provide a recognized fictional identity using the {Header} header."));
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, identity.SubjectId),
            new("tenant_code", identity.TenantCode),
            new(ClaimTypes.Name, identity.SubjectId)
        };
        claims.AddRange(identity.Roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName)));
    }

    private sealed record DevelopmentIdentity(string TenantCode, string SubjectId, string[] Roles);
}

