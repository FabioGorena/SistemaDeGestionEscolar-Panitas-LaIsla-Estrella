using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class VwRecursoDisponibilidad
{
    public int IdRecurso { get; set; }

    public string Codigo { get; set; } = null!;

    public string Nombre { get; set; } = null!;

    public string Tipo { get; set; } = null!;

    public string Estado { get; set; } = null!;

    public int? CantidadTotal { get; set; }

    public int? CantidadDisponible { get; set; }
}
