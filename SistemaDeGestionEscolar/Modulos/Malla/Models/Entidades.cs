using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace SistemaDeGestionEscolar.Modulos.Malla.Models;

// Integración: los modelos de CU03/CU04 ahora se mapean a las tablas de GestionEscolar3Grupos
// (antes usaban la base de demostración PanitasMallaFabrizioDB). Se conservan los nombres de
// propiedades que usan las páginas; las diferencias con el esquema real están en EscolarContext.

public class Materia
{
    [Key] public int IdMateria { get; set; }
    [Required, MaxLength(100)] public string Nombre { get; set; } = "";
    [MaxLength(255)] public string? Descripcion { get; set; }
    public int CargaHorariaSemanal { get; set; }
    /// <summary>Columna activo.</summary>
    public bool Estado { get; set; } = true;
}

public class Curso
{
    [Key] public int IdCurso { get; set; }
    [Required, MaxLength(80)] public string Nombre { get; set; } = "";
    [Required, MaxLength(60)] public string Nivel { get; set; } = "";
}

/// <summary>En el esquema común el paralelo pertenece a un curso (Paralelo.idCurso) y se identifica por su letra.</summary>
public class Paralelo
{
    [Key] public int IdParalelo { get; set; }
    public int IdCurso { get; set; }
    public string Letra { get; set; } = "";
    public bool Activo { get; set; } = true;
    [NotMapped] public string Nombre => "Paralelo " + Letra.Trim();
}

public class GestionAcademica
{
    [Key] public int IdGestion { get; set; }
    public int Anio { get; set; }
    /// <summary>Columna estado: Planificada, EnCurso o Cerrada.</summary>
    public string EstadoTexto { get; set; } = "Planificada";
    /// <summary>La malla de una gestión cerrada solo se consulta.</summary>
    [NotMapped] public bool Estado => EstadoTexto != "Cerrada";
}

/// <summary>Tabla MallaCurricular: una malla por gestión y paralelo (UQ_Malla).</summary>
public class MallaCurricular
{
    [Key] public int IdMalla { get; set; }
    public int IdGestion { get; set; }
    public int IdParalelo { get; set; }
    /// <summary>Columna estado: Borrador, Vigente o Cerrada.</summary>
    public string EstadoTexto { get; set; } = "Vigente";
    /// <summary>El curso sale del paralelo; se guarda solo para el formulario.</summary>
    [NotMapped] public int IdCurso { get; set; }
    [NotMapped] public bool Estado => EstadoTexto != "Cerrada";
    public GestionAcademica Gestion { get; set; } = null!;
    public Paralelo Paralelo { get; set; } = null!;
    public List<AsignacionMateria> Asignaciones { get; set; } = new();
}

/// <summary>Tabla DetalleMalla: materias asignadas a la malla.</summary>
public class AsignacionMateria
{
    [Key] public int IdAsignacion { get; set; }
    public int IdMalla { get; set; }
    public int IdMateria { get; set; }
    public int HorasSemanales { get; set; }
    public DateTime FechaAsignacion { get; set; }
    /// <summary>Columna activo.</summary>
    public bool Estado { get; set; } = true;
    public MallaCurricular Malla { get; set; } = null!;
    public Materia Materia { get; set; } = null!;
}
