using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Seguridad;

namespace SistemaDeGestionEscolar.Pages.Acceso;

public record UsuarioListado(int IdUsuario, string Nombre, string Rol, string NombreUsuario);

/// <summary>Selector de usuario: inicia la sesión con cookie sin contraseña (Seguridad es un módulo simulado).</summary>
public class IndexModel(GestionEscolarContext db, IWebHostEnvironment entorno) : PaginaBase
{
    public List<UsuarioListado> Usuarios { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync()
    {
        if (!entorno.IsDevelopment()) return NotFound();

        await CargarAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int idUsuario)
    {
        if (!entorno.IsDevelopment()) return NotFound();

        var usuario = await db.Usuarios.AsNoTracking().Include(u => u.Rol).Include(u => u.Persona)
            .FirstOrDefaultAsync(u => u.IdUsuario == idUsuario && u.Estado == "Activo");
        if (usuario is null)
        {
            MensajeError = "El usuario no existe o no está activo.";
            await CargarAsync();
            return Page();
        }

        // Misma sesión que el inicio de sesión con contraseña (Seguridad/Sesion.cs): sirve a los 3 grupos.
        var nombre = usuario.Persona?.NombreCompleto ?? usuario.NombreUsuario;
        await HttpContext.SignInAsync(Sesion.Esquema,
            Sesion.CrearPrincipal(usuario.IdUsuario, usuario.IdPersona, nombre, usuario.Rol.Nombre));
        return RedirectToPage("/Index");
    }

    public async Task<IActionResult> OnPostSalirAsync()
    {
        await HttpContext.SignOutAsync(Sesion.Esquema);
        return RedirectToPage("/Acceso/Index");
    }

    private async Task CargarAsync() =>
        Usuarios = await db.Usuarios.AsNoTracking().Where(u => u.Estado == "Activo")
            .OrderBy(u => u.Rol.Nombre).ThenBy(u => u.Persona!.Apellidos)
            .Select(u => new UsuarioListado(u.IdUsuario,
                u.Persona != null ? u.Persona.Nombres + " " + u.Persona.Apellidos : u.NombreUsuario,
                u.Rol.Nombre, u.NombreUsuario)).ToListAsync();
}
