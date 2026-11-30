using Erp101.Api.Infrastructure;
using Erp101.Application.Common.Pagination;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchases;
using Erp101.Application.Features.Procurement.Purchases.Queries.GetPurchasesFull;
using Erp101.Domain.People;
using Erp101.Domain.Procurement;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Purchases.GetPurchases;

internal sealed class GetPurchasesEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("purchases", async (
                    ISender sender,
                    CancellationToken ct,
                    string? q = null,
                    string? kind = null,
                    Guid? projectId = null,
                    Guid? supplierId = null,
                    string? priority = null,
                    string? stage = null,
                    string? state = null,
                    string? view = null,
                    int page = 1,
                    int pageSize = 50,
                    Guid? involving = null,
                    bool withoutProject = false,
                    Guid? nodeId = null) =>
            {
                var parsedKind = KebabCaseEnum.ParseQuery<PurchaseKind>(kind, nameof(kind), out var kindProblem);
                if (kindProblem is not null)
                {
                    return kindProblem;
                }

                var parsedPriority = KebabCaseEnum.ParseQuery<PurchasePriority>(priority, nameof(priority), out var priorityProblem);
                if (priorityProblem is not null)
                {
                    return priorityProblem;
                }

                var parsedStage = KebabCaseEnum.ParseQuery<PurchaseStageKey>(stage, nameof(stage), out var stageProblem);
                if (stageProblem is not null)
                {
                    return stageProblem;
                }

                var parsedState = KebabCaseEnum.ParseQuery<PurchaseState>(state, nameof(state), out var stateProblem);
                if (stateProblem is not null)
                {
                    return stateProblem;
                }

                var full = ListView.IsFull(view, out var viewProblem);
                if (viewProblem is not null)
                {
                    return viewProblem;
                }

                var query = new GetPurchasesQuery(q, parsedKind, projectId, supplierId, parsedPriority, parsedStage, parsedState, new PageRequest(page, pageSize), involving, withoutProject, nodeId);
                return full
                    ? (await sender.Send(new GetPurchasesFullQuery(query), ct)).ToHttpResult()
                    : (await sender.Send(query, ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.ProcurementView)
            .WithTags(ProcurementTags.Purchases)
            .WithSummary("Purchase requests")
            .WithDescription("Newest number first, paged. q matches the number or title. kind: component | standalone | supply. priority: normal | high | urgent. "
                + "stage: the stage the request is waiting on (technical-info … warehouse-receipt). "
                + "state: open | completed | incoming | awaiting-quotes | awaiting-receipt | delayed | late. "
                + "supplierId: the chosen supplier; involving: chosen or quoted. withoutProject=true: requests of no project. nodeId: the component's request. "
                + "view=full: each item is what GET purchases/{id} returns (stages, contacts, quotes, mcdm, version) instead of the list row; same filters and paging.");
}
