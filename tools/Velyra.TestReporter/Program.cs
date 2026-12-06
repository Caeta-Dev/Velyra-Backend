using Velyra.TestReporter.Services;

if (args.Length is not (5 or 6 or 7))
{
    Console.Error.WriteLine(
        "Uso: dotnet run --project tools/Velyra.TestReporter -- " +
        "<diretorio-trx> <relatorio-html> <unit-outcome> " +
        "<integration-outcome> <api-outcome> " +
        "[reporter-tests-outcome] [reporter-tests-trx-directory]");
    return 2;
}

var runner = new QualityGateRunner(
    new TrxParser(),
    new HtmlReportGenerator());

return runner.Run(
    args[0],
    args[1],
    args[2..5],
    args.Length >= 6 ? args[5] : null,
    args.Length == 7 ? args[6] : null);
