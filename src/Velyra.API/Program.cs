using Microsoft.EntityFrameworkCore;
using Velyra.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<Velyra.Application.Services.ImportacaoFinanceiraService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapGet("/", () => "Velyra API está ativa!");

app.MapPost("/api/financeiro/importar", async (IFormFile file, Velyra.Application.Services.ImportacaoFinanceiraService importService) =>
{
    if (file == null || file.Length == 0)
    {
        return Results.BadRequest("Por favor, envie um arquivo Excel válido.");
    }

    using var stream = file.OpenReadStream();
    var result = importService.ImportarPlanilha(stream);

    if (!result.Success)
    {
        return Results.BadRequest(result);
    }

    return Results.Ok(result);
}).DisableAntiforgery();

app.Run();

public partial class Program { }



