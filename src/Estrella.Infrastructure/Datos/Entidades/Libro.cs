using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Libro
{
    public int IdRecurso { get; set; }

    public string Autor { get; set; } = null!;

    public string? Isbn { get; set; }

    public string? Editorial { get; set; }

    public int? AnioPublicacion { get; set; }

    public virtual Recurso IdRecursoNavigation { get; set; } = null!;
}
