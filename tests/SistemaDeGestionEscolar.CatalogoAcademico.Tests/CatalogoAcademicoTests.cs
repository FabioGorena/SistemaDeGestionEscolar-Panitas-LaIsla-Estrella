using System.Data.Common;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Data;
using Xunit;

namespace SistemaDeGestionEscolar.CatalogoAcademico.Tests;

public sealed class CatalogoAcademicoTests
{
    // Si una entrada inválida llegara a persistencia, fallaría por conexión: no se utiliza una BD sustituta.
    private static CatalogoAcademicoService Service() => new(new SqlCatalogoAcademicoRepository("Server=invalid;Database=invalid;Connect Timeout=1"));

    [Theory]
    [InlineData("", "Matemáticas", 6)]
    [InlineData("MAT", " ", 6)]
    [InlineData("MAT", "Matemáticas", 0)]
    [InlineData("MAT", "Matemáticas", -1)]
    [InlineData("1234567890123456", "Matemáticas", 6)]
    public async Task MateriaInvalidaNoAlcanzaLaPersistencia(string codigo, string nombre, int carga)
    {
        var error = await Assert.ThrowsAsync<ErrorAcademico>(() => Service().CrearMateriaAsync(new(codigo, nombre, null, null, carga)));
        Assert.Equal(TipoErrorAcademico.Validacion, error.Tipo);
    }
    [Theory]
    [InlineData(0, 1, "A", 30)]
    [InlineData(1, 0, "A", 30)]
    [InlineData(1, 1, "A", 0)]
    [InlineData(1, 1, "A", -10)]
    [InlineData(1, 1, "AB", 10)]
    [InlineData(1, 1, "1", 10)]
    public async Task ParaleloInvalidoNoAlcanzaLaPersistencia(int curso, int turno, string letra, int cupo)
    {
        var error = await Assert.ThrowsAsync<ErrorAcademico>(() => Service().CrearParaleloAsync(new(curso, turno, letra, cupo)));
        Assert.Equal(TipoErrorAcademico.Validacion, error.Tipo);
    }
    [Theory]
    [InlineData("", 1, "Curso")]
    [InlineData("Universidad", 1, "Curso")]
    [InlineData("Primaria", 0, "Curso")]
    [InlineData("Primaria", 7, "Curso")]
    [InlineData("Primaria", 1, " ")]
    public async Task CursoInvalidoNoAlcanzaLaPersistencia(string nivel, int grado, string nombre)
    {
        var error = await Assert.ThrowsAsync<ErrorAcademico>(() => Service().CrearCursoAsync(new(nivel, grado, nombre)));
        Assert.Equal(TipoErrorAcademico.Validacion, error.Tipo);
    }
    [Fact]
    public async Task IdInvalidoNoAlcanzaLaPersistencia()
    {
        var error = await Assert.ThrowsAsync<ErrorAcademico>(() => Service().ObtenerMateriaAsync(0));
        Assert.Equal(TipoErrorAcademico.Validacion, error.Tipo);
    }
}
