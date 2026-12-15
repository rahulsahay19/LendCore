namespace LendCore.Legacy.Business;

public sealed record LegacyDrawdownRequest(string TenantCode, decimal Amount, string Currency, string? DeskCode = null, string? RiskCategory = null);
public sealed record LegacyValidationError(string Code, string Field, string Message);
public sealed record LegacyDrawdownOutcome(bool Accepted, IReadOnlyList<LegacyValidationError> Errors, string Currency, decimal? BaseFee, decimal? PricingAdjustment, decimal? FinalFee, int? RequiredApprovals, string? ApprovalPolicy, string? IntegrationRoute);
public sealed class AssemblyMarker;
