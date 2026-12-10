using Erp101.Application.Abstractions.Storage;
using Erp101.Domain.Common;

namespace Erp101.IntegrationTests.Files;

/// <summary>Stands in for <c>dwg2dxf</c> in the tests: converts to fixed bytes, or fails when told to.</summary>
public sealed class FakeDwgConverter : IDwgConverter
{
    public static readonly byte[] Dxf = "0\nSECTION\n2\nHEADER\n0\nENDSEC\n0\nEOF\n"u8.ToArray();

    public bool Fail { get; set; }

    public Task<Result<Stream>> ConvertToDxfAsync(Stream dwg, CancellationToken cancellationToken) =>
        Task.FromResult<Result<Stream>>(Fail ? Error.Failure("File.DwgConversionFailed", "fake failure") : new MemoryStream(Dxf));
}
