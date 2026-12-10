using Erp101.Application.Abstractions.Data;
using Erp101.Application.Features.Organization.Projects.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Erp101.Domain.Organization;
using Erp101.Domain.Production;

namespace Erp101.Application.Features.Organization.Projects.Commands.CreateProductionCopy;

/// <summary>
/// Spec 19, T4 and T5: makes the new rows of a copy from the template's data and adds them to the context, with every id mapped to its
/// copy. Progress, quality state, posted consumables, models, orders, tasks and purchases are never read, so they are not copied.
/// </summary>
internal sealed class CopyBuilder(IApplicationDbContext db, ProductionCopySource source, Project project, IReadOnlyDictionary<Guid, string> codes)
{
    private readonly Dictionary<Guid, BomNode> _nodes = [];
    private readonly Dictionary<Guid, NodeVersion> _versions = [];
    private readonly List<(string From, string To)> _objects = [];

    /// <summary>The stored objects to copy before the save: file bytes and ready previews.</summary>
    public IReadOnlyList<(string From, string To)> ObjectCopies => _objects;

    public Result Build()
    {
        db.Projects.Add(project);
        CopyNodes();
        CopyVersions();
        CopyImpacts();
        CopyFiles();
        CopyRoutes();
        return Result.Success();
    }

    private void CopyNodes()
    {
        foreach (var (old, _) in source.Tree.Flatten())
        {
            var isRoot = old.IsRoot;
            var node = BomNode.CopyOf(old, project.Id, isRoot ? null : _nodes[old.ParentId!.Value].Id, codes[old.Id], isRoot ? project.Name : old.Name);
            _nodes[old.Id] = node;
            db.BomNodes.Add(node);
        }
    }

    private void CopyVersions()
    {
        foreach (var old in source.Versions)
        {
            if (!_nodes.TryGetValue(old.NodeId, out var node))
            {
                continue;
            }

            var version = NodeVersion.Create(node.Id, old.Number, old.Description, old.MaterialId);
            if (old.Retired)
            {
                version.Retire();
            }

            _versions[old.Id] = version;
            db.NodeVersions.Add(version);
        }

        foreach (var (oldId, node) in _nodes)
        {
            var own = _versions.Values.Where(v => v.NodeId == node.Id).ToList();
            var oldCurrent = source.Tree.Node(oldId)!.CurrentVersionId;
            if (!(oldCurrent is { } current && _versions.TryGetValue(current, out var mapped) && node.SetCurrentVersion(mapped).IsSuccess))
            {
                node.EnsureCurrentVersion(own); // K1: the template had none (or a stale one)
            }
        }

        foreach (var link in source.Links)
        {
            if (_versions.TryGetValue(link.InfluencerVersionId, out var influencer) && _versions.TryGetValue(link.AffectedVersionId, out var affected))
            {
                db.VersionLinks.Add(new VersionLink(influencer.Id, affected.Id));
            }
        }
    }

    private void CopyImpacts()
    {
        foreach (var old in source.Impacts)
        {
            if (_nodes.TryGetValue(old.InfluencerNodeId, out var influencer) && _nodes.TryGetValue(old.AffectedNodeId, out var affected))
            {
                db.NodeImpacts.Add(NodeImpact.Create(project.Id, influencer.Id, affected.Id, old.Description));
            }
        }
    }

    private void CopyFiles()
    {
        var folders = new Dictionary<Guid, Folder>();
        var pending = source.Folders.ToList();
        while (pending.Count > 0)
        {
            var ready = pending.Where(f => f.ParentId is null || folders.ContainsKey(f.ParentId.Value)).ToList();
            if (ready.Count == 0)
            {
                break; // a folder whose parent is gone is left out
            }

            foreach (var old in ready)
            {
                if (!_nodes.TryGetValue(old.OwnerId, out var owner))
                {
                    continue;
                }

                var created = Folder.Create(AttachmentOwnerType.BomNode, owner.Id, old.ParentId is { } parent ? folders[parent].Id : null, old.Name);
                if (created.IsSuccess)
                {
                    folders[old.Id] = created.Value;
                    db.Folders.Add(created.Value);
                }
            }

            pending.RemoveAll(ready.Contains);
        }

        foreach (var old in source.Files)
        {
            if (!_nodes.TryGetValue(old.OwnerId, out var owner))
            {
                continue;
            }

            var copy = old.CopyTo(owner.Id, old.FolderId is { } folder && folders.TryGetValue(folder, out var mapped) ? mapped.Id : null);
            db.Attachments.Add(copy);
            _objects.Add((old.StorageKey, copy.StorageKey));
            if (old.PreviewStatus == PreviewStatus.Ready && old.PreviewKey is not null && copy.PreviewKey is not null)
            {
                _objects.Add((old.PreviewKey, copy.PreviewKey));
            }

            if (source.Tree.Node(old.OwnerId)?.ImageId == old.Id)
            {
                owner.SetImage(copy.Id);
            }
        }
    }

    private void CopyRoutes()
    {
        var groups = new Dictionary<Guid, OperationGroup>();
        foreach (var old in source.Groups)
        {
            if (_nodes.TryGetValue(old.NodeId, out var node))
            {
                groups[old.Id] = OperationGroup.Create(node.Id, old.UnitCost);
                db.OperationGroups.Add(groups[old.Id]);
            }
        }

        var operations = new Dictionary<Guid, RoutingOperation>();
        foreach (var old in source.Operations)
        {
            if (!_nodes.TryGetValue(old.NodeId, out var node))
            {
                continue;
            }

            var copy = RoutingOperation.Create(node.Id, old.ToPlan());
            copy.SetCustomFields(old.CustomFields);
            if (old.GroupId is { } group && groups.TryGetValue(group, out var mappedGroup))
            {
                copy.SetGroup(mappedGroup.Id);
            }

            operations[old.Id] = copy;
        }

        foreach (var old in source.Operations.Where(o => operations.ContainsKey(o.Id)))
        {
            var copy = operations[old.Id];
            var inputs = new List<(OperationInputKind Kind, Guid RefId, decimal Quantity)>();
            foreach (var input in old.Inputs)
            {
                Guid? target = input.Kind switch
                {
                    OperationInputKind.Component => _nodes.TryGetValue(input.RefId, out var n) ? n.Id : null,
                    OperationInputKind.Operation => operations.TryGetValue(input.RefId, out var o) ? o.Id : null,
                    _ => input.RefId,
                };
                if (target is { } id)
                {
                    inputs.Add((input.Kind, id, input.Quantity));
                }
            }

            if (inputs.Count > 0)
            {
                copy.SetInputs(inputs);
            }

            if (old.Consumables.Count > 0)
            {
                copy.SetConsumables(old.Consumables.Select(c => (c.MaterialId, c.Quantity)));
            }

            db.Operations.Add(copy);
        }
    }
}
