using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Estrella.Application.Alertas;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Datos.Entidades;
using SistemaDeGestionEscolar.Seguridad;
using SistemaDeGestionEscolar.Servicios.Asistencia;
using SistemaDeGestionEscolar.Servicios.Comun;

namespace SistemaDeGestionEscolar.CatalogoAcademico.Tests;

public sealed class IntegracionPermisosAvisosTests(BaseSqlPrueba database) : IClassFixture<BaseSqlPrueba>
{
    private GestionEscolarContext Contexto() => new(new DbContextOptionsBuilder<GestionEscolarContext>()
        .UseSqlServer(database.ConnectionString).Options);

    [SqlTheory]
    [InlineData("Director", true)]
    [InlineData("Subdirector", true)]
    [InlineData("Estudiante", false)]
    [InlineData("Tutor", false)]
    public async Task ActoresDeCU04PuedenConsultarSinAmpliarPermisosDeAsignacion(string rol, bool puedeAsignar)
    {
        await using var app=new AplicacionPrueba(database.ConnectionString);
        using var client=app.Cliente(rol);
        var result=await client.GetAsync("/MallaCurricular/Consultar?IdGestion=1&IdCurso=1&IdParalelo=1");
        Assert.Equal(HttpStatusCode.OK,result.StatusCode);
        var html=WebUtility.HtmlDecode(await result.Content.ReadAsStringAsync());
        Assert.Contains("Materias de la malla curricular",html);
        Assert.DoesNotContain("Su usuario no tiene permiso",html);
        var opciones=MenuModulos.Para(rol).SelectMany(s=>s.Opciones).ToList();
        Assert.Contains(opciones,o=>o.Pagina=="/MallaCurricular/Consultar");
        Assert.Equal(puedeAsignar,opciones.Any(o=>o.Pagina=="/MallaCurricular/Asignar"));
        Assert.Equal(puedeAsignar,html.Contains("Ir a asignación"));
        var asignacion=await client.GetAsync("/MallaCurricular/Asignar");
        Assert.Equal(puedeAsignar?HttpStatusCode.OK:HttpStatusCode.Forbidden,asignacion.StatusCode);
        if(!puedeAsignar)
        {
            var escritura=await client.PostAsync("/MallaCurricular/Asignar?handler=ConfirmarAsignacion",
                new FormUrlEncodedContent(new Dictionary<string,string>{{"IdGestion","1"},{"IdCurso","1"},{"IdParalelo","1"},{"ListaConfirmada","true"}}));
            Assert.Equal(HttpStatusCode.Forbidden,escritura.StatusCode);
        }
    }

    [SqlTheory]
    [InlineData(null)]
    [InlineData("Docente")]
    [InlineData("Bibliotecario")]
    public async Task ConsultaDeMallaConservaRestriccionesParaOtrosActores(string? rol)
    {
        await using var app=new AplicacionPrueba(database.ConnectionString);using var client=app.Cliente(rol);
        Assert.Equal(rol is null?HttpStatusCode.Unauthorized:HttpStatusCode.Forbidden,
            (await client.GetAsync("/MallaCurricular/Consultar")).StatusCode);
    }

    [SqlFact]
    public async Task AvisosDistinguenPeriodoInformadoYNoSeRepitenAlCambiarElReloj()
    {
        await using var db=Contexto();var reloj=new RelojPrueba(new(2026,12,9,8,0,0));
        var notifier=new NotificadorFaltasRecurrentesProvisional(db,new NotificacionService(db,reloj));
        Task<List<Notificacion>> Avisos() => db.Notificaciones.AsNoTracking()
            .Where(n=>n.Tipo==NotificadorFaltasRecurrentesProvisional.Tipo&&n.IdReferencia==1).ToListAsync();
        var antes=(await Avisos()).Count;
        await notifier.NotificarAsync(1,2026,11,5,0);
        var noviembre=await Avisos();Assert.True(noviembre.Count>antes);
        Assert.All(noviembre.Skip(antes),n=>Assert.Equal(reloj.Ahora,n.FechaCreacion));
        await notifier.NotificarAsync(1,2026,12,5,0);
        var diciembre=await Avisos();Assert.Equal(2*(noviembre.Count-antes)+antes,diciembre.Count);
        Assert.Contains(diciembre,n=>n.Asunto.StartsWith("Faltas recurrentes (11/2026)"));
        Assert.Contains(diciembre,n=>n.Asunto.StartsWith("Faltas recurrentes (12/2026)"));
        await notifier.NotificarAsync(1,2026,11,6,1);
        reloj.Ahora=new(2027,1,5,8,0,0);
        await notifier.NotificarAsync(1,2026,12,7,1);
        Assert.Equal(diciembre.Count,(await Avisos()).Count);
        await notifier.NotificarAsync(1,2025,11,5,0);
        Assert.Equal(diciembre.Count+noviembre.Count-antes,(await Avisos()).Count);
    }

