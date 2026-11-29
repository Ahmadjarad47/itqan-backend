using Microsoft.AspNetCore.Http.Metadata;

namespace Erp101.Api.Infrastructure;

/// <summary>How large the body of one endpoint may be. Endpoints without it get <see cref="BodyLimitMiddleware"/>'s default.</summary>
public sealed record BodyLimit(long? MaxRequestBodySize) : IRequestSizeLimitMetadata;
