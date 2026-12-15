using System.Net;
using System.Text.Json;
using LendCore.Legacy.DesktopClient;

namespace LendCore.ModernizationTests;

public sealed class LegacyDesktopApiClientTests
{
    [Fact]
    public async Task BankB_UsesSharedMigrationContractAndAuthenticatedIdentity()
    {
        string? capturedIdentity = null;
        string? capturedUri = null;
        string? capturedBody = null;
        var handler = new StubHandler(async request =>
        {
            capturedIdentity = request.Headers.GetValues("X-Development-Identity").Single();
            capturedUri = request.RequestUri!.AbsolutePath;
            capturedBody = await request.Content!.ReadAsStringAsync();
            var response = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""
                    {"policy":{"tenantCode":"BANK_B","mode":"Legacy","version":"migration-b-v1"},"authoritativeProcessor":"Legacy","outcome":{"accepted":true,"errors":[],"currency":"GBP","baseFee":300,"pricingAdjustment":0,"finalFee":300,"requiredApprovals":2,"approvalPolicy":"Bank B amount and risk threshold","integrationRoute":"IBM MQ (simulated)"}}
                    """, System.Text.Encoding.UTF8, "application/json")
            };
            await Task.CompletedTask;
            return response;
        });
        var client = new LegacyDesktopApiClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost:8080/") });

        var result = await client.EvaluateAsync("BANK_B", 1_500_000m, new Dictionary<string, string?> { ["riskCategory"] = "Medium" });

        Assert.Equal("bank-b-maker", capturedIdentity);
        Assert.Equal("/api/v1/migration/evaluations", capturedUri);
        var body = JsonDocument.Parse(capturedBody!);
        Assert.Equal("Medium", body.RootElement.GetProperty("customFields").GetProperty("riskCategory").GetString());
        Assert.Equal("Legacy", result.Policy.Mode);
        Assert.Equal(300m, result.Outcome.FinalFee);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => send(request);
    }
}
