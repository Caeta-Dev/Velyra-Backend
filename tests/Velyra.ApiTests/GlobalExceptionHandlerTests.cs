using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Velyra.Api.Middleware;
using Velyra.Domain.Exceptions;

namespace Velyra.ApiTests;

public sealed class GlobalExceptionHandlerTests
{
    public static IEnumerable<object[]> ExpectedExceptions =>
    [
        [new InvalidCredentialsException(), StatusCodes.Status401Unauthorized],
        [new InvalidRefreshTokenException(), StatusCodes.Status401Unauthorized],
        [new ArgumentException("Entrada inválida."), StatusCodes.Status400BadRequest],
        [new InvalidOperationException("Operação inválida."), StatusCodes.Status400BadRequest],
        [new UnauthorizedAccessException("Acesso proibido."), StatusCodes.Status403Forbidden],
        [new KeyNotFoundException("Recurso não encontrado."), StatusCodes.Status404NotFound],
        [new PagamentoJaPagoException(), StatusCodes.Status409Conflict],
        [new CpfDuplicateException("CPF já cadastrado."), StatusCodes.Status409Conflict]
    ];

    [Theory]
    [MemberData(nameof(ExpectedExceptions))]
    public async Task TryHandleAsync_ShouldReturnProblemDetailsForExpectedExceptions(
        Exception exception,
        int expectedStatusCode)
    {
        var context = CreateContext();
        var logger = new CapturingLogger<GlobalExceptionHandler>();
        var handler = new GlobalExceptionHandler(logger);

        var handled = await handler.TryHandleAsync(
            context,
            exception,
            CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(expectedStatusCode);
        context.Response.ContentType.Should().Be("application/problem+json");

        var problem = await ReadResponseAsync(context);
        problem.RootElement.GetProperty("status").GetInt32().Should().Be(expectedStatusCode);
        problem.RootElement.GetProperty("traceId").GetString().Should().Be("request-test-123");

        logger.Entries.Should().ContainSingle();
        logger.Entries[0].Level.Should().Be(LogLevel.Warning);
        logger.Entries[0].Message.Should().Contain(exception.GetType().Name);
        logger.Entries[0].Message.Should().Contain("request-test-123");
        logger.Entries[0].Exception.Should().BeNull();
        AssertStructuredFields(logger.Entries[0], expectedStatusCode, exception.GetType().Name);
    }

    [Fact]
    public async Task TryHandleAsync_WhenUnexpectedException_ShouldHideDetailsAndLogSafeFields()
    {
        const string secret = "password=super-secret;token=private-token";
        var context = CreateContext();
        var logger = new CapturingLogger<GlobalExceptionHandler>();
        var handler = new GlobalExceptionHandler(logger);

        var handled = await handler.TryHandleAsync(
            context,
            new Exception(secret),
            CancellationToken.None);

        handled.Should().BeTrue();
        context.Response.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);

        var body = await ReadResponseAsync(context);
        var serialized = body.RootElement.GetRawText();
        serialized.Should().Contain("Ocorreu um erro inesperado no servidor.");
        serialized.Should().Contain("request-test-123");
        serialized.Should().NotContain(secret);

        logger.Entries.Should().ContainSingle();
        logger.Entries[0].Level.Should().Be(LogLevel.Error);
        logger.Entries[0].Message.Should().Contain("exception type Exception");
        logger.Entries[0].Message.Should().Contain("500");
        logger.Entries[0].Message.Should().Contain("request-test-123");
        logger.Entries[0].Message.Should().NotContain(secret);
        logger.Entries[0].Exception.Should().BeNull();
        AssertStructuredFields(logger.Entries[0], StatusCodes.Status500InternalServerError, nameof(Exception));
        logger.Entries[0].Fields.Values.OfType<string>().Should().NotContain(value => value.Contains(secret));
    }

    private static void AssertStructuredFields(LogEntry entry, int statusCode, string exceptionType)
    {
        entry.Fields["StatusCode"].Should().Be(statusCode);
        entry.Fields["TraceId"].Should().Be("request-test-123");
        entry.Fields["ExceptionType"].Should().Be(exceptionType);
        entry.Fields["{OriginalFormat}"].Should().Be(statusCode >= 500
            ? "Request failed with status {StatusCode}; trace {TraceId}; exception type {ExceptionType}."
            : "Request was rejected with status {StatusCode}; trace {TraceId}; exception type {ExceptionType}.");
    }

    private static DefaultHttpContext CreateContext()
    {
        var context = new DefaultHttpContext();
        context.TraceIdentifier = "request-test-123";
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<JsonDocument> ReadResponseAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        return await JsonDocument.ParseAsync(context.Response.Body);
    }

    private sealed class CapturingLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var fields = ((IEnumerable<KeyValuePair<string, object?>>)state!)
                .ToDictionary(field => field.Key, field => field.Value);
            Entries.Add(new LogEntry(logLevel, formatter(state, exception), exception, fields));
        }
    }

    private sealed record LogEntry(
        LogLevel Level,
        string Message,
        Exception? Exception,
        IReadOnlyDictionary<string, object?> Fields);
}
