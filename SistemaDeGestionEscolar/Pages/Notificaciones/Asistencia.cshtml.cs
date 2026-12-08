using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Asistencia;

namespace SistemaDeGestionEscolar.Pages.Notificaciones;

public class AsistenciaModel(GestionEscolarContext db, UsuarioActual usuario) : PageModel
{
    private const int TamanoPagina = 25;
    public List<Notificacion> Alertas { get; private set; } = [];
    public int Pagina { get; private set; }
    public bool HaySiguiente { get; private set; }

    public async Task<IActionResult> OnGetAsync(int pagina = 1, CancellationToken ct = default)
    {
        if (usuario.IdPersona is not int idPersona) return Forbid();
        if (pagina < 1 || pagina > int.MaxValue / TamanoPagina) return BadRequest();
        Pagina = pagina;
        Alertas = await db.Notificaciones.AsNoTracking().Where(n => n.IdPersonaDestino == idPersona
            && n.Tipo == NotificadorFaltasRecurrentes.Tipo && n.Canal == "Sistema")
            .OrderByDescending(n => n.FechaCreacion).ThenByDescending(n => n.IdNotificacion)
            .Skip((pagina - 1) * TamanoPagina).Take(TamanoPagina + 1).ToListAsync(ct);
        HaySiguiente = Alertas.Count > TamanoPagina;
        if (HaySiguiente) Alertas.RemoveAt(TamanoPagina);
        return Page();
    }
}
