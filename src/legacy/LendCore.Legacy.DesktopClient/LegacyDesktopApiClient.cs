using System.Net.Http.Json;

namespace LendCore.Legacy.DesktopClient;

public sealed record DesktopValidationError(string Code, string Field, string Message);
public sealed record DesktopOutcome(
    bool Accepted,
    IReadOnlyList<DesktopValidationError> Errors,
    string Currency,
    decimal? BaseFee,
    decimal? PricingAdjustment,
    decimal? FinalFee,
    int? RequiredApprovals,
    string? ApprovalPolicy,
    string? IntegrationRoute);
public sealed record DesktopMigrationPolicy(string TenantCode, string Mode, string Version);
public sealed record DesktopMigrationEvaluation(
    DesktopMigrationPolicy Policy,
    string AuthoritativeProcessor,
    DesktopOutcome Outcome);

public sealed class LegacyDesktopApiClient(HttpClient httpClient)
{
    private static readonly IReadOnlyDictionary<string, string> Identities =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["BANK_A"] = "bank-a-maker",
            ["BANK_B"] = "bank-b-maker"
        };

    public async Task<DesktopMigrationEvaluation> EvaluateAsync(
        string tenantCode,
        decimal amount,
        IReadOnlyDictionary<string, string?> customFields,
        CancellationToken cancellationToken = default)
    {
        if (!Identities.TryGetValue(tenantCode, out var identity))
        {
            throw new InvalidOperationException($"The legacy desktop has no identity mapping for '{tenantCode}'.");
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "api/v1/migration/evaluations")
        {
            Content = JsonContent.Create(new { amount, currency = "GBP", customFields })
        };
        request.Headers.Add("X-Development-Identity", identity);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<DesktopMigrationEvaluation>(cancellationToken)
            ?? throw new InvalidOperationException("The migration API returned an empty response.");
    }
}
