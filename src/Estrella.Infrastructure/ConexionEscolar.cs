using Estrella.Application;
using Estrella.Application.Acceso;
using Estrella.Application.Alertas;
using Estrella.Application.Biblioteca;
using Estrella.Application.Gestion;
using Estrella.Application.Prestamos;
using Estrella.Application.Recursos;
using Estrella.Application.Uso;
using Estrella.Infrastructure.Datos;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Estrella.Infrastructure;

public static class RegistroInfrastructure
{
    public static IServiceCollection AgregarDatosEscolares(this IServiceCollection services, string? cadena)
    {
        var conexion = new ConexionEscolar(cadena);
        services.AddSingleton(conexion);
        services.AddDbContext<GestionEscolarContext>(options => options.UseSqlServer(conexion.Cadena));
        services.AddScoped<ICuentasEstrella, CuentasSql>();
        services.AddScoped<ILecturaRecursos, LecturaRecursosSql>();
        services.AddScoped<IEscrituraRecursos, EscrituraRecursosSql>();
        services.AddScoped<IGestionAcademica, GestionAcademicaSql>();
        services.AddScoped<IPrestamosPersonales, PrestamosPersonalesSql>();
        services.AddScoped<ILecturaHistorial, LecturaHistorialSql>();
        services.AddScoped<ILecturaUso, LecturaUsoSql>();
        services.AddScoped<IAlertasEstrella, AlertasSql>();
        services.AddScoped<IDatosBiblioteca, BibliotecaSql>();
        services.AddScoped<AprovisionamientoCuentas>();
        return services;
    }
}

public sealed class ConexionEscolar
{
    internal ConexionEscolar(string? cadena)
    {
        if (string.IsNullOrWhiteSpace(cadena))
            return;

        try
        {
            var opciones = new SqlConnectionStringBuilder(cadena) { PersistSecurityInfo = false };
            if (!string.IsNullOrWhiteSpace(opciones.DataSource))
                Cadena = opciones.ConnectionString;
        }
        catch (Exception error) when (error is ArgumentException or FormatException)
        {
            // El host puede iniciar con la dependencia SQL sin configurar.
        }
    }

    internal string? Cadena { get; }

    internal async Task<T> ConsultarAsync<T>(Func<Task<T>> consulta)
    {
        if (Cadena is null)
            throw new DatosNoDisponiblesException();

        try
        {
            return await consulta();
        }
        catch (DbUpdateException error) when (error.InnerException is SqlException sql)
        {
            throw new DatosNoDisponiblesException(sql);
        }
        catch (Exception error) when (error is SqlException or TimeoutException)
        {
            throw new DatosNoDisponiblesException(error);
        }
    }
}
