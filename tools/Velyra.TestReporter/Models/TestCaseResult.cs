namespace Velyra.TestReporter.Models;

public sealed record TestCaseResult(
    string Name,
    string Outcome,
    TimeSpan Duration,
    string? ErrorMessage,
    string SourceFile
);
