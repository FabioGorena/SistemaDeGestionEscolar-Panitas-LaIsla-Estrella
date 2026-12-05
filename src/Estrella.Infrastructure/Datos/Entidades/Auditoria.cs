using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Auditoria
{
    public long IdAuditoria { get; set; }

    public int IdUsuario { get; set; }

    public DateTime FechaHora { get; set; }

    public string Accion { get; set; } = null!;

    public string Entidad { get; set; } = null!;

    public int IdRegistro { get; set; }

    public string? Campo { get; set; }

    public string? ValorAnterior { get; set; }

    public string? ValorNuevo { get; set; }

    public string? Motivo { get; set; }

    public virtual Usuario IdUsuarioNavigation { get; set; } = null!;
}
