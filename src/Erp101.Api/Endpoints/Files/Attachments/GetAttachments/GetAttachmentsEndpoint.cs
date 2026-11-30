using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Files.Attachments.Queries.GetAttachments;
using Erp101.Domain.Files;
using Erp101.Domain.Procurement;
using Mediator;

namespace Erp101.Api.Endpoints.Files.Attachments.GetAttachments;

internal sealed class GetAttachmentsEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapGet("files", async (ISender sender, CancellationToken ct, string? ownerType = null, Guid? ownerId = null, string? subKey = null, string? kind = null, Guid? subId = null) =>
            {
                if (KebabCaseEnum.ParseQuery<AttachmentOwnerType>(ownerType, nameof(ownerType), out var ownerProblem) is not { } owner || ownerId is not { } id)
                {
                    return ownerProblem ?? Results.BadRequest(new { detail = "ownerType and ownerId are required." });
                }

                var stage = KebabCaseEnum.ParseQuery<PurchaseStageKey>(subKey, nameof(subKey), out var stageProblem);
                if (stageProblem is not null)
                {
                    return stageProblem;
                }

                var parsedKind = KebabCaseEnum.ParseQuery<AttachmentKind>(kind, nameof(kind), out var kindProblem);
                return kindProblem ?? (await sender.Send(new GetAttachmentsQuery(owner, id, stage, parsedKind, subId), ct)).ToHttpResult();
            })
            .WithTags(FilesTags.Files)
            .WithSummary("The files of one owner")
            .WithDescription("ownerType and ownerId are required; subKey narrows a purchase request to one stage, kind to one kind. Oldest first; component pictures (kind image) are left out unless kind=image is asked for. "
                + "Needs the owner's view permission (component projects.view, card and stock movement inventory.view, purchase procurement.view, task: its assignee or tasks.manage).");
}
