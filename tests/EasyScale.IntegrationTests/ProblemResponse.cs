namespace EasyScale.IntegrationTests;

internal sealed record ProblemResponse(
    string? Type,
    int? Status,
    string? Title,
    string? Detail,
    string? Instance,
    string? TraceId,
    Dictionary<string, string[]>? Errors);
