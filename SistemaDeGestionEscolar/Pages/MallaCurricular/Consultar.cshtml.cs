using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Modulos.Malla.Data;
using SistemaDeGestionEscolar.Modulos.Malla.ViewModels;
namespace SistemaDeGestionEscolar.Pages.MallaCurricular;
public class ConsultarModel(EscolarContext db) : PageModel
{
    public MallaViewModel Datos { get; private set; } = new();
    public async Task OnGetAsync(FiltrosMalla filtros)
        => Datos = await ConsultasMalla.CargarFiltros(db, filtros, true);
}
