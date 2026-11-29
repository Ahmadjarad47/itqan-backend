using Erp101.Application.Common.Pagination;
using FluentValidation;

namespace Erp101.Application.Features.Procurement.Suppliers.Queries.GetSuppliers;

internal sealed class GetSuppliersQueryValidator : AbstractValidator<GetSuppliersQuery>
{
    public GetSuppliersQueryValidator()
    {
        RuleFor(q => q.Sort)
            .Must(sort => sort is null || GetSuppliersQuery.Sorts.Contains(sort))
            .WithMessage($"sort غير صالح. القيم المسموحة: {string.Join("، ", GetSuppliersQuery.Sorts)}.");
        RuleFor(q => q.Ids)
            .Must(ids => ids is null || ids.Count <= PageRequest.MaxPageSize)
            .WithMessage($"أقصى عدد للمعرّفات {PageRequest.MaxPageSize}.");
    }
}
