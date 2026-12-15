using LendCore.Application;

namespace LendCore.ParityEngine;

public sealed record OutcomeComparison(string Key, string Label, bool Matches);
public sealed record ParityComparison(ParityOutcome Legacy, ParityOutcome Modern, IReadOnlyList<OutcomeComparison> Comparisons)
{
    public bool Achieved => Comparisons.All(item => item.Matches);
}

public sealed class OutcomeParityEngine
{
    public ParityComparison Compare(ParityOutcome legacy, ParityOutcome modern)
    {
        var comparisons = new[]
        {
            new OutcomeComparison("validation", "Validation", legacy.Accepted == modern.Accepted && legacy.Errors.SequenceEqual(modern.Errors)),
            new OutcomeComparison("baseFee", "Base fee", legacy.BaseFee == modern.BaseFee),
            new OutcomeComparison("finalFee", "Final fee", legacy.FinalFee == modern.FinalFee),
            new OutcomeComparison("approvals", "Approval policy", legacy.RequiredApprovals == modern.RequiredApprovals && legacy.ApprovalPolicy == modern.ApprovalPolicy),
            new OutcomeComparison("integration", "Integration routing", legacy.IntegrationRoute == modern.IntegrationRoute)
        };
        return new(legacy, modern, comparisons);
    }
}

public sealed class AssemblyMarker;
