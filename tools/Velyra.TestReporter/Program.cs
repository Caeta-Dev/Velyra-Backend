using Velyra.TestReporter.Services;

if (args.Length != 5)
{
    Console.Error.WriteLine(
        "Uso: dotnet run --project tools/Velyra.TestReporter -- " +
        "<diretorio-trx> <relatorio-html> <unit-outcome> " +
        "<integration-outcome> <api-outcome>");
    return 2;
}

var runner = new QualityGateRunner(
    new TrxParser(),
    new HtmlReportGenerator());

return runner.Run(
    args[0],
    args[1],
    args[2..]);
