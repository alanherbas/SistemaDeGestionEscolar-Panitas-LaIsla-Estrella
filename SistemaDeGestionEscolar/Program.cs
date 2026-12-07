using System.Globalization;
using SistemaDeGestionEscolar.Controllers;
using SistemaDeGestionEscolar.Data;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico;

var cultura = new CultureInfo("es-BO");
CultureInfo.DefaultThreadCurrentCulture = cultura;
CultureInfo.DefaultThreadCurrentUICulture = cultura;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages()
    .AddMvcOptions(o =>
        o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);

// ALAN HERBAS - CU01 Y CU02
builder.Services.AddCatalogoAcademico();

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
