using Erp101.Api.Infrastructure;
using Erp101.Application.Features.Procurement.Suppliers.Commands.CreateSupplier;
using Erp101.Domain.People;
using Mediator;

namespace Erp101.Api.Endpoints.Procurement.Suppliers.CreateSupplier;

internal sealed class CreateSupplierEndpoint : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.MapPost("suppliers", async (CreateSupplierRequest r, ISender sender, HttpResponse response, CancellationToken ct) =>
            {
                var command = new CreateSupplierCommand(
                    r.Name ?? string.Empty, r.Category ?? string.Empty, r.Rating, r.ContactPerson ?? string.Empty, r.Phone ?? string.Empty,
                    r.Email ?? string.Empty, r.City ?? string.Empty);
                return (await sender.Send(command, ct)).ToCreatedETagResult(response, s => s.Version, s => $"/api/v1/suppliers/{s.Id}");
            })
            .RequireAuthorization(Permissions.SuppliersManage)
            .WithTags(ProcurementTags.Suppliers)
            .WithSummary("Create a supplier")
            .WithDescription("name is required and unique (409 Supplier.NameTaken). rating is 1 to 5.");
}
