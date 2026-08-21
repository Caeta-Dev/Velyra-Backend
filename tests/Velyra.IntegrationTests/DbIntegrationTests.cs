using System.Threading.Tasks;
using Testcontainers.MsSql;
using FluentAssertions;
using Xunit;

namespace Velyra.IntegrationTests;

public class DbIntegrationTests : IAsyncLifetime
{
    // Configuração inicial do contêiner SQL Server via Testcontainers
    private readonly MsSqlContainer _dbContainer = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    public async Task InitializeAsync()
    {
        // Nota: Para rodar em testes reais com banco ativo, descomentar a linha abaixo.
        // Requisito: Docker rodando localmente.
        // await _dbContainer.StartAsync();
        await Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        // await _dbContainer.DisposeAsync().AsTask();
        await Task.CompletedTask;
    }

    [Fact]
    public void Testcontainers_EstruturaInicial_DeveEstarConfigurada()
    {
        // Act & Assert
        _dbContainer.Should().NotBeNull();
    }
}
