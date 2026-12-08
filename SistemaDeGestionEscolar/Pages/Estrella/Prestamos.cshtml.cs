using System.Data;
using Estrella.Application.Gestion;
using Estrella.Infrastructure.Datos;
using Estrella.Infrastructure.Datos.Entidades;
using Estrella.Web.Seguridad;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace Estrella.Web.Pages.Estrella;

public sealed class PrestamosModel(EstrellaContext db, RelojEscolar reloj) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Buscar { get; set; }
    [BindProperty(SupportsGet = true)] public string? Estado { get; set; }
    public List<Prestamo> Filas { get; private set; } = [];
    public List<Solicitud> Aprobadas { get; private set; } = [];
    public Solicitud? Seleccion { get; private set; }
    public Prestamo? Detalle { get; private set; }
    public List<Ejemplar> Unidades { get; private set; } = [];
    private HashSet<int> Vencidos { get; set; } = [];
    public string EstadoVisible(Prestamo prestamo) => Vencidos.Contains(prestamo.IdPrestamo) ? "Vencido" : prestamo.Estado;

    public async Task OnGetAsync(int? solicitud, int? prestamo, CancellationToken ct)
    {
        var ahora = reloj.Ahora;
        var vencidos = db.Prestamo.Where(p => p.FechaDevolucionPrevista < ahora
            && db.Pendientes().Any(d => d.IdPrestamo == p.IdPrestamo)).Select(p => p.IdPrestamo);
        Vencidos = (await vencidos.ToListAsync(ct)).ToHashSet();
        var consulta = db.Prestamo.AsNoTracking().Include(p => p.IdPersonaPrestatarioNavigation).AsQueryable();
        if (Estado == "Vencido") consulta = consulta.Where(p => vencidos.Contains(p.IdPrestamo));
        else if (!string.IsNullOrWhiteSpace(Estado))
            consulta = consulta.Where(p => p.Estado == Estado && !vencidos.Contains(p.IdPrestamo));
        if (!string.IsNullOrWhiteSpace(Buscar))
        {
            var texto = Buscar.Trim();
            int.TryParse(texto, out var numero);
            consulta = consulta.Where(p => p.IdPrestamo == numero ||
                (p.IdPersonaPrestatarioNavigation.Nombres + " " + p.IdPersonaPrestatarioNavigation.Apellidos).Contains(texto) ||
                p.DetallePrestamo.Any(d => d.IdEjemplarNavigation.CodigoInventario.Contains(texto) ||
                    d.IdEjemplarNavigation.IdRecursoNavigation.Nombre.Contains(texto)));
        }
        Filas = await consulta.OrderByDescending(p => p.IdPrestamo).ToListAsync(ct);
        Aprobadas = await db.Solicitud.AsNoTracking().Include(s => s.IdRecursoNavigation)
            .Include(s => s.IdPersonaSolicitanteNavigation).Where(s => s.Estado == "Aprobada" && s.Prestamo == null)
            .OrderBy(s => s.FechaInicioUso).ToListAsync(ct);
        Seleccion = Aprobadas.Find(s => s.IdSolicitud == solicitud);
        if (Seleccion != null)
            Unidades = await db.Ejemplar.AsNoTracking().Where(e => e.IdRecurso == Seleccion.IdRecurso && e.Estado == "Disponible")
                .OrderBy(e => e.CodigoInventario).ToListAsync(ct);
        if (prestamo.HasValue)
            Detalle = await db.Prestamo.AsNoTracking().Include(p => p.IdPersonaPrestatarioNavigation)
                .Include(p => p.DetallePrestamo).ThenInclude(d => d.IdEjemplarNavigation).ThenInclude(e => e.IdRecursoNavigation)
                .SingleOrDefaultAsync(p => p.IdPrestamo == prestamo, ct);
    }

    public async Task<IActionResult> OnPostEntregarAsync(int solicitud, int[] ejemplares, CancellationToken ct)
    {
        if (!User.IsInRole("Bibliotecario") || SesionCookie.PersonaDe(User) is not int responsable) return Forbid();
        try
        {
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var s = await db.Solicitud.Include(s => s.IdRecursoNavigation).SingleOrDefaultAsync(s => s.IdSolicitud == solicitud, ct);
            if (s == null || s.Estado != "Aprobada") return Aviso("La solicitud debe estar aprobada.", solicitud);
            var previo = await db.Prestamo.Include(p => p.DetallePrestamo).SingleOrDefaultAsync(p => p.IdSolicitud == solicitud, ct);
            if (previo != null)
            {
                if (!previo.DetallePrestamo.Select(d => d.IdEjemplar).Order().SequenceEqual(ejemplares.Order()))
                    return Aviso("La entrega ya existe con otros ejemplares.", solicitud);
                return RedirectToPage(new { prestamo = previo.IdPrestamo });
            }
            var ahora = reloj.Ahora;
            if (ahora < s.FechaInicioUso || ahora >= s.FechaFinSolicitada)
                return Aviso("La entrega debe realizarse dentro del período aprobado.", solicitud);
            if (ejemplares.Length == 0 || ejemplares.Length != s.CantidadAprobada || ejemplares.Distinct().Count() != ejemplares.Length)
                return Aviso("Selecciona exactamente la cantidad aprobada, sin repetir ejemplares.", solicitud);
            if (await db.Restriccion.AnyAsync(r => r.IdPersona == s.IdPersonaSolicitante && r.Estado == "Vigente" &&
                r.FechaInicio < s.FechaFinSolicitada && (r.FechaFin == null || r.FechaFin > ahora), ct))
                return Aviso("El beneficiario tiene una restricción para este período.", solicitud);
            var disponibles = await db.Ejemplar.Where(e => e.IdRecurso == s.IdRecurso && e.Estado == "Disponible").ToListAsync(ct);
            var seleccionados = disponibles.Where(e => ejemplares.Contains(e.IdEjemplar)).ToList();
            if (s.IdRecursoNavigation.Estado == "Baja" || seleccionados.Count != ejemplares.Length)
                return Aviso("La disponibilidad cambió. Revisa los códigos de inventario.", solicitud);
            var reservas = await db.Solicitud.Where(r => r.IdSolicitud != solicitud && r.IdRecurso == s.IdRecurso &&
                r.Estado == "Aprobada" && r.Prestamo == null && r.FechaInicioUso < s.FechaFinSolicitada && r.FechaFinSolicitada > ahora)
                .Select(r => new { r.FechaInicioUso, r.FechaFinSolicitada, Cantidad = r.CantidadAprobada ?? r.CantidadSolicitada }).ToListAsync(ct);
            var eventos = new SortedDictionary<DateTime, long>();
            foreach (var reserva in reservas)
            {
                var inicio = reserva.FechaInicioUso < ahora ? ahora : reserva.FechaInicioUso;
                eventos[inicio] = eventos.GetValueOrDefault(inicio) + reserva.Cantidad;
                eventos[reserva.FechaFinSolicitada] = eventos.GetValueOrDefault(reserva.FechaFinSolicitada) - reserva.Cantidad;
            }
            long ocupados = seleccionados.Count;
            foreach (var cambio in eventos.Values)
            {
                ocupados += cambio;
                if (ocupados > disponibles.Count) return Aviso("Hay unidades comprometidas en otra reserva.", solicitud);
            }
            var prestamo = new Prestamo { IdSolicitud = solicitud, IdPersonaPrestatario = s.IdPersonaSolicitante,
                IdPersonalEntrega = responsable, FechaPrestamo = ahora, FechaDevolucionPrevista = s.FechaFinSolicitada, Estado = "Prestado" };
            foreach (var ejemplar in seleccionados)
            {
                ejemplar.Estado = "Prestado";
                prestamo.DetallePrestamo.Add(new DetallePrestamo { IdEjemplar = ejemplar.IdEjemplar });
            }
            db.Prestamo.Add(prestamo);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            TempData["Entrega"] = "Entrega registrada.";
            return RedirectToPage(new { prestamo = prestamo.IdPrestamo });
        }
        catch (Exception ex) when (ex.GetBaseException() is SqlException { Number: 1205 or 2601 or 2627 })
        {
            return Aviso("Otra operación actualizó la entrega. Consulta el listado antes de reintentar.", solicitud);
        }
    }

    private IActionResult Aviso(string texto, int solicitud)
    {
        TempData["Entrega"] = texto;
        return RedirectToPage(new { solicitud });
    }
}

