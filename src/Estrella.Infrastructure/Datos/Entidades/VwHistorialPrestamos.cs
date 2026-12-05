using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class VwHistorialPrestamos
{
    public int IdPrestamo { get; set; }

    public DateTime FechaPrestamo { get; set; }

    public DateTime FechaDevolucionPrevista { get; set; }

    public DateTime? FechaCierre { get; set; }

    public string Estado { get; set; } = null!;

    public int IdPersona { get; set; }

    public string Prestatario { get; set; } = null!;

    public int IdRecurso { get; set; }

    public string Recurso { get; set; } = null!;

    public int? Cantidad { get; set; }
}
