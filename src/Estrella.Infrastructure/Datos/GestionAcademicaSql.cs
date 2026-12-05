using Estrella.Application.Gestion;
using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure.Datos;

internal sealed class GestionAcademicaSql(GestionEscolarContext db, ConexionEscolar conexion) : IGestionAcademica
{
    public Task<int?> ObtenerAnioVigenteAsync(CancellationToken ct) =>
        conexion.ConsultarAsync(() =>
            db.GestionAcademica.AsNoTracking()
                .Where(g => g.Estado == "EnCurso" && g.FechaInicio <= DateOnly.FromDateTime(DateTime.Today)
                    && g.FechaFin >= DateOnly.FromDateTime(DateTime.Today))
                .OrderByDescending(g => g.Anio)
                .Select(g => (int?)g.Anio)
                .FirstOrDefaultAsync(ct));
}
