using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Suppliers.Commands.UpdateSupplier;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Suppliers.UpdateSupplier;

internal sealed class UpdateSupplierEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPut("suppliers/{id:guid}", async (Guid id, UpdateSupplierRequest r, ISender sender, HttpContext http, CancellationToken ct) =>
            {
                if (http.Request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                var command = new UpdateSupplierCommand(
                    id, r.Name ?? string.Empty, r.Category ?? string.Empty, r.Rating, r.ContactPerson ?? string.Empty, r.Phone ?? string.Empty,
                    r.Email ?? string.Empty, r.City ?? string.Empty, version);
                return (await sender.Send(command, ct)).ToETagResult(http.Response, s => s.Version);
            })
            .RequireAuthorization(Permissions.SuppliersManage)
            .WithTags(ProcurementTags.Suppliers)
            .WithSummary("Update a supplier (If-Match)");
}
