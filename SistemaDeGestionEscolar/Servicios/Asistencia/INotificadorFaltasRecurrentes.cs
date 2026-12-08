using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Asistencia;

/// <summary>
/// Contrato de UC12 (Notificar faltas o atrasos recurrentes). UC6 lo invoca cuando un estudiante
/// supera el límite mensual de faltas o atrasos sin justificar.
/// </summary>
public interface INotificadorFaltasRecurrentes
{
    Task NotificarAsync(int idInscripcion, int anio, int mes, int faltas, int atrasos, CancellationToken ct = default);
}

/// <summary>
/// IMPLEMENTACIÓN PROVISIONAL de UC12. Santi la reemplaza por la definitiva (correo, contacto pendiente,
/// reintentos...): basta registrar otra clase que implemente <see cref="INotificadorFaltasRecurrentes"/>
/// en Program.cs en lugar de esta.
/// Inserta una Notificacion 'FaltasRecurrentes' (canal Sistema) al tutor de contacto principal y a los
/// Directores, sin repetir si ya existe una del mismo tipo para esa inscripción y período informado.
/// </summary>
public class NotificadorFaltasRecurrentesProvisional(
    GestionEscolarContext db,
    NotificacionService notificaciones) : INotificadorFaltasRecurrentes
{
    public const string Tipo = "FaltasRecurrentes";

    public async Task NotificarAsync(int idInscripcion, int anio, int mes, int faltas, int atrasos, CancellationToken ct = default)
    {
        // El período informado puede ser anterior al día de registro (asistencia tardía autorizada).
        // La fecha de creación sigue siendo la real; la identidad del aviso es inscripción + período.
        _ = new DateOnly(anio, mes, 1);
        var periodo = FormattableString.Invariant($"{mes:00}/{anio:0000}");
        var prefijo = $"Faltas recurrentes ({periodo})";
        var periodoAnterior = $"en {periodo}.";
        var yaNotificado = await db.Notificaciones.AnyAsync(n => n.Tipo == Tipo && n.EntidadReferencia == "Inscripcion"
            && n.IdReferencia == idInscripcion
            && (n.Asunto.StartsWith(prefijo) || n.Mensaje.Contains(periodoAnterior)), ct);
        if (yaNotificado) return;

        var datos = await db.Inscripciones.AsNoTracking().Where(i => i.IdInscripcion == idInscripcion)
            .Select(i => new
            {
                Estudiante = i.Estudiante.Persona.Nombres + " " + i.Estudiante.Persona.Apellidos,
                Curso = i.Paralelo.Curso.Nombre + " " + i.Paralelo.Letra,
                i.IdEstudiante
            }).FirstOrDefaultAsync(ct);
        if (datos is null) return;

        var asunto = $"{prefijo} de {datos.Estudiante}";
        var mensaje = $"{datos.Estudiante} ({datos.Curso}) acumula {faltas} falta(s) y {atrasos} atraso(s) sin justificar " +
                      $"en {periodo}. Comuníquese con dirección.";

        var tutores = await db.EstudiantesTutores.Where(t => t.IdEstudiante == datos.IdEstudiante && t.EsContactoPrincipal)
            .Select(t => t.IdTutor).ToListAsync(ct);
        foreach (var idTutor in tutores)
            notificaciones.Crear(idTutor, Tipo, asunto, mensaje, "Inscripcion", idInscripcion);
        await notificaciones.NotificarDirectoresAsync(Tipo, asunto, mensaje, "Inscripcion", idInscripcion, ct);
        await db.SaveChangesAsync(ct);
    }
}
