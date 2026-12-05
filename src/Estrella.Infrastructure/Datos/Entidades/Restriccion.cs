using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Restriccion
{
    public int IdRestriccion { get; set; }

    public int IdPersona { get; set; }

    public int IdMulta { get; set; }

    public int? IdDetalleDevolucion { get; set; }

    public string MotivoAplicado { get; set; } = null!;

    public string TipoRestriccion { get; set; } = null!;

    public DateTime FechaInicio { get; set; }

    public DateTime? FechaFin { get; set; }

    public string Estado { get; set; } = null!;

    public virtual DetalleDevolucion? IdDetalleDevolucionNavigation { get; set; }

    public virtual Multa IdMultaNavigation { get; set; } = null!;

    public virtual Persona IdPersonaNavigation { get; set; } = null!;
}
