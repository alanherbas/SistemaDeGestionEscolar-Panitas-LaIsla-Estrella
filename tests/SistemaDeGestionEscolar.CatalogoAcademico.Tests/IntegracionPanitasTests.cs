using System.Net;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;
using SistemaDeGestionEscolar.Modulos.Malla.Data;
using SistemaDeGestionEscolar.Modulos.Malla.ViewModels;
using SistemaDeGestionEscolar.Modulos.Inscripciones;
using SistemaDeGestionEscolar.Modulos.Inscripciones.Controllers;
using IM = SistemaDeGestionEscolar.Modulos.Inscripciones.Models;
using RM = SistemaDeGestionEscolar.Models;

namespace SistemaDeGestionEscolar.CatalogoAcademico.Tests;

public sealed class IntegracionPanitasTests(BaseSqlPrueba database) : IClassFixture<BaseSqlPrueba>
{
    private async Task<int> Numero(string sql)
    {
        await using var cn = new SqlConnection(database.ConnectionString);await cn.OpenAsync();
        await using var command = new SqlCommand(sql,cn);return Convert.ToInt32(await command.ExecuteScalarAsync());
    }
    private IConfiguration Configuracion() => new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
    { ["ConnectionStrings:GestionEscolar"]=database.ConnectionString,["Sesion:IdUsuario"]="1" }).Build();
    private static FormUrlEncodedContent Asignar(int curso,int paralelo,params int[] materias) => new(
        new[]{new KeyValuePair<string,string>("IdGestion","1"),new("IdCurso",curso.ToString()),new("IdParalelo",paralelo.ToString()),new("ListaConfirmada","true")}
        .Concat(materias.Select(id=>new KeyValuePair<string,string>("MateriasIds",id.ToString()))));

    [SqlFact]
    public async Task CatalogoYMallasCompartenMateriaAsignacionYConsulta()
    {
        await using var app=new AplicacionPrueba(database.ConnectionString);using var http=app.Cliente();await AplicacionPrueba.PrepararToken(http);
        using var scope=app.Services.CreateScope();var catalogo=scope.ServiceProvider.GetRequiredService<CatalogoAcademicoService>();
        var materia=await catalogo.CrearMateriaAsync(new("IN"+Guid.NewGuid().ToString("N")[..10],"Materia compartida de integración",null,null,7));
        var options=new DbContextOptionsBuilder<EscolarContext>().UseSqlServer(database.ConnectionString).Options;
        await using(var db=new EscolarContext(options))
        {
            var vm=await ConsultasMalla.CargarFiltros(db,new(){IdGestion=1,IdCurso=1,IdParalelo=1},false);
            Assert.Contains(vm.Disponibles,m=>m.IdMateria==materia.IdMateria);Assert.All(vm.Paralelos,p=>Assert.Equal(1,p.IdCurso));
        }
        Assert.Equal(HttpStatusCode.Redirect,(await http.PostAsync("/MallaCurricular/Asignar?handler=ConfirmarAsignacion",Asignar(1,1,materia.IdMateria))).StatusCode);
        Assert.Equal(7,await Numero($"SELECT horasSemanales FROM DetalleMalla WHERE idMateria={materia.IdMateria}"));
        await using(var db=new EscolarContext(options))
        {
            var vm=await ConsultasMalla.CargarFiltros(db,new(){IdGestion=1,IdCurso=1,IdParalelo=1},true);
            Assert.Contains(vm.Asignadas,a=>a.IdMateria==materia.IdMateria);
        }
        var consulta=await http.GetStringAsync("/MallaCurricular/Consultar?IdGestion=1&IdCurso=1&IdParalelo=1");Assert.Contains(materia.Nombre,WebUtility.HtmlDecode(consulta));
        await http.PostAsync("/MallaCurricular/Asignar?handler=ConfirmarAsignacion",Asignar(1,1));
        Assert.Equal(0,await Numero($"SELECT CAST(activo AS int) FROM DetalleMalla WHERE idMateria={materia.IdMateria}"));
        await http.PostAsync("/MallaCurricular/Asignar?handler=ConfirmarAsignacion",Asignar(1,1,materia.IdMateria));
        Assert.Equal(1,await Numero($"SELECT COUNT(*) FROM DetalleMalla WHERE idMateria={materia.IdMateria} AND activo=1"));
    }

    [SqlFact]
    public async Task MallaRechazaCursoYParaleloQueNoCorresponden()
    {
        await using var app=new AplicacionPrueba(database.ConnectionString);using var http=app.Cliente();await AplicacionPrueba.PrepararToken(http);
        var antes=await Numero("SELECT COUNT(*) FROM DetalleMalla WHERE activo=1");
        await http.PostAsync("/MallaCurricular/Asignar?handler=ConfirmarAsignacion",Asignar(2,1,1));
        Assert.Equal(antes,await Numero("SELECT COUNT(*) FROM DetalleMalla WHERE activo=1"));
        var pagina=await http.GetStringAsync("/MallaCurricular/Asignar?IdGestion=1&IdCurso=2&IdParalelo=1");
        Assert.Contains("no son válidos",WebUtility.HtmlDecode(pagina));
    }

    [SqlFact]
    public async Task MallaUsaLaConexionCompartidaRegistradaEnElHost()
    {
        await using var app=new AplicacionPrueba(database.ConnectionString);using var scope=app.Services.CreateScope();
        var db=scope.ServiceProvider.GetRequiredService<EscolarContext>();
        var actual=new SqlConnectionStringBuilder(db.Database.GetConnectionString());var esperado=new SqlConnectionStringBuilder(database.ConnectionString);
        Assert.Equal(esperado.DataSource,actual.DataSource);Assert.Equal(esperado.InitialCatalog,actual.InitialCatalog);
        Assert.NotEmpty(await db.Gestiones.AsNoTracking().ToListAsync());
    }

    [SqlFact]
    public async Task RegistroModificacionYAnulacionCompartenInscripcionYCupos()
    {
        var config=Configuracion();var modulo=new ModuloInscripciones(config);var suffix=Guid.NewGuid().ToString("N")[..10];
        var estudiante=new IM.Estudiante{Ci="IT"+suffix,Nombres="Prueba",Apellidos="Integración",FechaNacimiento=new DateOnly(2013,5,10)};
        var idConstancia=await modulo.Registro.ConfirmarInscripcionAsync(estudiante,new(){IdGestion=2,IdCurso=1,IdParalelo=1,CodigoRude="RD"+suffix},default);
        var id=await Numero($"SELECT idInscripcion FROM Constancia WHERE idConstancia={idConstancia}");
        estudiante.Telefono="71234567";
        await modulo.Modificacion.ConfirmarCambiosAsync(id,new CambiosInscripcion{Estudiante=estudiante,IdParalelo=2},default);
        Assert.Equal(2,await Numero($"SELECT idParalelo FROM Inscripcion WHERE idInscripcion={id}"));
        Assert.True(await Numero($"SELECT COUNT(*) FROM Auditoria WHERE entidad=N'Inscripcion' AND idRegistro={id}")>0);
        var conexion=new SistemaDeGestionEscolar.Data.ConexionSql(config);
        var controlador=new SistemaDeGestionEscolar.Controllers.InscripcionesController(new(conexion),new(conexion,config),TimeProvider.System);
        var resultado=await controlador.AnularInscripcionAsync(id,"Solicitud familiar","Prueba de integración");
        Assert.True(resultado.Exito,resultado.Mensaje);
        Assert.Equal(1,await Numero($"SELECT COUNT(*) FROM Inscripcion WHERE idInscripcion={id} AND estado=N'Anulada'"));
        var cupos=await modulo.Repositorio.ParalelosAsync(2,1,default);Assert.All(cupos,p=>Assert.Equal(0,p.Ocupados));
    }

    [SqlFact]
    public async Task RetiroActualizaEstadoConservaNotasYEmiteConstancia()
    {
        var config=Configuracion();var conexion=new SistemaDeGestionEscolar.Data.ConexionSql(config);
        var controlador=new SistemaDeGestionEscolar.Controllers.RetirosController(new(conexion),new(conexion),new(conexion,config),TimeProvider.System);
        var antes=await Numero("SELECT COUNT(*) FROM Calificacion c JOIN Inscripcion i ON i.idInscripcion=c.idInscripcion WHERE i.idEstudiante=8");
        var resultado=await controlador.RegistrarRetiroAsync(new(){IdInscripcion=1,Tipo=RM.TipoRetiro.Retiro,Fecha=new DateTime(2026,11,30),MotivoPrincipal="Cambio de domicilio de la familia"});
        Assert.True(resultado.Exito,resultado.Mensaje);
        Assert.Equal(antes,await Numero("SELECT COUNT(*) FROM Calificacion c JOIN Inscripcion i ON i.idInscripcion=c.idInscripcion WHERE i.idEstudiante=8"));
        Assert.Equal(1,await Numero("SELECT COUNT(*) FROM Inscripcion WHERE idInscripcion=1 AND estado=N'Retirada'"));
        Assert.Equal(1,await Numero("SELECT COUNT(*) FROM Constancia WHERE idInscripcion=1 AND tipo=N'Retiro'"));
    }
}