    [SqlFact]
    public async Task AvisosAnterioresSeReconocenPorSuPeriodoSinUsarLaFechaDeCreacion()
    {
        await using var db=Contexto();var reloj=new RelojPrueba(new(2026,12,9,8,0,0));
        var avisos=new NotificacionService(db,reloj);
        avisos.Crear(1,NotificadorFaltasRecurrentesProvisional.Tipo,"Faltas recurrentes de prueba",
            "El estudiante acumula 5 falta(s) sin justificar en 11/2026. Comuníquese con dirección.","Inscripcion",2);
        await db.SaveChangesAsync();
        var notifier=new NotificadorFaltasRecurrentesProvisional(db,avisos);
        var antes=await db.Notificaciones.CountAsync(n=>n.Tipo==NotificadorFaltasRecurrentesProvisional.Tipo&&n.IdReferencia==2);
        await notifier.NotificarAsync(2,2026,11,5,0);
        Assert.Equal(antes,await db.Notificaciones.CountAsync(n=>n.Tipo==NotificadorFaltasRecurrentesProvisional.Tipo&&n.IdReferencia==2));
        await notifier.NotificarAsync(2,2026,12,5,0);
        Assert.True(await db.Notificaciones.CountAsync(n=>n.Tipo==NotificadorFaltasRecurrentesProvisional.Tipo&&n.IdReferencia==2)>antes);
    }

    [SqlFact]
    public async Task AvisosSimultaneosSePublicanUnaSolaVezPorPeriodo()
    {
        await Task.WhenAll(Enumerable.Range(0, 4).Select(async _ =>
        {
            await using var db = Contexto();
            var reloj = new RelojPrueba(new(2026, 12, 9, 8, 0, 0));
            await new NotificadorFaltasRecurrentesProvisional(db, new NotificacionService(db, reloj))
                .NotificarAsync(1, 2022, 7, 8, 1);
        }));
        await using var lectura = Contexto();
        var avisos = await lectura.Notificaciones.AsNoTracking().Where(n => n.Tipo == "FaltasRecurrentes"
            && n.IdReferencia == 1 && n.Asunto.StartsWith("Faltas recurrentes (07/2022)")).ToListAsync();
        Assert.NotEmpty(avisos);
        Assert.All(avisos.GroupBy(n => n.IdPersonaDestino), grupo => Assert.Single(grupo));
        Assert.All(avisos, n =>
        {
            Assert.Equal("Enviada", n.Estado);
            Assert.Equal(n.FechaCreacion, n.FechaEnvio);
            Assert.Equal(1, n.Intentos);
        });
    }

    [SqlTheory]
    [InlineData("Director")]
    [InlineData("Subdirector")]
    [InlineData("Secretario")]
    [InlineData("Administrativo")]
    [InlineData("Docente")]
    [InlineData("Estudiante")]
    [InlineData("Tutor")]
    [InlineData("Bibliotecario")]
    public async Task CadaRolPuedeConsultarSusAvisosSinAbrirElCatalogoAlTutor(string rol)
    {
        await using var app = new AplicacionPrueba(database.ConnectionString);
        using var client = app.Cliente(rol);
        client.DefaultRequestHeaders.Add("X-Test-Persona", "1");
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Estrella/Notificaciones")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/estrella/notificaciones/mias")).StatusCode);
        Assert.Contains(MenuModulos.Para(rol).SelectMany(s => s.Opciones), o => o.Pagina == "/Estrella/Notificaciones");
        if (rol == "Tutor")
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/Estrella/Catalogo")).StatusCode);
    }

    [SqlFact]
    public async Task AvisoAcademicoAnteriorPuedeLeerseSoloPorSuDestinatario()
    {
        await using var db = Contexto();
        new NotificacionService(db, new RelojPrueba(new(2026, 12, 9, 8, 0, 0)))
            .Crear(1, "FaltasRecurrentes", "Aviso académico anterior", "Contenido del aviso", "Inscripcion", 1);
        await db.SaveChangesAsync();
        var id = await db.Notificaciones.Where(n => n.Asunto == "Aviso académico anterior")
            .Select(n => n.IdNotificacion).SingleAsync();
        await using var app = new AplicacionPrueba(database.ConnectionString);
        using var scope = app.Services.CreateScope();
        var alertas = scope.ServiceProvider.GetRequiredService<ControlAlertas>();
        var propios = await alertas.PersonalesAsync(1, new FiltroAvisos(), default);
        var aviso = Assert.Single(propios.Avisos.Items, n => n.IdNotificacion == id);
        Assert.Null(aviso.IdPrestamoRelacionado);
        var ajenos = await alertas.PersonalesAsync(2, new FiltroAvisos(), default);
        Assert.DoesNotContain(ajenos.Avisos.Items, n => n.IdNotificacion == id);
        Assert.Equal(ResultadoAlerta.NoEncontrada, await alertas.MarcarLeidaAsync(2, id, default));
        Assert.Equal(ResultadoAlerta.Correcto, await alertas.MarcarLeidaAsync(1, id, default));
        Assert.Equal(ResultadoAlerta.Correcto, await alertas.MarcarLeidaAsync(1, id, default));
        Assert.DoesNotContain((await alertas.PersonalesAsync(1, new FiltroAvisos { NoLeidas = true }, default))
            .Avisos.Items, n => n.IdNotificacion == id);
    }

    private sealed class RelojPrueba(DateTime ahora) : IReloj
    {
        public DateTime Ahora { get; set; }=ahora;
        public DateOnly Hoy=>DateOnly.FromDateTime(Ahora);
        public bool EsSimulado=>true;
    }
}
