using System.Data;
using Estrella.Application.Acceso;
using Estrella.Infrastructure.Datos;
using Estrella.Infrastructure.Datos.Entidades;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure;

public sealed record CuentaPrueba(string Usuario, string Rol, string Codigo, string Ci, string? TipoPersonal)
{
    internal string Correo => Usuario + "@pruebas.estrella.invalid";
    internal string Apellidos => "Estrella " + Rol;
}

public sealed class ConflictoAprovisionamientoException(string mensaje) : Exception(mensaje);

public sealed class AprovisionamientoCuentas(
    GestionEscolarContext db, ConexionEscolar conexion, IHashContrasenas hashes)
{
    public const string BaseEsperada = "GestionEscolar3Grupos";

    private static readonly CuentaPrueba[] Cuentas =
    [
        new("estrella.prueba.estudiante", RolesEstrella.Estudiante, "EST-PRUEBA-RUDE-01", "ESTRELLA-QA-01", null),
        new("estrella.prueba.director", RolesEstrella.Director, "EST-PRUEBA-EMP-02", "ESTRELLA-QA-02", "Directivo"),
        new("estrella.prueba.bibliotecario", RolesEstrella.Bibliotecario, "EST-PRUEBA-EMP-03", "ESTRELLA-QA-03", "Apoyo")
    ];

    public Task<string> VerificarDestinoAsync(string servidorEsperado, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            var opciones = new SqlConnectionStringBuilder(conexion.Cadena);
            if (!string.Equals(opciones.DataSource, servidorEsperado, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(opciones.InitialCatalog, BaseEsperada, StringComparison.OrdinalIgnoreCase)
                || !string.IsNullOrEmpty(opciones.AttachDBFilename))
            {
                throw new ConflictoAprovisionamientoException("La conexión debe apuntar al servidor indicado y a GestionEscolar3Grupos.");
            }

            var baseActual = await db.Database.SqlQueryRaw<string>("SELECT DB_NAME() AS [Value]").SingleAsync(ct);
            if (!string.Equals(baseActual, BaseEsperada, StringComparison.OrdinalIgnoreCase))
                throw new ConflictoAprovisionamientoException("La conexión abrió una base distinta de GestionEscolar3Grupos.");

            return await db.Database.SqlQueryRaw<string>(
                "SELECT CONVERT(nvarchar(128), SERVERPROPERTY('ServerName')) AS [Value]").SingleAsync(ct);
        });

    public Task<CuentaPrueba[]> BuscarFaltantesAsync(CancellationToken ct) =>
        conexion.ConsultarAsync(async () => (await InspeccionarAsync(ct))
            .Where(a => !a.Existe).Select(a => a.Cuenta).ToArray());

    public Task<int> CrearAsync(string servidorEsperado, IReadOnlyDictionary<string, string> claves, CancellationToken ct) =>
        conexion.ConsultarAsync(async () =>
        {
            await using var transaccion = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            await VerificarDestinoAsync(servidorEsperado, ct);
            var faltantes = (await InspeccionarAsync(ct)).Where(a => !a.Existe).ToArray();

            var usadas = new HashSet<string>(StringComparer.Ordinal);
            foreach (var alta in faltantes)
            {
                if (!claves.TryGetValue(alta.Cuenta.Usuario, out var clave) || clave.Length is < 16 or > 256
                    || string.IsNullOrWhiteSpace(clave) || !usadas.Add(clave))
                {
                    throw new ConflictoAprovisionamientoException(
                        "Cada cuenta nueva requiere una contraseña distinta de 16 a 256 caracteres.");
                }
            }

            var personas = faltantes.Select(a => new Persona
            {
                Ci = a.Cuenta.Ci, Nombres = "Prueba", Apellidos = a.Cuenta.Apellidos,
                Correo = a.Cuenta.Correo, Activo = true
            }).ToArray();
            db.Persona.AddRange(personas);
            await db.SaveChangesAsync(ct);

            for (var i = 0; i < faltantes.Length; i++)
            {
                var (cuenta, idRol, _) = faltantes[i];
                var idPersona = personas[i].IdPersona;
                if (cuenta.TipoPersonal is null)
                {
                    db.Estudiante.Add(new Estudiante
                    {
                        IdPersona = idPersona, CodigoRude = cuenta.Codigo,
                        FechaIngreso = DateOnly.FromDateTime(DateTime.Today), Estado = "Activo"
                    });
                }
                else
                {
                    db.Personal.Add(new Personal
                    {
                        IdPersona = idPersona, CodigoEmpleado = cuenta.Codigo,
                        TipoPersonal = cuenta.TipoPersonal, Estado = "Activo"
                    });
                }

                var identidad = new IdentidadEstrella(0, idPersona, "Prueba " + cuenta.Apellidos, cuenta.Rol);
                db.Usuario.Add(new Usuario
                {
                    IdPersona = idPersona, IdRol = idRol, NombreUsuario = cuenta.Usuario, Estado = "Activo",
                    ContrasenaHash = hashes.Crear(identidad, claves[cuenta.Usuario])
                });
            }

            await db.SaveChangesAsync(ct);
            if ((await InspeccionarAsync(ct)).Any(a => !a.Existe))
                throw new ConflictoAprovisionamientoException("El alta no produjo los tres vínculos esperados.");

            await transaccion.CommitAsync(ct);
            return faltantes.Length;
        });

    private async Task<List<Inspeccion>> InspeccionarAsync(CancellationToken ct)
    {
        var resultado = new List<Inspeccion>(Cuentas.Length);
        foreach (var cuenta in Cuentas)
        {
            var rol = await db.Rol.AsNoTracking().SingleOrDefaultAsync(r => r.Nombre == cuenta.Rol, ct);
            if (rol?.Nombre != cuenta.Rol)
                throw new ConflictoAprovisionamientoException($"Falta el rol requerido {cuenta.Rol}.");

            var usuario = await db.Usuario.AsNoTracking().SingleOrDefaultAsync(u => u.NombreUsuario == cuenta.Usuario, ct);
            var personas = await db.Persona.AsNoTracking()
                .Where(p => p.Ci == cuenta.Ci || p.Correo == cuenta.Correo).Take(2).ToListAsync(ct);
            var idPersona = usuario?.IdPersona;
            var esEstudiante = cuenta.TipoPersonal is null;
            var estudiantes = await db.Estudiante.AsNoTracking()
                .Where(e => e.IdPersona == idPersona || (esEstudiante && e.CodigoRude == cuenta.Codigo)).Take(2).ToListAsync(ct);
            var personal = await db.Personal.AsNoTracking()
                .Where(p => p.IdPersona == idPersona || (!esEstudiante && p.CodigoEmpleado == cuenta.Codigo)).Take(2).ToListAsync(ct);

            if (usuario is null && personas.Count == 0 && estudiantes.Count == 0 && personal.Count == 0)
            {
                resultado.Add(new(cuenta, rol.IdRol, false));
                continue;
            }

            var personaCoincide = personas is [var persona] && persona.IdPersona == idPersona
                && persona.Activo && persona.Ci == cuenta.Ci && persona.Correo == cuenta.Correo
                && persona.Nombres == "Prueba" && persona.Apellidos == cuenta.Apellidos;
            var perfilCoincide = esEstudiante
                ? personal.Count == 0 && estudiantes is [var e] && e.IdPersona == idPersona
                    && e.Estado == "Activo" && e.CodigoRude == cuenta.Codigo
                : estudiantes.Count == 0 && personal is [var p] && p.IdPersona == idPersona
                    && p.Estado == "Activo" && p.TipoPersonal == cuenta.TipoPersonal && p.CodigoEmpleado == cuenta.Codigo;
            if (usuario?.NombreUsuario != cuenta.Usuario || usuario.IdRol != rol.IdRol || usuario.Estado != "Activo"
                || usuario.ContrasenaHash == "HASH_SIMULADO" || !personaCoincide || !perfilCoincide)
            {
                throw new ConflictoAprovisionamientoException($"Identificadores en conflicto o perfil incompleto para {cuenta.Usuario}.");
            }

            resultado.Add(new(cuenta, rol.IdRol, true));
        }

        return resultado;
    }

    private sealed record Inspeccion(CuentaPrueba Cuenta, int IdRol, bool Existe);
}
