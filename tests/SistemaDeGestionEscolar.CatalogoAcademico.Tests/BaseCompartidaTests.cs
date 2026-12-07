using System.Net;

namespace SistemaDeGestionEscolar.CatalogoAcademico.Tests;

public sealed class BaseCompartidaTests
{
    [Theory]
    [InlineData("/", "Catálogo académico")]
    [InlineData("/Privacy", "Privacy")]
    public async Task PaginasDeLaBaseSiguenDisponiblesSinSesionNiBaseDeDatos(string path, string texto)
    {
        await using var app = new AplicacionPrueba();
        using var client = app.Cliente(null);
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        Assert.Contains(texto, WebUtility.HtmlDecode(html));
        Assert.Contains("/lib/bootstrap/", html);
        Assert.DoesNotContain("/catalogo/css/", html);
    }

    [Theory]
    [InlineData("/catalogo/css/catalogo.css", "text/css")]
    [InlineData("/catalogo/js/catalogo.js", "text/javascript")]
    [InlineData("/catalogo/fonts/material-symbols-outlined.woff2", "font/woff2")]
    public async Task RecursosDelModuloSeSirvenDesdeLaBaseOficial(string path, string contentType)
    {
        await using var app = new AplicacionPrueba();
        using var client = app.Cliente(null);
        var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
        Assert.NotEmpty(await response.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task SaludDelProcesoNoNecesitaSesionNiConexionSql()
    {
        await using var app = new AplicacionPrueba();
        using var client = app.Cliente(null);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
    }
}
