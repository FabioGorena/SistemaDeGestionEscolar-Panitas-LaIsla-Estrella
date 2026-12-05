using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Materia
{
    public int IdMateria { get; set; }

    public int? IdAreaAcademica { get; set; }

    public string Codigo { get; set; } = null!;

    public string Nombre { get; set; } = null!;

    public string? Descripcion { get; set; }

    public int CargaHorariaSemanal { get; set; }

    public bool Activo { get; set; }

    public virtual AreaAcademica? IdAreaAcademicaNavigation { get; set; }

    public virtual ICollection<MaterialDidactico> MaterialDidactico { get; set; } = new List<MaterialDidactico>();
}
