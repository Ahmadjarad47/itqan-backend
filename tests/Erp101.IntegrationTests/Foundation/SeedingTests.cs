using Erp101.Infrastructure;
using Erp101.IntegrationTests.Infrastructure;
using Erp101.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

#pragma warning disable EF1003 // The table names and filters are the constants below.

namespace Erp101.IntegrationTests.Foundation;

/// <summary>Deleting seeded records must not stop the next start, and must not bring them back.</summary>
[Collection(ApiCollection.Name)]
public sealed class SeedingTests(ApiFactory factory)
{
    [Theory]
    [InlineData("people.roles", "is_system = false")]
    [InlineData("people.departments", "true")]
    [InlineData("production.workstations", "true")]
    [InlineData("procurement.suppliers", "true")]
    [InlineData("custom.field_definitions", "true")]
    [InlineData("org.projects", "true")]
    [InlineData("org.programs", "true")]
    public async Task Seeding_again_after_a_soft_delete_works_and_revives_nothing(string table, string filter)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var ids = await db.Database.SqlQueryRaw<Guid>("SELECT id AS \"Value\" FROM " + table + " WHERE is_deleted = false AND " + filter).ToListAsync();
        Assert.NotEmpty(ids);
        var mark = "UPDATE " + table + " SET is_deleted = {1} WHERE id = ANY({0})";
        await db.Database.ExecuteSqlRawAsync(mark, ids.ToArray(), true);
        try
        {
            await factory.Services.SeedDatabaseAsync(factory.Services.GetRequiredService<IConfiguration>());

            var live = "SELECT count(*)::int AS \"Value\" FROM " + table + " WHERE is_deleted = false AND " + filter;
            Assert.Equal(0, (await db.Database.SqlQueryRaw<int>(live).ToListAsync()).Single());
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync(mark, ids.ToArray(), false);
        }
    }
}
