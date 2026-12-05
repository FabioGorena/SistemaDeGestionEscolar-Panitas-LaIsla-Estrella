using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Curso
{
    public int IdCurso { get; set; }

    public string Nivel { get; set; } = null!;

    public int Grado { get; set; }

    public string Nombre { get; set; } = null!;

    public bool Activo { get; set; }

    public virtual ICollection<Paralelo> Paralelo { get; set; } = new List<Paralelo>();
}
