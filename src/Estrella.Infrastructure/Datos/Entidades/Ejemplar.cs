using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Ejemplar
{
    public int IdEjemplar { get; set; }

    public int IdRecurso { get; set; }

    public string CodigoInventario { get; set; } = null!;

    public string Estado { get; set; } = null!;

    public virtual ICollection<DetallePrestamo> DetallePrestamo { get; set; } = new List<DetallePrestamo>();

    public virtual Recurso IdRecursoNavigation { get; set; } = null!;
}
