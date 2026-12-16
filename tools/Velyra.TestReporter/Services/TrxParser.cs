using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Velyra.TestReporter.Models;

namespace Velyra.TestReporter.Services;

public sealed class TrxParser
{
    private static readonly XNamespace TrxNamespace =
        "http://microsoft.com/schemas/VisualStudio/TeamTest/2010";

    private static readonly string[] RequiredSuites =
    [
        "unit/unit.trx",
        "integration/integration.trx",
        "api/api.trx"
    ];

    private static readonly string[] RequiredCounters =
    [
        "total",
        "executed",
        "passed",
        "failed",
        "error",
        "timeout",
        "aborted",
        "inconclusive",
        "passedButRunAborted",
        "notRunnable",
        "notExecuted",
        "disconnected",
        "warning",
        "completed",
        "inProgress",
        "pending"
    ];

    private static readonly IReadOnlyDictionary<string, string> CounterByOutcome =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["Passed"] = "passed",
            ["Failed"] = "failed",
            ["Error"] = "error",
            ["Timeout"] = "timeout",
            ["Aborted"] = "aborted",
            ["Inconclusive"] = "inconclusive",
            ["PassedButRunAborted"] = "passedButRunAborted",
            ["NotRunnable"] = "notRunnable",
            ["NotExecuted"] = "notExecuted",
            ["Skipped"] = "notExecuted",
            ["Disconnected"] = "disconnected",
            ["Warning"] = "warning"
        };

    public TestRunSummary Parse(string directory)
    {
        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException(
                $"Diretório TRX não encontrado: {directory}");

        var rootDirectory = Path.GetFullPath(directory);
        var expectedFiles = RequiredSuites
            .Select(relativePath => Path.GetFullPath(
                Path.Combine(rootDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar))))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var actualFiles = Directory.GetFiles(
                rootDirectory, "*.trx", SearchOption.AllDirectories)
            .Select(Path.GetFullPath)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        if (expectedFiles.Any(path => !actualFiles.Contains(path)))
            throw new FileNotFoundException(
                "Um ou mais arquivos TRX das suítes obrigatórias estão ausentes.");

        if (actualFiles.Count != expectedFiles.Count)
            throw new InvalidDataException(
                "Foram encontrados arquivos TRX extras; a execução pode conter resultados antigos ou misturados.");

        var runStartedAt = ReadRunStart(rootDirectory);
        var tests = new List<TestCaseResult>();
        var runIds = new HashSet<Guid>();

        foreach (var relativePath in RequiredSuites)
        {
            var file = Path.Combine(
                rootDirectory,
                relativePath.Replace('/', Path.DirectorySeparatorChar));
            var run = ParseRun(file, relativePath, runStartedAt);

            if (!runIds.Add(run.RunId))
                throw new InvalidDataException(
                    $"O TRX {relativePath} reutiliza o identificador de outra suíte.");

            tests.AddRange(run.Tests);
        }

        var passed = tests.Count(test => test.Outcome == "Passed");
        var failed = tests.Count(test => IsFailureOutcome(test.Outcome));
        var skipped = tests.Count(test => IsSkippedOutcome(test.Outcome));
        var unknown = tests.Count(test =>
            test.Outcome != "Passed" &&
            !IsFailureOutcome(test.Outcome) &&
            !IsSkippedOutcome(test.Outcome));

        return new TestRunSummary(
            Total: tests.Count,
            Passed: passed,
            Failed: failed,
            Skipped: skipped,
            Unknown: unknown,
            Tests: tests);
    }

    public TestRunSummary ParseReporterTests(string directory)
    {
        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException(
                $"Diretório TRX do Test Reporter não encontrado: {directory}");

        var rootDirectory = Path.GetFullPath(directory);
        var expectedFile = Path.GetFullPath(
            Path.Combine(rootDirectory, "reporter-tests.trx"));
        var trxFiles = Directory.GetFiles(
            rootDirectory, "*.trx", SearchOption.AllDirectories);

        if (trxFiles.Length != 1 ||
            !string.Equals(
                Path.GetFullPath(trxFiles[0]),
                expectedFile,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                "A evidência do Test Reporter deve conter somente reporter-tests.trx.");
        }

        var runStartedAt = ReadRunStart(rootDirectory);
        var run = ParseRun(expectedFile, "reporter-tests.trx", runStartedAt);
        var counts = CountTests(run.Tests);

        if (counts.Total == 0)
            throw new InvalidDataException(
                "O TRX do Test Reporter não contém resultados de teste.");

        return new TestRunSummary(
            counts.Total,
            counts.Passed,
            counts.Failed,
            counts.Skipped,
            counts.Unknown,
            run.Tests);
    }

    public TestRunSummary ParsePartial(string directory)
    {
        if (!Directory.Exists(directory))
        {
            var reason = $"Diretório TRX não encontrado: {directory}";
            return CreateSummary(
                RequiredSuites.Select(path => BlockedSuite(path, reason)).ToArray(),
                []);
        }

        var rootDirectory = Path.GetFullPath(directory);
        var expectedFiles = RequiredSuites
            .Select(relativePath => Path.GetFullPath(
                Path.Combine(rootDirectory, relativePath.Replace('/', Path.DirectorySeparatorChar))))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        string[] actualFiles;

        try
        {
            actualFiles = Directory.GetFiles(
                rootDirectory, "*.trx", SearchOption.AllDirectories)
                .Select(Path.GetFullPath)
                .ToArray();
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException)
        {
            var reason = $"Não foi possível enumerar os arquivos TRX: {exception.Message}";
            return CreateSummary(
                RequiredSuites.Select(path => BlockedSuite(path, reason)).ToArray(),
                []);
        }

        var actualFileSet = actualFiles.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var blockReasons = new List<string>();

        if (actualFiles.Any(path => !expectedFiles.Contains(path)))
        {
            blockReasons.Add(
                "Foram encontrados arquivos TRX extras; a execução pode conter resultados antigos ou misturados.");
        }

        DateTimeOffset? runStartedAt = null;
        string? markerError = null;

        try
        {
            runStartedAt = ReadRunStart(rootDirectory);
        }
        catch (Exception exception) when (
            exception is IOException or
            InvalidDataException or
            FormatException or
            UnauthorizedAccessException)
        {
            markerError = exception.Message;
        }

        var suites = new List<TestSuiteSummary>(RequiredSuites.Length);
        var runIds = new Dictionary<Guid, int>();

        foreach (var relativePath in RequiredSuites)
        {
            var file = Path.Combine(
                rootDirectory,
                relativePath.Replace('/', Path.DirectorySeparatorChar));

            if (!actualFileSet.Contains(Path.GetFullPath(file)))
            {
                var reason = markerError is null
                    ? $"Arquivo obrigatório ausente: {relativePath}."
                    : $"Arquivo obrigatório ausente: {relativePath}. {markerError}";
                suites.Add(BlockedSuite(relativePath, reason));
                continue;
            }

            ParsedRun run;
            try
            {
                run = ParseRun(file, relativePath, runStartedAt: null);
            }
            catch (Exception exception) when (
                exception is IOException or
                InvalidDataException or
                InvalidOperationException or
                System.Xml.XmlException or
                FormatException or
                UnauthorizedAccessException)
            {
                var reason = markerError is null
                    ? exception.Message
                    : $"{exception.Message} {markerError}";
                suites.Add(BlockedSuite(relativePath, reason));
                continue;
            }

            var reasons = new List<string>();
            if (markerError is not null)
                reasons.Add($"A atualidade do TRX não pôde ser confirmada: {markerError}");
            else if (runStartedAt is not null && run.Finish < runStartedAt)
                reasons.Add($"O TRX {relativePath} é anterior ao início desta execução.");

            if (runIds.TryGetValue(run.RunId, out var previousIndex))
            {
                var duplicateReason =
                    $"O TRX {relativePath} reutiliza o identificador de outra suíte.";
                suites[previousIndex] = MarkBlocked(suites[previousIndex], duplicateReason);
                reasons.Add(duplicateReason);
            }
            else
            {
                runIds.Add(run.RunId, suites.Count);
            }

            var counts = CountTests(run.Tests);
            var status = GetSuiteStatus(counts.Failed, counts.Skipped, counts.Unknown);
            var reasonText = reasons.Count == 0 ? null : string.Join(" ", reasons);

            if (reasonText is not null)
                status = QualityGateStatus.Blocked;

            suites.Add(new TestSuiteSummary(
                GetSuiteName(relativePath),
                status,
                counts.Total,
                counts.Passed,
                counts.Failed,
                counts.Skipped,
                counts.Unknown,
                run.Tests,
                reasonText ?? GetOutcomeReason(status, counts.Failed, counts.Skipped, counts.Unknown)));
        }

        return CreateSummary(suites, blockReasons);
    }

    private static DateTimeOffset ReadRunStart(string directory)
    {
        var markerPath = Path.Combine(directory, "run-start-utc.txt");

        if (!File.Exists(markerPath))
            throw new FileNotFoundException(
                "O marcador de início da execução está ausente: run-start-utc.txt");

        var value = File.ReadAllText(markerPath).Trim();

        if (!DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var runStartedAt))
        {
            throw new InvalidDataException(
                "O marcador de início da execução contém uma data inválida.");
        }

        return runStartedAt;
    }

    private static ParsedRun ParseRun(
        string file,
        string relativePath,
        DateTimeOffset? runStartedAt)
    {
        XDocument document;

        using (var stream = File.OpenRead(file))
        using (var reader = XmlReader.Create(stream, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 32 * 1024 * 1024,
            MaxCharactersFromEntities = 0
        }))
        {
            document = XDocument.Load(reader);
        }

        var root = document.Root
            ?? throw new InvalidDataException($"TRX sem elemento raiz: {relativePath}");

        if (root.Name != TrxNamespace + "TestRun")
            throw new InvalidDataException(
                $"O elemento raiz do arquivo {relativePath} não é um TestRun TRX válido.");

        var runId = ParseGuid(RequiredAttribute(root, "id"), "TestRun.id");
        RequiredAttribute(root, "name");

        var times = RequiredElement(root, "Times");
        var creation = ParseTimestamp(RequiredAttribute(times, "creation"), "Times.creation");
        var queuing = ParseTimestamp(RequiredAttribute(times, "queuing"), "Times.queuing");
        var start = ParseTimestamp(RequiredAttribute(times, "start"), "Times.start");
        var finish = ParseTimestamp(RequiredAttribute(times, "finish"), "Times.finish");

        if (creation > finish || queuing > finish || start > finish)
            throw new InvalidDataException(
                $"Os horários do TRX {relativePath} são inconsistentes.");

        if (runStartedAt is not null && finish < runStartedAt)
            throw new InvalidDataException(
                $"O TRX {relativePath} é anterior ao início desta execução.");

        var settings = RequiredElement(root, "TestSettings");
        RequiredAttribute(settings, "name");
        ParseGuid(RequiredAttribute(settings, "id"), "TestSettings.id");

        var testLists = RequiredElement(root, "TestLists");
        if (!testLists.Elements(TrxNamespace + "TestList").Any())
            throw new InvalidDataException(
                $"O TRX {relativePath} não contém listas de teste.");

        var results = RequiredElement(root, "Results")
            .Elements(TrxNamespace + "UnitTestResult")
            .ToList();

        if (results.Count == 0)
            throw new InvalidDataException(
                $"A suíte obrigatória {relativePath} não contém resultados de teste.");

        var definitions = RequiredElement(root, "TestDefinitions")
            .Elements(TrxNamespace + "UnitTest")
            .ToList();
        if (definitions.Count == 0)
            throw new InvalidDataException(
                $"O TRX {relativePath} não contém definições de teste.");

        var definitionIds = new HashSet<Guid>();
        foreach (var definition in definitions)
        {
            var definitionId = ParseGuid(
                RequiredAttribute(definition, "id"),
                "UnitTest.id");
            RequiredAttribute(definition, "name");

            if (!definitionIds.Add(definitionId))
                throw new InvalidDataException(
                    $"O TRX {relativePath} contém definições duplicadas.");
        }

        var entries = RequiredElement(root, "TestEntries")
            .Elements(TrxNamespace + "TestEntry")
            .ToList();
        var entryIds = new HashSet<(Guid TestId, Guid ExecutionId)>();

        foreach (var entry in entries)
        {
            var testId = ParseGuid(RequiredAttribute(entry, "testId"), "TestEntry.testId");
            var executionId = ParseGuid(
                RequiredAttribute(entry, "executionId"),
                "TestEntry.executionId");
            ParseGuid(RequiredAttribute(entry, "testListId"), "TestEntry.testListId");

            if (!entryIds.Add((testId, executionId)))
                throw new InvalidDataException(
                    $"O TRX {relativePath} contém entradas de teste duplicadas.");
        }

        if (entries.Count != results.Count)
            throw new InvalidDataException(
                $"As entradas e os resultados de teste divergem em {relativePath}.");

        var tests = new List<TestCaseResult>(results.Count);
        var resultIds = new HashSet<Guid>();

        foreach (var result in results)
        {
            var executionId = ParseGuid(
                RequiredAttribute(result, "executionId"),
                "UnitTestResult.executionId");
            var testId = ParseGuid(
                RequiredAttribute(result, "testId"),
                "UnitTestResult.testId");
            var name = RequiredAttribute(result, "testName");
            var outcome = RequiredAttribute(result, "outcome");

            if (!resultIds.Add(executionId) ||
                !definitionIds.Contains(testId) ||
                !entryIds.Contains((testId, executionId)))
            {
                throw new InvalidDataException(
                    $"Os identificadores do resultado em {relativePath} não correspondem às definições e entradas.");
            }

            if (!TimeSpan.TryParse(
                    RequiredAttribute(result, "duration"),
                    CultureInfo.InvariantCulture,
                    out var duration) ||
                duration < TimeSpan.Zero)
            {
                throw new InvalidDataException(
                    $"A duração do resultado em {relativePath} é inválida.");
            }

            var resultStart = ParseTimestamp(
                RequiredAttribute(result, "startTime"),
                "UnitTestResult.startTime");
            var resultEnd = ParseTimestamp(
                RequiredAttribute(result, "endTime"),
                "UnitTestResult.endTime");

            if (resultStart > resultEnd)
                throw new InvalidDataException(
                    $"Os horários do resultado em {relativePath} são inconsistentes.");

            var errorMessage = result
                .Element(TrxNamespace + "Output")?
                .Element(TrxNamespace + "ErrorInfo")?
                .Element(TrxNamespace + "Message")?
                .Value;

            tests.Add(new TestCaseResult(
                name,
                outcome,
                duration,
                errorMessage,
                relativePath));
        }

        ValidateCounters(root, relativePath, tests);
        return new ParsedRun(runId, finish, tests);
    }

    private static TestRunSummary CreateSummary(
        IReadOnlyList<TestSuiteSummary> suites,
        IReadOnlyList<string> blockReasons)
    {
        var tests = suites.SelectMany(suite => suite.Tests).ToList();
        var counts = CountTests(tests);

        return new TestRunSummary(
            counts.Total,
            counts.Passed,
            counts.Failed,
            counts.Skipped,
            counts.Unknown,
            tests,
            suites,
            blockReasons);
    }

    private static TestSuiteSummary BlockedSuite(string relativePath, string reason) =>
        new(
            GetSuiteName(relativePath),
            QualityGateStatus.Blocked,
            Total: null,
            Passed: null,
            Failed: null,
            Skipped: null,
            Unknown: null,
            Tests: [],
            Reason: reason);

    private static TestSuiteSummary MarkBlocked(
        TestSuiteSummary suite,
        string reason) =>
        suite with
        {
            Status = QualityGateStatus.Blocked,
            Reason = string.IsNullOrWhiteSpace(suite.Reason)
                ? reason
                : $"{suite.Reason} {reason}"
        };

    private static string GetSuiteName(string relativePath) =>
        Path.GetFileNameWithoutExtension(relativePath);

    private static (
        int Total,
        int Passed,
        int Failed,
        int Skipped,
        int Unknown) CountTests(IReadOnlyList<TestCaseResult> tests)
    {
        var passed = tests.Count(test => test.Outcome == "Passed");
        var failed = tests.Count(test => IsFailureOutcome(test.Outcome));
        var skipped = tests.Count(test => IsSkippedOutcome(test.Outcome));
        var unknown = tests.Count(test =>
            test.Outcome != "Passed" &&
            !IsFailureOutcome(test.Outcome) &&
            !IsSkippedOutcome(test.Outcome));

        return (tests.Count, passed, failed, skipped, unknown);
    }

    private static QualityGateStatus GetSuiteStatus(
        int failed,
        int skipped,
        int unknown) =>
        skipped > 0 || unknown > 0
            ? QualityGateStatus.Blocked
            : failed > 0
                ? QualityGateStatus.Fail
                : QualityGateStatus.Pass;

    private static string? GetOutcomeReason(
        QualityGateStatus status,
        int failed,
        int skipped,
        int unknown)
    {
        if (status == QualityGateStatus.Fail)
            return $"{failed} resultado(s) de teste falharam.";

        if (status == QualityGateStatus.Blocked)
        {
            var details = new List<string>();
            if (skipped > 0)
                details.Add($"{skipped} teste(s) ignorado(s)");
            if (unknown > 0)
                details.Add($"{unknown} resultado(s) desconhecido(s)");
            return $"A suíte contém evidências que bloqueiam aprovação: {string.Join(", ", details)}.";
        }

        return null;
    }

    private static void ValidateCounters(
        XElement root,
        string relativePath,
        IReadOnlyList<TestCaseResult> tests)
    {
        var summary = RequiredElement(root, "ResultSummary");
        var summaryOutcome = RequiredAttribute(summary, "outcome");

        if (summaryOutcome is not ("Completed" or "Failed"))
            throw new InvalidDataException(
                $"O status geral do TRX {relativePath} é desconhecido: {summaryOutcome}.");

        var countersElement = RequiredElement(summary, "Counters");
        var counters = RequiredCounters.ToDictionary(
            name => name,
            name => ParseCounter(RequiredAttribute(countersElement, name), name),
            StringComparer.Ordinal);

        var outcomeCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var test in tests)
        {
            if (CounterByOutcome.TryGetValue(test.Outcome, out var counterName))
            {
                outcomeCounts.TryGetValue(counterName, out var count);
                outcomeCounts[counterName] = count + 1;
            }
        }

        if (counters["total"] != tests.Count)
            throw new InvalidDataException(
                $"O contador total não corresponde aos resultados em {relativePath}.");

        foreach (var counterName in CounterByOutcome.Values.Distinct(StringComparer.Ordinal))
        {
            outcomeCounts.TryGetValue(counterName, out var resultCount);
            if (counters[counterName] != resultCount)
                throw new InvalidDataException(
                    $"O contador {counterName} não corresponde aos resultados em {relativePath}.");
        }

        var notExecuted = outcomeCounts.TryGetValue("notExecuted", out var skippedCount)
            ? skippedCount
            : 0;

        if (counters["executed"] != tests.Count - notExecuted)
            throw new InvalidDataException(
                $"O contador executed não corresponde aos resultados em {relativePath}.");

        if (counters["completed"] != 0 ||
            counters["inProgress"] != 0 ||
            counters["pending"] != 0)
        {
            throw new InvalidDataException(
                $"O TRX {relativePath} contém testes incompletos.");
        }

        var hasExecutionFailures = tests.Any(test =>
            test.Outcome is "Failed" or "Error" or "Timeout" or "Aborted" or
                "Inconclusive" or "PassedButRunAborted" or "NotRunnable" or
                "Disconnected");

        if ((summaryOutcome == "Failed") != hasExecutionFailures)
            throw new InvalidDataException(
                $"O status geral e os resultados de teste divergem em {relativePath}.");
    }

    private static XElement RequiredElement(XElement parent, string name)
    {
        var elements = parent.Elements(TrxNamespace + name).ToList();
        if (elements.Count != 1)
            throw new InvalidDataException(
                $"Elemento TRX obrigatório ausente ou duplicado: {name}.");

        return elements[0];
    }

    private static string RequiredAttribute(XElement element, string name)
    {
        var value = (string?)element.Attribute(name);
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidDataException(
                $"Atributo TRX obrigatório ausente ou vazio: {name}.");

        return value;
    }

    private static Guid ParseGuid(string value, string fieldName)
    {
        if (!Guid.TryParse(value, out var id))
            throw new InvalidDataException($"Identificador TRX inválido: {fieldName}.");

        return id;
    }

    private static DateTimeOffset ParseTimestamp(string value, string fieldName)
    {
        if (!DateTimeOffset.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind,
                out var timestamp))
        {
            throw new InvalidDataException($"Data/hora TRX inválida: {fieldName}.");
        }

        return timestamp;
    }

    private static int ParseCounter(string value, string name)
    {
        if (!int.TryParse(
                value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out var counter) ||
            counter < 0)
        {
            throw new InvalidDataException($"Contador TRX inválido: {name}.");
        }

        return counter;
    }

    private static bool IsFailureOutcome(string outcome) =>
        outcome is "Failed" or "Error" or "Timeout" or "Aborted" or
            "Inconclusive" or "PassedButRunAborted" or "NotRunnable" or
            "Disconnected";

    private static bool IsSkippedOutcome(string outcome) =>
        outcome is "NotExecuted" or "Skipped";

    private sealed record ParsedRun(
        Guid RunId,
        DateTimeOffset Finish,
        IReadOnlyList<TestCaseResult> Tests);
}
