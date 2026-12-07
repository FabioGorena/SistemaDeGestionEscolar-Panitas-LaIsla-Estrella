using System.Data;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;
using Microsoft.Data.SqlClient;

namespace SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Data;

/// <summary>Acceso parametrizado al esquema dbo de SQL Server; no crea ni modifica el esquema.</summary>
public sealed class SqlCatalogoAcademicoRepository(string connectionString) : ICatalogoAcademicoRepository
{
    private const string Materias = """
        SELECT m.idMateria,m.codigo,m.nombre,m.idAreaAcademica,a.nombre,m.descripcion,m.cargaHorariaSemanal,m.activo
        FROM dbo.Materia m LEFT JOIN dbo.AreaAcademica a ON a.idAreaAcademica=m.idAreaAcademica
        """;
    private const string Paralelos = """
        SELECT p.idParalelo,p.idCurso,c.nombre,p.idTurno,t.nombre,p.letra,p.cupoMaximo,p.activo
        FROM dbo.Paralelo p JOIN dbo.Curso c ON c.idCurso=p.idCurso JOIN dbo.Turno t ON t.idTurno=p.idTurno
        """;
    public Task<IReadOnlyList<Materia>> ListarMateriasAsync(CancellationToken ct) =>
        Leer(Materias + " ORDER BY m.codigo,m.idMateria", MapMateria, ct);
    public async Task<Materia?> ObtenerMateriaAsync(int id, CancellationToken ct) =>
        (await Leer(Materias + " WHERE m.idMateria=@id", MapMateria, ct, Numero("@id", id))).SingleOrDefault();
    public async Task<Materia> CrearMateriaAsync(GuardarMateria d, CancellationToken ct) =>
        (await Ejecutar("""
            INSERT INTO dbo.Materia(idAreaAcademica,codigo,nombre,descripcion,cargaHorariaSemanal,activo)
            VALUES(@area,@codigo,@nombre,@descripcion,@carga,1);
            """ + Materias + " WHERE m.idMateria=CONVERT(int,SCOPE_IDENTITY());", MapMateria, true, ct, Parametros(d))).Single();
    public async Task<Materia> ActualizarMateriaAsync(int id, GuardarMateria d, CancellationToken ct) =>
        (await Ejecutar("""
            UPDATE dbo.Materia SET idAreaAcademica=@area,codigo=@codigo,nombre=@nombre,
                descripcion=@descripcion,cargaHorariaSemanal=@carga WHERE idMateria=@id;
            IF @@ROWCOUNT=0 THROW 50004,N'La materia no existe.',1;
            """ + Materias + " WHERE m.idMateria=@id;", MapMateria, true, ct,
            [.. Parametros(d), Numero("@id", id)])).Single();
    public async Task DesactivarMateriaAsync(int id, CancellationToken ct) =>
        _ = await Ejecutar("""
            UPDATE dbo.Materia SET activo=0 WHERE idMateria=@id;
            IF @@ROWCOUNT=0 THROW 50004,N'La materia no existe.',1;
            SELECT 1;
            """, r => r.GetInt32(0), true, ct, Numero("@id", id));
    public Task<IReadOnlyList<Curso>> ListarCursosAsync(CancellationToken ct) =>
        Leer("SELECT idCurso,nivel,grado,nombre,activo FROM dbo.Curso ORDER BY nivel,grado,idCurso", MapCurso, ct);
    public async Task<Curso> CrearCursoAsync(GuardarCurso d, CancellationToken ct) =>
        (await Ejecutar("""
            INSERT INTO dbo.Curso(nivel,grado,nombre,activo)
            OUTPUT inserted.idCurso,inserted.nivel,inserted.grado,inserted.nombre,inserted.activo
            VALUES(@nivel,@grado,@nombre,1);
            """, MapCurso, true, ct, Texto("@nivel", d.Nivel, 20), Numero("@grado", d.Grado), Texto("@nombre", d.Nombre, 60))).Single();
    public Task<IReadOnlyList<Paralelo>> ListarParalelosAsync(int? idCurso, CancellationToken ct) =>
        Leer(Paralelos + " WHERE (@curso IS NULL OR p.idCurso=@curso) ORDER BY p.idCurso,p.idTurno,p.letra", MapParalelo, ct, Numero("@curso", idCurso));
    public async Task<Paralelo> CrearParaleloAsync(GuardarParalelo d, CancellationToken ct) =>
        (await Ejecutar("""
            IF NOT EXISTS(SELECT 1 FROM dbo.Curso WITH (UPDLOCK,HOLDLOCK) WHERE idCurso=@curso)
                THROW 50004,N'El curso no existe.',1;
            IF EXISTS(SELECT 1 FROM dbo.Curso WHERE idCurso=@curso AND activo=0)
                THROW 50009,N'No se pueden crear paralelos para un curso inactivo.',1;
            INSERT INTO dbo.Paralelo(idCurso,idTurno,letra,cupoMaximo,activo)
            VALUES(@curso,@turno,@letra,@cupo,1);
            """ + Paralelos + " WHERE p.idParalelo=CONVERT(int,SCOPE_IDENTITY());", MapParalelo, true, ct,
            Numero("@curso", d.IdCurso), Numero("@turno", d.IdTurno), Texto("@letra", d.Letra, 1), Numero("@cupo", d.CupoMaximo))).Single();
    public async Task DarDeBajaParaleloAsync(int id, CancellationToken ct) =>
        _ = await Ejecutar("""
            IF NOT EXISTS(SELECT 1 FROM dbo.Paralelo WITH (UPDLOCK,HOLDLOCK) WHERE idParalelo=@id)
                THROW 50004,N'El paralelo no existe.',1;
            IF EXISTS(SELECT 1 FROM dbo.Inscripcion WITH (UPDLOCK,HOLDLOCK)
                WHERE idParalelo=@id AND estado IN (N'Pendiente',N'Activa'))
                THROW 50009,N'El paralelo tiene inscripciones pendientes o activas y no puede darse de baja.',1;
            UPDATE dbo.Paralelo SET activo=0 WHERE idParalelo=@id;
            SELECT 1;
            """, r => r.GetInt32(0), true, ct, Numero("@id", id));
    public Task<IReadOnlyList<AreaAcademica>> ListarAreasAsync(CancellationToken ct) =>
        Leer("SELECT idAreaAcademica,nombre,descripcion FROM dbo.AreaAcademica ORDER BY nombre", r =>
            new AreaAcademica(r.GetInt32(0), r.GetString(1), Cadena(r, 2)), ct);
    public Task<IReadOnlyList<Turno>> ListarTurnosAsync(CancellationToken ct) =>
        Leer("SELECT idTurno,nombre,horaInicio,horaFin FROM dbo.Turno ORDER BY horaInicio", r =>
            new Turno(r.GetInt32(0), r.GetString(1), TimeOnly.FromTimeSpan(r.GetTimeSpan(2)), TimeOnly.FromTimeSpan(r.GetTimeSpan(3))), ct);

