using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class DetalleDevolucion
{
    public int IdDetalleDevolucion { get; set; }

    public int IdDevolucion { get; set; }

    public int IdDetallePrestamo { get; set; }

    public string Resultado { get; set; } = null!;

    public string? Observaciones { get; set; }

    public virtual DetallePrestamo IdDetallePrestamoNavigation { get; set; } = null!;

    public virtual Devolucion IdDevolucionNavigation { get; set; } = null!;

    public virtual ICollection<Restriccion> Restriccion { get; set; } = new List<Restriccion>();
}
