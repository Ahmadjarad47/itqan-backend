using Erp101.Domain.Production;

namespace Erp101.Application.Features.Production.Lines.Common;

internal static class LineMapping
{
    public static LineResponse ToResponse(this Line line) => new(line.Id, line.Code, line.Name, line.Kind, line.Version);
}
