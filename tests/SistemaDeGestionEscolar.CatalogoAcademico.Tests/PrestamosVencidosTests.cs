using Estrella.Application.Gestion;
using Estrella.Infrastructure.Datos;
using Estrella.Infrastructure.Datos.Entidades;
using Estrella.Web.Pages.Estrella;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace SistemaDeGestionEscolar.CatalogoAcademico.Tests;

public sealed class PrestamosVencidosTests(BaseSqlPrueba database) : IClassFixture<BaseSqlPrueba>
{
    [SqlFact]
    public async Task VencimientoRespetaHoraLimiteDevolucionesParcialesYDevolucionCompleta()
    {
        await using var app = new AplicacionPrueba(database.ConnectionString);
        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EstrellaContext>();
        var prestamo = await db.Prestamo.Include(p => p.DetallePrestamo).SingleAsync(p => p.IdPrestamo == 2);
        prestamo.FechaDevolucionPrevista = new(2026, 12, 9, 10, 0, 0);
        var tiempo = new TiempoPrueba { Instante = new(2026, 12, 9, 14, 0, 0, TimeSpan.Zero) };
        var pagina = new PrestamosModel(db, new RelojEscolar(tiempo));

        foreach (var estado in new[] { "Prestado", "DevueltoParcial" })
        {
            prestamo.Estado = estado;
            await db.SaveChangesAsync();
            // En el instante de devolución todavía no está vencido.
            pagina.Estado = "Vencido";
            await pagina.OnGetAsync(null, 2, default);
            Assert.DoesNotContain(pagina.Filas, p => p.IdPrestamo == 2);
            Assert.Equal(estado, pagina.EstadoVisible(pagina.Detalle!));

            tiempo.Instante = tiempo.Instante.AddSeconds(1);
            await pagina.OnGetAsync(null, 2, default);
            Assert.Contains(pagina.Filas, p => p.IdPrestamo == 2);
            Assert.DoesNotContain(pagina.Filas, p => p.IdPrestamo == 1); // Ya devuelto.
            Assert.Equal("Vencido", pagina.EstadoVisible(pagina.Detalle!));
            pagina.Estado = estado;
            await pagina.OnGetAsync(null, null, default);
            Assert.DoesNotContain(pagina.Filas, p => p.IdPrestamo == 2);
            tiempo.Instante = tiempo.Instante.AddSeconds(-1);
        }

        tiempo.Instante = tiempo.Instante.AddHours(1);
        db.Devolucion.Add(new Devolucion
        {
            IdPrestamo = 2, IdPersonalRecibe = 6, FechaDevolucion = new(2026, 12, 9, 11, 0, 0),
            DetalleDevolucion = prestamo.DetallePrestamo.Select(d => new DetalleDevolucion
                { IdDetallePrestamo = d.IdDetallePrestamo, Resultado = "Bueno" }).ToList()
        });
        await db.SaveChangesAsync();
        pagina.Estado = "Vencido";
        await pagina.OnGetAsync(null, 2, default);
        Assert.DoesNotContain(pagina.Filas, p => p.IdPrestamo == 2);
        Assert.NotEqual("Vencido", pagina.EstadoVisible(pagina.Detalle!));
    }

    private sealed class TiempoPrueba : TimeProvider
    {
        public DateTimeOffset Instante { get; set; }
        public override DateTimeOffset GetUtcNow() => Instante;
    }
}
