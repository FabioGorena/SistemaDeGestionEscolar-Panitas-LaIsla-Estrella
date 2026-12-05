using Microsoft.AspNetCore.Mvc;
using PanitasMalla.Data;
using PanitasMalla.ViewModels;
namespace PanitasMalla.Controllers;
public class ControlConsultaMallas(EscolarContext db) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(FiltrosMalla filtros) => View("VistaConsultarMalla", await ConsultasMalla.CargarFiltros(db,filtros,true));
}
