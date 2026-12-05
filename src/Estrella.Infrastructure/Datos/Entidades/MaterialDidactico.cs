using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class MaterialDidactico
{
    public int IdRecurso { get; set; }

    public int? IdMateria { get; set; }

    public string? Formato { get; set; }

    public string? Nivel { get; set; }

    public virtual Materia? IdMateriaNavigation { get; set; }

    public virtual Recurso IdRecursoNavigation { get; set; } = null!;
}
