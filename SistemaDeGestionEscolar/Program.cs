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
        builder.Configuration.GetConnectionString("GestionEscolar")
        ?? throw new InvalidOperationException(
            "Falta ConnectionStrings:GestionEscolar.")));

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

var app = builder.Build();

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
