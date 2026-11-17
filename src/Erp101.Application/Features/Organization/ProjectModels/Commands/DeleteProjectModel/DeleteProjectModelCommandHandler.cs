using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Common;

namespace Erp101.Application.Features.Organization.ProjectModels.Commands.DeleteProjectModel;

/// <summary>Units are loaded with the model so each deleted unit is written to audit_log.</summary>
internal sealed class DeleteProjectModelCommandHandler(IApplicationDbContext db, IUnitOfWork unitOfWork)
    : ICommandHandler<DeleteProjectModelCommand>
{
    public async ValueTask<Result> Handle(DeleteProjectModelCommand command, CancellationToken cancellationToken)
    {
        var loaded = await ProjectModelLoader.ForChangeAsync(db, command.Id, command.ExpectedVersion, cancellationToken);
        if (loaded.IsFailure)
        {
            return loaded.Error;
        }

        db.ProjectModels.Remove(loaded.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
