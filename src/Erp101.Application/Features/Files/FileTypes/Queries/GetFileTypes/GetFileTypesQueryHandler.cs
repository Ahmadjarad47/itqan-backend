using Erp101.Application.Abstractions.Data;
using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.FileTypes.Common;
using Erp101.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace Erp101.Application.Features.Files.FileTypes.Queries.GetFileTypes;

internal sealed class GetFileTypesQueryHandler(IApplicationDbContext db) : IQueryHandler<GetFileTypesQuery, IReadOnlyList<FileTypeResponse>>
{
    public async ValueTask<Result<IReadOnlyList<FileTypeResponse>>> Handle(GetFileTypesQuery query, CancellationToken cancellationToken)
    {
        var rules = await db.FileTypeRules.AsNoTracking().ToListAsync(cancellationToken);
        IReadOnlyList<FileTypeResponse> list = rules.OrderBy(r => (int)r.Kind).Select(r => r.ToResponse()).ToList();
        return Result.Success(list);
    }
}
