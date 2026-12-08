using System.Net;
using Microsoft.AspNetCore.Hosting;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;
using SistemaDeGestionEscolar.Datos;
using SistemaDeGestionEscolar.Servicios.Consultas;
using SistemaDeGestionEscolar.Modulos.Inscripciones;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;
using IM=SistemaDeGestionEscolar.Modulos.Inscripciones.Models;

namespace SistemaDeGestionEscolar.CatalogoAcademico.Tests;

public sealed class ConsultaInscritosTests(BaseSqlPrueba database) : IClassFixture<BaseSqlPrueba>
{
    private ConsultaInscripcionesContext Contexto() => new(new DbContextOptionsBuilder<ConsultaInscripcionesContext>().UseSqlServer(database.ConnectionString).Options);
    private static ConsultaEstudiantesInscritosService Servicio(ConsultaInscripcionesContext db,string? rol="Director") => new(db,new HttpContextAccessor
    {
        HttpContext=new DefaultHttpContext{User=new ClaimsPrincipal(rol is null?new ClaimsIdentity():new ClaimsIdentity([new Claim(ClaimTypes.Role,rol)],"Prueba"))}
    });
    // Usuario con sesión iniciada (Directora, idUsuario 1) tal como lo arma el inicio de sesión integrado.
    private static SistemaDeGestionEscolar.Seguridad.UsuarioActual Usuario() => new(new HttpContextAccessor
    {
        HttpContext=new DefaultHttpContext{User=SistemaDeGestionEscolar.Seguridad.Sesion.CrearPrincipal(1,null,"Directora","Director")}
    });
    private async Task<int> Numero(string sql)
    {
        await using var cn=new SqlConnection(database.ConnectionString);await cn.OpenAsync();await using var cmd=new SqlCommand(sql,cn);return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }
    [SqlFact]
    public async Task ConsultaVistaCompartidaConResumenSinModificarDatos()
    {
        await using var db=Contexto();var servicio=Servicio(db);
        var antes=await Numero("SELECT COUNT(*) FROM Auditoria");
        var total=await Numero("SELECT COUNT(*) FROM Inscripcion WHERE idGestion=1");
        var r=await servicio.BuscarAsync(new(1,null,null,"Todos",null),default);
        Assert.Equal(total,r.Total);Assert.Equal(total,r.Resumen.Total);
        Assert.Equal(r.Resumen.Total,r.Resumen.Activas+r.Resumen.Pendientes+r.Resumen.RetiradasOAnuladas);
        Assert.Empty(db.ChangeTracker.Entries());Assert.Equal(antes,await Numero("SELECT COUNT(*) FROM Auditoria"));
        Assert.Contains(await servicio.GestionesAsync(default),g=>g.Id==1);
        Assert.All(await servicio.ParalelosAsync(1,default),p=>Assert.Contains(p.Texto,new[]{"A · Mañana","B · Mañana"}));
    }
    [SqlFact]
    public async Task FiltraCursoParaleloEstadoTextoYPagina()
    {
        await using var db=Contexto();var servicio=Servicio(db);
        var r=await servicio.BuscarAsync(new(1,1,1,"Activa","RUDE-80001",999),default);
        Assert.Single(r.Filas);Assert.Equal("RUDE-80001",r.Filas[0].CodigoRude);Assert.Equal(1,r.Pagina);Assert.Equal("Activa",r.Filas[0].Estado);
        var vacio=await servicio.BuscarAsync(new(1,1,1,"Todos","INEXISTENTE-CU09",-10),default);
        Assert.Empty(vacio.Filas);Assert.Equal(0,vacio.Total);Assert.Equal(0,vacio.Desde);Assert.Equal(0,vacio.Hasta);Assert.Equal(1,vacio.Pagina);
    }
    [SqlTheory]
    [InlineData(999,null,null,"Activa")]
    [InlineData(1,999,null,"Activa")]
    [InlineData(1,null,1,"Activa")]
    [InlineData(1,2,1,"Activa")]
    [InlineData(1,1,999,"Activa")]
    [InlineData(1,1,1,"Desconocido")]
    public async Task RechazaFiltrosInvalidos(int gestion,int? curso,int? paralelo,string estado)
    {
        await using var db=Contexto();await Assert.ThrowsAsync<ErrorConsultaInscripciones>(()=>Servicio(db).BuscarAsync(new(gestion,curso,paralelo,estado,null),default));
    }
    [SqlFact]
    public async Task RechazaTextoDemasiadoLargo()
    {
        await using var db=Contexto();await Assert.ThrowsAsync<ErrorConsultaInscripciones>(()=>Servicio(db).BuscarAsync(new(1,null,null,"Todos",new string('x',81)),default));
    }
    [Theory]
    [InlineData(null)]
    [InlineData("Secretario")]
    public async Task ExigeDirectorEnPaginaYServicio(string? rol)
    {
        await using var app=new AplicacionPrueba(database.ConnectionString);using var http=app.Cliente(rol);
        Assert.Equal(rol is null?HttpStatusCode.Unauthorized:HttpStatusCode.Forbidden,(await http.GetAsync("/Director/EstudiantesInscritos")).StatusCode);
        await using var db=Contexto();await Assert.ThrowsAsync<ErrorConsultaInscripciones>(()=>Servicio(db,rol).GestionesAsync(default));
    }
    [SqlFact]
    public async Task PaginaPresentaBusquedaErroresYResultadoVacio()
    {
        await using var app=new AplicacionPrueba(database.ConnectionString);using var http=app.Cliente();
        var inicio=WebUtility.HtmlDecode(await http.GetStringAsync("/Director/EstudiantesInscritos"));Assert.Contains("Seleccione los filtros",inicio);
        var lista=await http.GetStringAsync("/Director/EstudiantesInscritos?Buscar=true&Gestion=1&Curso=1&Paralelo=1&Estado=Activa");Assert.Contains("tblListaEstudiantes",lista);Assert.Contains("RUDE-80001",lista);
        var vacio=WebUtility.HtmlDecode(await http.GetStringAsync("/Director/EstudiantesInscritos?Buscar=true&Gestion=1&Texto=INEXISTENTE-CU09"));Assert.Contains("No se encontraron",vacio);
        var error=WebUtility.HtmlDecode(await http.GetStringAsync("/Director/EstudiantesInscritos?Buscar=true&Gestion=1&Curso=2&Paralelo=1"));Assert.Contains("no pertenece al curso",error);
        var malformado=WebUtility.HtmlDecode(await http.GetStringAsync("/Director/EstudiantesInscritos?Buscar=true&Gestion=abc"));Assert.Contains("no son válidos",malformado);
    }
    [SqlFact]
    public async Task RegistroModificacionYAnulacionSeReflejanEnLaConsulta()
    {
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["ConnectionStrings:GestionEscolar"]=database.ConnectionString}).Build();
        var modulo=new ModuloInscripciones(config,Usuario());var sufijo=Guid.NewGuid().ToString("N")[..10];var rude="CU09"+sufijo;
        var estudiante=new IM.Estudiante{Ci="CI"+sufijo,Nombres="Consulta",Apellidos="Integración",FechaNacimiento=new DateOnly(2013,5,10)};
        var constancia=await modulo.Registro.ConfirmarInscripcionAsync(estudiante,new(){IdGestion=2,IdCurso=1,IdParalelo=1,CodigoRude=rude},default);
        var id=await Numero($"SELECT idInscripcion FROM Constancia WHERE idConstancia={constancia}");
        await using var db=Contexto();var servicio=Servicio(db);
        Assert.Single((await servicio.BuscarAsync(new(2,1,1,"Todos",rude),default)).Filas);
        await modulo.Modificacion.ConfirmarCambiosAsync(id,new CambiosInscripcion{Estudiante=estudiante,IdParalelo=2},default);
        Assert.Empty((await servicio.BuscarAsync(new(2,1,1,"Todos",rude),default)).Filas);
        Assert.Single((await servicio.BuscarAsync(new(2,1,2,"Todos",rude),default)).Filas);
        var conexion=new SistemaDeGestionEscolar.Data.ConexionSql(config);
        var bajas=new SistemaDeGestionEscolar.Controllers.InscripcionesController(new(conexion),Usuario(),TimeProvider.System);
        var resultado=await bajas.AnularInscripcionAsync(id,"Solicitud familiar","Integración CU09");Assert.True(resultado.Exito,resultado.Mensaje);
        Assert.Single((await servicio.BuscarAsync(new(2,1,2,"Anulada",rude),default)).Filas);
        Assert.Empty((await servicio.BuscarAsync(new(2,1,2,"Activa",rude),default)).Filas);
    }
    [SqlFact]
    public async Task RetiroSeReflejaEnConsultaSinPerderCalificaciones()
    {
        var config=new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>{["ConnectionStrings:GestionEscolar"]=database.ConnectionString}).Build();
        var conexion=new SistemaDeGestionEscolar.Data.ConexionSql(config);
        var retiros=new SistemaDeGestionEscolar.Controllers.RetirosController(new(conexion),new(conexion),Usuario(),TimeProvider.System);
        var antes=await Numero("SELECT COUNT(*) FROM Calificacion WHERE idInscripcion=2");
        var resultado=await retiros.RegistrarRetiroAsync(new(){IdInscripcion=2,Tipo=SistemaDeGestionEscolar.Models.TipoRetiro.Retiro,Fecha=new DateTime(2026,11,30),MotivoPrincipal="Cambio de domicilio de la familia"});
        Assert.True(resultado.Exito,resultado.Mensaje);
        await using var db=Contexto();var servicio=Servicio(db);
        Assert.Single((await servicio.BuscarAsync(new(1,1,1,"Retirada","RUDE-80002"),default)).Filas);
        Assert.Empty((await servicio.BuscarAsync(new(1,1,1,"Activa","RUDE-80002"),default)).Filas);
        Assert.Equal(antes,await Numero("SELECT COUNT(*) FROM Calificacion WHERE idInscripcion=2"));
    }
    [SqlFact]
    public async Task PaginacionDe25FilasConservaFiltrosYNoRepiteEstudiantes()
    {
        var prefijo="PG"+Guid.NewGuid().ToString("N")[..8];
        await using(var cn=new SqlConnection(database.ConnectionString))
        {
            await cn.OpenAsync();await using var cmd=new SqlCommand("""
                DECLARE @n int=1;
                WHILE @n<=28 BEGIN
                    DECLARE @codigo nvarchar(30)=@prefijo+RIGHT('00'+CAST(@n AS varchar(2)),2);
                    INSERT Persona(ci,nombres,apellidos) VALUES(@codigo,N'Prueba',N'Paginación');
                    DECLARE @id int=CAST(SCOPE_IDENTITY() AS int);
                    INSERT Estudiante(idPersona,codigoRude,fechaIngreso,estado) VALUES(@id,@codigo,CAST(GETDATE() AS date),N'Activo');
                    INSERT Inscripcion(idEstudiante,idParalelo,idGestion,idUsuarioRegistro,fechaInscripcion,estado,pagoInicial,documentacionCompleta)
                    VALUES(@id,2,2,1,GETDATE(),N'Activa',0,0);
                    SET @n=@n+1;
                END
                """,cn);cmd.Parameters.AddWithValue("@prefijo",prefijo);await cmd.ExecuteNonQueryAsync();
        }
        await using var db=Contexto();var service=Servicio(db);
        var primera=await service.BuscarAsync(new(2,1,2,"Activa",prefijo,1),default);
        var segunda=await service.BuscarAsync(new(2,1,2,"Activa",prefijo,2),default);
        Assert.Equal(28,primera.Total);Assert.Equal(25,primera.Filas.Count);Assert.Equal(3,segunda.Filas.Count);
        Assert.True(primera.HaySiguiente);Assert.True(segunda.HayAnterior);Assert.False(segunda.HaySiguiente);
        Assert.Empty(primera.Filas.Select(f=>f.IdInscripcion).Intersect(segunda.Filas.Select(f=>f.IdInscripcion)));
        await using var app=new AplicacionPrueba(database.ConnectionString);using var http=app.Cliente();
        var html=await http.GetStringAsync($"/Director/EstudiantesInscritos?Buscar=true&Gestion=2&Curso=1&Paralelo=2&Estado=Activa&Texto={prefijo}");
        Assert.Contains("Pagina=2",html);Assert.Contains("Gestion=2",html);Assert.Contains("Texto="+prefijo,html);
    }
    [BrowserFact]
    public async Task ConsultaFuncionaEnNavegadorYRecargaParalelos()
    {
        await using var app=new AplicacionPrueba(database.ConnectionString);
        app.UseKestrel(o=>o.Listen(IPAddress.Loopback,0,l=>l.UseHttps()));using var http=app.CreateClient();
        using var playwright=await Playwright.CreateAsync();
        await using var browser=await playwright.Chromium.LaunchAsync(new(){Headless=true,Channel=Environment.GetEnvironmentVariable("PANITAS_BROWSER_CHANNEL")});
        await using var context=await browser.NewContextAsync(new(){BaseURL=http.BaseAddress!.ToString(),IgnoreHTTPSErrors=true,ExtraHTTPHeaders=new Dictionary<string,string>{{"X-Test-Role","Director"}},ViewportSize=new(){Width=1440,Height=1050}});
        var page=await context.NewPageAsync();var errores=new List<string>();page.PageError+=(_,e)=>errores.Add(e);
        await page.GotoAsync("/");await page.Locator("a[href='/Director/EstudiantesInscritos']").First.ClickAsync();
        await page.Locator("#Curso").SelectOptionAsync("1");
        await Expect(page.Locator("#Paralelo option")).ToHaveCountAsync(3);
        await page.Locator("#Paralelo").SelectOptionAsync("1");await page.Locator("#Estado").SelectOptionAsync("Todos");
        await page.GetByRole(AriaRole.Button,new(){Name="Buscar",Exact=true}).ClickAsync();
        await Expect(page.Locator("#tblListaEstudiantes")).ToBeVisibleAsync();
        await Expect(page.Locator("#tblListaEstudiantes")).ToContainTextAsync("RUDE-80001");
        await page.EvaluateAsync("document.fonts.ready");
        if(Environment.GetEnvironmentVariable("PANITAS_CU09_EVIDENCIA") is string output)
        {Directory.CreateDirectory(output);await page.ScreenshotAsync(new(){Path=Path.Combine(output,"CU09_consulta.png")});}
        await page.Locator("#Texto").FillAsync("SIN-COINCIDENCIAS-CU09");await page.GetByRole(AriaRole.Button,new(){Name="Buscar",Exact=true}).ClickAsync();
        await Expect(page.GetByText("No se encontraron estudiantes inscritos con los filtros seleccionados.",new(){Exact=true})).ToBeVisibleAsync();
        await page.GetByRole(AriaRole.Link,new(){Name="Limpiar",Exact=true}).ClickAsync();
        await Expect(page.Locator("#Texto")).ToHaveValueAsync("");
        await page.Locator("#Curso").SelectOptionAsync("2");
        await Expect(page.Locator("#Paralelo option[value='1']")).ToHaveCountAsync(0);
        await page.SetViewportSizeAsync(390,844);
        var desborde=await page.EvaluateAsync<string>("JSON.stringify([...document.querySelectorAll('body *')].filter(e=>e.getBoundingClientRect().right>innerWidth+1).slice(0,12).map(e=>({tag:e.tagName,clase:e.className,ancho:e.getBoundingClientRect().width})))");
        Assert.True(await page.EvaluateAsync<bool>("document.documentElement.scrollWidth <= innerWidth + 1"),desborde);
        Assert.Empty(errores);
    }
}

public sealed class SqlTheoryAttribute : TheoryAttribute
{
    public SqlTheoryAttribute()
    {
        if(string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PANITAS_SQL_SCRIPT")))
            Skip="Requiere PANITAS_SQL_SCRIPT para ejecutar sobre una base SQL temporal.";
    }
}
