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
        b.Entity<Materia>().ToTable("Materia", "dbo");
        b.Entity<Materia>().Property(x => x.Estado).HasColumnName("activo");
        b.Entity<Curso>().ToTable("Curso", "dbo");
        b.Entity<Turno>().ToTable("Turno", "dbo");
        b.Entity<Paralelo>().ToTable("Paralelo", "dbo");
        b.Entity<Paralelo>().Property(x => x.Letra).HasColumnType("nchar(1)");
        b.Entity<Paralelo>().HasOne(x => x.Turno).WithMany().HasForeignKey(x => x.IdTurno).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Paralelo>().HasOne<Curso>().WithMany().HasForeignKey(x => x.IdCurso).OnDelete(DeleteBehavior.Restrict);
        b.Entity<GestionAcademica>().ToTable("GestionAcademica", "dbo").HasIndex(x => x.Anio).IsUnique();
        b.Entity<GestionAcademica>().Property(x => x.Situacion).HasColumnName("estado").HasMaxLength(20);
        b.Entity<MallaCurricular>().ToTable("MallaCurricular", "dbo").HasIndex(x => new { x.IdGestion, x.IdParalelo }).IsUnique();
        b.Entity<MallaCurricular>().Property(x => x.Situacion).HasColumnName("estado").HasMaxLength(20);
        b.Entity<AsignacionMateria>().ToTable("DetalleMalla", "dbo").HasIndex(x => new { x.IdMalla, x.IdMateria }).IsUnique();
        b.Entity<AsignacionMateria>().Property(x => x.IdAsignacion).HasColumnName("idDetalleMalla");
        b.Entity<AsignacionMateria>().Property(x => x.Estado).HasColumnName("activo");
        b.Entity<AsignacionMateria>().Property(x => x.FechaAsignacion).HasColumnType("date");
        b.Entity<MallaCurricular>().HasOne(x => x.Gestion).WithMany().HasForeignKey(x => x.IdGestion).OnDelete(DeleteBehavior.Restrict);
        b.Entity<MallaCurricular>().HasOne(x => x.Paralelo).WithMany().HasForeignKey(x => x.IdParalelo).OnDelete(DeleteBehavior.Restrict);
        b.Entity<AsignacionMateria>().HasOne(x => x.Malla).WithMany(x => x.Asignaciones).HasForeignKey(x => x.IdMalla).OnDelete(DeleteBehavior.Restrict);
        b.Entity<AsignacionMateria>().HasOne(x => x.Materia).WithMany().HasForeignKey(x => x.IdMateria).OnDelete(DeleteBehavior.Restrict);
    }
}
