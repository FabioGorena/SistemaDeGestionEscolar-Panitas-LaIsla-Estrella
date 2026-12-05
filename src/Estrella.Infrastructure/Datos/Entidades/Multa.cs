using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Multa
{
    public int IdMulta { get; set; }

    public string Nombre { get; set; } = null!;

    public string Causa { get; set; } = null!;

    public string TipoRestriccion { get; set; } = null!;

    public int? DuracionDias { get; set; }

    public DateTime VigenteDesde { get; set; }

    public bool Activa { get; set; }

    public virtual ICollection<Restriccion> Restriccion { get; set; } = new List<Restriccion>();
}
