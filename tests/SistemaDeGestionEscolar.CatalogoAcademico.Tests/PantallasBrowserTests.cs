using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace SistemaDeGestionEscolar.CatalogoAcademico.Tests;

public sealed class BrowserFactAttribute : FactAttribute
{
    public BrowserFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("PANITAS_BROWSER_TESTS") != "1" || string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PANITAS_SQL_SCRIPT")))
            Skip = "Requiere PANITAS_BROWSER_TESTS=1, PANITAS_SQL_SCRIPT y Chromium instalado con Playwright.";
    }
}

/// <summary>Flujos reales en Chromium, con HTTPS y una base SQL desechable.</summary>
public sealed class PantallasBrowserTests(BaseSqlPrueba database) : IClassFixture<BaseSqlPrueba>
{
    [BrowserFact]
    public async Task MateriasCursosYParalelosFuncionanDesdeLasPantallas()
    {
        await using var app = new AplicacionPrueba(database.ConnectionString);
        app.UseKestrel(options => options.Listen(IPAddress.Loopback, 0, listen => listen.UseHttps()));
        using var http = app.CreateClient();
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new() { Headless = true, Channel = Environment.GetEnvironmentVariable("PANITAS_BROWSER_CHANNEL") });
        await using var context = await browser.NewContextAsync(new()
        {
            BaseURL = http.BaseAddress!.ToString(), IgnoreHTTPSErrors = true,
            ExtraHTTPHeaders = new Dictionary<string, string> { ["X-Test-Role"] = "Director" },
            ViewportSize = new() { Width = 1440, Height = 1000 }
        });
        var page = await context.NewPageAsync();
        var output = Path.GetFullPath("artifacts/pantallas");
        Directory.CreateDirectory(output);
        var errors = new List<string>();
        var recursosFallidos = new List<string>();
        page.PageError += (_, error) => { errors.Add(error); Console.WriteLine("Error de navegador: " + error); };
        page.Response += (_, response) =>
        {
            if (response.Status >= 400 && response.Request.ResourceType is "script" or "stylesheet" or "font")
                recursosFallidos.Add(response.Status + " " + response.Url);
        };
        var codigo = "UI" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();

