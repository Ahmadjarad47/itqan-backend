using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Production.Operations.Commands.CreateOperation;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Production.Operations.CreateOperation;

internal sealed class CreateOperationEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("nodes/{nodeId:guid}/operations", async (
                    Guid nodeId, CreateOperationRequest? body, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var r = body ?? new CreateOperationRequest();
                var command = new CreateOperationCommand(
                    nodeId,
                    r.Sequence,
                    r.Name,
                    r.Description,
                    r.Location,
                    r.WorkstationId,
                    r.DepartmentId,
                    r.CompanyHourlyRate,
                    r.Subcontractor,
                    r.ExternalUnitCost,
                    r.EarliestStart,
                    r.LatestFinish,
                    r.PlannedHours,
                    r.SetupMinutes,
                    r.RunMinutesPerUnit,
                    r.Instructions,
                    r.Inputs,
                    r.CostMode,
                    r.LumpUnitCost,
                    r.MachineHourlyRate,
                    r.WorkerHourlyRate);
                return (await sender.Send(command, ct)).ToCreatedETagResult(response, o => o.Version, o => $"/api/v1/operations/{o.Id}");
            })
            .RequireAuthorization(Permissions.RoutingEdit)
            .WithTags(ProductionTags.Operations)
            .WithSummary("إضافة عملية لمسار مكوّن")
            .WithDescription("بس لمكوّن قراره make أو assemble (422 Operation.NotMakeComponent). كل الحقول اختيارية: التسلسل آخر رقم + 10، "
                + "والبداية تاني يوم بعد آخر عملية (أو اليوم) لمدة 3 أيام، 8 ساعات، تجهيز 15 دقيقة، تشغيل 30 دقيقة للقطعة. "
                + "location: internal | company | external (الداخلية بالمصنع بسعر بالساعة costMode=hourly: machineHourlyRate وworkerHourlyRate، أو مبلغ مقطوع للقطعة costMode=lump مع lumpUnitCost؛ "
                + "اختيار محطة بدون machineHourlyRate بينسخ سعرها اليوم وبيحتفظ فيه للعملية؛ «داخل الشركة» و«خارجي» بنفس الحقول: subcontractor وexternalUnitCost للعنصر).  inputs: [{ kind: component | operation, refId, quantity }].");
}
