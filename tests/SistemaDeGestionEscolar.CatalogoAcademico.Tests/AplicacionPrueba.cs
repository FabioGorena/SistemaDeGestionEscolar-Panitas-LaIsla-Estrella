using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SistemaDeGestionEscolar.CatalogoAcademico.Tests;

public sealed class AplicacionPrueba(string? connectionString = null) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseStaticWebAssets();
        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:GestionEscolar"] = connectionString ?? "Server=invalid;Database=invalid;Connect Timeout=1"
        }));
        builder.ConfigureTestServices(services => services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = "Prueba";
            options.DefaultChallengeScheme = "Prueba";
            options.DefaultForbidScheme = "Prueba";
        }).AddScheme<AuthenticationSchemeOptions, AutenticacionPrueba>("Prueba", _ => { }));
    }
    public HttpClient Cliente(string? rol = "Director")
    {
        var client = CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        if (rol is not null) client.DefaultRequestHeaders.Add("X-Test-Role", rol);
        return client;
    }
    public static async Task PrepararToken(HttpClient client)
    {
        var response = await client.GetAsync("/api/academico/antiforgery");
        response.EnsureSuccessStatusCode();
        var token = await response.Content.ReadFromJsonAsync<TokenRespuesta>();
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", token!.Token);
    }
    private sealed record TokenRespuesta(string Token);
}

// Este esquema existe únicamente en el ensamblado de pruebas; la aplicación utiliza cookies firmadas.
public sealed class AutenticacionPrueba(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("X-Test-Role", out var rol)) return Task.FromResult(AuthenticateResult.NoResult());
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] {
            new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Name, "Directora"), new Claim(ClaimTypes.Role, rol.ToString())
        }, Scheme.Name));
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
    }
}

public sealed class ApiSecurityTests
{
    [Theory]
    [InlineData("/Academico/Materias")]
    [InlineData("/Academico/Materias/Guardar")]
    [InlineData("/Academico/Cursos")]
    [InlineData("/Academico/Cursos/Guardar")]
    public async Task PantallasRequierenDirector(string path)
    {
        await using var app = new AplicacionPrueba();
        using var anonimo = app.Cliente(null);
        using var secretario = app.Cliente("Secretario");
        Assert.Equal(HttpStatusCode.Unauthorized, (await anonimo.GetAsync(path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await secretario.GetAsync(path)).StatusCode);
    }

    [Theory]
    [InlineData("/Academico/Materias/Guardar")]
    [InlineData("/Academico/Materias?handler=Desactivar")]
    [InlineData("/Academico/Cursos/Guardar")]
    [InlineData("/Academico/Cursos?handler=Baja")]
    public async Task FormulariosRechazanEscriturasSinAntifalsificacion(string path)
    {
        await using var app = new AplicacionPrueba();
        using var client = app.Cliente();
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync(path, new FormUrlEncodedContent(new Dictionary<string, string> { ["id"] = "1" }))).StatusCode);
    }
    [Fact]
    public async Task CatalogoRequiereSesion()
    {
        await using var app = new AplicacionPrueba();
        using var client = app.Cliente(null);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/academico/materias")).StatusCode);
    }
    [Fact]
    public async Task OtroRolNoPuedeAdministrarCatalogo()
    {
        await using var app = new AplicacionPrueba();
        using var client = app.Cliente("Docente");
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/academico/materias")).StatusCode);
    }
    [Theory]
    [InlineData("POST", "/api/academico/materias")]
    [InlineData("PUT", "/api/academico/materias/1")]
    [InlineData("DELETE", "/api/academico/materias/1")]
    [InlineData("POST", "/api/academico/cursos")]
    [InlineData("POST", "/api/academico/paralelos")]
    [InlineData("DELETE", "/api/academico/paralelos/1")]
    public async Task EscrituraSinTokenNoPuedeCambiarDatos(string method, string path)
    {
        await using var app = new AplicacionPrueba();
        using var client = app.Cliente();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        if (method != "DELETE") request.Content = JsonContent.Create(new { codigo = "X", nombre = "Prueba", cargaHorariaSemanal = 1, nivel = "Primaria", grado = 1, idCurso = 1, idTurno = 1, letra = "Z", cupoMaximo = 20 });
        var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("antifalsificación", await response.Content.ReadAsStringAsync());
    }
}
