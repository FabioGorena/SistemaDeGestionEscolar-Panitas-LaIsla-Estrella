using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Solicitud
{
    public int IdSolicitud { get; set; }

    public int IdPersonaSolicitante { get; set; }

    public int IdRecurso { get; set; }

    public int? IdPersonalAtiende { get; set; }

    public int CantidadSolicitada { get; set; }

    public int? CantidadAprobada { get; set; }

    public string TipoPrestamo { get; set; } = null!;

    public DateTime FechaSolicitud { get; set; }

    public DateTime FechaInicioUso { get; set; }

    public DateTime FechaFinSolicitada { get; set; }

    public string Estado { get; set; } = null!;

    public string? MotivoRechazo { get; set; }

    public virtual Persona IdPersonaSolicitanteNavigation { get; set; } = null!;

    public virtual Personal? IdPersonalAtiendeNavigation { get; set; }

    public virtual Recurso IdRecursoNavigation { get; set; } = null!;

    public virtual Prestamo? Prestamo { get; set; }
}
