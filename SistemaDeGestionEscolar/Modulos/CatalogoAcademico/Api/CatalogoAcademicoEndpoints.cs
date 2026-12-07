using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;
using Microsoft.AspNetCore.Antiforgery;

namespace SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Api;

public static class CatalogoAcademicoEndpoints
{
    public static void MapCatalogoAcademico(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api/academico").RequireAuthorization("AdministrarCatalogoAcademico");
        api.AddEndpointFilter(async (context, next) =>
        {
            var request = context.HttpContext.Request;
            if (!HttpMethods.IsGet(request.Method) && !HttpMethods.IsHead(request.Method))
            {
                try
                {
                    await context.HttpContext.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context.HttpContext);
                }
                catch (AntiforgeryValidationException)
                {
                    return Results.Problem(statusCode: 400, title: "Solicitud no válida", detail: "El token antifalsificación está ausente o no es válido.");
                }
            }
            return await next(context);
        });
        api.MapGet("/antiforgery", (HttpContext http, IAntiforgery antiforgery) =>
        {
            http.Response.Headers.CacheControl = "no-store";
            return TypedResults.Ok(new { token = antiforgery.GetAndStoreTokens(http).RequestToken, header = "X-CSRF-TOKEN" });
        });
        api.MapGet("/materias", async (CatalogoAcademicoService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ListarMateriasAsync(ct)));
        api.MapGet("/materias/{id:int}", async (int id, CatalogoAcademicoService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ObtenerMateriaAsync(id, ct)));
        api.MapPost("/materias", async (GuardarMateria datos, CatalogoAcademicoService service, CancellationToken ct) =>
        {
            var materia = await service.CrearMateriaAsync(datos, ct);
            return TypedResults.Created($"/api/academico/materias/{materia.IdMateria}", materia);
        });
        api.MapPut("/materias/{id:int}", async (int id, GuardarMateria datos, CatalogoAcademicoService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ActualizarMateriaAsync(id, datos, ct)));
        api.MapDelete("/materias/{id:int}", async (int id, CatalogoAcademicoService service, CancellationToken ct) =>
        {
            await service.DesactivarMateriaAsync(id, ct);
            return TypedResults.NoContent();
        });
        api.MapGet("/cursos", async (CatalogoAcademicoService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ListarCursosAsync(ct)));
        api.MapPost("/cursos", async (GuardarCurso datos, CatalogoAcademicoService service, CancellationToken ct) =>
            TypedResults.Ok(await service.CrearCursoAsync(datos, ct)));
        api.MapGet("/paralelos", async (int? idCurso, CatalogoAcademicoService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ListarParalelosAsync(idCurso, ct)));
        api.MapPost("/paralelos", async (GuardarParalelo datos, CatalogoAcademicoService service, CancellationToken ct) =>
            TypedResults.Ok(await service.CrearParaleloAsync(datos, ct)));
        api.MapDelete("/paralelos/{id:int}", async (int id, CatalogoAcademicoService service, CancellationToken ct) =>
        {
            await service.DarDeBajaParaleloAsync(id, ct);
            return TypedResults.NoContent();
        });
        api.MapGet("/areas-academicas", async (CatalogoAcademicoService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ListarAreasAsync(ct)));
        api.MapGet("/turnos", async (CatalogoAcademicoService service, CancellationToken ct) =>
            TypedResults.Ok(await service.ListarTurnosAsync(ct)));
    }
}
