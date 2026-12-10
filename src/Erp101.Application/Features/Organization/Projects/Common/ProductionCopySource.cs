using Erp101.Application.Abstractions.Data;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Erp101.Domain.Organization;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Common;

/// <summary>Spec 19, T4: a template's tree, versions, relations, files and routes, read once (not tracked) for the preview and the copy.</summary>
internal sealed class ProductionCopySource
{
    private ProductionCopySource(
        Project project,
        BomTree tree,
        List<NodeVersion> versions,
        List<NodeImpact> impacts,
        List<VersionLink> links,
        List<Folder> folders,
        List<Attachment> files,
        List<OperationGroup> groups,
        List<RoutingOperation> operations)
    {
        Project = project;
        Tree = tree;
        Versions = versions;
        Impacts = impacts;
        Links = links;
        Folders = folders;
        Files = files;
        Groups = groups;
        Operations = operations;
    }

    public Project Project { get; }

    public BomTree Tree { get; }

    public List<NodeVersion> Versions { get; }

    public List<NodeImpact> Impacts { get; }

    public List<VersionLink> Links { get; }

    public List<Folder> Folders { get; }

    public List<Attachment> Files { get; }

    public List<OperationGroup> Groups { get; }

    public List<RoutingOperation> Operations { get; }

    public static async Task<ProductionCopySource> LoadAsync(IApplicationDbContext db, Project project, CancellationToken cancellationToken)
    {
        var nodes = await db.BomNodes.AsNoTracking().Include(n => n.Materials).Where(n => n.ProjectId == project.Id).ToListAsync(cancellationToken);
        var nodeIds = nodes.Select(n => n.Id).ToList();
        var versions = await db.NodeVersions.AsNoTracking().Where(v => nodeIds.Contains(v.NodeId)).OrderBy(v => v.Number).ToListAsync(cancellationToken);
        var impacts = await db.NodeImpacts.AsNoTracking().Where(i => i.ProjectId == project.Id).ToListAsync(cancellationToken);
        var versionIds = versions.Select(v => v.Id).ToList();
        var links = await db.VersionLinks.AsNoTracking().Where(l => versionIds.Contains(l.InfluencerVersionId)).ToListAsync(cancellationToken);
        var folders = await db.Folders.AsNoTracking()
            .Where(f => f.OwnerType == AttachmentOwnerType.BomNode && nodeIds.Contains(f.OwnerId)).ToListAsync(cancellationToken);
        var files = await db.Attachments.AsNoTracking()
            .Where(a => a.OwnerType == AttachmentOwnerType.BomNode && nodeIds.Contains(a.OwnerId)).ToListAsync(cancellationToken);
        var groups = await db.OperationGroups.AsNoTracking().Where(g => nodeIds.Contains(g.NodeId)).ToListAsync(cancellationToken);
        var operations = await db.Operations.AsNoTracking().Include(o => o.Inputs).Include(o => o.Consumables)
            .Where(o => nodeIds.Contains(o.NodeId)).OrderBy(o => o.Sequence).ToListAsync(cancellationToken);
        return new ProductionCopySource(project, new BomTree(nodes), versions, impacts, links, folders, files, groups, operations);
    }

    public ProductionCopyCounts Counts() => new(
        Tree.Count,
        Tree.Nodes.Count(n => n.IsVariable),
        Versions.Count,
        Impacts.Count,
        Files.Count,
        Files.Sum(f => f.Size),
        Operations.Count);

    /// <summary>T3: the code every component gets in the copy; the root takes the project code (B1).</summary>
    public Dictionary<Guid, string> NewCodes(string newProjectCode)
    {
        var oldPrefix = ProductionCopyCodes.PrefixOf(Project.Code);
        var newPrefix = ProductionCopyCodes.PrefixOf(newProjectCode);
        return Tree.Nodes.ToDictionary(n => n.Id, n => n.IsRoot ? newProjectCode.Trim() : ProductionCopyCodes.Remap(n.Code, oldPrefix, newPrefix));
    }

    /// <summary>T3, B4: the new codes that already exist anywhere (deleted components keep their codes too), plus the project code if taken.</summary>
    public static async Task<List<string>> ConflictsAsync(IApplicationDbContext db, Dictionary<Guid, string> codes, CancellationToken cancellationToken)
    {
        var wanted = codes.Values.ToList();
        var taken = await db.BomNodes.IgnoreQueryFilters().AsNoTracking().Where(n => wanted.Contains(n.Code)).Select(n => n.Code).ToListAsync(cancellationToken);
        return [.. taken.Distinct().OrderBy(c => c, CodeComparer.Instance)];
    }

    /// <summary>T8 and T3's length rule.</summary>
    public Result CheckLimits(Dictionary<Guid, string> codes)
    {
        if (Tree.Count > ProductionCopyLimits.MaxNodes)
        {
            return ProjectErrors.CopyTooLarge($"المشروع أكبر من الحد المسموح للنسخ ({ProductionCopyLimits.MaxNodes} مكوّن).");
        }

        if (Files.Sum(f => f.Size) > ProductionCopyLimits.MaxFileBytes)
        {
            return ProjectErrors.CopyTooLarge("حجم ملفات المشروع أكبر من الحد المسموح للنسخ (5 غيغابايت).");
        }

        return codes.Values.Any(c => c.Length > BomNode.CodeMaxLength)
            ? ProjectErrors.InvalidCode($"رمز المشروع يعطي رموز مكوّنات أطول من {BomNode.CodeMaxLength} حرفاً. استعمل بادئة أقصر.")
            : Result.Success();
    }
}
