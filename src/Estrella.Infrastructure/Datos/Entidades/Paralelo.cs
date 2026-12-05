using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Paralelo
{
    public int IdParalelo { get; set; }

    public int IdCurso { get; set; }

    public int IdTurno { get; set; }

    public string Letra { get; set; } = null!;

    public int CupoMaximo { get; set; }

    public bool Activo { get; set; }

    public virtual Curso IdCursoNavigation { get; set; } = null!;

    public virtual ICollection<Inscripcion> Inscripcion { get; set; } = new List<Inscripcion>();
}
