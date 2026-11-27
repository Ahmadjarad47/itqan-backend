using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Files.Attachments.Common;

namespace Erp101.Application.Features.Files.Attachments.Queries.GetAttachmentById;

public sealed record GetAttachmentByIdQuery(Guid Id) : IQuery<AttachmentResponse>;
