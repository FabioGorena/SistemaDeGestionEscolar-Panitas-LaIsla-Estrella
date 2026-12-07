using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;

namespace SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Api;

public sealed class ErroresAcademicosHandler(IProblemDetailsService problems, ILogger<ErroresAcademicosHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception error, CancellationToken ct)
    {
        if (error is ErrorAcademico academico)
        {
            http.Response.StatusCode = academico.Tipo switch
            {
                TipoErrorAcademico.Validacion => 400,
                TipoErrorAcademico.NoEncontrado => 404,
                _ => 409
            };
            return await problems.TryWriteAsync(new()
            {
                HttpContext = http,
                ProblemDetails = new() { Status = http.Response.StatusCode, Title = "Operación académica no completada", Detail = academico.Message }
            });
        }
        if (error is SqlException)
        {
            // El detalle técnico se mantiene fuera de la respuesta HTTP.
            logger.LogError("No se pudo completar el acceso a SQL Server. Identificador: {TraceId}", http.TraceIdentifier);
            http.Response.StatusCode = 503;
            return await problems.TryWriteAsync(new()
            {
                HttpContext = http,
                ProblemDetails = new() { Status = 503, Title = "Servicio de datos no disponible", Detail = "No se pudo completar la operación. Inténtelo más tarde." }
            });
        }
        return false;
    }
}
