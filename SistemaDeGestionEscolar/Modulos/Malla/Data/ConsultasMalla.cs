using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Modulos.Malla.Models;
using SistemaDeGestionEscolar.Modulos.Malla.ViewModels;
namespace SistemaDeGestionEscolar.Modulos.Malla.Data;
public static class ConsultasMalla
{
    public static IQueryable<MallaCurricular> Buscar(EscolarContext db, FiltrosMalla f) => db.Mallas.Where(m => m.IdGestion == f.IdGestion && m.IdCurso == f.IdCurso && m.IdParalelo == f.IdParalelo);
    public static async Task<MallaViewModel> CargarFiltros(EscolarContext db, FiltrosMalla f, bool consulta)
    {
        var vm = new MallaViewModel { IdGestion=f.IdGestion, IdCurso=f.IdCurso, IdParalelo=f.IdParalelo, EsConsulta=consulta,
            Gestiones=await db.Gestiones.AsNoTracking().OrderByDescending(x=>x.Anio).ToListAsync(),
            Cursos=await db.Cursos.AsNoTracking().OrderBy(x=>x.Nombre).ToListAsync(),
            Paralelos=await db.Paralelos.AsNoTracking().OrderBy(x=>x.Nombre).ToListAsync() };
        var gestion = vm.Gestiones.FirstOrDefault(x=>x.IdGestion==f.IdGestion);
        vm.FiltrosValidos = f.Completos && gestion != null && vm.Cursos.Any(x=>x.IdCurso==f.IdCurso) && vm.Paralelos.Any(x=>x.IdParalelo==f.IdParalelo);
        if (!vm.FiltrosValidos) { if(f.Completos) vm.Mensaje="Los filtros seleccionados no son válidos."; return vm; }
        var malla = await Buscar(db,f).AsNoTracking().FirstOrDefaultAsync();
        vm.ExisteMalla = malla is { Estado:true };
        vm.PuedeEditar = !consulta && gestion!.Estado && (malla==null || malla.Estado);
        if (vm.ExisteMalla)
            vm.Asignadas = await db.Asignaciones.AsNoTracking().Include(x=>x.Materia).Where(x=>x.IdMalla==malla!.IdMalla && x.Estado).OrderBy(x=>x.Materia.Nombre).ToListAsync();
        if (vm.PuedeEditar)
        {
            var ids = vm.Asignadas.Select(x=>x.IdMateria).ToList();
            vm.Disponibles = await db.Materias.AsNoTracking().Where(x=>x.Estado && !ids.Contains(x.IdMateria)).OrderBy(x=>x.Nombre).ToListAsync();
        }
        if(!consulta && !vm.PuedeEditar) vm.Mensaje="Esta gestión o malla está inactiva. Solo se permite consultar.";
        return vm;
    }
}
