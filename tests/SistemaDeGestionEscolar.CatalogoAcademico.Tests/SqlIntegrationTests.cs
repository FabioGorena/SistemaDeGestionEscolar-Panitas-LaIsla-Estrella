using System.Net;
using System.Net.Http.Json;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;
using Microsoft.Data.SqlClient;

namespace SistemaDeGestionEscolar.CatalogoAcademico.Tests;

public sealed class SqlIntegrationTests(BaseSqlPrueba database) : IClassFixture<BaseSqlPrueba>
{
    private static string Codigo() => "T" + Guid.NewGuid().ToString("N")[..12];
    private async Task<(AplicacionPrueba App, HttpClient Client)> Cliente()
    {
        var app = new AplicacionPrueba(database.ConnectionString);
        var client = app.Cliente();
        await AplicacionPrueba.PrepararToken(client);
        return (app, client);
    }
    [SqlFact]
    public async Task MateriaSeRegistraConsultaModificaYDesactivaEnSqlServer()
    {
        var (app, client) = await Cliente();
        await using var scope = app;
        using var http = client;
        var codigo = Codigo();
        var respuesta = await http.PostAsJsonAsync("/api/academico/materias", new GuardarMateria(" " + codigo.ToLowerInvariant() + " ", " Materia de prueba ", 1, " Descripción ", 4));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var materia = (await respuesta.Content.ReadFromJsonAsync<Materia>())!;
        Assert.Equal(codigo.ToUpperInvariant(), materia.Codigo);
        Assert.Equal("Ciencias Exactas", materia.AreaAcademica);
        Assert.Equal("Materia de prueba", materia.Nombre);
        Assert.Equal("Descripción", materia.Descripcion);
        Assert.Equal($"/api/academico/materias/{materia.IdMateria}", respuesta.Headers.Location!.OriginalString);
        var editada = await http.PutAsJsonAsync($"/api/academico/materias/{materia.IdMateria}", new GuardarMateria(codigo, "Nombre nuevo", null, null, 5));
        Assert.Equal(HttpStatusCode.OK, editada.StatusCode);
        var actual = await http.GetFromJsonAsync<Materia>($"/api/academico/materias/{materia.IdMateria}");
        Assert.Equal("Nombre nuevo", actual!.Nombre);
        Assert.Null(actual.IdAreaAcademica);
        Assert.Equal(5, actual.CargaHorariaSemanal);
        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/academico/materias/{materia.IdMateria}")).StatusCode);
        Assert.False((await http.GetFromJsonAsync<Materia>($"/api/academico/materias/{materia.IdMateria}"))!.Activo);
        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/academico/materias/{materia.IdMateria}")).StatusCode);
    }
    [SqlFact]
    public async Task DuplicadosYReferenciasInvalidasDevuelvenErroresSinGuardar()
    {
        var (app, client) = await Cliente();
        await using var scope = app;
        using var http = client;
        var materias = (await http.GetFromJsonAsync<Materia[]>("/api/academico/materias"))!;
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsJsonAsync("/api/academico/materias", new GuardarMateria("MAT-101", "Duplicada", 1, null, 2))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync("/api/academico/materias", new GuardarMateria(Codigo(), "Área inexistente", int.MaxValue, null, 2))).StatusCode);
        Assert.Equal(materias.Length, (await http.GetFromJsonAsync<Materia[]>("/api/academico/materias"))!.Length);
        Assert.Equal(HttpStatusCode.NotFound, (await http.GetAsync("/api/academico/materias/2147483647")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.DeleteAsync("/api/academico/materias/2147483647")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await http.PutAsJsonAsync("/api/academico/materias/2147483647", new GuardarMateria(Codigo(), "No existe", null, null, 2))).StatusCode);
    }
    [SqlFact]
    public async Task BajaDeMateriaReferenciadaConservaLaMalla()
    {
        var (app, client) = await Cliente();
        await using var scope = app;
        using var http = client;
        await using var connection = new SqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var before = new SqlCommand("SELECT COUNT(*) FROM dbo.DetalleMalla WHERE idMateria=4", connection);
        var count = (int)(await before.ExecuteScalarAsync())!;
        Assert.True(count > 0);
        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync("/api/academico/materias/4")).StatusCode);
        Assert.Equal(count, (int)(await before.ExecuteScalarAsync())!);
    }
    [SqlFact]
    public async Task CursosYParalelosRespetanTurnosCuposYDuplicados()
    {
        var (app, client) = await Cliente();
        await using var scope = app;
        using var http = client;
        var cursoResponse = await http.PostAsJsonAsync("/api/academico/cursos", new GuardarCurso(" primaria ", 1, "Primero de primaria"));
        cursoResponse.EnsureSuccessStatusCode();
        var curso = (await cursoResponse.Content.ReadFromJsonAsync<Curso>())!;
        Assert.Equal("Primaria", curso.Nivel);
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsJsonAsync("/api/academico/cursos", new GuardarCurso("Primaria", 1, "Duplicado"))).StatusCode);
        var request = new GuardarParalelo(curso.IdCurso, 1, " a ", 25);
        var response = await http.PostAsJsonAsync("/api/academico/paralelos", request);
        response.EnsureSuccessStatusCode();
        var paralelo = (await response.Content.ReadFromJsonAsync<Paralelo>())!;
        Assert.Equal("A", paralelo.Letra);
        Assert.Equal("Manana", paralelo.Turno);
        Assert.Equal(25, paralelo.CupoMaximo);
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsJsonAsync("/api/academico/paralelos", request)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsJsonAsync("/api/academico/paralelos", request with { IdTurno = 2 })).StatusCode);
        var filtrados = (await http.GetFromJsonAsync<Paralelo[]>($"/api/academico/paralelos?idCurso={curso.IdCurso}"))!;
        Assert.Equal(2, filtrados.Length);
        Assert.All(filtrados, p => Assert.Equal(curso.IdCurso, p.IdCurso));
        Assert.Equal(HttpStatusCode.NoContent, (await http.DeleteAsync($"/api/academico/paralelos/{paralelo.IdParalelo}")).StatusCode);
        Assert.False((await http.GetFromJsonAsync<Paralelo[]>($"/api/academico/paralelos?idCurso={curso.IdCurso}"))!.Single(p => p.IdParalelo == paralelo.IdParalelo).Activo);
    }
    [SqlFact]
    public async Task ParaleloConInscritosNoPuedeDarseDeBaja()
    {
        var (app, client) = await Cliente();
        await using var scope = app;
        using var http = client;
        Assert.Equal(HttpStatusCode.Conflict, (await http.DeleteAsync("/api/academico/paralelos/1")).StatusCode);
        Assert.True((await http.GetFromJsonAsync<Paralelo[]>("/api/academico/paralelos?idCurso=1"))!.Single(p => p.IdParalelo == 1).Activo);
        Assert.Equal(HttpStatusCode.NotFound, (await http.DeleteAsync("/api/academico/paralelos/2147483647")).StatusCode);
    }
    [SqlFact]
    public async Task ParaleloRechazaCursoOTurnoInexistente()
    {
        var (app, client) = await Cliente();
        await using var scope = app;
        using var http = client;
        Assert.Equal(HttpStatusCode.NotFound, (await http.PostAsJsonAsync("/api/academico/paralelos", new GuardarParalelo(int.MaxValue, 1, "Z", 20))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsJsonAsync("/api/academico/paralelos", new GuardarParalelo(1, int.MaxValue, "Z", 20))).StatusCode);
    }
    [SqlFact]
    public async Task CatalogosCompartenLosIdentificadoresDelEsquema()
    {
        var (app, client) = await Cliente();
        await using var scope = app;
        using var http = client;
        var areas = await http.GetFromJsonAsync<AreaAcademica[]>("/api/academico/areas-academicas");
        var turnos = await http.GetFromJsonAsync<Turno[]>("/api/academico/turnos");
        Assert.Equal(4, areas!.Length);
        Assert.Equal(3, turnos!.Length);
        Assert.Equal(new TimeOnly(7, 30), turnos.Single(t => t.IdTurno == 1).HoraInicio);
        var cursos = await http.GetFromJsonAsync<Curso[]>("/api/academico/cursos");
        Assert.Contains(cursos!, c => c.IdCurso == 1 && c.Nivel == "Secundaria");
    }
    [SqlFact]
    public async Task CreacionConcurrenteDelMismoCodigoSoloGuardaUnaMateria()
    {
        var codigo = Codigo();
        var repository = new SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Data.SqlCatalogoAcademicoRepository(database.ConnectionString);
        var service = new CatalogoAcademicoService(repository);
        var resultados = await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            try { await service.CrearMateriaAsync(new(codigo, "Concurrente", null, null, 2)); return true; }
            catch (ErrorAcademico error) when (error.Tipo == TipoErrorAcademico.Conflicto) { return false; }
        }));
        Assert.Equal(1, resultados.Count(r => r));
        Assert.Single(await service.ListarMateriasAsync(), m => m.Codigo == codigo.ToUpperInvariant());
    }
}
