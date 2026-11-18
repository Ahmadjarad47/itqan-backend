using Erp101.Application.Abstractions.Messaging;
using Erp101.Application.Features.Bom.Nodes.Common;

namespace Erp101.Application.Features.Bom.Nodes.Commands.SetNodeMaterials;

/// <summary>Spec 05b, P6: replaces the component's raw materials. <paramref name="ExpectedVersion"/> is the component's ETag.</summary>
public sealed record SetNodeMaterialsCommand(Guid Id, IReadOnlyList<NodeMaterialInput> Materials, uint ExpectedVersion) : ICommand<BomNodeResponse>;
