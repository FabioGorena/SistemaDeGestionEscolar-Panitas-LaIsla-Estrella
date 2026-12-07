namespace SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;

public sealed record GuardarMateria(string Codigo, string Nombre, int? IdAreaAcademica, string? Descripcion, int CargaHorariaSemanal);
public sealed record Materia(int IdMateria, string Codigo, string Nombre, int? IdAreaAcademica, string? AreaAcademica, string? Descripcion, int CargaHorariaSemanal, bool Activo);
public sealed record GuardarCurso(string Nivel, int Grado, string Nombre);
public sealed record Curso(int IdCurso, string Nivel, int Grado, string Nombre, bool Activo);
public sealed record GuardarParalelo(int IdCurso, int IdTurno, string Letra, int CupoMaximo);
public sealed record Paralelo(int IdParalelo, int IdCurso, string Curso, int IdTurno, string Turno, string Letra, int CupoMaximo, bool Activo);
public sealed record AreaAcademica(int IdAreaAcademica, string Nombre, string? Descripcion);
public sealed record Turno(int IdTurno, string Nombre, TimeOnly HoraInicio, TimeOnly HoraFin);

/// <summary>Persistencia del catálogo académico sobre la base compartida.</summary>
public interface ICatalogoAcademicoRepository
{
    Task<IReadOnlyList<Materia>> ListarMateriasAsync(CancellationToken ct);
    Task<Materia?> ObtenerMateriaAsync(int id, CancellationToken ct);
    Task<Materia> CrearMateriaAsync(GuardarMateria datos, CancellationToken ct);
    Task<Materia> ActualizarMateriaAsync(int id, GuardarMateria datos, CancellationToken ct);
    Task DesactivarMateriaAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<Curso>> ListarCursosAsync(CancellationToken ct);
    Task<Curso> CrearCursoAsync(GuardarCurso datos, CancellationToken ct);
    Task<IReadOnlyList<Paralelo>> ListarParalelosAsync(int? idCurso, CancellationToken ct);
    Task<Paralelo> CrearParaleloAsync(GuardarParalelo datos, CancellationToken ct);
    Task DarDeBajaParaleloAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<AreaAcademica>> ListarAreasAsync(CancellationToken ct);
    Task<IReadOnlyList<Turno>> ListarTurnosAsync(CancellationToken ct);
}

public enum TipoErrorAcademico { Validacion, NoEncontrado, Conflicto }
public sealed class ErrorAcademico(TipoErrorAcademico tipo, string mensaje) : Exception(mensaje)
{
    public TipoErrorAcademico Tipo { get; } = tipo;
}
