using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;

namespace SistemaDeGestionEscolar.Servicios.Asistencia;

public record EstudianteRecurrente(int IdInscripcion, string Nombre, string Curso, int Faltas, int Atrasos);
public record IncidenciaAsistencia(DateOnly Fecha, string Materia, string Estado, TimeOnly? HoraLlegada, string? Observacion);

public class ConsultaRecurrenciasService(GestionEscolarContext db)
{
    internal static IQueryable<AsistenciaEstudiante> Incidencias(GestionEscolarContext db, DateOnly inicio, DateOnly fin) =>
        db.Asistencias.AsNoTracking().Where(a => !a.Justificado
            && (a.Estado == "Falta" || a.Estado == "Atraso")
            && a.SesionClase.Fecha >= inicio && a.SesionClase.Fecha <= fin);

    public Task<List<EstudianteRecurrente>> BuscarAsync(Periodo periodo, string? nivel, int? idCurso, int umbral, CancellationToken ct)
    {
        return Incidencias(db, periodo.FechaInicio, periodo.FechaFin)
            .Where(a => a.Inscripcion.IdGestion == periodo.IdGestion
                && (nivel == null || a.Inscripcion.Paralelo.Curso.Nivel == nivel)
                && (idCurso == null || a.Inscripcion.Paralelo.IdCurso == idCurso))
            .GroupBy(a => new
            {
                a.IdInscripcion,
                a.Inscripcion.Estudiante.Persona.Apellidos,
                a.Inscripcion.Estudiante.Persona.Nombres,
                Curso = a.Inscripcion.Paralelo.Curso.Nombre,
                a.Inscripcion.Paralelo.Letra
            })
            .Select(g => new
            {
                g.Key.IdInscripcion,
                Nombre = g.Key.Apellidos + ", " + g.Key.Nombres,
                Curso = g.Key.Curso + " " + g.Key.Letra,
                Faltas = g.Count(a => a.Estado == "Falta"),
                Atrasos = g.Count(a => a.Estado == "Atraso")
            })
            .Where(e => e.Faltas >= umbral || e.Atrasos >= umbral)
            .OrderBy(e => e.Nombre).ThenBy(e => e.IdInscripcion)
            .Select(e => new EstudianteRecurrente(e.IdInscripcion, e.Nombre, e.Curso, e.Faltas, e.Atrasos)).ToListAsync(ct);
    }

    public Task<List<IncidenciaAsistencia>> DetalleAsync(Periodo periodo, int idInscripcion, CancellationToken ct) =>
        Incidencias(db, periodo.FechaInicio, periodo.FechaFin).Where(a => a.IdInscripcion == idInscripcion)
            .OrderBy(a => a.SesionClase.Fecha).ThenBy(a => a.SesionClase.Bloque.HoraInicio).ThenBy(a => a.IdAsistencia)
            .Select(a => new IncidenciaAsistencia(a.SesionClase.Fecha, a.SesionClase.Bloque.AsignacionDocente.Materia.Nombre,
                a.Estado, a.HoraLlegada, db.Justificaciones.Where(j => j.IdAsistencia == a.IdAsistencia)
                    .OrderByDescending(j => j.FechaRegistro).ThenByDescending(j => j.IdJustificacion)
                    .Select(j => j.Motivo).FirstOrDefault())).ToListAsync(ct);
}
