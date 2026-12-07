using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Api;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Data;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;

namespace SistemaDeGestionEscolar.Modulos.CatalogoAcademico;

/// <summary>Registro de servicios, permisos y endpoints del catálogo académico CU01/CU02.</summary>
public static class ModuloCatalogoAcademico
{
    public static IServiceCollection AddCatalogoAcademico(this IServiceCollection services)
    {
        services.Configure<RazorPagesOptions>(options =>
            options.Conventions.AuthorizeFolder("/Academico", "AdministrarCatalogoAcademico"));
        services.AddScoped<CatalogoAcademicoService>();
        services.AddScoped<ICatalogoAcademicoRepository>(provider =>
            new SqlCatalogoAcademicoRepository(Conexion(provider)));
        services.AddScoped(provider => new ConsultaOcupacion(Conexion(provider)));
        services.AddProblemDetails();
        services.AddExceptionHandler<ErroresAcademicosHandler>();
        services.AddHealthChecks();
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
        {
            options.Cookie.Name = "GestionEscolar.Sesion";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Events.OnRedirectToLogin = context => { context.Response.StatusCode = 401; return Task.CompletedTask; };
            options.Events.OnRedirectToAccessDenied = context => { context.Response.StatusCode = 403; return Task.CompletedTask; };
        });
        services.AddAuthorization(options => options.AddPolicy("AdministrarCatalogoAcademico", policy =>
            policy.RequireAuthenticatedUser().RequireRole("Director")));
        services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.Name = "GestionEscolar.Antiforgery";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        });
        return services;
    }

    public static IApplicationBuilder UseCatalogoAcademico(this IApplicationBuilder app)
    {
        app.UseExceptionHandler();
        app.UseAuthentication();
        return app;
    }

    public static IEndpointRouteBuilder MapCatalogoAcademicoModulo(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapCatalogoAcademico();
        endpoints.MapHealthChecks("/health");
        return endpoints;
    }

    private static string Conexion(IServiceProvider provider) =>
        provider.GetRequiredService<IConfiguration>().GetConnectionString("GestionEscolar")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:GestionEscolar antes de utilizar el catálogo académico.");
}
