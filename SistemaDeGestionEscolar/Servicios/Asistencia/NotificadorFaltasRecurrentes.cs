using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Asistencia;

public class NotificadorFaltasRecurrentes(GestionEscolarContext db, NotificacionService notificaciones, IReloj reloj)
{
    internal const string Tipo = "FaltasRecurrentes";
    internal const string TipoEvaluacion = "EvaluarFaltasRecurrentes";

    public void EncolarEvaluacion(int idSesion)
    {
        db.Notificaciones.Add(new Notificacion
        {
            Tipo = TipoEvaluacion, Canal = "Sistema", Estado = "Pendiente", FechaCreacion = reloj.Ahora,
            Asunto = "Evaluación de asistencia", Mensaje = "Evaluar los límites mensuales de la sesión.",
            EntidadReferencia = "SesionClase", IdReferencia = idSesion
        });
    }

    internal async Task EvaluarAsync(int idSesion, CancellationToken ct)
    {
        var sesion = await db.SesionesClase.AsNoTracking().Where(s => s.IdSesionClase == idSesion)
            .Select(s => new { s.Fecha, s.Bloque.AsignacionDocente.IdGestion }).SingleOrDefaultAsync(ct);
        if (sesion is null) return;

        var limites = await db.ParametrosAsistencia.AsNoTracking().SingleOrDefaultAsync(p => p.IdGestion == sesion.IdGestion, ct);
        if (limites is null) return;

        var inicio = new DateOnly(sesion.Fecha.Year, sesion.Fecha.Month, 1);
        var fin = inicio.AddMonths(1).AddDays(-1);
        var inscritos = db.Asistencias.Where(a => a.IdSesionClase == idSesion).Select(a => a.IdInscripcion);
        var incidencias = await ConsultaRecurrenciasService.Incidencias(db, inicio, fin)
            .Where(a => inscritos.Contains(a.IdInscripcion))
            .OrderBy(a => a.SesionClase.Fecha)
            .Select(a => new
            {
                a.IdInscripcion, a.Inscripcion.IdEstudiante, a.Estado, a.SesionClase.Fecha,
                Nombre = a.Inscripcion.Estudiante.Persona.Nombres + " " + a.Inscripcion.Estudiante.Persona.Apellidos,
                Curso = a.Inscripcion.Paralelo.Curso.Nombre + " " + a.Inscripcion.Paralelo.Letra
            }).ToListAsync(ct);

        foreach (var grupo in incidencias.GroupBy(a => new { a.IdInscripcion, a.IdEstudiante, a.Nombre, a.Curso, a.Estado }))
        {
            var datos = grupo.Key;
            var limite = datos.Estado == "Falta" ? limites.MaxFaltasMes : limites.MaxAtrasosMes;
            var cantidad = grupo.Count();
            if (cantidad <= limite) continue;

            var clase = datos.Estado == "Falta" ? "faltas" : "atrasos";
            var referencia = FormattableString.Invariant($"Inscripcion:{inicio:yyyy-MM}:{datos.Estado}");
            var dias = string.Join(", ", grupo.GroupBy(x => x.Fecha).Select(g =>
                g.Count() == 1 ? $"{g.Key.Day:00}" : $"{g.Key.Day:00} (×{g.Count()})"));
            var asunto = Formato.Recortar($"Aviso de {clase} recurrentes de {datos.Nombre}", 150);
            var mensaje = Formato.Recortar($"{datos.Nombre} ({datos.Curso}) registra {cantidad} {clase} sin justificar en " +
                $"{inicio.Month:00}/{inicio.Year} (máximo: {limite}). Días con incidencias: {dias}.", 1000);

            await CrearAlertasAsync(datos.IdInscripcion, datos.IdEstudiante, referencia, asunto, mensaje, ct);
        }
    }

    private async Task CrearAlertasAsync(int idInscripcion, int idEstudiante, string referencia,
        string asunto, string mensaje, CancellationToken ct)
    {
        var existentes = await db.Notificaciones.AsNoTracking().Where(n => n.Tipo == Tipo && n.IdReferencia == idInscripcion
            && n.EntidadReferencia == referencia && n.Canal == "Sistema" && n.IdPersonaDestino != null)
            .Select(n => n.IdPersonaDestino!.Value).ToHashSetAsync(ct);

        var tutores = await db.EstudiantesTutores.AsNoTracking().Where(t => t.IdEstudiante == idEstudiante
            && t.Tutor.Persona.Activo && (t.EsContactoPrincipal || t.EsTutorLegal))
            .Select(t => new { t.IdTutor, t.EsContactoPrincipal }).ToListAsync(ct);
        var hayContactoPrincipal = tutores.Any(t => t.EsContactoPrincipal);
        var contactos = tutores.Where(t => !hayContactoPrincipal || t.EsContactoPrincipal).Select(t => t.IdTutor);

        foreach (var contacto in contactos)
        {
            if (existentes.Add(contacto))
                notificaciones.Crear(contacto, Tipo, asunto, mensaje, referencia, idInscripcion);
        }

        foreach (var director in await notificaciones.PersonasDirectoresAsync(ct))
        {
            if (!existentes.Add(director)) continue;
            var aviso = tutores.Count == 0 ? mensaje + " El estudiante no tiene un contacto familiar activo." : mensaje;
            notificaciones.Crear(director, Tipo, asunto, aviso, referencia, idInscripcion);
        }
    }
}
