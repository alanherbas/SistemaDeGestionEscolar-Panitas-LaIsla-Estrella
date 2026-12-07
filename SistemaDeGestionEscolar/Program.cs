using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SistemaDeGestionEscolar.Controllers;
using SistemaDeGestionEscolar.Data;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico;
using SistemaDeGestionEscolar.Modulos.Malla.Data;

var cultura = new CultureInfo("es-BO");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages()
    .AddMvcOptions(o =>
        o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

// ALAN HERBAS - CU01 Y CU02
builder.Services.AddCatalogoAcademico();

// FABRIZIO MENDOZA - CU03 Y CU04
builder.Services.AddDbContext<EscolarContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("MallaCurricularDemo")
        ?? throw new InvalidOperationException(
            "Falta ConnectionStrings:MallaCurricularDemo.")));

// CRISTHIAN BULLAIN - CU05 Y CU06
// El modulo utiliza IConfiguration directamente.

// RODOLFO JIMENEZ - CU07 Y CU08
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ConexionSql>();
builder.Services.AddScoped<UsuarioActual>();
builder.Services.AddScoped<InscripcionRepository>();
builder.Services.AddScoped<RetiroRepository>();
builder.Services.AddScoped<InscripcionesController>();
builder.Services.AddScoped<RetirosController>();

// CÉSAR ALIAGA - CU09
builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<SistemaDeGestionEscolar.Datos.ConsultaInscripcionesContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("GestionEscolar")
        ?? throw new InvalidOperationException("Falta ConnectionStrings:GestionEscolar.")));
builder.Services.AddScoped<SistemaDeGestionEscolar.Servicios.Consultas.ConsultaEstudiantesInscritosService>();

var app = builder.Build();

// Inicializacion opcional de la base de demostracion.
if (builder.Configuration.GetValue<bool>("MallaCurricular:InicializarDemo"))
{
    var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(
        builder.Configuration.GetConnectionString("MallaCurricularDemo"));

    if (!string.Equals(connection.InitialCatalog,
        "PanitasMallaFabrizioDB",
        StringComparison.OrdinalIgnoreCase))
    {
        throw new InvalidOperationException(
            "La inicializacion solo se permite en la base demo.");
    }

    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<EscolarContext>();
    await db.Database.EnsureCreatedAsync();
    await DatosDemo.Inicializar(db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseCatalogoAcademico();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapCatalogoAcademicoModulo();

app.Run();

public partial class Program;
