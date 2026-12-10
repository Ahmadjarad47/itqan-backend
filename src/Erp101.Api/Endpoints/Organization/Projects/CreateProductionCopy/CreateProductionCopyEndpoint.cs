using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Organization.Projects.Commands.CreateProductionCopy;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Organization.Projects.CreateProductionCopy;

internal sealed class CreateProductionCopyEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("projects/{id:guid}/production-copies", async (Guid id, CreateProductionCopyRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
                (await sender.Send(new CreateProductionCopyCommand(id, r.Code, r.Name, r.ProductionQuantity, r.DueDate), ct))
                    .ToCreatedETagResult(response, c => c.Version, c => $"/api/v1/projects/{c.Id}"))
            .RequireAuthorization(Permissions.ProjectsManage)
            .WithTags(OrganizationTags.Projects)
            .WithSummary("إرسال قالب للإنتاج: نسخة مستقلة كاملة")
            .WithDescription("بيعمل نسخة إنتاج من القالب: الشجرة والإصدارات والعلاقات والملفات والمسار. بادئة code (قبل أول -) بتحلّ محل بادئة القالب بكل رموز المكوّنات. "
                + "400 Project.NotTemplate (نسخة)، 409 Project.CodeTaken، 400 Project.InvalidCode (نفس البادئة)، 409 BomNode.CodesTaken، 400 Project.CopyTooLarge، 503 File.StorageUnavailable. "
                + "الرد: id وcode وcopyNumber وnodeCount وvariableCount وversionCount وfileCount وoperationCount، مع ETag وLocation.");
}
