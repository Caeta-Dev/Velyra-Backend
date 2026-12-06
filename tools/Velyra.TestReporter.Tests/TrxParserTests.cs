using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Velyra.TestReporter.Models;
using Velyra.TestReporter.Services;

namespace Velyra.TestReporter.Tests;

public sealed class TrxParserTests : IDisposable
{
    private static readonly XNamespace TrxNamespace =
        "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";

    private readonly string _directory = Path.Combine(
        Path.GetTempPath(),
        "Velyra.TestReporter.Tests",
        Guid.NewGuid().ToString("N"));

    private readonly TrxParser _parser = new();
    private readonly HtmlReportGenerator _reportGenerator = new();

    public TrxParserTests()
    {
        Directory.CreateDirectory(_directory);
        WriteRunStart(DateTimeOffset.UtcNow.AddMinutes(-1));
        WriteAllSuites();
    }

    [Fact]
    public void Parse_ValidPassedSuites_ReportsAllResultsAsPassed()
    {
        var summary = _parser.Parse(_directory);

        Assert.Equal(3, summary.Total);
        Assert.Equal(3, summary.Passed);
        Assert.Equal(0, summary.Failed);
        Assert.Equal(0, summary.Skipped);
        Assert.Equal(0, summary.Unknown);
    }

    [Fact]
    public void Parse_SanitizedDotnetTestFixture_ParsesActualTrxStructure()
    {
        WriteFixture("unit/unit.trx", "dotnet-test-passed.trx");

        var summary = _parser.Parse(_directory);

        Assert.Contains(
            summary.Tests,
            test => test.Name == "SanitizedTests.SamplePass" &&
                    test.SourceFile == "unit/unit.trx");
    }

    [Fact]
    public void Parse_SanitizedLinuxDotnetTestFixtureWithoutRunUser_AcceptsRun()
    {
        WriteFixture("unit/unit.trx", "dotnet-test-linux.trx");

        var summary = _parser.Parse(_directory);

        Assert.Equal(3, summary.Total);
        Assert.Equal(3, summary.Passed);
        Assert.Contains(
            summary.Tests,
            test => test.Name == "SanitizedTests.SamplePass" &&
                    test.SourceFile == "unit/unit.trx");
    }

    [Fact]
    public void QualityGate_LinuxTrxWithoutRunUserStillRejectsMissingRequiredMetadata()
    {
        WriteFixture("unit/unit.trx", "dotnet-test-linux.trx");
        var unitPath = GetSuitePath("unit/unit.trx");
        var document = XDocument.Load(unitPath);
        document.Root!.Attribute("name")!.Remove();
        document.Save(unitPath);

        var exitCode = RunGate("success", "success", "success");
        var html = ReadReport();

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", html);
        Assert.DoesNotContain("QUALITY GATE: PASS", html);
        Assert.Contains(
            "Atributo TRX obrigat&#243;rio ausente ou vazio: name",
            html);
    }

    [Fact]
    public void QualityGate_LinuxTrxWithoutRunUserStillRejectsMissingRunId()
    {
        WriteFixture("unit/unit.trx", "dotnet-test-linux.trx");
        var unitPath = GetSuitePath("unit/unit.trx");
        var document = XDocument.Load(unitPath);
        document.Root!.Attribute("id")!.Remove();
        document.Save(unitPath);

        var exitCode = RunGate("success", "success", "success");
        var html = ReadReport();

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", html);
        Assert.DoesNotContain("QUALITY GATE: PASS", html);
        Assert.Contains(
            "Atributo TRX obrigat&#243;rio ausente ou vazio: id",
            html);
    }

