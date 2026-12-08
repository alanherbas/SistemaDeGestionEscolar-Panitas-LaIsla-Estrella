using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace SistemaDeGestionEscolar.Seguridad;

/// <summary>
/// Sesión única de los 3 grupos. Antes cada grupo tenía la suya:
/// La Isla (cookie con claims "idUsuario", "rol"... elegida en /Acceso), Estrella (login con contraseña,
/// claims ClaimTypes.Role) y Panitas (usuario fijo en appsettings, rol Director para el catálogo).
/// Ahora hay un solo esquema de cookies y un solo principal con los claims que esperan todos:
/// <list type="bullet">
/// <item>"idUsuario", "idPersona", "nombre", "rol" → <see cref="UsuarioActual"/> y <see cref="Politicas"/> (La Isla, Panitas).</item>
/// <item><see cref="ClaimTypes.Name"/> y <see cref="ClaimTypes.Role"/> → User.IsInRole / RequireRole (Estrella, catálogo de Alan).</item>
/// </list>
/// </summary>
public static class Sesion
{
    public const string Esquema = CookieAuthenticationDefaults.AuthenticationScheme;
    public const string NombreCookie = "GestionEscolar.Sesion";
    public const string NombreCookieAntiforgery = "GestionEscolar.Antiforgery";
    public const string CabeceraAntiforgery = "X-CSRF-TOKEN";
    public const string PaginaInicioSesion = "/Cuenta/IniciarSesion";
    public const string PaginaAccesoDenegado = "/Acceso/Denegado";

    /// <summary>Arma el principal de la sesión; lo usan /Acceso (desarrollo) y /Cuenta/IniciarSesion.</summary>
    public static ClaimsPrincipal CrearPrincipal(int idUsuario, int? idPersona, string nombre, string rol)
    {
        var claims = new List<Claim>
        {
            new(Politicas.ClaimIdUsuario, idUsuario.ToString(CultureInfo.InvariantCulture)),
            new(Politicas.ClaimNombre, nombre),
            new(Politicas.ClaimRol, rol),
            new(ClaimTypes.Name, nombre),
            new(ClaimTypes.Role, rol)
        };
        if (idPersona is int persona)
            claims.Add(new Claim(Politicas.ClaimIdPersona, persona.ToString(CultureInfo.InvariantCulture)));

        return new ClaimsPrincipal(new ClaimsIdentity(claims, Esquema, ClaimTypes.Name, ClaimTypes.Role));
    }

    /// <summary>Las rutas /api (Estrella y catálogo de Alan) responden 401/403 en lugar de redirigir al login.</summary>
    public static bool EsApi(HttpRequest solicitud) => solicitud.Path.StartsWithSegments("/api");
}
