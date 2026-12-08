using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Servicios.Consultas;

namespace SistemaDeGestionEscolar.Pages.Director;

/// <summary>
/// CU09 - Consultar Estudiantes Inscritos (Club Panitas, César Aliaga). VistaConsultaEstudiantes.
/// La carpeta /Director ya exige la política Director (Program.cs); el servicio vuelve a verificar el rol.
/// Los filtros viajan por GET para que la búsqueda se pueda recargar y compartir.
/// </summary>
[Authorize(Policy = "AdministrarCatalogoAcademico")]
public class EstudiantesInscritosModel(ConsultaEstudiantesInscritosService consulta, ILogger<EstudiantesInscritosModel> logger)
    : PageModel
{
    [BindProperty(SupportsGet = true)] public int? Gestion { get; set; }
    [BindProperty(SupportsGet = true)] public int? Curso { get; set; }
    [BindProperty(SupportsGet = true)] public int? Paralelo { get; set; }
    [BindProperty(SupportsGet = true)] public string? Estado { get; set; }
    [BindProperty(SupportsGet = true)] public string? Texto { get; set; }
    [BindProperty(SupportsGet = true)] public int Pagina { get; set; } = 1;

    /// <summary>true solo cuando se pulsa btnBuscar; al cambiar de curso solo se recargan los paralelos.</summary>
    [BindProperty(SupportsGet = true)] public bool Buscar { get; set; }

    public string? MensajeError { get; private set; }

    public List<OpcionGestion> Gestiones { get; private set; } = [];
    public List<ItemSeleccion> Cursos { get; private set; } = [];
    public List<ItemSeleccion> Paralelos { get; private set; } = [];
    public ResultadoEstudiantesInscritos? Resultado { get; private set; }

    public int? AnioSeleccionado => Gestiones.FirstOrDefault(g => g.Id == Gestion)?.Anio;

    /// <summary>Parámetros de la búsqueda actual con otra página (enlaces Anterior / Siguiente).</summary>
    public Dictionary<string, string> RutaPagina(int pagina)
    {
        var ruta = new Dictionary<string, string> { ["Buscar"] = "true", ["Pagina"] = pagina.ToString() };
        if (Gestion is int gestion) ruta["Gestion"] = gestion.ToString();
        if (Curso is int curso) ruta["Curso"] = curso.ToString();
        if (Paralelo is int paralelo) ruta["Paralelo"] = paralelo.ToString();
        if (!string.IsNullOrWhiteSpace(Estado)) ruta["Estado"] = Estado;
        if (!string.IsNullOrWhiteSpace(Texto)) ruta["Texto"] = Texto.Trim();
        return ruta;
    }

    public async Task OnGetAsync(CancellationToken ct)
    {
        Estado = string.IsNullOrWhiteSpace(Estado) ? ConsultaEstudiantesInscritosService.EstadoPorDefecto : Estado.Trim();
        try
        {
            {
                // cargarFiltros()
                Gestiones = await consulta.GestionesAsync(ct);
                Cursos = await consulta.CursosAsync(ct);
                if (Gestiones.Count == 0)
                    throw new ErrorConsultaInscripciones("No hay gestiones académicas registradas.");

                if (!ModelState.IsValid)
                    throw new ErrorConsultaInscripciones("Algunos filtros recibidos no son válidos. Corríjalos y vuelva a buscar.");

                // Primera visita: se propone la gestión en curso (o la más reciente).
                if (Gestion is null && !Buscar)
                    Gestion = (Gestiones.FirstOrDefault(g => g.EnCurso) ?? Gestiones[0]).Id;

                if (Curso is int idCurso)
                    Paralelos = await consulta.ParalelosAsync(idCurso, ct);

                if (!Buscar) return;

                // obtenerFiltros() + buscarEstudiantesInscritos()
                if (Gestion is not int idGestion)
                    throw new ErrorConsultaInscripciones("Seleccione la gestión académica para buscar.");
                Resultado = await consulta.BuscarAsync(
                    new FiltroEstudiantesInscritos(idGestion, Curso, Paralelo, Estado, Texto, Pagina), ct);
            }
        }
        catch (ErrorConsultaInscripciones ex)
        {
            MensajeError = ex.Message;
        }
        catch (Exception ex) when (ex is DbException or TimeoutException)
        {
            logger.LogError(ex, "Error al consultar estudiantes inscritos (CU09)");
            MensajeError = "No se pudo consultar la base de datos. Vuelva a intentar en unos momentos.";
        }
    }
}
