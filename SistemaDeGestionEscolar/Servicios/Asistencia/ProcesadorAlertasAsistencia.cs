using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Servicios.Asistencia;

public class ProcesadorAlertasAsistencia(IServiceScopeFactory scopes,
    ILogger<ProcesadorAlertasAsistencia> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        using var intervalo = new PeriodicTimer(TimeSpan.FromSeconds(5));
        try
        {
            do
            {
                try
                {
                    await ProcesarLoteAsync(ct);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    log.LogError(ex, "No se pudo procesar la cola de asistencia. Se volverá a intentar.");
                }
            }
            while (await intervalo.WaitForNextTickAsync(ct));
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
    }

    private async Task ProcesarLoteAsync(CancellationToken ct)
    {
        await using var consulta = scopes.CreateAsyncScope();
        var db = consulta.ServiceProvider.GetRequiredService<GestionEscolarContext>();
        var ids = await db.Notificaciones.AsNoTracking()
            .Where(n => n.Tipo == NotificadorFaltasRecurrentes.TipoEvaluacion && n.Canal == "Sistema"
                && n.Estado == "Pendiente" && n.IdReferencia != null)
            .OrderBy(n => n.Intentos).ThenBy(n => n.IdNotificacion)
            .Select(n => n.IdNotificacion).Take(100).ToListAsync(ct);

        foreach (var id in ids)
        {
            try
            {
                await ProcesarAsync(id, ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                log.LogError(ex, "No se pudo evaluar el registro de asistencia en cola {IdNotificacion}.", id);
                await db.Notificaciones.Where(n => n.IdNotificacion == id && n.Estado == "Pendiente")
                    .ExecuteUpdateAsync(s => s.SetProperty(n => n.Intentos, n => n.Intentos + 1), ct);
            }
        }
    }

    private async Task ProcesarAsync(int id, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<GestionEscolarContext>();
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // Serializa la creación de alertas de distintas clases incluso si hay varias instancias de la aplicación.
        await db.Database.ExecuteSqlRawAsync("""
            DECLARE @resultado int;
            EXEC @resultado = sys.sp_getapplock @Resource = 'Asistencia:EvaluarRecurrencias', @LockMode = 'Exclusive',
                @LockOwner = 'Transaction', @LockTimeout = 3000;
            IF @resultado < 0 THROW 51001, 'La cola de asistencia está ocupada.', 1;
            """, ct);

        var item = await db.Notificaciones.SingleOrDefaultAsync(n => n.IdNotificacion == id && n.Estado == "Pendiente", ct);
        if (item?.IdReferencia is not int idSesion) return;

        var servicio = scope.ServiceProvider.GetRequiredService<NotificadorFaltasRecurrentes>();
        await servicio.EvaluarAsync(idSesion, ct);

        item.Estado = "Enviada";
        item.FechaEnvio = scope.ServiceProvider.GetRequiredService<IReloj>().Ahora;
        item.Intentos++;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
