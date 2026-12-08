using System.Globalization;
using Estrella.Application.Acceso;
using Estrella.Application.Alertas;
using Estrella.Application.Biblioteca;
using Estrella.Application.Gestion;
using Estrella.Application.Prestamos;
using Estrella.Application.Recursos;
using Estrella.Application.Uso;
using Estrella.Infrastructure;
using Estrella.Web.Seguridad;
using Estrella.Web.Servicios;
using Estrella.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Controllers;
using SistemaDeGestionEscolar.Data;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico;
using SistemaDeGestionEscolar.Modulos.Inscripciones;
using SistemaDeGestionEscolar.Modulos.Malla.Data;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Asistencia;
using SistemaDeGestionEscolar.Servicios.Autorizaciones;
using SistemaDeGestionEscolar.Servicios.Calificaciones;
using SistemaDeGestionEscolar.Servicios.Comun;
using SistemaDeGestionEscolar.Servicios.Consultas;
using SistemaDeGestionEscolar.Servicios.Tareas;

// =====================================================================================
//  Sistema de Gestión Escolar — integración de los grupos Panitas, La Isla y Estrella.
//  Un solo proyecto Razor Pages, una sola base SQL Server (GestionEscolar3Grupos) y una
//  sola sesión. Cada bloque indica de qué grupo y caso de uso viene lo que se registra.
// =====================================================================================

// Estrella: "dotnet run -- --aprovisionar-cuentas --servidor <INSTANCIA>" crea sus cuentas de prueba con contraseña.
var esComando = args.FirstOrDefault() == ComandoCuentas.Opcion;
var builder = WebApplication.CreateBuilder(esComando ? [] : args);

var cultura = CultureInfo.GetCultureInfo("es-BO");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

// Una sola base (GestionEscolar3Grupos) para los 3 grupos. Se valida al iniciar, pero cada servicio
// lee la cadena al crearse (Cadena(sp)): así las pruebas pueden apuntar a una base temporal.
if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("GestionEscolar")))
    throw new InvalidOperationException("Falta la cadena de conexión ConnectionStrings:GestionEscolar.");
static string Cadena(IServiceProvider sp) =>
    sp.GetRequiredService<IConfiguration>().GetConnectionString("GestionEscolar")!;

// ---------------------------------------------------------------------------------
//  Común: sesión única, autorización y servicios compartidos
// ---------------------------------------------------------------------------------
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<UsuarioActual>();

builder.Services.AddAuthentication(Sesion.Esquema).AddCookie(opciones =>
{
    opciones.Cookie.Name = Sesion.NombreCookie;
    opciones.Cookie.HttpOnly = true;
    opciones.Cookie.SameSite = SameSiteMode.Lax;
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    opciones.LoginPath = Sesion.PaginaInicioSesion;
    opciones.AccessDeniedPath = Sesion.PaginaAccesoDenegado;
    opciones.ExpireTimeSpan = TimeSpan.FromHours(8);
    opciones.SlidingExpiration = true;
    // Revalida en cada solicitud que el usuario siga activo y con el mismo rol (de Estrella);
    // en /api responde 401/403 en lugar de redirigir.
    opciones.EventsType = typeof(SesionCookie);
});
builder.Services.AddAntiforgery(opciones =>
{
    opciones.HeaderName = Sesion.CabeceraAntiforgery;
    opciones.Cookie.Name = Sesion.NombreCookieAntiforgery;
    opciones.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
});
builder.Services.AddAuthorization(opciones =>
{
    // La Isla y Panitas: políticas por claim "rol".
    Politicas.Registrar(opciones);
    // Estrella: políticas por rol (ClaimTypes.Role).
    foreach (var politica in new[] { PoliticasEstrella.Administracion, PoliticasEstrella.Biblioteca,
                 PoliticasEstrella.Portal, PoliticasEstrella.Solicitudes, PoliticasEstrella.AvisosPersonales })
        opciones.AddPolicy(politica, p => p.RequireRole(Navegacion.Roles(politica)));
});

builder.Services.AddProblemDetails();

