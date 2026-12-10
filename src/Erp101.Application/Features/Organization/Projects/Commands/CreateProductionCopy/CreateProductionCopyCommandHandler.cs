using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Abstractions.Storage;
using Erp101.Application.Features.Organization.Projects.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Files;
using Erp101.Domain.Organization;
using Erp101.Domain.Production;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.Projects.Commands.CreateProductionCopy;

/// <summary>
/// Spec 19: the whole copy is one save, so all rows or none (T8). The stored objects are copied first and removed again when the
/// save does not happen. The audit log and the live events come from the saved rows (T10).
/// </summary>
internal sealed class CreateProductionCopyCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork, IFileStorage storage)
    : ICommandHandler<CreateProductionCopyCommand, ProductionCopyResponse>
{
    public async ValueTask<Result<ProductionCopyResponse>> Handle(CreateProductionCopyCommand command, CancellationToken cancellationToken)
    {
        var template = await db.Projects.AsNoTracking().SingleOrDefaultAsync(p => p.Id == command.SourceId, cancellationToken);
        if (template is null)
        {
            return ProjectErrors.NotFound;
        }

        if (!template.IsTemplate)
        {
            return ProjectErrors.NotTemplate; // T2
        }

        var code = command.Code.Trim();
        if (await db.Projects.IgnoreQueryFilters().AnyAsync(p => p.Code == code, cancellationToken))
        {
            return ProjectErrors.CodeTaken; // P2
        }

        var prefixes = ProductionCopyCodes.CheckPrefixes(template.Code, code);
        if (prefixes.IsFailure)
        {
            return prefixes.Error; // T3
        }

        var source = await ProductionCopySource.LoadAsync(db, template, cancellationToken);
        if (source.Tree.Root is null)
        {
            return BomNodeErrors.NotFound;
        }

        var codes = source.NewCodes(code);
        var limits = source.CheckLimits(codes);
        if (limits.IsFailure)
        {
            return limits.Error; // T8
        }

        var conflicts = await ProductionCopySource.ConflictsAsync(db, codes, cancellationToken);
        if (conflicts.Count > 0)
        {
            return BomNodeErrors.CodesTaken(conflicts); // T3, B4
        }

        var copyNumber = (await db.Projects.IgnoreQueryFilters()
            .Where(p => p.SourceProjectId == template.Id).Select(p => p.CopyNumber).MaxAsync(cancellationToken) ?? 0) + 1;
        var project = Project.CreateProductionCopy(template, code, command.Name, command.ProductionQuantity, command.DueDate, copyNumber);
        var copy = new CopyBuilder(db, source, project, codes);
        var built = copy.Build();
        if (built.IsFailure)
        {
            return built.Error;
        }

        var stored = new List<string>();
        try
        {
            var copied = await CopyObjectsAsync(copy.ObjectCopies, stored, cancellationToken);
            if (copied.IsFailure)
            {
                await RemoveAsync(stored);
                return copied.Error; // 503: nothing saved
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await RemoveAsync(stored);
            throw;
        }

        var counts = source.Counts();
        return new ProductionCopyResponse(
            project.Id, project.Code, copyNumber, counts.NodeCount, counts.VariableCount, counts.VersionCount, counts.FileCount, counts.OperationCount, project.Version);
    }

    private async Task<Result> CopyObjectsAsync(IReadOnlyList<(string From, string To)> copies, List<string> stored, CancellationToken cancellationToken)
    {
        foreach (var (from, to) in copies)
        {
            stored.Add(to); // listed before the call: a copy that failed half way is removed too
            var result = await storage.CopyAsync(from, to, cancellationToken);
            if (result.IsFailure)
            {
                return result.Error.Type == ErrorType.NotFound ? FileErrors.StorageUnavailable : result;
            }
        }

        return Result.Success();
    }

    private async Task RemoveAsync(IEnumerable<string> keys)
    {
        foreach (var key in keys)
        {
            await storage.DeleteAsync(key, CancellationToken.None);
        }
    }
}
