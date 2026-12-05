using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure.Datos;

public partial class GestionEscolarContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder) => modelBuilder.HasDefaultSchema("dbo");
}
