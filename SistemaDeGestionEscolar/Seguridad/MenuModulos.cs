namespace SistemaDeGestionEscolar.Seguridad;

/// <summary>Una opción del menú integrado. <paramref name="Roles"/> vacío = cualquier usuario con sesión.</summary>
public sealed record OpcionMenu(string Texto, string Pagina, string Icono, string Grupo, string[] Roles,
    string? CasoUso = null, string[]? Tambien = null)
{
    public bool Permite(string rol) => Roles.Length == 0 || Roles.Contains(rol);

    /// <summary>La opción queda marcada en su página y en las páginas de detalle que dependen de ella.</summary>
    public bool Marca(string pagina) => Pagina == pagina || (Tambien?.Contains(pagina) ?? false);
}

/// <summary>Sección del menú (un área funcional del colegio).</summary>
public sealed record SeccionMenu(string Titulo, IReadOnlyList<OpcionMenu> Opciones);

/// <summary>
/// Menú único de la aplicación integrada. Es la "tabla de contenidos" de los 3 grupos: cada layout
/// (La Isla, Panitas, Estrella) lo pinta con su estilo mediante el parcial _MenuModulos, y la página de
/// inicio arma sus tarjetas con él. Los roles de cada opción repiten las políticas de Program.cs:
/// el menú solo oculta lo que el usuario no puede abrir; la autorización real la hacen las políticas.
/// </summary>
public static class MenuModulos
{
    private const string Director = Politicas.RolDirector;
    private const string Subdirector = Politicas.RolSubdirector;
    private const string Secretario = Politicas.RolSecretario;
    private const string Administrativo = Politicas.RolAdministrativo;
    private const string Docente = Politicas.RolDocente;
    private const string Estudiante = Politicas.RolEstudiante;
    private const string Tutor = Politicas.RolTutor;
    private const string Bibliotecario = Politicas.RolBibliotecario;

    private static readonly string[] Inscripciones = [Secretario, Administrativo, Director, Subdirector];
    private static readonly string[] Malla = [Director, Subdirector];
    private static readonly string[] ConsultaMalla = [Director, Subdirector, Estudiante, Tutor];
    private static readonly string[] AdminBiblioteca = [Director, Bibliotecario];
    private static readonly string[] PortalBiblioteca = [Estudiante, Docente];

