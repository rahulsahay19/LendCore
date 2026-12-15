namespace LendCore.Legacy.Business;

/// <summary>Illustrative hard-coded baseline retained to demonstrate the legacy customization problem.</summary>
public sealed class LegacyDrawdownProcessor
{
    public const string BankA = "BANK_A";
    public const string BankB = "BANK_B";
    private const decimal FeeRate = 0.0002m;

    public LegacyDrawdownOutcome Evaluate(LegacyDrawdownRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        var errors = CommonErrors(request);
        if (request.TenantCode == BankA)
        {
            if (string.IsNullOrWhiteSpace(request.DeskCode)) errors.Add(new("desk_code.required", "deskCode", "Desk Code is required for Bank A."));
            return errors.Count > 0 ? Rejected(request.Currency, errors) : BankAOutcome(request);
        }

        if (request.TenantCode == BankB)
        {
            if (string.IsNullOrWhiteSpace(request.RiskCategory)) errors.Add(new("risk_category.required", "riskCategory", "Risk Category is required for Bank B."));
            else if (!new[] { "Low", "Medium", "High" }.Contains(request.RiskCategory, StringComparer.OrdinalIgnoreCase)) errors.Add(new("risk_category.invalid", "riskCategory", "Risk Category must be Low, Medium, or High."));
            return errors.Count > 0 ? Rejected(request.Currency, errors) : BankBOutcome(request);
        }

        errors.Add(new("tenant.unsupported", "tenantCode", "The illustrative legacy processor supports only Bank A and Bank B."));
        return Rejected(request.Currency, errors);
    }

    private static List<LegacyValidationError> CommonErrors(LegacyDrawdownRequest request)
    {
        var errors = new List<LegacyValidationError>();
        if (request.Amount <= 0m) errors.Add(new("amount.positive", "amount", "Drawdown amount must be greater than zero."));
        if (request.Currency != "GBP") errors.Add(new("currency.unsupported", "currency", "The illustrative legacy scenarios support GBP only."));
        return errors;
    }

    private static LegacyDrawdownOutcome BankAOutcome(LegacyDrawdownRequest request)
    {
        var baseFee = Fee(request.Amount); var discount = decimal.Round(baseFee * .10m, 2, MidpointRounding.AwayFromZero);
        return new(true, [], request.Currency, baseFee, -discount, baseFee - discount, request.Amount >= 1_000_000m ? 2 : 1, "Bank A amount threshold", "Kafka (simulated)");
    }

    private static LegacyDrawdownOutcome BankBOutcome(LegacyDrawdownRequest request)
    {
        var baseFee = Fee(request.Amount); var risk = request.RiskCategory!;
        var approvals = risk.Equals("High", StringComparison.OrdinalIgnoreCase) || request.Amount >= 2_000_000m ? 3 : risk.Equals("Medium", StringComparison.OrdinalIgnoreCase) || request.Amount >= 1_000_000m ? 2 : 1;
        return new(true, [], request.Currency, baseFee, 0m, baseFee, approvals, "Bank B amount and risk threshold", "IBM MQ (simulated)");
    }

    private static decimal Fee(decimal amount) => decimal.Round(amount * FeeRate, 2, MidpointRounding.AwayFromZero);
    private static LegacyDrawdownOutcome Rejected(string currency, IReadOnlyList<LegacyValidationError> errors) => new(false, errors.ToArray(), currency, null, null, null, null, null, null);
}
