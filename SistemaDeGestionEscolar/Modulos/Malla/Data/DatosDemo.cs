using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Modulos.Malla.Models;
namespace SistemaDeGestionEscolar.Modulos.Malla.Data;
public static class DatosDemo
{
    public static async Task Inicializar(EscolarContext db)
    {
        if (await db.Gestiones.AnyAsync() || await db.Cursos.AnyAsync() || await db.Paralelos.AnyAsync() || await db.Materias.AnyAsync()) return;
        var g = new GestionAcademica { Anio = 2026 };
        var c = new Curso { Nombre = "1.º de Secundaria", Nivel = "Secundaria" };
        var p = new Paralelo { Nombre = "A", Ciclo = "Regular" };
        var materias = new[] {
            new Materia { Nombre = "Matemáticas", Descripcion = "Aritmética, álgebra y razonamiento lógico." },
            new Materia { Nombre = "Lenguaje y Literatura", Descripcion = "Comunicación oral y escrita." },
            new Materia { Nombre = "Ciencias Naturales", Descripcion = "Estudio del entorno natural." },
            new Materia { Nombre = "Ciencias Sociales", Descripcion = "Historia, geografía y sociedad." },
            new Materia { Nombre = "Inglés", Descripcion = "Comunicación en lengua extranjera." },
            new Materia { Nombre = "Educación Física", Descripcion = "Actividad física y salud." },
            new Materia { Nombre = "Artes Plásticas", Descripcion = "Expresión y creatividad artística." },
            new Materia { Nombre = "Tecnología", Descripcion = "Competencias tecnológicas básicas." }
        };
        db.Gestiones.AddRange(g, new GestionAcademica { Anio = 2025, Estado = false });
        db.Cursos.AddRange(c, new Curso { Nombre = "2.º de Secundaria", Nivel = "Secundaria" }, new Curso { Nombre = "6.º de Primaria", Nivel = "Primaria" });
        db.Paralelos.AddRange(p, new Paralelo { Nombre = "B", Ciclo = "Regular" });
        db.Materias.AddRange(materias);
        var malla = new MallaCurricular { Gestion = g, Curso = c, Paralelo = p };
        db.Mallas.Add(malla);
        db.Asignaciones.AddRange(materias.Take(3).Select(m => new AsignacionMateria { Malla = malla, Materia = m, FechaAsignacion = new DateTime(2026, 2, 2) }));
        await db.SaveChangesAsync();
    }
}
