using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Estudiante
{
    public int IdPersona { get; set; }

    public string CodigoRude { get; set; } = null!;

    public DateOnly FechaIngreso { get; set; }

    public string Estado { get; set; } = null!;

    public virtual Persona IdPersonaNavigation { get; set; } = null!;

    public virtual ICollection<Inscripcion> Inscripcion { get; set; } = new List<Inscripcion>();
}