        await page.GotoAsync("/");
        await Expect(page.Locator("link[href*='/lib/bootstrap/']")).ToHaveCountAsync(1);
        await Expect(page.Locator("link[href*='/catalogo/']")).ToHaveCountAsync(0);
        await page.GetByRole(AriaRole.Link, new() { Name = "Materias", Exact = true }).ClickAsync();
        await Expect(page.Locator("link[href*='/catalogo/css/catalogo']")).ToHaveCountAsync(1);
        await Expect(page.Locator("link[href*='/lib/bootstrap/']")).ToHaveCountAsync(0);
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Gestión de materias", Exact = true })).ToBeVisibleAsync();
        await page.EvaluateAsync("document.fonts.ready");
        Assert.True(await page.EvaluateAsync<bool>("document.fonts.check('20px \"Material Symbols Outlined\"')"));
        await page.ScreenshotAsync(new() { Path = Path.Combine(output, "materias-escritorio.png"), FullPage = true });
        await page.GetByRole(AriaRole.Link, new() { Name = "Nueva materia", Exact = true }).ClickAsync();
        await page.Locator("#Datos_Codigo").FillAsync(codigo);
        await page.Locator("#Datos_Nombre").FillAsync("Materia de interfaz");
        await page.Locator("#Datos_Descripcion").FillAsync("<script>alert('x')</script>");
        await page.Locator("#Datos_CargaHorariaSemanal").FillAsync("21");
        await page.ScreenshotAsync(new() { Path = Path.Combine(output, "materia-formulario.png"), FullPage = true });
        await page.GetByRole(AriaRole.Button, new() { Name = "Guardar materia", Exact = true }).ClickAsync();
        var row = page.GetByRole(AriaRole.Row).Filter(new() { HasText = codigo });
        await Expect(row).ToContainTextAsync("21 hrs/sem");
        await Expect(row).ToContainTextAsync("Sin área");
        await row.GetByRole(AriaRole.Link, new() { Name = "Ver detalles de Materia de interfaz", Exact = true }).ClickAsync();
        await Expect(page.Locator("#Datos_Nombre")).ToBeDisabledAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Modificar materia", Exact = true }).ClickAsync();
        await page.Locator("#Datos_Nombre").FillAsync("Materia modificada");
        await page.GetByRole(AriaRole.Button, new() { Name = "Guardar cambios", Exact = true }).ClickAsync();
        await Expect(row).ToContainTextAsync("Materia modificada");
        Assert.Empty(errors);
        await Expect(page.Locator("#confirmacion")).ToHaveCountAsync(1);
        await row.GetByRole(AriaRole.Button, new() { Name = "Desactivar", Exact = true }).ClickAsync();
        await Expect(page.Locator("#confirmacion")).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Cancelar", Exact = true }).ClickAsync();
        await Expect(row).ToContainTextAsync("Activa");
        await row.GetByRole(AriaRole.Button, new() { Name = "Desactivar", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Confirmar", Exact = true }).ClickAsync();
        await Expect(row).ToContainTextAsync("Inactiva");

        // Un duplicado conserva los datos y presenta el error del servicio en la página.
        await page.GetByRole(AriaRole.Link, new() { Name = "Nueva materia", Exact = true }).ClickAsync();
        await page.Locator("#Datos_Codigo").FillAsync(codigo);
        await page.Locator("#Datos_Nombre").FillAsync("Intento duplicado");
        await page.GetByRole(AriaRole.Button, new() { Name = "Guardar materia", Exact = true }).ClickAsync();
        await Expect(page.Locator(".validation-summary-errors")).ToBeVisibleAsync();
        await Expect(page.Locator("#Datos_Nombre")).ToHaveValueAsync("Intento duplicado");

        await page.GotoAsync("/Academico/Cursos/Guardar?tipo=curso");
        await page.Locator("#Curso_Nivel").SelectOptionAsync(new SelectOptionValue { Label = "Inicial" });
        await page.Locator("#Curso_Grado").FillAsync("1");
        await page.Locator("#Curso_Nombre").FillAsync("Inicial de interfaz");
        await page.GetByRole(AriaRole.Button, new() { Name = "Guardar curso", Exact = true }).ClickAsync();
        Assert.True(await page.Locator("#Paralelo_IdCurso").CountAsync() > 0, await page.Locator("body").InnerTextAsync());
        await Expect(page.Locator("#Paralelo_IdCurso option:checked")).ToHaveTextAsync("Inicial de interfaz");
        await page.Locator("#Paralelo_Letra").FillAsync("Z");
        await page.Locator("#Paralelo_IdTurno").SelectOptionAsync(new SelectOptionValue { Label = "Noche" });
        await page.Locator("#Paralelo_CupoMaximo").FillAsync("46");
        await Expect(page.Locator("#vista-cupos")).ToHaveTextAsync("46");
        await Expect(page.Locator("#vista-horario")).ToHaveTextAsync("19:00 – 22:00");
        await page.ScreenshotAsync(new() { Path = Path.Combine(output, "paralelo-formulario.png"), FullPage = true });
        await page.GetByRole(AriaRole.Button, new() { Name = "Guardar paralelo", Exact = true }).ClickAsync();
        var article = page.GetByRole(AriaRole.Article).Filter(new() { HasText = "Inicial de interfaz" });
        await Expect(article).ToContainTextAsync("46");
        await article.GetByRole(AriaRole.Button, new() { Name = "Dar de baja", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Confirmar", Exact = true }).ClickAsync();
        await Expect(article).ToContainTextAsync("Baja registrada");

        // El selector de gestión actualiza los inscritos del esquema institucional.
        // La base institucional puede usar nombres distintos para el curso; se identifica por su enlace.
        var cursoConInscritos = page.Locator("article").Filter(new() { Has = page.Locator("a[href*='idCurso=1']") });
        var paraleloA = cursoConInscritos.GetByRole(AriaRole.Row).Filter(new() { Has = page.GetByRole(AriaRole.Cell, new() { Name = "A", Exact = true }) });
        await Expect(paraleloA.GetByRole(AriaRole.Cell).Nth(3)).ToHaveTextAsync("3");
        await paraleloA.GetByRole(AriaRole.Button, new() { Name = "Dar de baja", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Button, new() { Name = "Confirmar", Exact = true }).ClickAsync();
        await Expect(page.Locator(".validation-summary-errors")).ToBeVisibleAsync();
        await Expect(paraleloA.GetByRole(AriaRole.Button, new() { Name = "Dar de baja", Exact = true })).ToBeVisibleAsync();
        await page.Locator("#Gestion").SelectOptionAsync("2");
        await page.GetByRole(AriaRole.Button, new() { Name = "Filtrar", Exact = true }).ClickAsync();
        await Expect(page.Locator("#Gestion")).ToHaveValueAsync("2");
        await Expect(paraleloA.GetByRole(AriaRole.Cell).Nth(3)).ToHaveTextAsync("0");
        var read = new SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Data.ConsultaOcupacion(database.ConnectionString);
        var counts = await read.ParalelosAsync(2, CancellationToken.None);
        Assert.DoesNotContain(counts, p => p.IdParalelo == 1 && p.Inscritos > 0);

        await page.ScreenshotAsync(new() { Path = Path.Combine(output, "cursos-escritorio.png"), FullPage = true });
        await page.SetViewportSizeAsync(390, 844);
        await page.GetByRole(AriaRole.Button, new() { Name = "Abrir menú", Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Link, new() { Name = "Materias", Exact = true }).ClickAsync();
        await page.ScreenshotAsync(new() { Path = Path.Combine(output, "materias-movil.png"), FullPage = true });
        Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth"));
        Assert.Empty(errors);
        Assert.Empty(recursosFallidos);
    }
}
