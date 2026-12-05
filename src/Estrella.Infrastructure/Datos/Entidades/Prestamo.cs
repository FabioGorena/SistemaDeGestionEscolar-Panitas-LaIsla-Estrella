using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Prestamo
{
    public int IdPrestamo { get; set; }

    public int? IdSolicitud { get; set; }

    public int IdPersonaPrestatario { get; set; }

    public int IdPersonalEntrega { get; set; }

    public DateTime FechaPrestamo { get; set; }

    public DateTime FechaDevolucionPrevista { get; set; }

    public DateTime? FechaCierre { get; set; }

    public string Estado { get; set; } = null!;

    public string? Observaciones { get; set; }

    public virtual ICollection<DetallePrestamo> DetallePrestamo { get; set; } = new List<DetallePrestamo>();

    public virtual ICollection<Devolucion> Devolucion { get; set; } = new List<Devolucion>();

    public virtual Persona IdPersonaPrestatarioNavigation { get; set; } = null!;

    public virtual Personal IdPersonalEntregaNavigation { get; set; } = null!;

    public virtual Solicitud? IdSolicitudNavigation { get; set; }
}
