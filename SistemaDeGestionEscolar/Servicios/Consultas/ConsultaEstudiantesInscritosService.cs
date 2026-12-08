using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;

namespace SistemaDeGestionEscolar.Servicios.Consultas;

/// <summary>Gestión académica que se ofrece en el filtro (la más reciente primero).</summary>
public record OpcionGestion(int Id, int Anio, string Estado)
{
    public bool EnCurso => Estado == "EnCurso";
    public string Texto => EnCurso ? $"{Anio} (en curso)" : Anio.ToString();
}

/// <summary>Filtros de CU09. La gestión es obligatoria; los demás son opcionales y se combinan.</summary>
public record FiltroEstudiantesInscritos(int IdGestion, int? IdCurso, int? IdParalelo, string? Estado, string? Texto, int Pagina = 1);

/// <summary>Una fila de la tabla de resultados (tblListaEstudiantes).</summary>
public record FilaEstudianteInscrito(int IdInscripcion, string CodigoRude, string Ci, string Apellidos, string Nombres,
    string Curso, string Paralelo, string Turno, string Estado)
{
    public string ApellidosNombres => $"{Apellidos}, {Nombres}";
}

/// <summary>Conteo por estado con los mismos filtros académicos (sin aplicar el filtro de estado).</summary>
public record ResumenInscripciones(int Total, int Activas, int Pendientes, int RetiradasOAnuladas);

/// <summary>Una página de resultados: filas mostradas, total de coincidencias y datos de paginación.</summary>
public record ResultadoEstudiantesInscritos(List<FilaEstudianteInscrito> Filas, int Total, int Pagina, int TamanoPagina,
    ResumenInscripciones Resumen)
{
    public int TotalPaginas => Total == 0 ? 1 : (Total + TamanoPagina - 1) / TamanoPagina;
    public int Desde => Total == 0 ? 0 : (Pagina - 1) * TamanoPagina + 1;
    public int Hasta => (Pagina - 1) * TamanoPagina + Filas.Count;
    public bool HayAnterior => Pagina > 1;
    public bool HaySiguiente => Pagina < TotalPaginas;
}

/// <summary>
/// CU09 - Consultar Estudiantes Inscritos (Club Panitas, César Aliaga).
/// Actor: Directora General (rol Director), según el diagrama de casos de uso del análisis de requerimientos.
/// Lee la vista vw_EstudiantesInscritos sin seguimiento de cambios; todos los filtros se ejecutan en SQL Server.
/// Utiliza la conexión GestionEscolar compartida por los m?dulos de Panitas.
/// </summary>
public class ConsultaEstudiantesInscritosService(ConsultaInscripcionesContext db, IHttpContextAccessor acceso)
{
    public const int TamanoPagina = 25;
    public const int LargoMaximoTexto = 80;
    public const string EstadoPorDefecto = "Activa";
    public const string EstadoTodos = "Todos";

    /// <summary>Estados del CHECK de Inscripcion.estado en el script SQL, en el orden del filtro.</summary>
    public static readonly string[] Estados = ["Activa", "Pendiente", "Retirada", "Anulada"];

    /// <summary>cmbFiltroGestion: todas las gestiones, la más reciente primero.</summary>
    public async Task<List<OpcionGestion>> GestionesAsync(CancellationToken ct)
    {
        ExigirDirector();
        return await db.Gestiones.AsNoTracking()
            .OrderByDescending(g => g.Anio)
            .Select(g => new OpcionGestion(g.IdGestion, g.Anio, g.Estado))
            .ToListAsync(ct);
    }

    /// <summary>cmbFiltroCurso: cursos ordenados por nivel (Inicial, Primaria, Secundaria) y grado.</summary>
    public async Task<List<ItemSeleccion>> CursosAsync(CancellationToken ct)
    {
        ExigirDirector();
        var cursos = await db.Cursos.AsNoTracking()
            .OrderBy(c => c.Nivel).ThenBy(c => c.Grado)
            .Select(c => new { c.IdCurso, c.Nombre, c.Activo })
            .ToListAsync(ct);
        return cursos.Select(c => new ItemSeleccion(c.IdCurso, c.Activo ? c.Nombre : $"{c.Nombre} (inactivo)")).ToList();
    }

    /// <summary>cmbFiltroParalelo: solo los paralelos del curso elegido (coherencia curso-paralelo).</summary>
    public async Task<List<ItemSeleccion>> ParalelosAsync(int idCurso, CancellationToken ct)
    {
        ExigirDirector();
        var paralelos = await db.Paralelos.AsNoTracking()
            .Where(p => p.IdCurso == idCurso)
            .OrderBy(p => p.Letra).ThenBy(p => p.IdTurno)
            .Select(p => new { p.IdParalelo, p.Letra, Turno = p.Turno.Nombre, p.Activo })
            .ToListAsync(ct);
        return paralelos.Select(p => new ItemSeleccion(p.IdParalelo,
            $"{p.Letra} · {NombreTurno(p.Turno)}{(p.Activo ? "" : " (inactivo)")}")).ToList();
    }

