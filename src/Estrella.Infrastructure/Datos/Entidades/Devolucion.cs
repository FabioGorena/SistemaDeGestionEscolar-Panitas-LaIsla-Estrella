using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Devolucion
{
    public int IdDevolucion { get; set; }

    public int IdPrestamo { get; set; }

    public int IdPersonalRecibe { get; set; }

    public DateTime FechaDevolucion { get; set; }

    public string? Observaciones { get; set; }

    public virtual ICollection<DetalleDevolucion> DetalleDevolucion { get; set; } = new List<DetalleDevolucion>();

    public virtual Personal IdPersonalRecibeNavigation { get; set; } = null!;

    public virtual Prestamo IdPrestamoNavigation { get; set; } = null!;
}
