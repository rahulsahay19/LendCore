using LendCore.Legacy.Business;

namespace LendCore.Legacy.CharacterizationTests;

public sealed record GoldenScenario(
    string Name,
    LegacyDrawdownRequest Request,
    LegacyDrawdownOutcome Expected);

