using System.Security.Claims;
using LendCore.Api;
using LendCore.Application;
using LendCore.Extensions;
using LendCore.Infrastructure;
using LendCore.LegacyAdapter;
using LendCore.MigrationRouter;
using LendCore.ParityEngine;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "LendCore Modernization API",
        Version = "v1",
        Description = "Illustrative lending API with tenant-aware legacy, shadow, and modern processing. All data and integrations are fictional."
    });
    options.AddSecurityDefinition("DevelopmentIdentity", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.ApiKey,
        Name = "X-Development-Identity",
        In = ParameterLocation.Header,
        Description = "Fictional identity, for example: bank-a-maker, bank-b-maker, or bank-c-maker."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("DevelopmentIdentity", document)] = []
    });
});

builder.Services.AddAuthentication(DevelopmentAuthenticationHandler.SchemeName)
    .AddScheme<AuthenticationSchemeOptions, DevelopmentAuthenticationHandler>(
        DevelopmentAuthenticationHandler.SchemeName,
        _ => { });
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("Maker", policy => policy.RequireRole("Maker"))
    .AddPolicy("Approver", policy => policy.RequireRole("Approver"))
    .AddPolicy("Poster", policy => policy.RequireRole("Poster"));

var registry = ApprovedExtensions.CreateRegistry();
builder.Services.AddSingleton(registry);
builder.Services.AddSingleton<ITenantConfigurationRepository, EmbeddedTenantConfigurationRepository>();
builder.Services.AddSingleton<DeterministicDrawdownPipeline>();
builder.Services.AddSingleton<ILegacyParityEvaluator, LegacyProcessorAdapter>();
builder.Services.AddSingleton<OutcomeParityEngine>();
builder.Services.AddSingleton<MigrationPolicyRepository>();
builder.Services.AddSingleton<DrawdownMigrationRouter>();

var connectionString = builder.Configuration.GetConnectionString("LendCore")
    ?? throw new InvalidOperationException("Connection string 'LendCore' is required.");
builder.Services.AddDbContext<LendCoreDbContext>(options => options.UseNpgsql(connectionString));
builder.Services.AddScoped<IDrawdownService, PersistentDrawdownService>();
builder.Services.AddSingleton<IIntegrationAdapter, SimulatedKafkaAdapter>();
builder.Services.AddSingleton<IIntegrationAdapter, SimulatedIbmMqAdapter>();
builder.Services.AddSingleton<IIntegrationAdapter, SimulatedFileDropAdapter>();

var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "LendCore API v1");
    options.DocumentTitle = "LendCore API";
    options.DisplayRequestDuration();
});
app.UseExceptionHandler();
app.UseAuthentication();
app.UseAuthorization();

if (app.Configuration.GetValue("Database:Initialize", true))
{
    await using var scope = app.Services.CreateAsyncScope();
    await DatabaseInitializer.InitializeAsync(scope.ServiceProvider.GetRequiredService<LendCoreDbContext>());
}

app.MapGet("/", () => Results.Ok(new
{
    application = "LendCore",
    phase = "5-demonstration",
    disclaimer = "Illustrative modernization prototype using fictional banking data."
}));

var api = app.MapGroup("/api/v1").RequireAuthorization();

api.MapGet("/session", (ClaimsPrincipal user) =>
{
    var identity = ToTenantIdentity(user);
    return Results.Ok(new
    {
        tenantCode = identity.TenantCode,
        subjectId = identity.SubjectId,
        roles = identity.Roles
    });
});

api.MapGet("/facilities", async (
    ClaimsPrincipal user,
    IDrawdownService service,
    CancellationToken cancellationToken) =>
    Results.Ok(await service.GetFacilitiesAsync(ToTenantIdentity(user), cancellationToken)));

api.MapGet("/drawdowns", async (
    ClaimsPrincipal user,
    IDrawdownService service,
    CancellationToken cancellationToken) =>
    Results.Ok(await service.ListAsync(ToTenantIdentity(user), cancellationToken)));

api.MapGet("/drawdown-form", (
    ClaimsPrincipal user,
    ITenantConfigurationRepository configurations) =>
{
    var identity = ToTenantIdentity(user);
    var configuration = configurations.GetRequired(identity.TenantCode);
    return Results.Ok(new
    {
        configurationVersion = configuration.Version,
        currency = configuration.Currency,
        fields = configuration.Fields.Select(field => new
        {
            field.Key,
            field.Label,
            type = field.Kind,
            field.Required,
            field.Options
        })
    });
});

api.MapGet("/configuration", (
    ClaimsPrincipal user,
    ITenantConfigurationRepository configurations) =>
{
    var identity = ToTenantIdentity(user);
    var configuration = configurations.GetRequired(identity.TenantCode);
    return Results.Ok(new
    {
        configuration.TenantCode,
        configuration.Version,
        configuration.Active,
        configuration.Currency,
        configuration.Fields,
        pricing = new
        {
            configuration.Pricing.StrategyId,
            configuration.Pricing.FeeRate,
            configuration.Pricing.AdjustmentRate
        },
        approval = new
        {
            configuration.Approval.PolicyId,
            configuration.Approval.PolicyName,
            configuration.Approval.DefaultApprovals,
            configuration.Approval.Rules
        },
        integration = new
        {
            configuration.Integration.ResolverId,
            configuration.Integration.Route
        }
    });
});

