using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Organization.ProjectModels.Common;
using Erp101.Domain.Bom;
using Erp101.Domain.Common;
using Erp101.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Organization.ProjectModels.Queries.GetModelConfiguration;

internal sealed class GetModelConfigurationQueryHandler(IApplicationDbContext db) : IQueryHandler<GetModelConfigurationQuery, ModelConfigurationResponse>
{
    public async ValueTask<Result<ModelConfigurationResponse>> Handle(GetModelConfigurationQuery query, CancellationToken cancellationToken)
    {
        var model = await db.ProjectModels.AsNoTracking().Include(m => m.Items).SingleOrDefaultAsync(m => m.Id == query.ModelId, cancellationToken);
        if (model is null)
        {
            return ProjectModelErrors.NotFound;
        }

        IReadOnlyList<ModelConfigurationItemResponse> items =
        [
            .. model.Items
                .OrderBy(i => i.NodeCode, CodeComparer.Instance)
                .Select(i => new ModelConfigurationItemResponse(
                    i.NodeId,
                    i.ParentNodeId,
                    i.NodeCode,
                    i.NodeName,
                    i.Quantity,
                    i.Unit,
                    i.VersionNumber,
                    i.VersionNumber is { } number ? NodeVersion.CodeOf(i.NodeCode, number) : null)),
        ];
        return new ModelConfigurationResponse(model.Id, model.Code, model.Name, model.ConfigurationKey, items);
    }
}
