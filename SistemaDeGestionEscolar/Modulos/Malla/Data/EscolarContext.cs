using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Modulos.Malla.Models;
namespace SistemaDeGestionEscolar.Modulos.Malla.Data;
public class EscolarContext(DbContextOptions<EscolarContext> options) : DbContext(options)
{
    public DbSet<Materia> Materias => Set<Materia>();
    public DbSet<Curso> Cursos => Set<Curso>();
    public DbSet<Paralelo> Paralelos => Set<Paralelo>();
    public DbSet<GestionAcademica> Gestiones => Set<GestionAcademica>();
    public DbSet<MallaCurricular> Mallas => Set<MallaCurricular>();
    public DbSet<AsignacionMateria> Asignaciones => Set<AsignacionMateria>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Materia>().ToTable("Materia");
        b.Entity<Curso>().ToTable("Curso");
        b.Entity<Paralelo>().ToTable("Paralelo");
        b.Entity<GestionAcademica>().ToTable("GestionAcademica").HasIndex(x => x.Anio).IsUnique();
        b.Entity<MallaCurricular>().ToTable("MallaCurricular").HasIndex(x => new { x.IdGestion, x.IdCurso, x.IdParalelo }).IsUnique();
        b.Entity<AsignacionMateria>().ToTable("AsignacionMateria").HasIndex(x => new { x.IdMalla, x.IdMateria }).IsUnique();
        b.Entity<MallaCurricular>().HasOne(x => x.Gestion).WithMany().HasForeignKey(x => x.IdGestion).OnDelete(DeleteBehavior.Restrict);
        b.Entity<MallaCurricular>().HasOne(x => x.Curso).WithMany().HasForeignKey(x => x.IdCurso).OnDelete(DeleteBehavior.Restrict);
        b.Entity<MallaCurricular>().HasOne(x => x.Paralelo).WithMany().HasForeignKey(x => x.IdParalelo).OnDelete(DeleteBehavior.Restrict);
        b.Entity<AsignacionMateria>().HasOne(x => x.Malla).WithMany(x => x.Asignaciones).HasForeignKey(x => x.IdMalla).OnDelete(DeleteBehavior.Restrict);
        b.Entity<AsignacionMateria>().HasOne(x => x.Materia).WithMany().HasForeignKey(x => x.IdMateria).OnDelete(DeleteBehavior.Restrict);
    }
}