api.MapPost("/drawdowns/preview", async (
    PreviewRequest request,
    ClaimsPrincipal user,
    IDrawdownService service,
    CancellationToken cancellationToken) =>
{
    var result = await service.PreviewAsync(
        ToTenantIdentity(user),
        request.FacilityId,
        request.Amount,
        request.Currency,
        request.CustomFields,
        request.ConfigurationVersion,
        cancellationToken);
    return result.Accepted ? Results.Ok(result) : Results.BadRequest(result);
});

api.MapPost("/parity/evaluations", (
    ParityApiRequest request,
    ClaimsPrincipal user,
    ILegacyParityEvaluator legacyEvaluator,
    DeterministicDrawdownPipeline modernPipeline,
    OutcomeParityEngine parityEngine) =>
{
    var identity = ToTenantIdentity(user);
    var parityRequest = new ParityRequest(
        identity.TenantCode,
        request.Amount,
        request.Currency,
        request.CustomFields);
    var legacy = legacyEvaluator.Evaluate(parityRequest);
    var modernRaw = modernPipeline.Evaluate(new(
        identity.TenantCode,
        request.Amount,
        request.Currency,
        request.CustomFields));
    var modern = new ParityOutcome(
        modernRaw.Accepted,
        modernRaw.Errors.Select(error => new ParityError(error.Code, error.Field, error.Message)).ToArray(),
        modernRaw.Currency,
        modernRaw.BaseFee,
        modernRaw.PricingAdjustment,
        modernRaw.FinalFee,
        modernRaw.RequiredApprovals,
        modernRaw.ApprovalPolicy,
        modernRaw.IntegrationRoute);

    var comparison = parityEngine.Compare(legacy, modern);

    return Results.Ok(new
    {
        legacy,
        modern,
        comparisons = comparison.Comparisons,
        parityAchieved = comparison.Achieved
    });
});

api.MapGet("/migration/policies", (MigrationPolicyRepository policies) => Results.Ok(policies.GetAll()));

api.MapPost("/migration/evaluations", (
    ParityApiRequest request,
    ClaimsPrincipal user,
    DrawdownMigrationRouter router) =>
{
    var identity = ToTenantIdentity(user);
    return Results.Ok(router.Evaluate(new(
        identity.TenantCode,
        request.Amount,
        request.Currency,
        request.CustomFields)));
});

api.MapPost("/drawdowns", async (
    SubmitRequest request,
    HttpRequest httpRequest,
    ClaimsPrincipal user,
    IDrawdownService service,
    CancellationToken cancellationToken) =>
{
    var idempotencyKey = httpRequest.Headers["Idempotency-Key"].ToString();
    if (string.IsNullOrWhiteSpace(idempotencyKey))
    {
        return Results.Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Idempotency key required",
            detail: "Provide the Idempotency-Key header.",
            extensions: new Dictionary<string, object?> { ["code"] = "idempotency_key.required" });
    }

    var result = await service.SubmitAsync(
        ToTenantIdentity(user),
        new(
            request.FacilityId,
            request.Amount,
            request.Currency,
            request.CustomFields,
            request.ConfigurationVersion,
            idempotencyKey),
        cancellationToken);
    return Results.Created($"/api/v1/drawdowns/{result.Id}", result);
}).RequireAuthorization("Maker");

api.MapGet("/drawdowns/{id:guid}", async (
    Guid id,
    ClaimsPrincipal user,
    IDrawdownService service,
    CancellationToken cancellationToken) =>
{
    var result = await service.GetAsync(ToTenantIdentity(user), id, cancellationToken);
    return result is null ? Results.NotFound() : Results.Ok(result);
});

api.MapPost("/drawdowns/{id:guid}/approvals", async (
    Guid id,
    ClaimsPrincipal user,
    IDrawdownService service,
    CancellationToken cancellationToken) =>
    Results.Ok(await service.ApproveAsync(ToTenantIdentity(user), id, cancellationToken)))
    .RequireAuthorization("Approver");

api.MapPost("/drawdowns/{id:guid}/post", async (
    Guid id,
    ClaimsPrincipal user,
    IDrawdownService service,
    CancellationToken cancellationToken) =>
    Results.Ok(await service.PostAsync(ToTenantIdentity(user), id, cancellationToken)))
    .RequireAuthorization("Poster");

api.MapGet("/audit", async (
    ClaimsPrincipal user,
    IDrawdownService service,
    CancellationToken cancellationToken) =>
    Results.Ok(await service.GetAuditAsync(ToTenantIdentity(user), cancellationToken)));

api.MapGet("/outbox", async (
    ClaimsPrincipal user,
    IDrawdownService service,
    CancellationToken cancellationToken) =>
    Results.Ok(await service.GetOutboxAsync(ToTenantIdentity(user), cancellationToken)));

api.MapPost("/outbox/dispatch", async (
    ClaimsPrincipal user,
    IDrawdownService service,
    CancellationToken cancellationToken) =>
    Results.Ok(new
    {
        dispatched = await service.DispatchOutboxAsync(ToTenantIdentity(user), cancellationToken)
    })).RequireAuthorization("Poster");

app.Run();

static TenantIdentity ToTenantIdentity(ClaimsPrincipal principal)
{
    var tenantCode = principal.FindFirstValue("tenant_code")
        ?? throw new InvalidOperationException("Authenticated identity has no tenant claim.");
    var subjectId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("Authenticated identity has no subject claim.");
    var roles = principal.FindAll(ClaimTypes.Role)
        .Select(claim => claim.Value)
        .ToHashSet(StringComparer.Ordinal);
    return new(tenantCode, subjectId, roles);
}

public partial class Program;

