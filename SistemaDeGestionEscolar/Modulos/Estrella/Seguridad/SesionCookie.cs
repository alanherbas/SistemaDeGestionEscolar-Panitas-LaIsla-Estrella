using System.Globalization;
using System.Security.Claims;
using Estrella.Application.Acceso;
using Estrella.Application.Recursos;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Estrella.Web.Seguridad;

internal sealed class SesionCookie(AccesoEstrella acceso) : CookieAuthenticationEvents
{
    public const string IdUsuario = "idUsuario";
    public const string IdPersona = "idPersona";

    public static int? PersonaDe(ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirstValue(IdPersona), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id : null;

    public static int? UsuarioDe(ClaimsPrincipal usuario) =>
        int.TryParse(usuario.FindFirstValue(IdUsuario), NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0
            ? id : null;

    public static OperadorRecursos OperadorRecursosDe(ClaimsPrincipal usuario) =>
        new(UsuarioDe(usuario), usuario.FindFirstValue(ClaimTypes.Role));

    // Integración: el principal lo arma la sesión única de los 3 grupos (incluye los claims de Estrella).
    public static ClaimsPrincipal CrearPrincipal(IdentidadEstrella identidad) =>
        global::SistemaDeGestionEscolar.Seguridad.Sesion.CrearPrincipal(
            identidad.IdUsuario, identidad.IdPersona, identidad.Nombre, identidad.Rol);

    // Integración: las rutas /api (Estrella y catálogo de Alan) responden 401/403; las páginas redirigen.
    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        if (!global::SistemaDeGestionEscolar.Seguridad.Sesion.EsApi(context.Request))
            return base.RedirectToLogin(context);
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        return Task.CompletedTask;
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        if (!global::SistemaDeGestionEscolar.Seguridad.Sesion.EsApi(context.Request))
            return base.RedirectToAccessDenied(context);
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }

    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        var principal = context.Principal;
        if (principal is not null && int.TryParse(principal.FindFirstValue(IdUsuario), out var idUsuario)
            && int.TryParse(principal.FindFirstValue(IdPersona), out var idPersona))
        {
            var actual = await acceso.RevalidarAsync(idUsuario, context.HttpContext.RequestAborted);
            if (actual is not null && actual.IdPersona == idPersona && principal.IsInRole(actual.Rol))
                return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }
}
