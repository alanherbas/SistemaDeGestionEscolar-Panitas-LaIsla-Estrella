using Microsoft.AspNetCore.Mvc.RazorPages;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Api;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Data;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Models;
using SistemaDeGestionEscolar.Modulos.CatalogoAcademico.Services;

namespace SistemaDeGestionEscolar.Modulos.CatalogoAcademico;

/// <summary>Registro de servicios, permisos y endpoints del catálogo académico CU01/CU02.</summary>
public static class ModuloCatalogoAcademico
{
    public static IServiceCollection AddCatalogoAcademico(this IServiceCollection services)
    {
        services.Configure<RazorPagesOptions>(options =>
            options.Conventions.AuthorizeFolder("/Academico", "AdministrarCatalogoAcademico"));
        services.AddScoped<CatalogoAcademicoService>();
        services.AddScoped<ICatalogoAcademicoRepository>(provider =>
            new SqlCatalogoAcademicoRepository(Conexion(provider)));
        services.AddScoped(provider => new ConsultaOcupacion(Conexion(provider)));
        services.AddProblemDetails();
        services.AddExceptionHandler<ErroresAcademicosHandler>();
        services.AddHealthChecks();
        // Integración: el esquema de cookies y el antiforgery se registran una sola vez en Program.cs
        // (Seguridad/Sesion.cs). Aquí se conserva solo la política del catálogo, como pedía el README.
        services.AddAuthorization(options => options.AddPolicy("AdministrarCatalogoAcademico", policy =>
            policy.RequireAuthenticatedUser().RequireRole("Director")));
        return services;
    }

    public static IEndpointRouteBuilder MapCatalogoAcademicoModulo(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapCatalogoAcademico();
        endpoints.MapHealthChecks("/health");
        return endpoints;
    }

    private static string Conexion(IServiceProvider provider) =>
        provider.GetRequiredService<IConfiguration>().GetConnectionString("GestionEscolar")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:GestionEscolar antes de utilizar el catálogo académico.");
}
