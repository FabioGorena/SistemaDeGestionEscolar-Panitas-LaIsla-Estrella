using Estrella.Application;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;

namespace Estrella.Web.ViewModels;

internal sealed class RespuestaError(ILogger<RespuestaError> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext contexto, Exception error, CancellationToken ct)
    {
        var datosNoDisponibles = error is DatosNoDisponiblesException;
        var codigo = datosNoDisponibles ? StatusCodes.Status503ServiceUnavailable : StatusCodes.Status500InternalServerError;
        var titulo = datosNoDisponibles ? "Base de datos no disponible" : "No se pudo completar la operación";
        var detalle = datosNoDisponibles ? "Vuelve a intentar cuando SQL Server esté disponible." : "Vuelve a intentar.";
        if (error.InnerException is SqlException sql)
            logger.LogWarning("Falló la consulta escolar. Código SQL {CodigoSql}.", sql.Number);

        contexto.Response.StatusCode = codigo;
        contexto.Response.Headers.CacheControl = "no-store";
        if (contexto.Request.Path.StartsWithSegments("/api"))
        {
            await Results.Problem(statusCode: codigo, title: titulo, detail: detalle).ExecuteAsync(contexto);
            return true;
        }

        contexto.Response.ContentType = "text/html; charset=utf-8";
        await contexto.Response.WriteAsync($"""
            <!doctype html>
            <html lang="es"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{titulo} · SGE</title><link rel="stylesheet" href="/css/sge.css"></head>
            <body class="account-page"><main id="contenido" class="account-main">
              <section class="card account-card"><h1>{titulo}</h1><p>{detalle}</p>
              <a class="button button-primary" href="/Cuenta/IniciarSesion">Ir a inicio de sesión</a></section>
            </main></body></html>
            """, ct);
        return true;
    }
}
