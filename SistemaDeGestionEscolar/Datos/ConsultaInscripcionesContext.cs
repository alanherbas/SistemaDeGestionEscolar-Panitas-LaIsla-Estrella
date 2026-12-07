using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos.Entidades;

namespace SistemaDeGestionEscolar.Datos;

/// <summary>Lectura de CU09 sobre el esquema compartido, sin creación ni migraciones de base de datos.</summary>
public sealed class ConsultaInscripcionesContext(DbContextOptions<ConsultaInscripcionesContext> options) : DbContext(options)
{
    public DbSet<EstudianteInscrito> EstudiantesInscritos => Set<EstudianteInscrito>();
    public DbSet<GestionAcademica> Gestiones => Set<GestionAcademica>();
    public DbSet<Curso> Cursos => Set<Curso>();
    public DbSet<Paralelo> Paralelos => Set<Paralelo>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<EstudianteInscrito>().HasNoKey().ToView("vw_EstudiantesInscritos", "dbo");
        b.Entity<GestionAcademica>().ToTable("GestionAcademica", "dbo").HasKey(x => x.IdGestion);
        b.Entity<Curso>().ToTable("Curso", "dbo").HasKey(x => x.IdCurso);
        b.Entity<Paralelo>().ToTable("Paralelo", "dbo").HasKey(x => x.IdParalelo);
        b.Entity<Turno>().ToTable("Turno", "dbo").HasKey(x => x.IdTurno);
        b.Entity<Paralelo>().HasOne(x => x.Curso).WithMany().HasForeignKey(x => x.IdCurso);
        b.Entity<Paralelo>().HasOne(x => x.Turno).WithMany().HasForeignKey(x => x.IdTurno);
        foreach (var entity in b.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties())
                property.SetColumnName(char.ToLowerInvariant(property.Name[0]) + property.Name[1..]);
    }
}