    /// <summary>buscarEstudiantesInscritos / filtrarPorGestionCursoParalelo: valida y combina los filtros.</summary>
    public async Task<ResultadoEstudiantesInscritos> BuscarAsync(FiltroEstudiantesInscritos filtro, CancellationToken ct)
    {
        ExigirDirector();

        if (!await db.Gestiones.AnyAsync(g => g.IdGestion == filtro.IdGestion, ct))
            throw new ErrorConsultaInscripciones("Seleccione una gestión académica válida.");

        if (filtro.IdCurso is int idCursoValidar && !await db.Cursos.AnyAsync(c => c.IdCurso == idCursoValidar, ct))
            throw new ErrorConsultaInscripciones("El curso seleccionado no existe.");

        if (filtro.IdParalelo is int idParaleloValidar)
        {
            if (filtro.IdCurso is null)
                throw new ErrorConsultaInscripciones("Seleccione el curso antes de elegir un paralelo.");
            var cursoDelParalelo = await db.Paralelos.AsNoTracking()
                .Where(p => p.IdParalelo == idParaleloValidar)
                .Select(p => (int?)p.IdCurso)
                .FirstOrDefaultAsync(ct)
                ?? throw new ErrorConsultaInscripciones("El paralelo seleccionado no existe.");
            if (cursoDelParalelo != filtro.IdCurso)
                throw new ErrorConsultaInscripciones("El paralelo seleccionado no pertenece al curso elegido.");
        }

        var estado = string.IsNullOrWhiteSpace(filtro.Estado) ? EstadoPorDefecto : filtro.Estado.Trim();
        if (estado != EstadoTodos && Array.IndexOf(Estados, estado) < 0)
            throw new ErrorConsultaInscripciones("El estado de inscripción seleccionado no es válido.");

        var texto = filtro.Texto?.Trim();
        if (texto is { Length: > LargoMaximoTexto })
            throw new ErrorConsultaInscripciones($"El texto de búsqueda admite como máximo {LargoMaximoTexto} caracteres.");

        // Filtros académicos y de texto (comunes al resumen y a la tabla).
        var consulta = db.EstudiantesInscritos.AsNoTracking().Where(v => v.IdGestion == filtro.IdGestion);
        if (filtro.IdCurso is int idCurso)
            consulta = consulta.Where(v => v.IdCurso == idCurso);
        if (filtro.IdParalelo is int idParalelo)
            consulta = consulta.Where(v => v.IdParalelo == idParalelo);
        if (texto is { Length: > 0 } termino)
            consulta = consulta.Where(v => v.Nombres.Contains(termino) || v.Apellidos.Contains(termino)
                || (v.Nombres + " " + v.Apellidos).Contains(termino) || (v.Apellidos + " " + v.Nombres).Contains(termino)
                || v.Ci.Contains(termino) || v.CodigoRude.Contains(termino));

        // Resumen por estado (un solo GROUP BY en SQL Server).
        var porEstado = await consulta.GroupBy(v => v.EstadoInscripcion)
            .Select(g => new { Estado = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.Estado, x => x.Cantidad, ct);
        var resumen = new ResumenInscripciones(
            porEstado.Values.Sum(),
            porEstado.GetValueOrDefault("Activa"),
            porEstado.GetValueOrDefault("Pendiente"),
            porEstado.GetValueOrDefault("Retirada") + porEstado.GetValueOrDefault("Anulada"));

        if (estado != EstadoTodos)
            consulta = consulta.Where(v => v.EstadoInscripcion == estado);
        var total = estado == EstadoTodos ? resumen.Total : porEstado.GetValueOrDefault(estado);

        // Página solicitada, ajustada al rango válido.
        var totalPaginas = total == 0 ? 1 : (total + TamanoPagina - 1) / TamanoPagina;
        var pagina = Math.Clamp(filtro.Pagina, 1, totalPaginas);
        if (total == 0) return new ResultadoEstudiantesInscritos([], 0, 1, TamanoPagina, resumen);

        var filas = await (from v in consulta
                           join c in db.Cursos on v.IdCurso equals c.IdCurso
                           orderby c.Nivel, c.Grado, v.Paralelo, v.Turno, v.Apellidos, v.Nombres, v.IdInscripcion
                           select new FilaEstudianteInscrito(v.IdInscripcion, v.CodigoRude, v.Ci, v.Apellidos, v.Nombres,
                               v.Curso, v.Paralelo, v.Turno, v.EstadoInscripcion))
            .Skip((pagina - 1) * TamanoPagina)
            .Take(TamanoPagina)
            .ToListAsync(ct);
        return new ResultadoEstudiantesInscritos(filas, total, pagina, TamanoPagina, resumen);
    }

    /// <summary>El esquema guarda el turno sin tilde (Manana); se muestra con ñ.</summary>
    public static string NombreTurno(string turno) => turno == "Manana" ? "Mañana" : turno;

    private void ExigirDirector()
    {
        if (acceso.HttpContext?.User.Identity?.IsAuthenticated != true || !acceso.HttpContext.User.IsInRole("Director"))
            throw new ErrorConsultaInscripciones("Solo la Dirección puede consultar los estudiantes inscritos.");
    }
}

public record ItemSeleccion(int Id, string Texto);
