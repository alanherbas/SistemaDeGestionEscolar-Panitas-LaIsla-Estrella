namespace SistemaDeGestionEscolar.Seguridad;

/// <summary>Nombres de roles de la tabla Rol y políticas de autorización de la aplicación.</summary>
public static class Politicas
{
    public const string RolDocente = "Docente";
    public const string RolDirector = "Director";
    public const string RolSecretario = "Secretario";
    public const string RolEstudiante = "Estudiante";
    public const string RolTutor = "Tutor";
    public const string RolSubdirector = "Subdirector";
    public const string RolAdministrativo = "Administrativo";
    public const string RolBibliotecario = "Bibliotecario";

    public const string Profesor = "Profesor";
    public const string Director = "Director";
    public const string ProfesorODirector = "ProfesorODirector";
    public const string Secretaria = "Secretaria";
    public const string Estudiante = "Estudiante";
    public const string EstudianteOTutor = "EstudianteOTutor";

    // Integración: políticas de las pantallas de Panitas (antes no tenían control de acceso).
    /// <summary>CU05-CU08: registrar, modificar y anular inscripciones; registrar retiros.</summary>
    public const string GestionInscripciones = "Panitas.GestionInscripciones";
    /// <summary>CU07: anular inscripción (acción exclusiva de Dirección).</summary>
    public const string AnularInscripcion = "Panitas.AnularInscripcion";
    /// <summary>CU03: asignar la malla curricular.</summary>
    public const string MallaCurricular = "Panitas.MallaCurricular";
    /// <summary>CU04: consultar la malla curricular sin modificar sus asignaciones.</summary>
    public const string ConsultarMallaCurricular = "Panitas.ConsultarMallaCurricular";

    public const string ClaimIdUsuario = "idUsuario";
    public const string ClaimIdPersona = "idPersona";
    public const string ClaimNombre = "nombre";
    public const string ClaimRol = "rol";

    public static void Registrar(Microsoft.AspNetCore.Authorization.AuthorizationOptions opciones)
    {
        opciones.AddPolicy(Profesor, p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolDocente));
        opciones.AddPolicy(Director, p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolDirector));
        opciones.AddPolicy(Secretaria, p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolSecretario));
        opciones.AddPolicy(Estudiante, p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolEstudiante));
        opciones.AddPolicy(EstudianteOTutor, p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolEstudiante, RolTutor));
        opciones.AddPolicy(ProfesorODirector,
            p => p.RequireAuthenticatedUser().RequireClaim(ClaimRol, RolDocente, RolDirector));
        opciones.AddPolicy(GestionInscripciones, p => p.RequireAuthenticatedUser()
            .RequireClaim(ClaimRol, RolSecretario, RolAdministrativo, RolDirector, RolSubdirector));
        opciones.AddPolicy(AnularInscripcion, p => p.RequireAuthenticatedUser()
            .RequireClaim(ClaimRol, RolDirector, RolSubdirector));
        opciones.AddPolicy(MallaCurricular, p => p.RequireAuthenticatedUser()
            .RequireClaim(ClaimRol, RolDirector, RolSubdirector));
        opciones.AddPolicy(ConsultarMallaCurricular, p => p.RequireAuthenticatedUser()
            .RequireClaim(ClaimRol, RolDirector, RolSubdirector, RolEstudiante, RolTutor));
    }
}
