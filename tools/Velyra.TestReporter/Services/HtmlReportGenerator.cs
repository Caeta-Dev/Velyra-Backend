using System.Globalization;
using System.Net;
using System.Text;
using Velyra.TestReporter.Models;

namespace Velyra.TestReporter.Services;

public sealed class HtmlReportGenerator
{
    public QualityGateStatus Generate(
        TestRunSummary summary,
        string outputPath,
        bool suiteExecutionsSucceeded = true,
        string? blockedReason = null,
        bool externalChecksFailed = false)
    {
        var actualTotal = summary.Tests.Count;
        var actualPassed = summary.Tests.Count(test => test.Outcome == "Passed");
        var actualFailed = summary.Tests.Count(test => IsFailureOutcome(test.Outcome));
        var actualSkipped = summary.Tests.Count(test => IsSkippedOutcome(test.Outcome));
        var actualUnknown = actualTotal - actualPassed - actualFailed - actualSkipped;

        var countersConsistent =
            summary.Total == actualTotal &&
            summary.Passed == actualPassed &&
            summary.Failed == actualFailed &&
            summary.Skipped == actualSkipped &&
            summary.Unknown == actualUnknown;

        var hasBlockedSuites = summary.Suites?.Any(
            suite => suite.Status == QualityGateStatus.Blocked) == true;
        var hasBlockingReasons = (summary.BlockReasons?.Count ?? 0) > 0;
        var status = hasBlockedSuites ||
                     hasBlockingReasons ||
                     !countersConsistent ||
                     !suiteExecutionsSucceeded ||
                     actualTotal == 0 ||
                     actualSkipped > 0 ||
                     actualUnknown > 0
            ? QualityGateStatus.Blocked
            : actualFailed > 0 || externalChecksFailed
                ? QualityGateStatus.Fail
                : QualityGateStatus.Pass;

        var percentage = actualTotal == 0
            ? 0
            : 100.0 * actualPassed / actualTotal;

        var rows = new StringBuilder();

        foreach (var test in summary.Tests.OrderBy(t => t.Outcome)
                                          .ThenBy(t => t.Name))
        {
            var statusText = WebUtility.HtmlEncode(test.Outcome);
            var cssClass = test.Outcome switch
            {
                "Passed" => "passed",
                "Failed" => "failed",
                _ when IsFailureOutcome(test.Outcome) => "failed",
                _ => "other"
            };

            rows.AppendLine($"""
                <tr>
                    <td><span class="status {cssClass}">{statusText}</span></td>
                    <td>{WebUtility.HtmlEncode(test.Name)}</td>
                    <td>{test.Duration.TotalMilliseconds:F0} ms</td>
                    <td>{WebUtility.HtmlEncode(test.SourceFile)}</td>
                    <td><pre>{WebUtility.HtmlEncode(test.ErrorMessage ?? "")}</pre></td>
                </tr>
                """);
        }

        var suiteRows = new StringBuilder();
        foreach (var suite in summary.Suites ?? [])
        {
            var suiteStatus = StatusText(suite.Status);
            var suiteClass = StatusClass(suite.Status);
            suiteRows.AppendLine($"""
                <tr>
                    <td>{WebUtility.HtmlEncode(suite.Name)}</td>
                    <td><span class="status {suiteClass}">{suiteStatus}</span></td>
                    <td>{FormatCounter(suite.Total)}</td>
                    <td>{FormatCounter(suite.Passed)}</td>
                    <td>{FormatCounter(suite.Failed)}</td>
                    <td>{FormatCounter(suite.Skipped)}</td>
                    <td>{FormatCounter(suite.Unknown)}</td>
                    <td>{WebUtility.HtmlEncode(suite.Reason ?? "")}</td>
                </tr>
                """);
        }

        var statusTextForGate = status switch
        {
            QualityGateStatus.Pass => StatusText(QualityGateStatus.Pass),
            QualityGateStatus.Fail => StatusText(QualityGateStatus.Fail),
            _ => StatusText(QualityGateStatus.Blocked)
        };
        var statusClass = StatusClass(status);
        var explanations = new List<string>();
        if (!string.IsNullOrWhiteSpace(blockedReason))
            explanations.Add(blockedReason);
        if (summary.BlockReasons is not null)
            explanations.AddRange(summary.BlockReasons);
        if (summary.Suites is not null)
        {
            explanations.AddRange(summary.Suites
                .Where(suite => suite.Status == QualityGateStatus.Blocked &&
                                !string.IsNullOrWhiteSpace(suite.Reason))
                .Select(suite => $"{suite.Name}: {suite.Reason}"));
        }

        if (status == QualityGateStatus.Blocked && explanations.Count == 0)
        {
            explanations.Add("Execução incompleta ou evidências inválidas.");
        }

        var explanation = string.Join(" ", explanations.Distinct(StringComparer.Ordinal));
        var html = $$"""
            <!DOCTYPE html>
            <html lang="pt-BR">
            <head>
                <meta charset="UTF-8">
                <meta name="viewport" content="width=device-width, initial-scale=1">
                <title>Velyra — Test Report</title>
                <style>
                    :root {
                        color-scheme: dark;
                        font-family: Inter, Segoe UI, Arial, sans-serif;
                    }
                    * { box-sizing: border-box; }
                    body {
                        margin: 0;
                        background: #0b1020;
                        color: #e8edf8;
                    }
                    main {
                        max-width: 1280px;
                        margin: 0 auto;
                        padding: 40px 24px;
                    }
                    header {
                        display: flex;
                        justify-content: space-between;
                        align-items: center;
                        gap: 20px;
                        margin-bottom: 32px;
                    }
                    h1 { margin: 8px 0; font-size: 32px; }
                    h2 { font-size: 20px; margin-top: 36px; }
                    .muted { color: #94a3b8; }
                    .eyebrow {
                        color: #60a5fa;
                        font-weight: 700;
                        letter-spacing: 2px;
                    }
                    .cards {
                        display: grid;
                        grid-template-columns: repeat(6, minmax(0, 1fr));
                        gap: 16px;
                    }
                    .card {
                        background: #151d32;
                        border: 1px solid #293650;
                        border-radius: 14px;
                        padding: 22px;
                    }
                    .card strong {
                        display: block;
                        font-size: 34px;
                        margin-bottom: 8px;
                    }
                    .status {
                        display: inline-block;
                        border-radius: 30px;
                        padding: 6px 12px;
                        font-weight: 700;
                        font-size: 12px;
                    }
                    .passed { color: #86efac; background: #14532d; }
                    .failed { color: #fca5a5; background: #7f1d1d; }
                    .blocked { color: #fde68a; background: #78350f; }
                    .other { color: #fde68a; background: #78350f; }
                    .table-wrap {
                        overflow-x: auto;
                        background: #151d32;
                        border: 1px solid #293650;
                        border-radius: 14px;
                    }
                    table {
                        width: 100%;
                        border-collapse: collapse;
                        text-align: left;
                    }
                    th, td {
                        padding: 15px;
                        border-bottom: 1px solid #293650;
                        vertical-align: top;
                    }
                    th { color: #94a3b8; font-size: 13px; }
                    td { font-size: 13px; }
                    pre {
                        white-space: pre-wrap;
                        overflow-wrap: anywhere;
                        max-width: 400px;
                        margin: 0;
                        font-family: Consolas, monospace;
                    }
                    .result {
                        font-size: 15px;
                        padding: 10px 16px;
                    }
                    .notice {
                        margin: 20px 0;
                        padding: 14px 18px;
                        border: 1px solid #78350f;
                        border-radius: 10px;
                        color: #fde68a;
                        background: #1c1917;
                    }
                    @media (max-width: 1050px) {
                        .cards { grid-template-columns: repeat(3, minmax(0, 1fr)); }
                    }
                    @media (max-width: 720px) {
                        header { flex-direction: column; align-items: start; }
                        .cards { grid-template-columns: repeat(2, minmax(0, 1fr)); }
                        h1 { font-size: 26px; }
                    }
                </style>
            </head>
            <body>
                <main>
                    <header>
                        <div>
                            <div class="eyebrow">VELYRA / QUALITY ENGINEERING</div>
                            <h1>Test Execution Report</h1>
                            <div class="muted">Gerado em {{DateTimeOffset.Now:dd/MM/yyyy HH:mm:ss zzz}}</div>
                        </div>
                        <span class="status result {{statusClass}}">
                            QUALITY GATE: {{statusTextForGate}}
                        </span>
                    </header>

                    {{(string.IsNullOrWhiteSpace(explanation) ? "" : $"<p class=\"notice\">{WebUtility.HtmlEncode(explanation)}</p>")}}

                    <section class="cards">
                        <div class="card"><strong>{{actualTotal}}</strong><span class="muted">Resultados parseados</span></div>
                        <div class="card"><strong>{{actualPassed}}</strong><span class="muted">Aprovados</span></div>
                        <div class="card"><strong>{{actualFailed}}</strong><span class="muted">Falhas</span></div>
                        <div class="card"><strong>{{actualSkipped}}</strong><span class="muted">Ignorados</span></div>
                        <div class="card"><strong>{{actualUnknown}}</strong><span class="muted">Desconhecidos</span></div>
                        <div class="card"><strong>{{percentage:F1}}%</strong><span class="muted">Taxa de aprovação</span></div>
                    </section>

                    <h2>Estado por suíte</h2>
                    <div class="table-wrap">
                        <table>
                            <thead>
                                <tr>
                                    <th>Suíte</th>
                                    <th>Estado</th>
                                    <th>Total</th>
                                    <th>Aprovados</th>
                                    <th>Falhas</th>
                                    <th>Ignorados</th>
                                    <th>Desconhecidos</th>
                                    <th>Causa / observação</th>
                                </tr>
                            </thead>
                            <tbody>
                                {{suiteRows}}
                            </tbody>
                        </table>
                    </div>

                    <h2>Resultados individuais</h2>
                    <div class="table-wrap">
                        <table>
                            <thead>
                                <tr>
                                    <th>Status</th>
                                    <th>Teste</th>
                                    <th>Duração</th>
                                    <th>Arquivo TRX</th>
                                    <th>Erro</th>
                                </tr>
                            </thead>
                            <tbody>
                                {{rows}}
                            </tbody>
                        </table>
                    </div>
                </main>
            </body>
            </html>
            """;

        var fullPath = Path.GetFullPath(outputPath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        File.WriteAllText(fullPath, html, Encoding.UTF8);
        return status;
    }

    public void GenerateBlocked(string outputPath, string reason)
    {
        var suites = new[] { "unit", "integration", "api" }
            .Select(name => new TestSuiteSummary(
                name,
                QualityGateStatus.Blocked,
                Total: null,
                Passed: null,
                Failed: null,
                Skipped: null,
                Unknown: null,
                Tests: [],
                Reason: reason))
            .ToArray();
        var emptySummary = new TestRunSummary(
            Total: 0,
            Passed: 0,
            Failed: 0,
            Skipped: 0,
            Unknown: 0,
            Tests: [],
            Suites: suites);

        Generate(
            emptySummary,
            outputPath,
            suiteExecutionsSucceeded: false,
            blockedReason: reason);
    }

    private static string StatusText(QualityGateStatus status) =>
        status switch
        {
            QualityGateStatus.Pass => "PASS",
            QualityGateStatus.Fail => "FAIL",
            _ => "BLOCKED"
        };

    private static string StatusClass(QualityGateStatus status) =>
        status switch
        {
            QualityGateStatus.Pass => "passed",
            QualityGateStatus.Fail => "failed",
            _ => "blocked"
        };

    private static string FormatCounter(int? counter) =>
        counter?.ToString(CultureInfo.InvariantCulture) ?? "N/A";

    private static bool IsFailureOutcome(string outcome) =>
        outcome is "Failed" or "Error" or "Timeout" or "Aborted" or
            "Inconclusive" or "PassedButRunAborted" or "NotRunnable" or
            "Disconnected";

    private static bool IsSkippedOutcome(string outcome) =>
        outcome is "NotExecuted" or "Skipped";
}
