using System.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Modulos.Malla.Data;
using SistemaDeGestionEscolar.Modulos.Malla.Models;
using SistemaDeGestionEscolar.Modulos.Malla.ViewModels;
namespace SistemaDeGestionEscolar.Pages.MallaCurricular;
public class AsignarModel(EscolarContext db) : PageModel
{
    public MallaViewModel Datos { get; private set; } = new();

    public async Task OnGetAsync(FiltrosMalla filtros)
        => Datos = await ConsultasMalla.CargarFiltros(db, filtros, false);
    public async Task<IActionResult> OnPostConfirmarAsignacionAsync(ConfirmacionMalla entrada)
    {
        IActionResult Volver() => RedirectToPage("/MallaCurricular/Asignar", new { entrada.IdGestion, entrada.IdCurso, entrada.IdParalelo });
        if (!ModelState.IsValid || !entrada.Completos || !entrada.ListaConfirmada) { TempData["Error"]="Selecciona filtros válidos y confirma desde la pantalla de asignación."; return Volver(); }
        var ids = entrada.MateriasIds.Distinct().ToList();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var filtrosValidos = await db.Gestiones.AnyAsync(x=>x.IdGestion==entrada.IdGestion && x.Estado) && await db.Cursos.AnyAsync(x=>x.IdCurso==entrada.IdCurso) && await db.Paralelos.AnyAsync(x=>x.IdParalelo==entrada.IdParalelo);
            var malla = await ConsultasMalla.Buscar(db,entrada).Include(x=>x.Asignaciones).SingleOrDefaultAsync();
            if (!filtrosValidos || malla is { Estado:false }) { TempData["Error"]="La gestión o malla no permite modificaciones."; return Volver(); }
            var previas = malla?.Asignaciones.Where(x=>x.Estado).Select(x=>x.IdMateria).ToList() ?? new List<int>();
            var nuevas = ids.Except(previas).ToList();
            if (await db.Materias.CountAsync(x=>nuevas.Contains(x.IdMateria) && x.Estado) != nuevas.Count) { TempData["Error"]="Existe una materia inexistente o inactiva."; return Volver(); }
            if (malla == null)
            {
                if(ids.Count==0) { TempData["Error"]="Asigna al menos una materia para crear la malla."; return Volver(); }
                malla = new SistemaDeGestionEscolar.Modulos.Malla.Models.MallaCurricular { IdGestion=entrada.IdGestion, IdCurso=entrada.IdCurso, IdParalelo=entrada.IdParalelo };
                db.Mallas.Add(malla);
            }
            foreach(var a in malla.Asignaciones)
            {
                var activo = ids.Contains(a.IdMateria);
                if(activo && !a.Estado) a.FechaAsignacion = DateTime.UtcNow;
                a.Estado = activo;
            }
            var existentes = malla.Asignaciones.Select(x=>x.IdMateria).ToHashSet();
            foreach(var id in ids.Where(x=>!existentes.Contains(x)))
                malla.Asignaciones.Add(new AsignacionMateria { IdMateria=id, FechaAsignacion=DateTime.UtcNow });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            TempData["Exito"]="Malla curricular guardada correctamente.";
        }
        catch (DbUpdateException) { await tx.RollbackAsync(); TempData["Error"]="No se pudo guardar. Recarga e inténtalo nuevamente."; }
        return Volver();
    }
}
