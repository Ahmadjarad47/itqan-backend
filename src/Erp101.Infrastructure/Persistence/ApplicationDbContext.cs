using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Infrastructure.Persistence;

/// <summary>
/// The single EF Core context over PostgreSQL. Each business module maps its tables
/// in its own schema through IEntityTypeConfiguration classes under Persistence/Configurations.
/// </summary>
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options), IUnitOfWork
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AssemblyReference).Assembly);
        base.OnModelCreating(modelBuilder);
        ApplyEntityConventions(modelBuilder);
    }

    /// <summary>
    /// Rules every <see cref="Entity"/> gets without repeating them in each configuration:
    /// <c>Version</c> is PostgreSQL's <c>xmin</c> (optimistic concurrency), domain events are not columns.
    /// </summary>
    private static void ApplyEntityConventions(ModelBuilder modelBuilder)
    {
        var roots = modelBuilder.Model.GetEntityTypes()
            .Where(t => t.BaseType is null && !t.IsOwned() && t.ClrType.IsAssignableTo(typeof(Entity)))
            .Select(t => t.ClrType)
            .ToList();

        foreach (var type in roots)
        {
            var entity = modelBuilder.Entity(type);
            entity.Ignore(nameof(Entity.DomainEvents));
            entity.Property(nameof(Entity.Version)).IsRowVersion();
        }
    }
}
