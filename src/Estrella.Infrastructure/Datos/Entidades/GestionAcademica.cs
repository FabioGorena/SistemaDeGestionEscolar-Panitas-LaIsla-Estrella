using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class GestionAcademica
{
    public int IdGestion { get; set; }

    public int Anio { get; set; }

    public DateOnly FechaInicio { get; set; }

    public DateOnly FechaInicioClases { get; set; }

    public DateOnly FechaFin { get; set; }

    public string Estado { get; set; } = null!;

    public virtual ICollection<Inscripcion> Inscripcion { get; set; } = new List<Inscripcion>();
}
