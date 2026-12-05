using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class DetallePrestamo
{
    public int IdDetallePrestamo { get; set; }

    public int IdPrestamo { get; set; }

    public int IdEjemplar { get; set; }

    public virtual DetalleDevolucion? DetalleDevolucion { get; set; }

    public virtual Ejemplar IdEjemplarNavigation { get; set; } = null!;

    public virtual Prestamo IdPrestamoNavigation { get; set; } = null!;
}
