using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace SistemaDeGestionEscolar.Modulos.Malla.Models;
public class Materia
{
    [Key] public int IdMateria { get; set; }
    [Required, MaxLength(80)] public string Nombre { get; set; } = "";
    [MaxLength(250)] public string? Descripcion { get; set; }
    public int CargaHorariaSemanal { get; set; }
    public bool Estado { get; set; } = true;
}
public class Curso
{
    [Key] public int IdCurso { get; set; }
    [Required, MaxLength(60)] public string Nombre { get; set; } = "";
    [Required, MaxLength(20)] public string Nivel { get; set; } = "";
    public bool Activo { get; set; }
}
public class Paralelo
{
    [Key] public int IdParalelo { get; set; }
    public int IdCurso { get; set; }
    public int IdTurno { get; set; }
    public string Letra { get; set; } = "";
    public bool Activo { get; set; }
    public Turno Turno { get; set; } = null!;
    [NotMapped] public string Nombre => $"{Letra} · {(Turno.Nombre == "Manana" ? "Mañana" : Turno.Nombre)}";
}
public class Turno
{
    [Key] public int IdTurno { get; set; }
    public string Nombre { get; set; } = "";
}
public class GestionAcademica
{
    [Key] public int IdGestion { get; set; }
    public int Anio { get; set; }
    public string Situacion { get; set; } = "Planificada";
    [NotMapped] public bool Estado => Situacion is "Planificada" or "EnCurso";
}
public class MallaCurricular
{
    [Key] public int IdMalla { get; set; }
    public int IdGestion { get; set; }
    public int IdParalelo { get; set; }
    public string Situacion { get; set; } = "Vigente";
    [NotMapped] public bool Estado => Situacion != "Cerrada";
    public GestionAcademica Gestion { get; set; } = null!;
    public Paralelo Paralelo { get; set; } = null!;
    public List<AsignacionMateria> Asignaciones { get; set; } = new();
}
public class AsignacionMateria
{
    [Key] public int IdAsignacion { get; set; }
    public int IdMalla { get; set; }
    public int IdMateria { get; set; }
    public int HorasSemanales { get; set; }
    public DateTime FechaAsignacion { get; set; }
    public bool Estado { get; set; } = true;
    public MallaCurricular Malla { get; set; } = null!;
    public Materia Materia { get; set; } = null!;
}
