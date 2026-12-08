using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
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
/// Publica un aviso interno 'FaltasRecurrentes' para el tutor de contacto principal y los Directores.
/// Coordina las solicitudes concurrentes por inscripción y período mediante un bloqueo transaccional.
/// La entrega corresponde al centro personal de notificaciones (canal Sistema).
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
        // El bloqueo pertenece a la transacción y coordina también otras instancias del servidor.
        await using var propia = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(ct) : null;
        await using var comando = db.Database.GetDbConnection().CreateCommand();
        comando.Transaction = db.Database.CurrentTransaction!.GetDbTransaction();
        comando.CommandText = """
            DECLARE @resultado int;
            EXEC @resultado = sys.sp_getapplock @Resource = @recurso,
                @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 15000;
            SELECT @resultado;
            """;
        var recurso = comando.CreateParameter();
        recurso.ParameterName = "@recurso";
        recurso.Value = FormattableString.Invariant($"Asistencia.Faltas.{idInscripcion}.{anio}.{mes}");
        comando.Parameters.Add(recurso);
        var bloqueo = Convert.ToInt32(await comando.ExecuteScalarAsync(ct));
        if (bloqueo < 0)
        {
            ct.ThrowIfCancellationRequested();
            throw new InvalidOperationException("No se pudo reservar el aviso mensual. Reintente la operación.");
        }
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
        foreach (var aviso in db.ChangeTracker.Entries<Notificacion>()
            .Where(e => e.State == EntityState.Added && e.Entity.Tipo == Tipo
                && e.Entity.IdReferencia == idInscripcion).Select(e => e.Entity))
        {
            // La entrega interna se confirma junto al registro; no implica envío por correo.
            aviso.Estado = "Enviada";
            aviso.FechaEnvio = aviso.FechaCreacion;
            aviso.Intentos = 1;
        }
        await db.SaveChangesAsync(ct);
        if (propia is not null) await propia.CommitAsync(ct);
    }
}
