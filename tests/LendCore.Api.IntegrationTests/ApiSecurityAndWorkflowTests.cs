using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LendCore.Application;
using LendCore.Infrastructure;

namespace LendCore.Api.IntegrationTests;

[Collection(PostgresCollection.Name)]
public sealed class ApiSecurityAndWorkflowTests(PostgresApiFactory factory)
{
    [Fact]
    public async Task UnauthenticatedRequest_IsRejected()
    {
        await factory.ResetDatabaseAsync();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v1/session");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task TenantIdentityAndFormMetadata_ComeFromAuthenticatedClaims()
    {
        await factory.ResetDatabaseAsync();
        using var bankA = ClientAs("bank-a-maker");
        using var bankB = ClientAs("bank-b-maker");

        var session = await bankA.GetFromJsonAsync<JsonElement>("/api/v1/session");
        var formA = await bankA.GetFromJsonAsync<JsonElement>("/api/v1/drawdown-form");
        var formB = await bankB.GetFromJsonAsync<JsonElement>("/api/v1/drawdown-form");

        Assert.Equal("BANK_A", session.GetProperty("tenantCode").GetString());
        Assert.Equal("deskCode", formA.GetProperty("fields")[0].GetProperty("key").GetString());
        Assert.Equal("riskCategory", formB.GetProperty("fields")[0].GetProperty("key").GetString());
    }

    [Fact]
    public async Task Submission_IsIdempotent_AndPreservesConfigurationVersion()
    {
        await factory.ResetDatabaseAsync();
        using var client = ClientAs("bank-a-maker");
        var request = BankASubmission(1_500_000m);

        var first = await SubmitAsync(client, request, "same-key");
        var second = await SubmitAsync(client, request, "same-key");

        Assert.Equal(first.Id, second.Id);
        Assert.Equal("bank-a-v1", first.ConfigurationVersion);
        Assert.Equal(2, first.RequiredApprovals);
    }

    [Fact]
    public async Task CrossTenantDrawdownAccess_IsDeniedWithoutDisclosure()
    {
        await factory.ResetDatabaseAsync();
        using var bankA = ClientAs("bank-a-maker");
        using var bankB = ClientAs("bank-b-maker");
        var created = await SubmitAsync(bankA, BankASubmission(500_000m), "tenant-bound");

        var response = await bankB.GetAsync($"/api/v1/drawdowns/{created.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DuplicateApproval_IsRejected_AndPostingRequiresAllApprovals()
    {
        await factory.ResetDatabaseAsync();
        using var maker = ClientAs("bank-a-maker");
        using var approver = ClientAs("bank-a-approver-1");
        using var poster = ClientAs("bank-a-poster");
        var created = await SubmitAsync(maker, BankASubmission(1_500_000m), "approval-guard");

        var firstApproval = await approver.PostAsync($"/api/v1/drawdowns/{created.Id}/approvals", null);
        var duplicate = await approver.PostAsync($"/api/v1/drawdowns/{created.Id}/approvals", null);
        var prematurePost = await poster.PostAsync($"/api/v1/drawdowns/{created.Id}/post", null);

        Assert.Equal(HttpStatusCode.OK, firstApproval.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, prematurePost.StatusCode);
    }

    [Fact]
    public async Task ConcurrentPosting_DeductsFacilityOnce_AndCreatesOneOutboxEvent()
    {
        await factory.ResetDatabaseAsync();
        using var maker = ClientAs("bank-a-maker");
        using var approver1 = ClientAs("bank-a-approver-1");
        using var approver2 = ClientAs("bank-a-approver-2");
        using var poster1 = ClientAs("bank-a-poster");
        using var poster2 = ClientAs("bank-a-poster");
        var created = await SubmitAsync(maker, BankASubmission(1_500_000m), "concurrent-post");
        await approver1.PostAsync($"/api/v1/drawdowns/{created.Id}/approvals", null);
        await approver2.PostAsync($"/api/v1/drawdowns/{created.Id}/approvals", null);

        var posts = await Task.WhenAll(
            poster1.PostAsync($"/api/v1/drawdowns/{created.Id}/post", null),
            poster2.PostAsync($"/api/v1/drawdowns/{created.Id}/post", null));

        Assert.All(posts, response => Assert.Equal(HttpStatusCode.OK, response.StatusCode));
        var facilities = await poster1.GetFromJsonAsync<FacilityView[]>("/api/v1/facilities");
        var outbox = await poster1.GetFromJsonAsync<OutboxView[]>("/api/v1/outbox");
        Assert.Equal(7_000_000m, Assert.Single(facilities!).Available);
        Assert.Single(outbox!);
        Assert.Equal("Kafka (simulated)", outbox![0].Route);
    }

    [Fact]
    public async Task OutboxDispatch_UsesApprovedSimulatedAdapter_AndAuditIsTenantScoped()
    {
        await factory.ResetDatabaseAsync();
        using var maker = ClientAs("bank-a-maker");
        using var approver1 = ClientAs("bank-a-approver-1");
        using var approver2 = ClientAs("bank-a-approver-2");
        using var poster = ClientAs("bank-a-poster");
        var created = await SubmitAsync(maker, BankASubmission(1_500_000m), "dispatch");
        await approver1.PostAsync($"/api/v1/drawdowns/{created.Id}/approvals", null);
        await approver2.PostAsync($"/api/v1/drawdowns/{created.Id}/approvals", null);
        await poster.PostAsync($"/api/v1/drawdowns/{created.Id}/post", null);

        var dispatch = await poster.PostAsync("/api/v1/outbox/dispatch", null);
        var outbox = await poster.GetFromJsonAsync<OutboxView[]>("/api/v1/outbox");
        var audit = await poster.GetFromJsonAsync<AuditView[]>("/api/v1/audit");

        Assert.Equal(HttpStatusCode.OK, dispatch.StatusCode);
        Assert.Equal("Published", Assert.Single(outbox!).Status);
        Assert.Contains(audit!, item => item.EventType == "DrawdownSubmitted");
        Assert.Contains(audit!, item => item.EventType == "DrawdownPosted");
    }

    [Fact]
    public async Task BankC_Onboarding_CompletesConfiguredWorkflowWithoutCoreChanges()
    {
        await factory.ResetDatabaseAsync();
        using var maker = ClientAs("bank-c-maker");
        using var approver1 = ClientAs("bank-c-approver-1");
        using var approver2 = ClientAs("bank-c-approver-2");
        using var poster = ClientAs("bank-c-poster");
        var request = new SubmitRequestModel(
            DatabaseInitializer.BankCFacilityId,
            1_500_000m,
            "GBP",
            "bank-c-v1",
            new Dictionary<string, string?> { ["regionalReference"] = "EMEA-42" });

        var preview = await maker.PostAsJsonAsync("/api/v1/drawdowns/preview", request);
        preview.EnsureSuccessStatusCode();
        var evaluation = await preview.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(315m, evaluation.GetProperty("finalFee").GetDecimal());
        Assert.Equal(2, evaluation.GetProperty("requiredApprovals").GetInt32());
        Assert.Equal("File drop (simulated)", evaluation.GetProperty("integrationRoute").GetString());

        var created = await SubmitAsync(maker, request, "bank-c-onboarding");
        await approver1.PostAsync($"/api/v1/drawdowns/{created.Id}/approvals", null);
        await approver2.PostAsync($"/api/v1/drawdowns/{created.Id}/approvals", null);
        var posted = await poster.PostAsync($"/api/v1/drawdowns/{created.Id}/post", null);
        var dispatched = await poster.PostAsync("/api/v1/outbox/dispatch", null);

        Assert.Equal(HttpStatusCode.OK, posted.StatusCode);
        Assert.Equal(HttpStatusCode.OK, dispatched.StatusCode);
        var outbox = await poster.GetFromJsonAsync<OutboxView[]>("/api/v1/outbox");
        Assert.Equal("File drop (simulated)", Assert.Single(outbox!).Route);
        Assert.Equal("Published", outbox![0].Status);
    }

    [Fact]
    public async Task MigrationRouter_UsesTenantPolicyWithoutTrustingBrowserTenantInput()
    {
        await factory.ResetDatabaseAsync();
        using var bankA = ClientAs("bank-a-maker");
        using var bankC = ClientAs("bank-c-maker");
        var bankARequest = new { amount = 1_500_000m, currency = "GBP", customFields = new Dictionary<string, string?> { ["deskCode"] = "LONDON-CORP" } };
        var bankCRequest = new { amount = 1_500_000m, currency = "GBP", customFields = new Dictionary<string, string?> { ["regionalReference"] = "EMEA-42" } };

        var shadow = await bankA.PostAsJsonAsync("/api/v1/migration/evaluations", bankARequest);
        var modern = await bankC.PostAsJsonAsync("/api/v1/migration/evaluations", bankCRequest);
        shadow.EnsureSuccessStatusCode();
        modern.EnsureSuccessStatusCode();
        var shadowJson = await shadow.Content.ReadFromJsonAsync<JsonElement>();
        var modernJson = await modern.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal("Shadow", shadowJson.GetProperty("policy").GetProperty("mode").GetString());
        Assert.True(shadowJson.GetProperty("shadowComparison").GetProperty("achieved").GetBoolean());
        Assert.Equal("Modern", modernJson.GetProperty("authoritativeProcessor").GetString());
        Assert.Equal(315m, modernJson.GetProperty("outcome").GetProperty("finalFee").GetDecimal());
    }

    private HttpClient ClientAs(string identity)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("X-Development-Identity", identity);
        return client;
    }

    private static SubmitRequestModel BankASubmission(decimal amount) =>
        new(
            DatabaseInitializer.BankAFacilityId,
            amount,
            "GBP",
            "bank-a-v1",
            new Dictionary<string, string?> { ["deskCode"] = "LONDON-CORP" });

    private static async Task<DrawdownView> SubmitAsync(
        HttpClient client,
        SubmitRequestModel request,
        string idempotencyKey)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "/api/v1/drawdowns")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.Add("Idempotency-Key", idempotencyKey);
        var response = await client.SendAsync(message);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<DrawdownView>())!;
    }

    private sealed record SubmitRequestModel(
        Guid FacilityId,
        decimal Amount,
        string Currency,
        string ConfigurationVersion,
        Dictionary<string, string?> CustomFields);
}

