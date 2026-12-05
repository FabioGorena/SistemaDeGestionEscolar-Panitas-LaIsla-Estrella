using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Usuario
{
    public int IdUsuario { get; set; }

    public int? IdPersona { get; set; }

    public int IdRol { get; set; }

    public string NombreUsuario { get; set; } = null!;

    public string ContrasenaHash { get; set; } = null!;

    public string Estado { get; set; } = null!;

    public virtual ICollection<Auditoria> Auditoria { get; set; } = new List<Auditoria>();

    public virtual Persona? IdPersonaNavigation { get; set; }

    public virtual Rol IdRolNavigation { get; set; } = null!;

    public virtual ICollection<Inscripcion> Inscripcion { get; set; } = new List<Inscripcion>();
}
