namespace SistemaDeGestionEscolar.Datos.Entidades;

/// <summary>
/// Fila de la vista vw_EstudiantesInscritos (CU09 - Consultar Estudiantes Inscritos, Club Panitas).
/// Entidad de solo lectura y sin clave: se mapea con HasNoKey + ToView en ConsultaInscripcionesContext.
/// Las columnas de la vista se resuelven con la regla camelCase del contexto
/// (Anio -> anio, EstadoInscripcion -> estadoInscripcion, IdEstudiante -> idEstudiante...).
/// La vista incluye inscripciones de todos los estados (Pendiente, Activa, Anulada, Retirada).
/// </summary>
public class EstudianteInscrito
{
    public int Anio { get; set; }
    public string Curso { get; set; } = string.Empty;
    public string Paralelo { get; set; } = string.Empty;
    public string Turno { get; set; } = string.Empty;
    public string CodigoRude { get; set; } = string.Empty;
    public string Ci { get; set; } = string.Empty;
    public string Apellidos { get; set; } = string.Empty;
    public string Nombres { get; set; } = string.Empty;
    public int IdInscripcion { get; set; }
    public string EstadoInscripcion { get; set; } = string.Empty;
    public int IdGestion { get; set; }
    public int IdCurso { get; set; }
    public int IdParalelo { get; set; }
    public int IdEstudiante { get; set; }
}
