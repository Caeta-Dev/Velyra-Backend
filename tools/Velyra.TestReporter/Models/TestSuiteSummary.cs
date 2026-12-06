namespace Velyra.TestReporter.Models;

public sealed record TestSuiteSummary(
    string Name,
    QualityGateStatus Status,
    int? Total,
    int? Passed,
    int? Failed,
    int? Skipped,
    int? Unknown,
    IReadOnlyList<TestCaseResult> Tests,
    string? Reason);
