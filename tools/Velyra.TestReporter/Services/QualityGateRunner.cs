using Velyra.TestReporter.Models;

namespace Velyra.TestReporter.Services;

public sealed class QualityGateRunner(
    TrxParser parser,
    HtmlReportGenerator reportGenerator)
{
    public int Run(
        string trxDirectory,
        string htmlPath,
        IReadOnlyList<string> suiteOutcomes,
        string? reporterTestsOutcome = null,
        string? reporterTestsTrxDirectory = null)
    {
        var summary = parser.ParsePartial(trxDirectory);
        var suiteNames = new[] { "unit", "integration", "api" };
        var suites = (summary.Suites ?? [])
            .Select((suite, index) => ApplyExecutionOutcome(
                suite,
                index < suiteOutcomes.Count ? suiteOutcomes[index] : null))
            .ToArray();
        var blockReasons = summary.BlockReasons?.ToList() ?? [];

        if (suiteOutcomes.Count != suiteNames.Length)
        {
            blockReasons.Add(
                "Os resultados de execução das três suítes são obrigatórios.");
        }

        TestRunSummary? reporterTests = null;
        var reporterFailure = string.Equals(
            reporterTestsOutcome,
            "failure",
            StringComparison.OrdinalIgnoreCase);

        if (reporterTestsOutcome is not null)
        {
            if (string.IsNullOrWhiteSpace(reporterTestsTrxDirectory))
            {
                blockReasons.Add(
                    "O diretório de evidências TRX do Test Reporter não foi fornecido.");
            }
            else
            {
                try
                {
                    reporterTests = parser.ParseReporterTests(
                        reporterTestsTrxDirectory);
                }
                catch (Exception exception) when (
                    exception is IOException or
                    InvalidDataException or
                    InvalidOperationException or
                    System.Xml.XmlException or
                    FormatException or
                    UnauthorizedAccessException)
                {
                    blockReasons.Add(
                        $"Evidência TRX do Test Reporter inválida: {exception.Message}");
                }
            }

            if (!IsSuccessOutcome(reporterTestsOutcome) && !reporterFailure)
            {
                blockReasons.Add(string.Equals(
                    reporterTestsOutcome,
                    "skipped",
                    StringComparison.OrdinalIgnoreCase)
                        ? "A suíte de testes do Test Reporter não foi executada."
                        : $"A suíte de testes do Test Reporter terminou com o estado '{reporterTestsOutcome}'.");
            }

            if (reporterTests is not null)
            {
                if (reporterTests.Failed > 0)
                    reporterFailure = true;

                if (reporterTests.Skipped > 0 || reporterTests.Unknown > 0)
                {
                    blockReasons.Add(
                        "A evidência do Test Reporter contém resultados ignorados ou desconhecidos.");
                }
            }
        }

        summary = summary with
        {
            Suites = suites,
            BlockReasons = blockReasons
        };

        var status = reportGenerator.Generate(
            summary,
            htmlPath,
            suiteExecutionsSucceeded: suiteOutcomes.Count == suiteNames.Length &&
                                      suites.All(suite =>
                                          suite.Status != QualityGateStatus.Blocked),
            blockedReason: reporterFailure
                ? "A suíte de testes do Test Reporter falhou."
                : null,
            externalChecksFailed: reporterFailure);

        Console.WriteLine($"Relatório HTML: {Path.GetFullPath(htmlPath)}");
        Console.WriteLine("=== VELYRA TEST REPORTER ===");
        foreach (var suite in suites)
        {
            Console.WriteLine(
                $"{suite.Name}: {StatusText(suite.Status)} " +
                $"(total={FormatCounter(suite.Total)}, " +
                $"aprovados={FormatCounter(suite.Passed)}, " +
                $"falhas={FormatCounter(suite.Failed)}, " +
                $"ignorados={FormatCounter(suite.Skipped)}, " +
                $"desconhecidos={FormatCounter(suite.Unknown)})");

            if (!string.IsNullOrWhiteSpace(suite.Reason))
                Console.WriteLine($"  Causa: {suite.Reason}");
        }

        if (reporterTests is not null)
        {
            Console.WriteLine(
                $"Test Reporter: total={reporterTests.Total}, " +
                $"aprovados={reporterTests.Passed}, " +
                $"falhas={reporterTests.Failed}, " +
                $"ignorados={reporterTests.Skipped}, " +
                $"desconhecidos={reporterTests.Unknown}");
        }

        Console.WriteLine($"Total:        {summary.Total}");
        Console.WriteLine($"Aprovados:    {summary.Passed}");
        Console.WriteLine($"Falhas:       {summary.Failed}");
        Console.WriteLine($"Ignorados:    {summary.Skipped}");
        Console.WriteLine($"Desconhecidos:{summary.Unknown}");
        foreach (var test in summary.Tests)
        {
            Console.WriteLine(
                $"[{test.Outcome}] {test.Name} ({test.Duration.TotalMilliseconds:F0} ms)");

            if (!string.IsNullOrWhiteSpace(test.ErrorMessage))
                Console.WriteLine($"  Erro: {test.ErrorMessage}");
        }

        var exitCode = status switch
        {
            QualityGateStatus.Pass => 0,
            QualityGateStatus.Fail => 1,
            _ => 2
        };

        var statusText = StatusText(status);
        Console.WriteLine($"Quality Gate: {statusText}");
        if (status == QualityGateStatus.Blocked)
            Console.Error.WriteLine("Quality Gate: BLOCKED. Evidências incompletas ou inválidas.");

        return exitCode;
    }

    private static TestSuiteSummary ApplyExecutionOutcome(
        TestSuiteSummary suite,
        string? outcome)
    {
        if (IsSuccessOutcome(outcome))
            return suite;

        if (string.Equals(outcome, "failure", StringComparison.OrdinalIgnoreCase) &&
            suite.Status == QualityGateStatus.Fail &&
            suite.Failed is > 0)
        {
            return suite;
        }

        var reason = outcome is null
            ? "O resultado da etapa de execução não foi fornecido."
            : string.Equals(outcome, "skipped", StringComparison.OrdinalIgnoreCase)
                ? "A suíte foi bloqueada antes da execução (etapa ignorada)."
                : $"A etapa de execução terminou com o estado '{outcome}'.";
        if (string.IsNullOrWhiteSpace(suite.Reason))
            reason = $"{suite.Name}: {reason}";
        else
            reason = $"{suite.Reason} {reason}";

        return suite with
        {
            Status = QualityGateStatus.Blocked,
            Reason = reason
        };
    }

    private static bool IsSuccessOutcome(string? outcome) =>
        string.Equals(outcome, "success", StringComparison.OrdinalIgnoreCase);

    private static string StatusText(QualityGateStatus status) =>
        status switch
        {
            QualityGateStatus.Pass => "PASS",
            QualityGateStatus.Fail => "FAIL",
            _ => "BLOCKED"
        };

    private static string FormatCounter(int? counter) =>
        counter?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "N/A";
}
