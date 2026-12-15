namespace LendCore.Domain;

public sealed record DrawdownInput(
    decimal Amount,
    string Currency,
    IReadOnlyDictionary<string, string?> CustomFields);

public sealed record ValidationFailure(
    string Code,
    string Field,
    string Message);

public sealed record PricingResult(
    decimal BaseFee,
    decimal Adjustment,
    decimal FinalFee);

public sealed record ApprovalResult(
    int RequiredApprovals,
    string PolicyName);

public sealed record ModernEvaluationOutcome(
    bool Accepted,
    IReadOnlyList<ValidationFailure> Errors,
    string Currency,
    decimal? BaseFee,
    decimal? PricingAdjustment,
    decimal? FinalFee,
    int? RequiredApprovals,
    string? ApprovalPolicy,
    string? IntegrationRoute,
    string ConfigurationVersion);

