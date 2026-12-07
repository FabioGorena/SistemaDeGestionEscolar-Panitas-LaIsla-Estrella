using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;

namespace SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;

public sealed class CatalogoAcademicoService(ICatalogoAcademicoRepository repository)
{
    public Task<IReadOnlyList<Materia>> ListarMateriasAsync(CancellationToken ct = default) => repository.ListarMateriasAsync(ct);
    public async Task<Materia> ObtenerMateriaAsync(int id, CancellationToken ct = default)
    {
        ValidarId(id);
        return await repository.ObtenerMateriaAsync(id, ct)
            ?? throw new ErrorAcademico(TipoErrorAcademico.NoEncontrado, "La materia no existe.");
    }
    public Task<Materia> CrearMateriaAsync(GuardarMateria datos, CancellationToken ct = default) => repository.CrearMateriaAsync(Normalizar(datos), ct);
    public Task<Materia> ActualizarMateriaAsync(int id, GuardarMateria datos, CancellationToken ct = default)
    {
        ValidarId(id);
        return repository.ActualizarMateriaAsync(id, Normalizar(datos), ct);
    }
    public Task DesactivarMateriaAsync(int id, CancellationToken ct = default)
    {
        ValidarId(id);
        return repository.DesactivarMateriaAsync(id, ct);
    }
    public Task<IReadOnlyList<Curso>> ListarCursosAsync(CancellationToken ct = default) => repository.ListarCursosAsync(ct);
    public Task<Curso> CrearCursoAsync(GuardarCurso datos, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        var nivel = Texto(datos.Nivel, "El nivel", 20);
        nivel = new[] { "Inicial", "Primaria", "Secundaria" }.FirstOrDefault(n => n.Equals(nivel, StringComparison.OrdinalIgnoreCase))
            ?? throw Validacion("El nivel debe ser Inicial, Primaria o Secundaria.");
        if (datos.Grado is < 1 or > 6) throw Validacion("El grado debe estar entre 1 y 6.");
        return repository.CrearCursoAsync(new(nivel, datos.Grado, Texto(datos.Nombre, "El nombre del curso", 60)), ct);
    }
    public Task<IReadOnlyList<Paralelo>> ListarParalelosAsync(int? idCurso = null, CancellationToken ct = default)
    {
        if (idCurso.HasValue) ValidarId(idCurso.Value);
        return repository.ListarParalelosAsync(idCurso, ct);
    }
    public Task<Paralelo> CrearParaleloAsync(GuardarParalelo datos, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(datos);
        ValidarId(datos.IdCurso);
        ValidarId(datos.IdTurno);
        if (datos.CupoMaximo <= 0) throw Validacion("El cupo máximo debe ser mayor que cero.");
        var letra = Texto(datos.Letra, "La letra del paralelo", 1).ToUpperInvariant();
        if (letra[0] is < 'A' or > 'Z') throw Validacion("El paralelo debe identificarse con una letra de A a Z.");
        return repository.CrearParaleloAsync(datos with { Letra = letra }, ct);
    }
    public Task DarDeBajaParaleloAsync(int id, CancellationToken ct = default)
    {
        ValidarId(id);
        return repository.DarDeBajaParaleloAsync(id, ct);
    }
    public Task<IReadOnlyList<AreaAcademica>> ListarAreasAsync(CancellationToken ct = default) => repository.ListarAreasAsync(ct);
    public Task<IReadOnlyList<Turno>> ListarTurnosAsync(CancellationToken ct = default) => repository.ListarTurnosAsync(ct);
    private static GuardarMateria Normalizar(GuardarMateria datos)
    {
        ArgumentNullException.ThrowIfNull(datos);
        if (datos.IdAreaAcademica.HasValue) ValidarId(datos.IdAreaAcademica.Value);
        if (datos.CargaHorariaSemanal <= 0) throw Validacion("La carga horaria semanal debe ser mayor que cero.");
        var descripcion = string.IsNullOrWhiteSpace(datos.Descripcion) ? null : datos.Descripcion.Trim();
        if (descripcion?.Length > 250) throw Validacion("La descripción admite hasta 250 caracteres.");
        return datos with
        {
            Codigo = Texto(datos.Codigo, "El código", 15).ToUpperInvariant(),
            Nombre = Texto(datos.Nombre, "El nombre", 80),
            Descripcion = descripcion
        };
    }
    private static string Texto(string? valor, string campo, int maximo)
    {
        if (string.IsNullOrWhiteSpace(valor)) throw Validacion($"{campo} es obligatorio.");
        var texto = valor.Trim();
        if (texto.Length > maximo) throw Validacion($"{campo} admite hasta {maximo} caracteres.");
        return texto;
    }
    private static ErrorAcademico Validacion(string mensaje) => new(TipoErrorAcademico.Validacion, mensaje);
    private static void ValidarId(int id)
    {
        if (id <= 0) throw Validacion("El identificador debe ser mayor que cero.");
    }
}