    private Task<IReadOnlyList<T>> Leer<T>(string sql, Func<SqlDataReader, T> map, CancellationToken ct, params SqlParameter[] parameters) =>
        Ejecutar(sql, map, false, ct, parameters);
    private async Task<IReadOnlyList<T>> Ejecutar<T>(string sql, Func<SqlDataReader, T> map, bool escritura,
        CancellationToken ct, params SqlParameter[] parameters)
    {
        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(ct);
            await using var transaction = escritura ? (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.Serializable, ct) : null;
            await using var command = new SqlCommand(sql, connection, transaction);
            command.Parameters.AddRange(parameters);
            var rows = new List<T>();
            await using (var reader = await command.ExecuteReaderAsync(ct))
                while (await reader.ReadAsync(ct)) rows.Add(map(reader));
            if (transaction is not null) await transaction.CommitAsync(ct);
            return rows;
        }
        catch (SqlException e) when (e.Number is 2601 or 2627)
        {
            throw new ErrorAcademico(TipoErrorAcademico.Conflicto, "Ya existe un registro con el mismo código o la misma combinación de curso, turno y paralelo. Los registros inactivos también conservan su identificador.");
        }
        catch (SqlException e) when (e.Number == 547)
        {
            throw new ErrorAcademico(TipoErrorAcademico.Validacion, "Los datos no cumplen las restricciones de la base de datos o hacen referencia a un catálogo inexistente.");
        }
        catch (SqlException e) when (e.Number is 50004 or 50009)
        {
            throw new ErrorAcademico(e.Number == 50004 ? TipoErrorAcademico.NoEncontrado : TipoErrorAcademico.Conflicto, e.Message);
        }
        catch (SqlException e) when (e.Number == 1205)
        {
            throw new ErrorAcademico(TipoErrorAcademico.Conflicto, "La operación coincidió con otro cambio. Vuelva a intentarlo.");
        }
    }
    private static SqlParameter Numero(string name, int? value) => new(name, SqlDbType.Int) { Value = (object?)value ?? DBNull.Value };
    private static SqlParameter Texto(string name, string? value, int size) => new(name, SqlDbType.NVarChar, size) { Value = (object?)value ?? DBNull.Value };
    private static SqlParameter[] Parametros(GuardarMateria d) => [Numero("@area", d.IdAreaAcademica), Texto("@codigo", d.Codigo, 15),
        Texto("@nombre", d.Nombre, 80), Texto("@descripcion", d.Descripcion, 250), Numero("@carga", d.CargaHorariaSemanal)];
    private static string? Cadena(SqlDataReader r, int i) => r.IsDBNull(i) ? null : r.GetString(i);
    private static Materia MapMateria(SqlDataReader r) => new(r.GetInt32(0), r.GetString(1), r.GetString(2), r.IsDBNull(3) ? null : r.GetInt32(3),
        Cadena(r, 4), Cadena(r, 5), r.GetInt32(6), r.GetBoolean(7));
    private static Curso MapCurso(SqlDataReader r) => new(r.GetInt32(0), r.GetString(1), r.GetInt32(2), r.GetString(3), r.GetBoolean(4));
    private static Paralelo MapParalelo(SqlDataReader r) => new(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetInt32(3), r.GetString(4), r.GetString(5).Trim(), r.GetInt32(6), r.GetBoolean(7));
}
