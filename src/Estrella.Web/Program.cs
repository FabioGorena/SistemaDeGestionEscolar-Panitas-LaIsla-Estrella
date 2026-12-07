using System.Globalization;
using Estrella.Application.Acceso;
using Estrella.Application.Alertas;
using Estrella.Application.Biblioteca;
using Estrella.Application.Gestion;
using Estrella.Application.Prestamos;
using Estrella.Application.Recursos;
using Estrella.Application.Uso;
using Estrella.Infrastructure;
using Estrella.Web.Seguridad;
using Estrella.Web.Servicios;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

var esComando = args.FirstOrDefault() == ComandoCuentas.Opcion;
var builder = WebApplication.CreateBuilder(esComando ? [] : args);

var cultura = CultureInfo.GetCultureInfo("es-BO");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

builder.Services.AgregarDatosEscolares(builder.Configuration.GetConnectionString("GestionEscolar"));
var uso = builder.Configuration.GetSection("Estrella:Uso").Get<OpcionesUso>() ?? new OpcionesUso();
var alertas = builder.Configuration.GetSection("Estrella:Alertas").Get<OpcionesAlertas>() ?? new OpcionesAlertas();
if (uso.UmbralStock < 0)
    throw new InvalidOperationException("Estrella:Uso:UmbralStock debe ser no negativo.");
if (alertas.DiasPreaviso is < 0 or > 365)
    throw new InvalidOperationException("Estrella:Alertas:DiasPreaviso debe estar entre 0 y 365.");

builder.Services.AddSingleton(uso);
builder.Services.AddSingleton(alertas);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<RelojEscolar>();
builder.Services.AddScoped<ConsultaRecursos>();
builder.Services.AddScoped<ControlRecurso>();
builder.Services.AddScoped<ConsultaHistorial>();
builder.Services.AddScoped<ConsultaUso>();
builder.Services.AddScoped<ControlAlertas>();
builder.Services.AddScoped<ControlBiblioteca>();
builder.Services.AddHostedService<VencimientosBiblioteca>();
builder.Services.AddScoped<AccesoEstrella>();
builder.Services.AddScoped<IPasswordHasher<IdentidadEstrella>, PasswordHasher<IdentidadEstrella>>();
builder.Services.AddScoped<IHashContrasenas, HashContrasenas>();
builder.Services.AddScoped<SesionCookie>();
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "__Host-Estrella.Sesion";
    options.Cookie.Path = "/";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.LoginPath = "/Cuenta/IniciarSesion";
    options.AccessDeniedPath = "/Cuenta/AccesoDenegado";
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
    options.EventsType = typeof(SesionCookie);
});
builder.Services.AddAuthorization(options =>
{
    foreach (var politica in new[] { Politicas.Administracion, Politicas.Biblioteca, Politicas.Portal, Politicas.Solicitudes })
        options.AddPolicy(politica, policy => policy.RequireRole(Navegacion.Roles(politica)));
});

builder.Services.AddRazorPages(options =>
{
    foreach (var pantalla in Navegacion.Pantallas)
        options.Conventions.AuthorizePage(pantalla.Pagina, pantalla.Politica);
    options.Conventions.AuthorizePage("/Cuenta/CerrarSesion");
});
builder.Services.AddControllers(options => options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<RespuestaError>();

var app = builder.Build();
if (esComando)
{
    Environment.ExitCode = await ComandoCuentas.EjecutarAsync(app.Services, args);
    return;
}

app.UseExceptionHandler();
if (!app.Environment.IsDevelopment())
    app.UseHsts();
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseStatusCodePages(async estado =>
{
    var contexto = estado.HttpContext;
    if (contexto.Request.Path.StartsWithSegments("/api"))
        await Results.Problem(statusCode: contexto.Response.StatusCode).ExecuteAsync(contexto);
});
app.UseAuthentication();
app.UseAuthorization();
app.MapRazorPages();
app.MapControllers();
app.Run();
