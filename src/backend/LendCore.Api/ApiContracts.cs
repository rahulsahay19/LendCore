namespace LendCore.Api;

public sealed record PreviewRequest(
    Guid FacilityId,
    decimal Amount,
    string Currency,
    string ConfigurationVersion,
    Dictionary<string, string?> CustomFields);

public sealed record SubmitRequest(
    Guid FacilityId,
    decimal Amount,
    string Currency,
    string ConfigurationVersion,
    Dictionary<string, string?> CustomFields);

public sealed record ParityApiRequest(
    decimal Amount,
    string Currency,
    Dictionary<string, string?> CustomFields);