    [Fact]
    public void QualityGate_AllSuitesPassed_ReturnsPassExitCode()
    {
        var exitCode = RunGate("success", "success", "success");

        Assert.Equal(0, exitCode);
        Assert.Contains("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsFailure_CannotProducePass()
    {
        var reporterResultsDirectory =
            WriteReporterEvidence("dotnet-test-failed.trx");
        var runner = new QualityGateRunner(_parser, _reportGenerator);
        var exitCode = runner.Run(
            _directory,
            Path.Combine(_directory, "report.html"),
            ["success", "success", "success"],
            reporterTestsOutcome: "failure",
            reporterTestsTrxDirectory: reporterResultsDirectory);
        var html = ReadReport();

        Assert.Equal(1, exitCode);
        Assert.Contains("QUALITY GATE: FAIL", html);
        Assert.Contains("Test Reporter falhou", html);
        Assert.DoesNotContain("QUALITY GATE: PASS", html);
    }

    [Fact]
    public void QualityGate_ReporterTestsSkipped_BlocksGlobalGate()
    {
        var runner = new QualityGateRunner(_parser, _reportGenerator);
        var exitCode = runner.Run(
            _directory,
            Path.Combine(_directory, "report.html"),
            ["success", "success", "success"],
            reporterTestsOutcome: "skipped",
            reporterTestsTrxDirectory: Path.Combine(
                _directory,
                "missing-reporter-results"));
        var html = ReadReport();

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", html);
        Assert.Contains("Test Reporter n&#227;o foi executada", html);
        Assert.DoesNotContain("QUALITY GATE: PASS", html);
    }

    [Fact]
    public void QualityGate_ReporterTestsPassWithCurrentConsistentTrx_ReturnsPass()
    {
        var reporterResultsDirectory =
            WriteReporterEvidence("dotnet-test-passed.trx");

        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success",
            reporterResultsDirectory);

        Assert.Equal(0, exitCode);
        Assert.Contains("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsSuccessWithFailedResult_ReturnsFail()
    {
        var reporterResultsDirectory =
            WriteReporterEvidence("dotnet-test-failed.trx");

        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success",
            reporterResultsDirectory);

        Assert.Equal(1, exitCode);
        Assert.Contains("QUALITY GATE: FAIL", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsSuccessWithoutTrx_BlocksGate()
    {
        var reporterResultsDirectory = CreateReporterResultsDirectory();

        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success",
            reporterResultsDirectory);

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsSuccessWithoutEvidenceDirectory_BlocksGate()
    {
        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success");

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsSuccessWithMalformedTrx_BlocksGate()
    {
        var reporterResultsDirectory =
            WriteReporterEvidence("dotnet-test-passed.trx");
        File.WriteAllText(
            Path.Combine(reporterResultsDirectory, "reporter-tests.trx"),
            "<TestRun");

        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success",
            reporterResultsDirectory);

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsSuccessWithZeroTests_BlocksGate()
    {
        var reporterResultsDirectory =
            WriteReporterEvidence("dotnet-test-passed.trx");
        var trxPath = Path.Combine(
            reporterResultsDirectory,
            "reporter-tests.trx");
        var document = XDocument.Load(trxPath);
        document.Descendants(TrxNamespace + "UnitTestResult").Remove();
        document.Save(trxPath);

        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success",
            reporterResultsDirectory);

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsSuccessWithStaleTrx_BlocksGate()
    {
        var reporterResultsDirectory = WriteReporterEvidence(
            "dotnet-test-passed.trx",
            DateTimeOffset.Parse(
                "2025-01-02T00:00:00Z",
                CultureInfo.InvariantCulture));

        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success",
            reporterResultsDirectory);

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsSuccessWithoutRunStartMarker_BlocksGate()
    {
        var reporterResultsDirectory =
            WriteReporterEvidence("dotnet-test-passed.trx");
        File.Delete(Path.Combine(
            reporterResultsDirectory,
            "run-start-utc.txt"));

        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success",
            reporterResultsDirectory);

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsSuccessWithInconsistentCounters_BlocksGate()
    {
        var reporterResultsDirectory =
            WriteReporterEvidence("dotnet-test-passed.trx");
        var trxPath = Path.Combine(
            reporterResultsDirectory,
            "reporter-tests.trx");
        var document = XDocument.Load(trxPath);
        document.Descendants(TrxNamespace + "Counters")
            .Single()
            .SetAttributeValue("passed", "0");
        document.Save(trxPath);

        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success",
            reporterResultsDirectory);

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsSuccessWithSkippedResults_BlocksGate()
    {
        var reporterResultsDirectory =
            WriteReporterEvidence("dotnet-test-passed.trx");
        var trxPath = Path.Combine(
            reporterResultsDirectory,
            "reporter-tests.trx");
        var document = XDocument.Load(trxPath);
        document.Descendants(TrxNamespace + "UnitTestResult")
            .Single()
            .SetAttributeValue("outcome", "NotExecuted");
        var counters = document.Descendants(TrxNamespace + "Counters").Single();
        counters.SetAttributeValue("executed", "0");
        counters.SetAttributeValue("passed", "0");
        counters.SetAttributeValue("notExecuted", "1");
        document.Save(trxPath);

        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success",
            reporterResultsDirectory);

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsSuccessWithUnknownResults_BlocksGate()
    {
        var reporterResultsDirectory =
            WriteReporterEvidence("dotnet-test-passed.trx");
        var trxPath = Path.Combine(
            reporterResultsDirectory,
            "reporter-tests.trx");
        var document = XDocument.Load(trxPath);
        document.Descendants(TrxNamespace + "UnitTestResult")
            .Single()
            .SetAttributeValue("outcome", "Unexpected");
        document.Save(trxPath);

        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success",
            reporterResultsDirectory);

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_ReporterTestsSuccessWithExtraTrx_BlocksMixedEvidence()
    {
        var reporterResultsDirectory =
            WriteReporterEvidence("dotnet-test-passed.trx");
        File.Copy(
            Path.Combine(reporterResultsDirectory, "reporter-tests.trx"),
            Path.Combine(reporterResultsDirectory, "old-reporter-tests.trx"));

        var exitCode = RunGate(
            "success",
            "success",
            "success",
            "success",
            reporterResultsDirectory);

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_InvalidAndUnexecutedSuitesPreserveValidPartialResults()
    {
        WriteFixture("unit/unit.trx", "dotnet-test-passed.trx");
        File.WriteAllText(GetSuitePath("integration/integration.trx"), "<TestRun");
        File.Delete(GetSuitePath("api/api.trx"));

        var exitCode = RunGate("success", "failure", "skipped");
        var html = ReadReport();

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", html);
        Assert.Contains("<td>unit</td>", html);
        Assert.Contains("<span class=\"status passed\">PASS</span>", html);
        Assert.Contains("SanitizedTests.SamplePass", html);
        Assert.Contains("<td>integration</td>", html);
        Assert.Contains("<td>api</td>", html);
        Assert.Contains("bloqueada antes da execu&#231;&#227;o", html);
        Assert.Contains(">N/A</td>", html);
        Assert.Contains(">1</strong><span class=\"muted\">Resultados parseados</span>", html);
        Assert.DoesNotContain("QUALITY GATE: PASS", html);
    }

    [Fact]
    public void QualityGate_RendersCountersForEachSuiteAndReturnsFailureExitCode()
    {
        WriteFixture("unit/unit.trx", "dotnet-test-passed.trx");
        WriteFixture("integration/integration.trx", "dotnet-test-failed.trx");

        var exitCode = RunGate("success", "failure", "success");
        var html = ReadReport();

        Assert.Equal(1, exitCode);
        Assert.Contains("<td>unit</td>", html);
        Assert.Contains("<td>integration</td>", html);
        Assert.Contains("<td>api</td>", html);
        Assert.Contains("<span class=\"status failed\">FAIL</span>", html);
        Assert.Contains("SanitizedTests.SampleFailure", html);
        Assert.Contains("QUALITY GATE: FAIL", html);
    }

    [Fact]
    public void QualityGate_FailedTest_ReturnsFailureAndWritesFailReport()
    {
        WriteSuite("unit/unit.trx", ["Failed"]);

        var exitCode = RunGate("failure", "success", "success");

        Assert.Equal(1, exitCode);
        Assert.Contains("QUALITY GATE: FAIL", ReadReport());
        Assert.DoesNotContain("QUALITY GATE: PASS", ReadReport());
    }

    [Fact]
    public void QualityGate_SkippedTest_ReturnsBlockedAndShowsSkippedCount()
    {
        WriteSuite("unit/unit.trx", ["NotExecuted"]);

        var exitCode = RunGate("success", "success", "success");
        var html = ReadReport();

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", html);
        Assert.Contains(">1</strong><span class=\"muted\">Ignorados</span>", html);
    }

    [Fact]
    public void QualityGate_MalformedXml_ReturnsBlockedAndWritesReport()
    {
        File.WriteAllText(GetSuitePath("unit/unit.trx"), "<TestRun");

        var exitCode = RunGate("success", "success", "success");

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
    }

    [Fact]
    public void Parse_XmlWithNonTrxRoot_RejectsDocument()
    {
        var path = GetSuitePath("unit/unit.trx");
        var document = XDocument.Load(path);
        document.Root!.Name = TrxNamespace + "Envelope";
        document.Save(path);

        Assert.Throws<InvalidDataException>(() => _parser.Parse(_directory));
    }

    [Fact]
    public void Parse_DtdDocument_RejectsXmlWithoutResolvingEntities()
    {
        File.WriteAllText(
            GetSuitePath("unit/unit.trx"),
            "<!DOCTYPE TestRun><TestRun />");

        Assert.Throws<XmlException>(() => _parser.Parse(_directory));
    }

    [Fact]
    public void QualityGate_MissingRequiredSuite_ReturnsBlocked()
    {
        File.Delete(GetSuitePath("api/api.trx"));

        var exitCode = RunGate("success", "success", "success");

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
    }

    [Fact]
    public void QualityGate_SuiteWithoutResults_ReturnsBlocked()
    {
        WriteSuite("unit/unit.trx", []);

        var exitCode = RunGate("success", "success", "success");

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
    }

    [Fact]
    public void QualityGate_InconsistentCounters_ReturnsBlocked()
    {
        var path = GetSuitePath("unit/unit.trx");
        var document = XDocument.Load(path);
        document.Descendants(TrxNamespace + "Counters")
            .Single()
            .SetAttributeValue("passed", "0");
        document.Save(path);

        Assert.Equal(2, RunGate("success", "success", "success"));
        Assert.Contains("QUALITY GATE: BLOCKED", ReadReport());
    }

    [Fact]
    public void QualityGate_UnknownOutcome_ReturnsBlockedAndShowsUnknownCount()
    {
        WriteSuite("unit/unit.trx", ["Unexpected"]);

        var exitCode = RunGate("success", "success", "success");
        var html = ReadReport();

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", html);
        Assert.Contains(">1</strong><span class=\"muted\">Desconhecidos</span>", html);
    }

    [Fact]
    public void Parse_OldTrxFromAnotherExecution_RejectsRun()
    {
        WriteRunStart(DateTimeOffset.UtcNow.AddMinutes(1));

        Assert.Throws<InvalidDataException>(() => _parser.Parse(_directory));
    }

    [Fact]
    public void Parse_ExtraTrxFromMixedExecution_RejectsRun()
    {
        var oldResult = GetSuitePath("unit/unit.trx");
        File.Copy(oldResult, GetSuitePath("unit/old-unit.trx"));

        Assert.Throws<InvalidDataException>(() => _parser.Parse(_directory));
    }

    [Fact]
    public void QualityGate_FailedExecutionStepCannotProducePass()
    {
        var exitCode = RunGate("failure", "success", "success");
        var html = ReadReport();

        Assert.Equal(2, exitCode);
        Assert.Contains("QUALITY GATE: BLOCKED", html);
        Assert.DoesNotContain("QUALITY GATE: PASS", html);
    }

    [Fact]
    public void HtmlReport_EncodesTrxNamesAndErrorMessages()
    {
        var summary = new TestRunSummary(
            Total: 1,
            Passed: 1,
            Failed: 0,
            Skipped: 0,
            Unknown: 0,
            Tests:
            [
                new TestCaseResult(
                    "<script>alert(1)</script>",
                    "Passed",
                    TimeSpan.Zero,
                    "<img src=x onerror=alert(1)>",
                    "unit/unit.trx")
            ]);
        var outputPath = Path.Combine(_directory, "escaped.html");

        _reportGenerator.Generate(summary, outputPath);
        var html = File.ReadAllText(outputPath);

        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt;", html);
        Assert.Contains("&lt;img src=x onerror=alert(1)&gt;", html);
        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.DoesNotContain("<img src=x onerror=alert(1)>", html);

        _reportGenerator.GenerateBlocked(outputPath, "<script>invalid evidence</script>");
        html = File.ReadAllText(outputPath);

        Assert.Contains("&lt;script&gt;invalid evidence&lt;/script&gt;", html);
        Assert.DoesNotContain("<script>invalid evidence</script>", html);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);

        if (Directory.Exists(ReporterResultsDirectory))
            Directory.Delete(ReporterResultsDirectory, recursive: true);
    }

    private int RunGate(
        string unitOutcome,
        string integrationOutcome,
        string apiOutcome,
        string? reporterTestsOutcome = null,
        string? reporterTestsTrxDirectory = null)
    {
        var runner = new QualityGateRunner(_parser, _reportGenerator);
        return runner.Run(
            _directory,
            Path.Combine(_directory, "report.html"),
            [unitOutcome, integrationOutcome, apiOutcome],
            reporterTestsOutcome,
            reporterTestsTrxDirectory);
    }

    private string ReadReport() =>
        File.ReadAllText(Path.Combine(_directory, "report.html"));

    private void WriteRunStart(DateTimeOffset timestamp)
    {
        File.WriteAllText(
            Path.Combine(_directory, "run-start-utc.txt"),
            timestamp.ToString("O", CultureInfo.InvariantCulture));
    }

    private string CreateReporterResultsDirectory(
        DateTimeOffset? runStartedAt = null)
    {
        var directory = ReporterResultsDirectory;
        Directory.CreateDirectory(directory);
        File.WriteAllText(
            Path.Combine(directory, "run-start-utc.txt"),
            (runStartedAt ?? DateTimeOffset.Parse(
                "2025-01-01T10:00:00Z",
                CultureInfo.InvariantCulture))
            .ToString("O", CultureInfo.InvariantCulture));
        return directory;
    }

    private string ReporterResultsDirectory =>
        $"{_directory}-ReporterTestResults";

    private string WriteReporterEvidence(
        string fixtureName,
        DateTimeOffset? runStartedAt = null)
    {
        var directory = CreateReporterResultsDirectory(runStartedAt);
        File.Copy(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName),
            Path.Combine(directory, "reporter-tests.trx"),
            overwrite: true);
        return directory;
    }

    private void WriteAllSuites()
    {
        WriteSuite("unit/unit.trx", ["Passed"]);
        WriteSuite("integration/integration.trx", ["Passed"]);
        WriteSuite("api/api.trx", ["Passed"]);
    }

    private void WriteFixture(string relativePath, string fixtureName)
    {
        WriteRunStart(DateTimeOffset.Parse(
            "2025-01-01T00:00:00Z",
            CultureInfo.InvariantCulture));
        File.Copy(
            Path.Combine(AppContext.BaseDirectory, "Fixtures", fixtureName),
            GetSuitePath(relativePath),
            overwrite: true);
    }

    private void WriteSuite(string relativePath, IReadOnlyList<string> outcomes)
    {
        var filePath = GetSuitePath(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);

        var listId = Guid.NewGuid();
        var testData = outcomes.Select(outcome => new
        {
            Outcome = outcome,
            TestId = Guid.NewGuid(),
            ExecutionId = Guid.NewGuid(),
            Name = $"{Path.GetFileNameWithoutExtension(relativePath)}.Test{Guid.NewGuid():N}"
        }).ToList();
        var startedAt = DateTimeOffset.UtcNow.AddSeconds(-10);
        var finishedAt = startedAt.AddSeconds(1);

        var results = testData.Select(test => new XElement(
            TrxNamespace + "UnitTestResult",
            new XAttribute("executionId", test.ExecutionId),
            new XAttribute("testId", test.TestId),
            new XAttribute("testName", test.Name),
            new XAttribute("computerName", "test-host"),
            new XAttribute("duration", "00:00:00.0100000"),
            new XAttribute("startTime", startedAt.ToString("O", CultureInfo.InvariantCulture)),
            new XAttribute("endTime", startedAt.AddMilliseconds(10).ToString("O", CultureInfo.InvariantCulture)),
            new XAttribute("testType", Guid.NewGuid()),
            new XAttribute("outcome", test.Outcome),
            new XAttribute("testListId", listId),
            new XAttribute("relativeResultsDirectory", test.ExecutionId),
            test.Outcome == "Failed"
                ? new XElement(
                    TrxNamespace + "Output",
                    new XElement(
                        TrxNamespace + "ErrorInfo",
                        new XElement(TrxNamespace + "Message", "Failure")))
                : null)).ToList();

        var definitions = testData.Select(test => new XElement(
            TrxNamespace + "UnitTest",
            new XAttribute("name", test.Name),
            new XAttribute("storage", "reporter-tests.dll"),
            new XAttribute("id", test.TestId),
            new XElement(TrxNamespace + "Execution",
                new XAttribute("id", test.ExecutionId)),
            new XElement(
                TrxNamespace + "TestMethod",
                new XAttribute("codeBase", "reporter-tests.dll"),
                new XAttribute("adapterTypeName", "xunit"),
                new XAttribute("className", "ReporterTests"),
                new XAttribute("name", test.Name)))).ToList();

        var entries = testData.Select(test => new XElement(
            TrxNamespace + "TestEntry",
            new XAttribute("testId", test.TestId),
            new XAttribute("executionId", test.ExecutionId),
            new XAttribute("testListId", listId))).ToList();

        var counterValues = new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["total"] = testData.Count,
            ["executed"] = testData.Count(test =>
                test.Outcome is not ("NotExecuted" or "Skipped")),
            ["passed"] = testData.Count(test => test.Outcome == "Passed"),
            ["failed"] = Count("Failed"),
            ["error"] = Count("Error"),
            ["timeout"] = Count("Timeout"),
            ["aborted"] = Count("Aborted"),
            ["inconclusive"] = Count("Inconclusive"),
            ["passedButRunAborted"] = Count("PassedButRunAborted"),
            ["notRunnable"] = Count("NotRunnable"),
            ["notExecuted"] = testData.Count(test =>
                test.Outcome is "NotExecuted" or "Skipped"),
            ["disconnected"] = Count("Disconnected"),
            ["warning"] = Count("Warning"),
            ["completed"] = 0,
            ["inProgress"] = 0,
            ["pending"] = 0
        };
        var hasExecutionFailures = testData.Any(test =>
            test.Outcome is "Failed" or "Error" or "Timeout" or "Aborted" or
                "Inconclusive" or "PassedButRunAborted" or "NotRunnable" or
                "Disconnected");

        var document = new XDocument(
            new XElement(
                TrxNamespace + "TestRun",
                new XAttribute("id", Guid.NewGuid()),
                new XAttribute("name", "Reporter test run"),
                new XAttribute("runUser", "test-user"),
                new XElement(
                    TrxNamespace + "Times",
                    new XAttribute("creation", startedAt.ToString("O", CultureInfo.InvariantCulture)),
                    new XAttribute("queuing", startedAt.ToString("O", CultureInfo.InvariantCulture)),
                    new XAttribute("start", startedAt.ToString("O", CultureInfo.InvariantCulture)),
                    new XAttribute("finish", finishedAt.ToString("O", CultureInfo.InvariantCulture))),
                new XElement(
                    TrxNamespace + "TestSettings",
                    new XAttribute("name", "default"),
                    new XAttribute("id", Guid.NewGuid()),
                    new XElement(
                        TrxNamespace + "Deployment",
                        new XAttribute("runDeploymentRoot", "reporter-tests"))),
                new XElement(TrxNamespace + "Results", results),
                new XElement(TrxNamespace + "TestDefinitions", definitions),
                new XElement(TrxNamespace + "TestEntries", entries),
                new XElement(
                    TrxNamespace + "TestLists",
                    new XElement(
                        TrxNamespace + "TestList",
                        new XAttribute("name", "Results Not in a List"),
                        new XAttribute("id", listId))),
                new XElement(
                    TrxNamespace + "ResultSummary",
                    new XAttribute("outcome", hasExecutionFailures ? "Failed" : "Completed"),
                    new XElement(
                        TrxNamespace + "Counters",
                        counterValues.Select(pair =>
                            new XAttribute(pair.Key, pair.Value))))));

        document.Save(filePath);

        int Count(string outcome) =>
            testData.Count(test => test.Outcome == outcome);
    }

    private string GetSuitePath(string relativePath) =>
        Path.Combine(
            _directory,
            relativePath.Replace('/', Path.DirectorySeparatorChar));
}
