using Microsoft.EntityFrameworkCore;

namespace Estrella.Infrastructure.Datos;

public partial class EstrellaContext
{
    partial void OnModelCreatingPartial(ModelBuilder modelBuilder) => modelBuilder.HasDefaultSchema("dbo");
}