// ---------------------------------------------------------------------------------
//  Grupo Panitas — Módulo 1: gestión académica e inscripciones
// ---------------------------------------------------------------------------------
// CU01-CU02 · Alan Herbas: catálogo de materias, cursos y paralelos (+ API /api/academico).
//   Se registra después de AddRazorPages (más abajo): su convención de /Academico se pierde si va antes.

// CU03-CU04 · Fabrizio Mendoza: malla curricular (EF Core sobre la base común).
builder.Services.AddDbContext<EscolarContext>((sp, o) => o.UseSqlServer(Cadena(sp)));

// CU05-CU06 · Cristhian Bullain: registrar y modificar inscripción (ADO.NET).
builder.Services.AddScoped<ModuloInscripciones>();

// CU07-CU08 · Rodolfo Jiménez: anular inscripción y registrar retiro (ADO.NET + procedimientos).
builder.Services.AddSingleton<ConexionSql>();
builder.Services.AddScoped<InscripcionRepository>();
builder.Services.AddScoped<RetiroRepository>();
builder.Services.AddScoped<InscripcionesController>();
builder.Services.AddScoped<RetirosController>();

// CU09 · César Aliaga: consulta de estudiantes inscritos (EF Core, vista vw_EstudiantesInscritos).
builder.Services.AddDbContext<ConsultaInscripcionesContext>((sp, o) => o.UseSqlServer(Cadena(sp)));
builder.Services.AddScoped<ConsultaEstudiantesInscritosService>();

// ---------------------------------------------------------------------------------
//  Grupo La Isla — calificaciones, tareas, asistencia y autorizaciones
// ---------------------------------------------------------------------------------
builder.Services.AddDbContext<GestionEscolarContext>((sp, o) => o.UseSqlServer(Cadena(sp)));
builder.Services.AddSingleton<IReloj, Reloj>();
builder.Services.AddSingleton<IAlmacenArchivos, AlmacenArchivos>();
builder.Services.AddScoped<AuditoriaService>();
builder.Services.AddScoped<NotificacionService>();
builder.Services.AddScoped<ContextoAcademicoService>();
builder.Services.AddScoped<ModificacionCalificacionService>();
builder.Services.AddScoped<RegistroCalificacionesService>();
builder.Services.AddScoped<ReporteRendimientoService>();
builder.Services.AddScoped<EmisionBoletaService>();
builder.Services.AddScoped<AsignacionTareaService>();
builder.Services.AddScoped<ConsultaEstudiantilService>();
builder.Services.AddScoped<RegistroAsistenciaService>();
builder.Services.AddScoped<JustificacionService>();
builder.Services.AddScoped<SolicitudAutorizacionService>();
// UC12 es de Santi: esta implementación provisional se reemplaza registrando la definitiva aquí.
builder.Services.AddScoped<INotificadorFaltasRecurrentes, NotificadorFaltasRecurrentesProvisional>();

// ---------------------------------------------------------------------------------
//  Grupo Estrella — biblioteca y recursos (+ API /api/estrella)
// ---------------------------------------------------------------------------------
builder.Services.AgregarDatosEscolares();
var uso = builder.Configuration.GetSection("Estrella:Uso").Get<OpcionesUso>() ?? new OpcionesUso();
var alertas = builder.Configuration.GetSection("Estrella:Alertas").Get<OpcionesAlertas>() ?? new OpcionesAlertas();
if (uso.UmbralStock < 0)
    throw new InvalidOperationException("Estrella:Uso:UmbralStock debe ser no negativo.");
if (alertas.DiasPreaviso is < 0 or > 365)
    throw new InvalidOperationException("Estrella:Alertas:DiasPreaviso debe estar entre 0 y 365.");
