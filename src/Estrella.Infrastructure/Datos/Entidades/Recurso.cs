using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Recurso
{
    public int IdRecurso { get; set; }

    public string Codigo { get; set; } = null!;

    public string Nombre { get; set; } = null!;

    public string Tipo { get; set; } = null!;

    public string? Descripcion { get; set; }

    public string Estado { get; set; } = null!;

    public string? Ubicacion { get; set; }

    public DateOnly FechaRegistro { get; set; }

    public virtual ICollection<Ejemplar> Ejemplar { get; set; } = new List<Ejemplar>();

    public virtual Libro? Libro { get; set; }

    public virtual MaterialDidactico? MaterialDidactico { get; set; }

    public virtual ICollection<Solicitud> Solicitud { get; set; } = new List<Solicitud>();
}
