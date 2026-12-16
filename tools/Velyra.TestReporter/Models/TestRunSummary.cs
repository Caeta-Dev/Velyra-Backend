namespace Velyra.TestReporter.Models;

public sealed record TestRunSummary(
    int Total,
    int Passed,
    int Failed,
    int Skipped,
    int Unknown,
    IReadOnlyList<TestCaseResult> Tests,
    IReadOnlyList<TestSuiteSummary>? Suites = null,
    IReadOnlyList<string>? BlockReasons = null
);
