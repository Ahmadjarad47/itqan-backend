using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Suppliers.Commands.DeleteSupplier;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Suppliers.DeleteSupplier;

internal sealed class DeleteSupplierEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapDelete("suppliers/{id:guid}", async (Guid id, ISender sender, HttpRequest request, CancellationToken ct) =>
            {
                if (request.ReadIfMatch(out var problem) is not { } version)
                {
                    return problem!;
                }

                return (await sender.Send(new DeleteSupplierCommand(id, version), ct)).ToHttpResult();
            })
            .RequireAuthorization(Permissions.SuppliersManage)
            .WithTags(ProcurementTags.Suppliers)
            .WithSummary("Delete a supplier (If-Match)")
            .WithDescription("Refused while any purchase request uses it as a contact, a quote or the chosen supplier (409 Supplier.InUse).");
}
