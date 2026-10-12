using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Velyra.ApiTests;

public class HomeApiTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _client;

    public HomeApiTests(WebApplicationFactory<Program> factory)
    {
        // Arrange
        _client = factory.WithWebHostBuilder(ApiTestAuth.ConfigureJwt).CreateClient();
    }

    [Fact]
    public async Task GetHome_Sempre_DeveRetornarMensagemDeSucesso()
    {
        // Act
        var response = await _client.GetAsync("/");

        // Assert
        response.EnsureSuccessStatusCode();
        var content = await response.Content.ReadAsStringAsync();
        Assert.Equal("Velyra API está ativa!", content);
    }
}
