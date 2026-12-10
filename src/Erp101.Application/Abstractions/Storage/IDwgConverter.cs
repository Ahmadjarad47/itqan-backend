using Erp101.Domain.Common;

namespace Erp101.Application.Abstractions.Storage;

/// <summary>V1: turns a DWG drawing into a DXF one (LibreDWG's <c>dwg2dxf</c>). A file that cannot be converted is a failed <see cref="Result"/>.</summary>
public interface IDwgConverter
{
    /// <summary>The DXF bytes; the caller disposes the stream.</summary>
    Task<Result<Stream>> ConvertToDxfAsync(Stream dwg, CancellationToken cancellationToken);
}
