using System.ComponentModel.DataAnnotations;
using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Servicios.Asistencia;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.Pages.Director;

public class RecurrenciasModel(GestionEscolarContext db, ConsultaRecurrenciasService servicio, IReloj reloj,
    ILogger<RecurrenciasModel> log) : PaginaBase
{
    [BindProperty(SupportsGet = true)] public int? IdPeriodo { get; set; }
    [BindProperty(SupportsGet = true)] public string? Nivel { get; set; }
    [BindProperty(SupportsGet = true)] public int? IdCurso { get; set; }
    [BindProperty(SupportsGet = true), Range(1, int.MaxValue, ErrorMessage = "El umbral debe ser mayor a cero.")]
    public int? Umbral { get; set; }

    public List<SelectListItem> Periodos { get; private set; } = [];
    public List<SelectListItem> Niveles { get; private set; } = [];
    public List<SelectListItem> Cursos { get; private set; } = [];
    public List<EstudianteRecurrente>? Resultados { get; private set; }
    public EstudianteRecurrente? Seleccionado { get; private set; }
    public List<IncidenciaAsistencia> Detalle { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(bool buscar, int? idInscripcion, CancellationToken ct)
    {
        try
        {
            var periodos = await db.Periodos.AsNoTracking().OrderByDescending(p => p.FechaInicio).ToListAsync(ct);
            Periodos = periodos.Select(p => new SelectListItem($"{p.Nombre} · {p.FechaInicio.Year}", p.IdPeriodo.ToString())).ToList();
            var cursos = await db.Cursos.AsNoTracking().OrderBy(c => c.Nivel).ThenBy(c => c.Grado).ThenBy(c => c.Nombre).ToListAsync(ct);
            Niveles = cursos.Select(c => c.Nivel).Distinct().Select(n => new SelectListItem(n, n)).ToList();
            Cursos = cursos.Select(c => new SelectListItem(c.Nombre, c.IdCurso.ToString())).ToList();
            if (!buscar)
            {
                IdPeriodo ??= (periodos.Find(p => p.FechaInicio <= reloj.Hoy) ?? periodos.FirstOrDefault())?.IdPeriodo;
                return Page();
            }

            var periodo = periodos.Find(p => p.IdPeriodo == IdPeriodo);
            if (periodo is null) ModelState.AddModelError(nameof(IdPeriodo), "Seleccione un periodo válido.");
            if (Umbral is null) ModelState.AddModelError(nameof(Umbral), "El umbral debe ser mayor a cero.");
            if (Nivel is not null && !Niveles.Any(n => n.Value == Nivel))
                ModelState.AddModelError(nameof(Nivel), "Seleccione un nivel válido.");
            if (IdCurso is int curso && !cursos.Any(c => c.IdCurso == curso && (Nivel == null || c.Nivel == Nivel)))
                ModelState.AddModelError(nameof(IdCurso), "Seleccione un curso del nivel indicado.");
            if (!ModelState.IsValid || periodo is null || Umbral is null) return Page();

            Resultados = await servicio.BuscarAsync(periodo, Nivel, IdCurso, Umbral.Value, ct);
            if (idInscripcion is int id)
            {
                Seleccionado = Resultados.Find(e => e.IdInscripcion == id);
                if (Seleccionado is null) MensajeError = "El estudiante ya no figura en los resultados de esta búsqueda.";
                else Detalle = await servicio.DetalleAsync(periodo, id, ct);
            }
        }
        catch (Exception ex) when (ex is DbException or TimeoutException)
        {
            log.LogWarning(ex, "Error de conexión al consultar recurrencias.");
            Seleccionado = null;
            if (Resultados is null)
            {
                ModelState.Clear();
                IdPeriodo = null;
                Nivel = null;
                IdCurso = null;
                Umbral = null;
                MensajeError = "No se pudo conectar con la base de datos. Vuelva a abrir la consulta.";
            }
            else MensajeError = "No se pudo cargar el detalle cronológico. La lista sigue disponible.";
        }
        return Page();
    }
}
