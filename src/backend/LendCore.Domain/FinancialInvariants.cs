namespace LendCore.Domain;

public static class FinancialInvariants
{
    public static void EnsureFacilityCanFund(
        decimal amount,
        string currency,
        decimal availableAmount,
        string facilityCurrency)
    {
        if (amount <= 0m)
        {
            throw new InvalidOperationException("Drawdown amount must be greater than zero.");
        }

        if (!string.Equals(currency, facilityCurrency, StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Drawdown and facility currencies must match.");
        }

        if (amount > availableAmount)
        {
            throw new InvalidOperationException("Drawdown amount exceeds facility availability.");
        }
    }

    public static void EnsurePostingAllowed(int approvalsReceived, int approvalsRequired, string status)
    {
        if (!string.Equals(status, "PendingApproval", StringComparison.Ordinal)
            && !string.Equals(status, "Approved", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Drawdown in status '{status}' cannot be posted.");
        }

        if (approvalsReceived < approvalsRequired)
        {
            throw new InvalidOperationException("All required approvals must be recorded before posting.");
        }
    }
}