    public static IReadOnlyList<SeccionMenu> Secciones { get; } =
    [
        new("Gestión académica",
        [
            new("Materias", "/Academico/Materias/Index", "book_2", "Panitas", [Director], "CU01", ["/Academico/Materias/Guardar"]),
            new("Cursos y paralelos", "/Academico/Cursos/Index", "meeting_room", "Panitas", [Director], "CU02", ["/Academico/Cursos/Guardar"]),
            new("Asignar malla curricular", "/MallaCurricular/Asignar", "account_tree", "Panitas", Malla, "CU03"),
            new("Consultar malla curricular", "/MallaCurricular/Consultar", "table_view", "Panitas", ConsultaMalla, "CU04"),
        ]),
        new("Inscripciones",
        [
            new("Registrar inscripción", "/Inscripciones/Registrar", "how_to_reg", "Panitas", Inscripciones, "CU05", ["/Inscripciones/Constancia"]),
            new("Modificar inscripción", "/Inscripciones/Buscar", "edit_note", "Panitas", Inscripciones, "CU06", ["/Inscripciones/Modificar", "/Inscripciones/Historial"]),
            new("Gestión de inscripciones", "/Inscripciones/Index", "assignment", "Panitas", Inscripciones, "CU07", ["/Inscripciones/Anular"]),
            new("Retiros de estudiantes", "/Retiros/Index", "person_remove", "Panitas", Inscripciones, "CU08", ["/Retiros/Registrar", "/Retiros/Detalle"]),
            new("Estudiantes inscritos", "/Director/EstudiantesInscritos", "groups", "Panitas", [Director], "CU09"),
        ]),
        new("Seguimiento académico",
        [
            new("Registrar calificaciones", "/Calificaciones/Registrar", "edit_document", "La Isla", [Docente]),
            new("Modificar calificaciones", "/Calificaciones/Modificar", "edit", "La Isla", [Docente]),
            new("Tareas", "/Tareas/Index", "task_alt", "La Isla", [Docente], Tambien: ["/Tareas/Asignar", "/Tareas/Editar", "/Tareas/Calificar"]),
            new("Asistencia", "/Asistencia/Registrar", "event_available", "La Isla", [Docente]),
            new("Justificaciones", "/Asistencia/Justificar", "fact_check", "La Isla", [Docente, Director]),
            new("Mis solicitudes", "/Profesor/MisSolicitudes", "inbox", "La Isla", [Docente]),
            new("Autorizaciones", "/Director/Solicitudes", "verified_user", "La Isla", [Director]),
            new("Reportes de rendimiento", "/Reportes/Rendimiento", "bar_chart", "La Isla", [Docente, Director]),
            new("Boletas de calificaciones", "/Secretaria/Boleta", "description", "La Isla", [Secretario]),
            new("Tareas y horario", "/Estudiantes/Tareas", "task_alt", "La Isla", [Estudiante], Tambien: ["/Estudiantes/Tarea"]),
            new("Mis calificaciones", "/Consultas/Calificaciones", "grading", "La Isla", [Estudiante]),
            new("Calificaciones y asistencia", "/Consultas/Calificaciones", "grading", "La Isla", [Tutor]),
        ]),
        new("Biblioteca y recursos",
        [
            new("Panel de biblioteca", "/Estrella/Index", "dashboard", "Estrella", AdminBiblioteca),
            new("Inventario de recursos", "/Estrella/Recursos/Index", "inventory_2", "Estrella", AdminBiblioteca, "CU01", ["/Estrella/Recursos/Formulario"]),
            new("Catálogo", "/Estrella/Catalogo/Index", "library_books", "Estrella", PortalBiblioteca),
            new("Solicitudes", "/Estrella/Solicitudes/Index", "description", "Estrella", [Bibliotecario, Docente, Estudiante], "CU02", ["/Estrella/Solicitudes/Nueva"]),
            new("Préstamos", "/Estrella/Prestamos", "swap_horiz", "Estrella", [Bibliotecario]),
            new("Devoluciones", "/Estrella/Devoluciones", "undo", "Estrella", [Bibliotecario]),
            new("Mis préstamos", "/Estrella/Historial/Personal", "history", "Estrella", PortalBiblioteca),
            new("Historial de préstamos", "/Estrella/Historial/General", "history", "Estrella", AdminBiblioteca),
            new("Estadísticas de uso", "/Estrella/Uso/Index", "analytics", "Estrella", AdminBiblioteca, Tambien: ["/Estrella/Uso/Detalle"]),
            new("Multas y restricciones", "/Estrella/Multas", "block", "Estrella", AdminBiblioteca),
            new("Reglas de multa", "/Estrella/ReglasMulta", "rule", "Estrella", AdminBiblioteca),
            new("Control de alertas", "/Estrella/Alertas", "notification_important", "Estrella", AdminBiblioteca),
        ]),
        new("Avisos personales",
        [
            new("Notificaciones", "/Estrella/Notificaciones", "notifications", "Sistema", []),
        ]),
    ];

    /// <summary>Secciones con las opciones que puede abrir el rol (las secciones vacías se omiten).</summary>
    public static IReadOnlyList<SeccionMenu> Para(string rol) =>
        Secciones.Select(s => new SeccionMenu(s.Titulo, s.Opciones.Where(o => o.Permite(rol)).ToList()))
            .Where(s => s.Opciones.Count > 0).ToList();

    /// <summary>Opción activa para la página actual (Razor Pages: RouteData "page").</summary>
    public static OpcionMenu? Activa(IEnumerable<SeccionMenu> secciones, string pagina) =>
        secciones.SelectMany(s => s.Opciones).FirstOrDefault(o => o.Marca(pagina));
}

/// <summary>
/// Clases CSS con las que cada layout pinta el menú integrado, para que las opciones se vean como el
/// resto de su barra lateral (cada grupo tiene su propio diseño).
/// </summary>
public sealed record EstiloMenu(string? ClaseEnlace = null, string? ClaseSeccion = "mi-seccion",
    string? ClaseIcono = "mi-icono", string? ClaseActivo = null);
