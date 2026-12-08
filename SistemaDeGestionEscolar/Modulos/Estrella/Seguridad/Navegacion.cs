using Estrella.Application.Acceso;

namespace Estrella.Web.Seguridad;

public static class PoliticasEstrella
{
    public const string Administracion = "Estrella.Administracion";
    public const string Biblioteca = "Estrella.Biblioteca";
    public const string Solicitudes = "Estrella.Solicitudes";
    public const string Portal = "Estrella.Portal";
    public const string AvisosPersonales = "Sistema.AvisosPersonales";
}

public sealed record Pantalla(string Pagina, string Ruta, string Politica, bool ConId = false, bool IdOpcional = false);

public static class Navegacion
{
    public static IReadOnlyList<Pantalla> Pantallas { get; } = Array.AsReadOnly<Pantalla>(
    [
        new("/Estrella/Index", "/Estrella", PoliticasEstrella.Administracion),
        new("/Estrella/Recursos/Index", "/Estrella/Recursos", PoliticasEstrella.Administracion),
        new("/Estrella/Recursos/Formulario", "/Estrella/Recursos/Formulario", PoliticasEstrella.Administracion, true, true),
        new("/Estrella/Catalogo/Index", "/Estrella/Catalogo", PoliticasEstrella.Portal),
        new("/Estrella/Solicitudes/Nueva", "/Estrella/Solicitudes/Nueva", PoliticasEstrella.Solicitudes, true),
        new("/Estrella/Solicitudes/Index", "/Estrella/Solicitudes", PoliticasEstrella.Solicitudes),
        new("/Estrella/Prestamos", "/Estrella/Prestamos", PoliticasEstrella.Biblioteca),
        new("/Estrella/Devoluciones", "/Estrella/Devoluciones", PoliticasEstrella.Biblioteca, true, true),
        new("/Estrella/Historial/Personal", "/Estrella/Historial/Personal", PoliticasEstrella.Portal),
        new("/Estrella/Historial/General", "/Estrella/Historial/General", PoliticasEstrella.Administracion),
        new("/Estrella/Uso/Index", "/Estrella/Uso", PoliticasEstrella.Administracion),
        new("/Estrella/Uso/Detalle", "/Estrella/Uso/Detalle", PoliticasEstrella.Administracion, true),
        new("/Estrella/Multas", "/Estrella/Multas", PoliticasEstrella.Administracion),
        new("/Estrella/ReglasMulta", "/Estrella/ReglasMulta", PoliticasEstrella.Administracion),
        new("/Estrella/Notificaciones", "/Estrella/Notificaciones", PoliticasEstrella.AvisosPersonales),
        new("/Estrella/Alertas", "/Estrella/Alertas", PoliticasEstrella.Administracion)
    ]);

    // Integración: todos los roles vuelven al inicio común (/Index), que muestra los módulos de su rol.
    public static string Inicio(string? rol) => "/Index";

    // Página de entrada del módulo de biblioteca según el rol (la usa el menú integrado).
    public static string InicioBiblioteca(string? rol) =>
        rol is RolesEstrella.Estudiante or RolesEstrella.Docente ? "/Estrella/Catalogo/Index" : "/Estrella/Index";

    public static string[] Roles(string politica) => politica switch
    {
        PoliticasEstrella.Administracion => [RolesEstrella.Director, RolesEstrella.Bibliotecario],
        PoliticasEstrella.Biblioteca => [RolesEstrella.Bibliotecario],
        PoliticasEstrella.Solicitudes => [RolesEstrella.Bibliotecario, RolesEstrella.Docente, RolesEstrella.Estudiante],
        PoliticasEstrella.Portal => [RolesEstrella.Estudiante, RolesEstrella.Docente],
        PoliticasEstrella.AvisosPersonales => ["Director", "Subdirector", "Secretario", "Administrativo", "Docente", "Estudiante", "Tutor", "Bibliotecario"],
        _ => []
    };

    public static bool PuedeVolver(string ruta, string rol)
    {
        var path = ruta.TrimEnd('/');
        if (path.Length == 0)
            path = "/";

        foreach (var pantalla in Pantallas.Where(p => Roles(p.Politica).Contains(rol)))
        {
            if (path.Equals(pantalla.Ruta, StringComparison.OrdinalIgnoreCase)
                && (!pantalla.ConId || pantalla.IdOpcional))
            {
                return pantalla.Pagina != "/Estrella/Recursos/Formulario" || rol == RolesEstrella.Bibliotecario;
            }

            if (pantalla.ConId && path.StartsWith(pantalla.Ruta + "/", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(path.AsSpan(pantalla.Ruta.Length + 1), out var id) && id > 0)
            {
                return true;
            }
        }

        return false;
    }
}
