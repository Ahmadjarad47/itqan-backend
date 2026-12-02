using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Operations.Commands.UpdateOperation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Operations.UpdateOperation;

internal sealed class UpdateOperationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("operations/{id:guid}", async (Guid id, UpdateOperationRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new UpdateOperationCommand(
                    id,
                    r.Sequence,
                    r.Name,
                    r.Description ?? string.Empty,
                    r.Location,
                    r.WorkstationId,
                    r.DepartmentId,
                    r.CompanyHourlyRate,
                    r.Subcontractor ?? string.Empty,
                    r.ExternalUnitCost,
                    r.EarliestStart,
                    r.LatestFinish,
                    r.PlannedHours,
                    r.SetupMinutes,
                    r.RunMinutesPerUnit,
                    r.Instructions ?? string.Empty,
                    r.Inputs ?? [],
                    r.Consumables ?? [],
                    version,
                    r.CostMode,
                    r.LumpUnitCost,
                    r.MachineHourlyRate,
                    r.WorkerHourlyRate);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, o => o.Version);
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Operations)
            .WithSummary("تعديل بيانات التخطيط (If-Match)")
            .WithDescription("التسلسل والاسم والمكان وحقوله والتواريخ والأزمنة والتعليمات والمدخلات والمستهلكات (كل قائمة بتنبدّل كلها)، وطريقة التكلفة: costMode hourly | lump مع machineHourlyRate وworkerHourlyRate وlumpUnitCost (ما انبعت بيضل متل ما هو، وسعر الآلة بيضل لو تغيّر سعر المحطة). "
                + "inputs: kind component | operation | material (بطاقة raw). consumables: [{ materialId (بطاقة consumable), quantity لكل قطعة }]. "
                + "المكوّن المُدخل لازم يكون تحت مكوّن العملية، والعملية المُدخلة قبلها بنفس المسار أو من مسار ابن مباشر.");
}
