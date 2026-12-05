using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Personal
{
    public int IdPersona { get; set; }

    public string CodigoEmpleado { get; set; } = null!;

    public string TipoPersonal { get; set; } = null!;

    public string Estado { get; set; } = null!;

    public virtual ICollection<Devolucion> Devolucion { get; set; } = new List<Devolucion>();

    public virtual Persona IdPersonaNavigation { get; set; } = null!;

    public virtual ICollection<Prestamo> Prestamo { get; set; } = new List<Prestamo>();

    public virtual ICollection<Solicitud> Solicitud { get; set; } = new List<Solicitud>();
}
