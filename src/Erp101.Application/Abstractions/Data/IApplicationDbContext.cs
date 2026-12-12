using Erp101.Domain.Bom;
using Erp101.Domain.CustomFields;
using Erp101.Domain.Files;
using Erp101.Domain.Inventory;
using Erp101.Domain.Organization;
using Erp101.Domain.People;
using Erp101.Domain.Procurement;
using Erp101.Domain.Production;
using Erp101.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Abstractions.Data;

/// <summary>
/// The tables handlers read and write, without knowing PostgreSQL. Each part adds its sets here.
/// Writes are committed with <see cref="IUnitOfWork.SaveChangesAsync"/>.
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Department> Departments { get; }

    DbSet<Role> Roles { get; }

    DbSet<Employee> Employees { get; }

    // Part 02 — organization hierarchy.
    DbSet<CompanyProfile> CompanyProfiles { get; }

    DbSet<Program> Programs { get; }

    DbSet<Project> Projects { get; }

    /// <summary>Serial units are loaded and changed through their model (<c>Include(m => m.Units)</c>).</summary>
    DbSet<ProjectModel> ProjectModels { get; }

    // Part 03 — product tree. One row per component; a tree is all the nodes of a project.
    DbSet<BomNode> BomNodes { get; }

    // Part 13 — versions of variable components, the influence between components, and the compatibility matrix.
    DbSet<NodeVersion> NodeVersions { get; }

    DbSet<NodeImpact> NodeImpacts { get; }

    DbSet<VersionLink> VersionLinks { get; }

    // Part 04 — production.
    DbSet<Workstation> Workstations { get; }

    DbSet<StationOperation> StationOperations { get; }

    DbSet<Line> Lines { get; }

    DbSet<OperationGroup> OperationGroups { get; }

    /// <summary>Inputs are loaded and changed through their operation (<c>Include(o => o.Inputs)</c>).</summary>
    DbSet<RoutingOperation> Operations { get; }

    // Part 05 — warehouses. Shelves load through their warehouse, stock locations through their card.
    DbSet<Warehouse> Warehouses { get; }

    DbSet<CatalogOption> CatalogOptions { get; }

    DbSet<Material> Materials { get; }

    /// <summary>Spec 13: the signed contracts turned into work. Reservations are loaded and changed through their order.</summary>
    DbSet<ProductionOrder> ProductionOrders { get; }

    /// <summary>Append only (S7): handlers add movements, never change or remove them.</summary>
    DbSet<StockMovement> StockMovements { get; }

    // Part 05b — material requisitions (lines load through their requisition).
    DbSet<Requisition> Requisitions { get; }

    // Part 06 — procurement. Stages, contacts and quotes load through their request (Include).
    DbSet<Supplier> Suppliers { get; }

    DbSet<PurchaseRequest> PurchaseRequests { get; }

    // Part 07 — tasks. Progress and history load through their task (Include); chat is outside the task's aggregate.
    DbSet<WorkTask> Tasks { get; }

    DbSet<TaskMessage> TaskMessages { get; }

    DbSet<TaskChatRead> TaskChatReads { get; }

    // Part 08 — custom field definitions. The values live on the records themselves (jsonb).
    DbSet<FieldDefinition> FieldDefinitions { get; }

    // Part 09 — file metadata. The bytes live in object storage (IFileStorage).
    DbSet<Attachment> Attachments { get; }

    DbSet<FileTypeRule> FileTypeRules { get; }

    // Part 18 — the folders of a component's files.
    DbSet<Folder> Folders { get; }
}
