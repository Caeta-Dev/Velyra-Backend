using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Velyra.Domain.Exceptions;

namespace Velyra.Api.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var problemDetails = new ProblemDetails();

        switch (exception)
        {
            case InvalidCredentialsException or InvalidRefreshTokenException:
                problemDetails.Status = StatusCodes.Status401Unauthorized;
                problemDetails.Title = "Credenciais inválidas";
                problemDetails.Detail = exception.Message;
                break;

            case ArgumentException or InvalidOperationException:
                problemDetails.Status = StatusCodes.Status400BadRequest;
                problemDetails.Title = "Requisição inválida";
                problemDetails.Detail = exception.Message;
                break;

            case UnauthorizedAccessException:
                problemDetails.Status = StatusCodes.Status403Forbidden;
                problemDetails.Title = "Acesso proibido";
                problemDetails.Detail = exception.Message;
                break;

            case KeyNotFoundException:
                problemDetails.Status = StatusCodes.Status404NotFound;
                problemDetails.Title = "Recurso não encontrado";
                problemDetails.Detail = exception.Message;
                break;

            case CpfDuplicateException or PagamentoJaPagoException:
                problemDetails.Status = StatusCodes.Status409Conflict;
                problemDetails.Title = "Conflito de dados";
                problemDetails.Detail = exception.Message;
                break;

            default:
                problemDetails.Status = StatusCodes.Status500InternalServerError;
                problemDetails.Title = "Erro interno do servidor";
                problemDetails.Detail = "Ocorreu um erro inesperado no servidor.";
                break;
        }

        httpContext.Response.StatusCode = problemDetails.Status.Value;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}
