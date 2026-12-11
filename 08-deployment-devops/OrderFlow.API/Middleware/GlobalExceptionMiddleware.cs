using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using OrderFlow.API.Services;

namespace OrderFlow.API.Middleware;

public sealed class GlobalExceptionMiddleware(
    RequestDelegate next,
    ILogger<GlobalExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (DomainException ex)
        {
            logger.LogWarning("Error de dominio ({StatusCode}): {Message}", ex.StatusCode, ex.Message);
            await WriteProblemDetailsAsync(context, ex.StatusCode, ex.Message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error inesperado procesando {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteProblemDetailsAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "Ocurrió un error interno al procesar la solicitud.");
        }
    }

    private static async Task WriteProblemDetailsAsync(HttpContext context, int statusCode, string detail)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = statusCode switch
            {
                StatusCodes.Status400BadRequest => "Solicitud inválida",
                StatusCodes.Status403Forbidden => "Acceso denegado",
                StatusCodes.Status404NotFound => "Recurso no encontrado",
                StatusCodes.Status409Conflict => "Conflicto de estado",
                _ => "Error interno del servidor"
            },
            Detail = detail,
            Instance = context.Request.Path
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