builder.Services.AddSingleton(uso);
builder.Services.AddSingleton(alertas);
builder.Services.AddSingleton<RelojEscolar>();
builder.Services.AddScoped<ConsultaRecursos>();
builder.Services.AddScoped<ControlRecurso>();
builder.Services.AddScoped<ConsultaHistorial>();
builder.Services.AddScoped<ConsultaUso>();
builder.Services.AddScoped<ControlAlertas>();
builder.Services.AddScoped<ControlBiblioteca>();
builder.Services.AddHostedService<VencimientosBiblioteca>();
builder.Services.AddScoped<AccesoEstrella>();
builder.Services.AddScoped<IPasswordHasher<IdentidadEstrella>, PasswordHasher<IdentidadEstrella>>();
builder.Services.AddScoped<IHashContrasenas, HashContrasenas>();
builder.Services.AddScoped<SesionCookie>();
builder.Services.AddExceptionHandler<RespuestaError>();
builder.Services.AddControllers(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// ---------------------------------------------------------------------------------
//  Razor Pages: autorización por carpeta (la de /Academico la agrega AddCatalogoAcademico)
// ---------------------------------------------------------------------------------
builder.Services.AddRazorPages(opciones =>
{
    var c = opciones.Conventions;
    // Todo requiere sesión, salvo el inicio de sesión, el acceso de desarrollo y los errores.
    c.AuthorizeFolder("/");
    c.AllowAnonymousToFolder("/Acceso");
    c.AllowAnonymousToPage("/Cuenta/IniciarSesion");
    c.AllowAnonymousToPage("/Cuenta/AccesoDenegado");
    c.AllowAnonymousToPage("/Error");
    c.AllowAnonymousToPage("/Privacy");

    // Panitas
    c.AuthorizeFolder("/MallaCurricular", Politicas.ConsultarMallaCurricular);
    c.AuthorizePage("/MallaCurricular/Asignar", Politicas.MallaCurricular);
    c.AuthorizeFolder("/Inscripciones", Politicas.GestionInscripciones);
    c.AuthorizePage("/Inscripciones/Anular", Politicas.AnularInscripcion);
    c.AuthorizeFolder("/Retiros", Politicas.GestionInscripciones);
    // (/Director/EstudiantesInscritos queda bajo la política Director de La Isla)

    // La Isla
    c.AuthorizeFolder("/Calificaciones", Politicas.Profesor);
    c.AuthorizeFolder("/Reportes", Politicas.ProfesorODirector);
    c.AuthorizeFolder("/Secretaria", Politicas.Secretaria);
    c.AuthorizeFolder("/Tareas", Politicas.Profesor);
    c.AuthorizeFolder("/Estudiantes", Politicas.Estudiante);
    c.AuthorizeFolder("/Consultas", Politicas.EstudianteOTutor);
    c.AuthorizeFolder("/Profesor", Politicas.Profesor);
    c.AuthorizeFolder("/Director", Politicas.Director);
    c.AuthorizeFolder("/Asistencia", Politicas.ProfesorODirector);
    c.AuthorizePage("/Asistencia/Registrar", Politicas.Profesor);

    // Estrella: una política por pantalla (Modulos/Estrella/Seguridad/Navegacion.cs)
    foreach (var pantalla in Navegacion.Pantallas)
        c.AuthorizePage(pantalla.Pagina, pantalla.Politica);
})
    // Panitas (CU07/CU08): mensajes de validación propios en español.
    .AddMvcOptions(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

// Panitas CU01-CU02 (Alan): servicios, API y política "AdministrarCatalogoAcademico" para /Academico.
builder.Services.AddCatalogoAcademico();

// Estrella: sus parciales viven en Pages/Estrella/Shared.
builder.Services.Configure<RazorViewEngineOptions>(o => o.PageViewLocationFormats.Add("/Pages/Estrella/Shared/{0}.cshtml"));

var app = builder.Build();

if (esComando)
{
    Environment.ExitCode = await ComandoCuentas.EjecutarAsync(app.Services, args);
    return;
}

// Primero los manejadores de cada módulo (catálogo, Estrella); lo demás va a /Error.
app.UseExceptionHandler("/Error");
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseStatusCodePages(async estado =>
{
    var contexto = estado.HttpContext;
    if (Sesion.EsApi(contexto.Request))
        await Results.Problem(statusCode: contexto.Response.StatusCode).ExecuteAsync(contexto);
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapControllers();
app.MapCatalogoAcademicoModulo();

app.Run();

// Permite a las pruebas de integración (tests/) levantar la aplicación con WebApplicationFactory.
public partial class Program;
