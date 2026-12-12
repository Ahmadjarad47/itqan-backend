using System.Data;
using System.Linq.Expressions;
using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.CustomFields;
using Erp101.Domain.Files;
using Erp101.Domain.Inventory;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Erp101.Domain.Procurement;
using Erp101.Domain.Production;
using Erp101.Domain.Tasks;
using Erp101.Infrastructure.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Infrastructure.Persistence;

/// <summary>
/// The single EF Core context over PostgreSQL. It is also the ASP.NET Core Identity user store
/// (<see cref="Employee"/> is the user; we don't use Identity roles, our <see cref="Role"/> carries permissions).
/// Each business module maps its tables in its own schema through IEntityTypeConfiguration classes.
/// </summary>
public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityUserContext<Employee, Guid>(options), IUnitOfWork, IApplicationDbContext
{
    public DbSet<Department> Departments => Set<Department>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    public DbSet<CompanyProfile> CompanyProfiles => Set<CompanyProfile>();

    public DbSet<Domain.Organization.Program> Programs => Set<Domain.Organization.Program>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<ProjectModel> ProjectModels => Set<ProjectModel>();

    public DbSet<BomNode> BomNodes => Set<BomNode>();

    public DbSet<NodeVersion> NodeVersions => Set<NodeVersion>();

    public DbSet<NodeImpact> NodeImpacts => Set<NodeImpact>();

    public DbSet<VersionLink> VersionLinks => Set<VersionLink>();

    public DbSet<Workstation> Workstations => Set<Workstation>();

    public DbSet<StationOperation> StationOperations => Set<StationOperation>();

    public DbSet<Line> Lines => Set<Line>();

    public DbSet<OperationGroup> OperationGroups => Set<OperationGroup>();

    public DbSet<RoutingOperation> Operations => Set<RoutingOperation>();

    public DbSet<Warehouse> Warehouses => Set<Warehouse>();

    public DbSet<CatalogOption> CatalogOptions => Set<CatalogOption>();

    public DbSet<Material> Materials => Set<Material>();

    public DbSet<ProductionOrder> ProductionOrders => Set<ProductionOrder>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    public DbSet<Requisition> Requisitions => Set<Requisition>();

    public DbSet<Supplier> Suppliers => Set<Supplier>();

    public DbSet<PurchaseRequest> PurchaseRequests => Set<PurchaseRequest>();

    public DbSet<WorkTask> Tasks => Set<WorkTask>();

    public DbSet<TaskMessage> TaskMessages => Set<TaskMessage>();

    public DbSet<TaskChatRead> TaskChatReads => Set<TaskChatRead>();

    public DbSet<FieldDefinition> FieldDefinitions => Set<FieldDefinition>();

    public DbSet<Attachment> Attachments => Set<Attachment>();

    public DbSet<FileTypeRule> FileTypeRules => Set<FileTypeRule>();

    public DbSet<Folder> Folders => Set<Folder>();

    private readonly List<Func<Task>> _afterCommit = [];

    /// <summary>Queues a side effect of the running transaction (see <c>AfterCommitInterceptor</c>).</summary>
    internal void RunAfterCommit(Func<Task> work) => _afterCommit.Add(work);

    public async Task<TResult> InTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> work, CancellationToken cancellationToken = default)
        where TResult : Result
    {
        // The retrying execution strategy only allows a transaction that it can re-run as a whole.
        var outcome = await Database.CreateExecutionStrategy().ExecuteAsync(async token =>
        {
            ChangeTracker.Clear();
            _afterCommit.Clear();
            await using var transaction = await Database.BeginTransactionAsync(IsolationLevel.ReadCommitted, token);

            var result = await work(token);
            if (result.IsFailure)
            {
                await transaction.RollbackAsync(token);
                _afterCommit.Clear();
                return result;
            }

            try
            {
                await transaction.CommitAsync(token);
            }
            catch (Exception ex)
            {
                // The server may or may not have committed. Running the work again could book it twice,
                // so this is wrapped in an exception the strategy does not retry.
                throw new InvalidOperationException("The outcome of the commit is unknown.", ex);
            }

            return result;
        }, cancellationToken);

        // The transaction is closed here, so the side effects can query the database again.
        var pending = _afterCommit.ToList();
        _afterCommit.Clear();
        foreach (var effect in pending)
        {
            await effect();
        }

        return outcome;
    }

    public async Task<T> InSnapshotAsync<T>(Func<CancellationToken, Task<T>> read, CancellationToken cancellationToken = default)
    {
        if (Database.CurrentTransaction is not null)
        {
            return await read(cancellationToken); // already inside one transaction: it is the snapshot
        }

        // The retrying execution strategy only allows a transaction it can re-run as a whole; a read is safe to re-run.
        return await Database.CreateExecutionStrategy().ExecuteAsync(async token =>
        {
            await using var transaction = await Database.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
            var result = await read(token);
            await transaction.CommitAsync(token);
            return result;
        }, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity's own mapping first, then ours (which renames its tables into the people schema).
        base.OnModelCreating(builder);
        NaturalCollation.Define(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AssemblyReference).Assembly);
        MapIdentityTables(builder);
        ApplyEntityConventions(builder);
    }

    private static void MapIdentityTables(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<IdentityUserClaim<Guid>>().ToTable("employee_claims", Schemas.People);
        modelBuilder.Entity<IdentityUserLogin<Guid>>().ToTable("employee_logins", Schemas.People);
        modelBuilder.Entity<IdentityUserToken<Guid>>().ToTable("employee_tokens", Schemas.People);    }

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

            // Ids are UUIDv7 made by the domain, never by the database. Without this, EF treats a new child
            // added to a loaded collection (e.g. a serial unit) as an existing row and issues an UPDATE.
            entity.Property(nameof(Entity.Id)).ValueGeneratedNever();
            entity.Ignore(nameof(Entity.DomainEvents));
            entity.Property(nameof(Entity.Version)).IsRowVersion();

            // Soft delete: hide deleted rows from every query (see SoftDeleteInterceptor).
            var parameter = Expression.Parameter(type, "e");
            entity.HasQueryFilter(Expression.Lambda(
                Expression.Not(Expression.Property(parameter, nameof(Entity.IsDeleted))), parameter));

            // A deleted row must not block re-using its code/name/number: unique indexes only cover live rows.
            foreach (var index in entity.Metadata.GetIndexes().Where(i => i.IsUnique))
            {
                index.SetFilter(index.GetFilter() is { } existing
                    ? $"({existing}) AND is_deleted = false"
                    : "is_deleted = false");
            }
        }
    }
}
