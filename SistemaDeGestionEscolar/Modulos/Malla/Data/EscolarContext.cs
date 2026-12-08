using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Modulos.Malla.Models;

namespace SistemaDeGestionEscolar.Modulos.Malla.Data;

/// <summary>
/// Contexto de CU03/CU04 sobre la base común GestionEscolar3Grupos (ConnectionStrings:GestionEscolar).
/// Sin migraciones ni EnsureCreated: el esquema lo crea database/01_GestionEscolar_3Grupos_SQLServer.sql.
/// </summary>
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
        b.Entity<Materia>(e =>
        {
            e.ToTable("Materia");
            e.Property(x => x.Estado).HasColumnName("activo");
        });
        b.Entity<Curso>().ToTable("Curso");
        b.Entity<Paralelo>(e =>
        {
            e.ToTable("Paralelo");
            e.Property(x => x.Letra).HasColumnType("nchar(1)");
        });
        b.Entity<GestionAcademica>(e =>
        {
            e.ToTable("GestionAcademica");
            e.Property(x => x.EstadoTexto).HasColumnName("estado");
        });
        b.Entity<MallaCurricular>(e =>
        {
            e.ToTable("MallaCurricular");
            e.Property(x => x.EstadoTexto).HasColumnName("estado");
            e.HasOne(x => x.Gestion).WithMany().HasForeignKey(x => x.IdGestion).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Paralelo).WithMany().HasForeignKey(x => x.IdParalelo).OnDelete(DeleteBehavior.Restrict);
        });
        b.Entity<AsignacionMateria>(e =>
        {
            e.ToTable("DetalleMalla");
            e.Property(x => x.IdAsignacion).HasColumnName("idDetalleMalla");
            e.Property(x => x.Estado).HasColumnName("activo");
            e.Property(x => x.FechaAsignacion).HasColumnType("date");
            e.HasOne(x => x.Malla).WithMany(x => x.Asignaciones).HasForeignKey(x => x.IdMalla).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Materia).WithMany().HasForeignKey(x => x.IdMateria).OnDelete(DeleteBehavior.Restrict);
        });

        // Las columnas del script están en camelCase (idMalla, fechaAsignacion...).
        foreach (var entidad in b.Model.GetEntityTypes())
            foreach (var propiedad in entidad.GetProperties())
                if (propiedad.GetColumnName() == propiedad.Name)
                    propiedad.SetColumnName(char.ToLowerInvariant(propiedad.Name[0]) + propiedad.Name[1..]);
    }
}
