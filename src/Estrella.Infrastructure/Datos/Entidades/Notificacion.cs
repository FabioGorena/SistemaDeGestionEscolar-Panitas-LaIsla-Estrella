using System;
using System.Collections.Generic;

namespace Estrella.Infrastructure.Datos.Entidades;

public partial class Notificacion
{
    public int IdNotificacion { get; set; }

    public int? IdPersonaDestino { get; set; }

    public string Tipo { get; set; } = null!;

    public string Asunto { get; set; } = null!;

    public string Mensaje { get; set; } = null!;

    public string Canal { get; set; } = null!;

    public DateTime FechaCreacion { get; set; }

    public DateTime? FechaEnvio { get; set; }

    public string Estado { get; set; } = null!;

    public int Intentos { get; set; }

    public string? EntidadReferencia { get; set; }

    public int? IdReferencia { get; set; }

    public virtual Persona? IdPersonaDestinoNavigation { get; set; }
}
