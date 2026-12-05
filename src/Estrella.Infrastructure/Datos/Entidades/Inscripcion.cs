using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Inscripcion
{
    public int IdInscripcion { get; set; }

    public int IdEstudiante { get; set; }

    public int IdParalelo { get; set; }

    public int IdGestion { get; set; }

    public int IdUsuarioRegistro { get; set; }

    public DateTime FechaInscripcion { get; set; }

    public string Estado { get; set; } = null!;

    public decimal PagoInicial { get; set; }

    public bool DocumentacionCompleta { get; set; }

    public string? MotivoAnulacion { get; set; }

    public DateTime? FechaAnulacion { get; set; }

    public virtual Estudiante IdEstudianteNavigation { get; set; } = null!;

    public virtual GestionAcademica IdGestionNavigation { get; set; } = null!;

    public virtual Paralelo IdParaleloNavigation { get; set; } = null!;

    public virtual Usuario IdUsuarioRegistroNavigation { get; set; } = null!;
}
