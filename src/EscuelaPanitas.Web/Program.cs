using EscuelaPanitas.Academico;
using EscuelaPanitas.Infrastructure;
using EscuelaPanitas.Web.Api;
using Microsoft.AspNetCore.Authentication.Cookies;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages(options => options.Conventions.AuthorizeFolder("/Academico", "AdministrarCatalogoAcademico"));
builder.Services.AddScoped<ConsultaOcupacion>(_ => new ConsultaOcupacion(
    builder.Configuration.GetConnectionString("GestionEscolar")
    ?? throw new InvalidOperationException("Configure la conexión a la base de datos.")));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ErroresAcademicosHandler>();
builder.Services.AddHealthChecks();
builder.Services.AddScoped<CatalogoAcademicoService>();
builder.Services.AddScoped<ICatalogoAcademicoRepository>(_ => new SqlCatalogoAcademicoRepository(
    builder.Configuration.GetConnectionString("GestionEscolar")
    ?? throw new InvalidOperationException("Configure ConnectionStrings:GestionEscolar antes de utilizar el catálogo académico.")));
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
{
    options.Cookie.Name = "GestionEscolar.Sesion";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
    options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAuthorization(options => options.AddPolicy("AdministrarCatalogoAcademico", policy =>
    policy.RequireAuthenticatedUser().RequireRole("Director")));
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "GestionEscolar.Antiforgery";
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});

var app = builder.Build();
app.UseExceptionHandler();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();
app.MapHealthChecks("/health");
app.MapRazorPages();
app.MapCatalogoAcademico();
app.Run();

public partial class Program;
