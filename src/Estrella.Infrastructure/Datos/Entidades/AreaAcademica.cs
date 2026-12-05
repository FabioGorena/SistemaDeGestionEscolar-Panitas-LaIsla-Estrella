using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class AreaAcademica
{
    public int IdAreaAcademica { get; set; }

    public string Nombre { get; set; } = null!;

    public string? Descripcion { get; set; }

    public virtual ICollection<Materia> Materia { get; set; } = new List<Materia>();
}
